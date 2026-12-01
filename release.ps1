<#
.SYNOPSIS
    SkyWeave Automated Release Build Script
.DESCRIPTION
    Builds, tests, publishes self-contained win-x64 binaries, and packages
    SkyWeave into both an Inno Setup installer (.exe) and a portable archive (.zip).
#>
param(
    [string]$Configuration = "Release",
    [string]$Version = "1.0.0",
    [switch]$SkipTests = $false
)

$ErrorActionPreference = "Stop"
$ScriptDir = $PSScriptRoot

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "       SkyWeave v$Version Automated Release Pipeline      " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# Step 1: Terminate running instances to release file locks
Write-Host "`n[1/8] Checking for running SkyWeave instances..." -ForegroundColor Yellow
$running = Get-Process -Name "SkyWeave*" -ErrorAction SilentlyContinue
if ($running) {
    Write-Host "Stopping running SkyWeave processes ($($running.Count))..." -ForegroundColor Yellow
    $running | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 1
}
Write-Host "Processes cleared." -ForegroundColor Green

# Step 2: Sync bridge packages and regenerate layout.json manifests
Write-Host "`n[2/8] Generating in-sim bridge package layouts..." -ForegroundColor Yellow
$buildLayoutScript = Join-Path $ScriptDir "bridge\build-layout.ps1"
$sourceBridge = Join-Path $ScriptDir "bridge\SkyWeaveWeatherBridge"
$packagedBridge = Join-Path $ScriptDir "bridge\Packages\skyweave-weather-bridge-package"
if (Test-Path $buildLayoutScript) {
    & $buildLayoutScript -PackagePath $sourceBridge
    if (Test-Path $packagedBridge) {
        & $buildLayoutScript -PackagePath $packagedBridge
    }
    Write-Host "Bridge layouts generated." -ForegroundColor Green
} else {
    Write-Host "Warning: build-layout.ps1 not found, skipping layout build." -ForegroundColor DarkYellow
}

# Step 3: Sync bridge to local MSFS Community folder if present
Write-Host "`n[3/8] Checking local MSFS Community folder..." -ForegroundColor Yellow
$communityCandidates = @()
$cfgFiles = @(
    "$env:LOCALAPPDATA\Packages\Microsoft.Limitless_8wekyb3d8bbwe\LocalCache\UserCfg.opt",
    "$env:APPDATA\Microsoft Flight Simulator 2024\UserCfg.opt"
)
foreach ($cfg in $cfgFiles) {
    if (Test-Path $cfg) {
        $match = Select-String -Path $cfg -Pattern '^\s*InstalledPackagesPath\s+"([^"]+)"' | Select-Object -First 1
        if ($match) {
            $pkgPath = $match.Matches[0].Groups[1].Value
            $commFromCfg = Join-Path $pkgPath "Community"
            if (Test-Path $commFromCfg) { $communityCandidates += $commFromCfg }
        }
    }
}
$communityCandidates += @(
    "$env:LOCALAPPDATA\Packages\Microsoft.Limitless_8wekyb3d8bbwe\LocalCache\Packages\Community",
    "$env:APPDATA\Microsoft Flight Simulator 2024\Packages\Community"
)
foreach ($comm in ($communityCandidates | Select-Object -Unique)) {
    if (Test-Path $comm) {
        $destBridge = Join-Path $comm "SkyWeaveWeatherBridge"
        Write-Host "Syncing bridge to $destBridge..." -ForegroundColor Cyan
        Copy-Item -Path $sourceBridge -Destination $comm -Recurse -Force
        Write-Host "Community bridge synchronized." -ForegroundColor Green
        break
    }
}

# Step 4: Clean & Build Solution (warnings as errors)
Write-Host "`n[4/8] Compiling solution ($Configuration /warnaserror)..." -ForegroundColor Yellow
$slnPath = Join-Path $ScriptDir "SkyWeave.sln"
dotnet build $slnPath -c $Configuration /warnaserror
if ($LASTEXITCODE -ne 0) {
    Write-Error "Solution build failed with exit code $LASTEXITCODE."
    exit $LASTEXITCODE
}
Write-Host "Build succeeded with 0 errors, 0 warnings." -ForegroundColor Green

# Step 5: Run Automated Tests (.NET + Bridge JS)
if (-not $SkipTests) {
    Write-Host "`n[5/8] Running .NET and JS test suites..." -ForegroundColor Yellow
    dotnet test $slnPath -c $Configuration --no-build --nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Error ".NET tests failed with exit code $LASTEXITCODE."
        exit $LASTEXITCODE
    }
    $bridgeTest = Join-Path $ScriptDir "tests\bridge-transitions.test.cjs"
    if (Test-Path $bridgeTest) {
        node --test $bridgeTest
        if ($LASTEXITCODE -ne 0) {
            Write-Error "Bridge JS tests failed with exit code $LASTEXITCODE."
            exit $LASTEXITCODE
        }
    }
    Write-Host "All test suites passed successfully." -ForegroundColor Green
} else {
    Write-Host "`n[5/8] Skipping test execution (-SkipTests specified)." -ForegroundColor DarkYellow
}

# Step 6: Publish Self-Contained Desktop App
Write-Host "`n[6/8] Publishing SkyWeave.App ($Version win-x64 self-contained)..." -ForegroundColor Yellow
$appProj = Join-Path $ScriptDir "src\SkyWeave.App\SkyWeave.App.csproj"
$publishDir = Join-Path $ScriptDir "bin\Release\App"
# Wipe first: a stale mix of framework-dependent and self-contained files ships a broken EXE.
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
# Self-contained win-x64: users must not need a .NET 8 install. Never single-file (breaks managed SimConnect).
dotnet publish $appProj -c $Configuration -r win-x64 --self-contained true -o $publishDir
if ($LASTEXITCODE -ne 0) {
    Write-Error "App publish failed with exit code $LASTEXITCODE."
    exit $LASTEXITCODE
}
Write-Host "Published to $publishDir" -ForegroundColor Green

# Guard: verify self-contained runtime + SimConnect + Web EFB + AtmosphereMod payload
$runtimeConfig = Join-Path $publishDir "SkyWeave.App.runtimeconfig.json"
$hasIncludedFrameworks = Select-String -Path $runtimeConfig -Pattern "includedFrameworks" -Quiet
if (-not (Test-Path (Join-Path $publishDir "hostfxr.dll")) -or -not $hasIncludedFrameworks) {
    Write-Error "Publish is not self-contained (missing hostfxr.dll or includedFrameworks). Refusing to package."
    exit 1
}
if (-not (Test-Path (Join-Path $publishDir "Microsoft.FlightSimulator.SimConnect.dll")) -or
    -not (Test-Path (Join-Path $publishDir "SimConnect.dll"))) {
    Write-Error "SimConnect assemblies missing from publish output. Refusing to package."
    exit 1
}
if (-not (Test-Path (Join-Path $publishDir "wwwroot\index.html"))) {
    Write-Error "Web EFB static assets (wwwroot\index.html) missing from publish output. Refusing to package."
    exit 1
}
if (-not (Test-Path (Join-Path $ScriptDir "atmosphere\payload\AtmosphereMod.addon64"))) {
    Write-Error "AtmosphereMod payload missing. Refusing to package."
    exit 1
}
Write-Host "Self-contained publish verified (hostfxr + SimConnect + wwwroot + AtmosphereMod present)." -ForegroundColor Green

# Step 7: Compile Inno Setup Installer
Write-Host "`n[7/8] Compiling Inno Setup installer..." -ForegroundColor Yellow
$isccCandidates = @(
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
)
$isccPath = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $isccPath) {
    $command = Get-Command "iscc.exe" -ErrorAction SilentlyContinue
    if ($command) { $isccPath = $command.Source }
}

if (-not $isccPath) {
    Write-Error "Inno Setup compiler (ISCC.exe) not found. Please install Inno Setup 6."
    exit 1
}

$installerIss = Join-Path $ScriptDir "installer.iss"
& $isccPath "/DAppVersion=$Version" $installerIss
if ($LASTEXITCODE -ne 0) {
    Write-Error "Inno Setup compilation failed with exit code $LASTEXITCODE."
    exit $LASTEXITCODE
}

# Step 8: Build Portable ZIP & Compute SHA-256 Checksums
Write-Host "`n[8/8] Packaging portable archive & SHA-256 checksums..." -ForegroundColor Yellow
$outDir = Join-Path $ScriptDir "bin\Release\Installer"
$installerExe = Join-Path $outDir "SkyWeave-Setup-$Version.exe"
if (-not (Test-Path $installerExe)) {
    Write-Error "Installer executable not found at expected path: $installerExe"
    exit 1
}

$portableZip = Join-Path $outDir "SkyWeave-$Version-win-x64-portable.zip"
if (Test-Path $portableZip) { Remove-Item $portableZip -Force }

$portableStage = Join-Path $env:TEMP "SkyWeave-$Version-portable-stage"
if (Test-Path $portableStage) { Remove-Item $portableStage -Recurse -Force }
New-Item -ItemType Directory -Path $portableStage | Out-Null

Copy-Item -Path (Join-Path $publishDir "*") -Destination $portableStage -Recurse -Force
if (Test-Path (Join-Path $ScriptDir "LICENSE")) { Copy-Item (Join-Path $ScriptDir "LICENSE") $portableStage -Force }
if (Test-Path (Join-Path $ScriptDir "THIRD-PARTY-NOTICES.md")) { Copy-Item (Join-Path $ScriptDir "THIRD-PARTY-NOTICES.md") $portableStage -Force }
Copy-Item -Path (Join-Path $ScriptDir "atmosphere") -Destination (Join-Path $portableStage "atmosphere") -Recurse -Force
$portableBridgeDest = Join-Path $portableStage "bridge"
New-Item -ItemType Directory -Path $portableBridgeDest -Force | Out-Null
Copy-Item -Path $sourceBridge -Destination (Join-Path $portableBridgeDest "SkyWeaveWeatherBridge") -Recurse -Force

Compress-Archive -Path (Join-Path $portableStage "*") -DestinationPath $portableZip -CompressionLevel Optimal -Force
Remove-Item $portableStage -Recurse -Force

$exeItem = Get-Item $installerExe
$zipItem = Get-Item $portableZip
$exeHash = (Get-FileHash -Path $installerExe -Algorithm SHA256).Hash
$zipHash = (Get-FileHash -Path $portableZip -Algorithm SHA256).Hash

$checksumFile = Join-Path $outDir "SHA256SUMS.txt"
$checksumContent = @(
    "$exeHash  $($exeItem.Name)",
    "$zipHash  $($zipItem.Name)"
) -join "`n"
[IO.File]::WriteAllText($checksumFile, $checksumContent + "`n", [Text.UTF8Encoding]::new($false))

$exeSizeMb = [math]::Round($exeItem.Length / 1MB, 2)
$zipSizeMb = [math]::Round($zipItem.Length / 1MB, 2)

Write-Host "`n==========================================================" -ForegroundColor Green
Write-Host "             RELEASE BUILD COMPLETED SUCCESSFULLY         " -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Green
Write-Host "Version:   $Version" -ForegroundColor White
Write-Host "Installer: $($exeItem.FullName) ($exeSizeMb MB)" -ForegroundColor White
Write-Host "SHA-256:   $exeHash" -ForegroundColor White
Write-Host "Portable:  $($zipItem.FullName) ($zipSizeMb MB)" -ForegroundColor White
Write-Host "SHA-256:   $zipHash" -ForegroundColor White
Write-Host "Checksums: $checksumFile" -ForegroundColor White
Write-Host "==========================================================`n" -ForegroundColor Green
