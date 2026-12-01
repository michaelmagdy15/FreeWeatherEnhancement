; SkyWeave Installer Script for Inno Setup
; Compile with Inno Setup 6.x

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

[Setup]
AppName=SkyWeave
AppVersion={#AppVersion}
AppPublisher=MITRIXO / FSMADDNESSPILOT
AppPublisherURL=https://skyweave.mitrixo.com
AppSupportURL=https://github.com/michaelmagdy15/FreeWeatherEnhancement/issues
AppUpdatesURL=https://github.com/michaelmagdy15/FreeWeatherEnhancement/releases
DefaultDirName={autopf}\SkyWeave
DefaultGroupName=SkyWeave
AllowNoIcons=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=bin\Release\Installer
OutputBaseFilename=SkyWeave-Setup-{#AppVersion}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
SetupIconFile=src\SkyWeave.App\Assets\SkyWeave.ico
UninstallDisplayIcon={app}\SkyWeave.App.exe
UninstallDisplayName=SkyWeave {#AppVersion} - Real Weather Engine for MSFS 2024
AppComments=Free, open-source real-weather injection engine for MSFS 2024
AppCopyright=MIT License
AppId={{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}
CloseApplications=force
RestartApplications=no
PrivilegesRequiredOverridesAllowed=dialog

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "installbridge"; Description: "Install or update MSFS 2024 In-Sim Weather Bridge into Community folder"; GroupDescription: "MSFS 2024 Integration"

[Files]
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "bin\Release\App\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "bridge\SkyWeaveWeatherBridge\*"; DestDir: "{app}\bridge\SkyWeaveWeatherBridge"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "bridge\SkyWeaveWeatherBridge\*"; DestDir: "{code:GetSelectedCommunityDir}\SkyWeaveWeatherBridge"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: ShouldInstallBridge

[Icons]
Name: "{group}\SkyWeave"; Filename: "{app}\SkyWeave.App.exe"; WorkingDir: "{app}"; IconFilename: "{app}\SkyWeave.App.exe"
Name: "{group}\{cm:UninstallProgram,SkyWeave}"; Filename: "{uninstallexe}"
Name: "{commondesktop}\SkyWeave"; Filename: "{app}\SkyWeave.App.exe"; WorkingDir: "{app}"; IconFilename: "{app}\SkyWeave.App.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\SkyWeave.App.exe"; Description: "{cm:LaunchProgram,SkyWeave}"; Flags: nowait postinstall skipifsilent
Filename: "https://github.com/tomwhoca/AtmosphereMod/releases/latest"; Description: "Open official AtmosphereMod releases page (by tomwhoca) in browser"; Flags: shellexec postinstall skipifsilent unchecked

[UninstallDelete]
Type: filesandordirs; Name: "{app}\logs"
Type: filesandordirs; Name: "{app}\cache"

[Code]
var
  CommunityDirPage: TInputDirWizardPage;

function ReadInstalledPackagesCommunity(ConfigFile: string): string;
var
  Lines: TArrayOfString;
  I: Integer;
  Line: string;
  PosQuote1, PosQuote2: Integer;
  PackagesPath, Candidate: string;
begin
  Result := '';
  if not FileExists(ConfigFile) then Exit;
  if LoadStringsFromFile(ConfigFile, Lines) then
  begin
    for I := 0 to GetArrayLength(Lines) - 1 do
    begin
      Line := Trim(Lines[I]);
      if Pos('InstalledPackagesPath', Line) = 1 then
      begin
        PosQuote1 := Pos('"', Line);
        if PosQuote1 > 0 then
        begin
          Delete(Line, 1, PosQuote1);
          PosQuote2 := Pos('"', Line);
          if PosQuote2 > 0 then
          begin
            PackagesPath := Copy(Line, 1, PosQuote2 - 1);
            Candidate := PackagesPath + '\Community';
            if DirExists(Candidate) then
            begin
              Result := Candidate;
              Exit;
            end;
            if DirExists(PackagesPath) and (Pos('Community', PackagesPath) > 0) then
            begin
              Result := PackagesPath;
              Exit;
            end;
          end;
        end;
      end;
    end;
  end;
end;

function GetMsfsCommunityDir(Param: string): string;
var
  StoreCfg, SteamCfg, CommunityPath: string;
  StorePath, SteamPath: string;
begin
  // 1. Check UserCfg.opt (Microsoft Store / Game Pass Edition)
  StoreCfg := ExpandConstant('{localappdata}\Packages\Microsoft.Limitless_8wekyb3d8bbwe\LocalCache\UserCfg.opt');
  CommunityPath := ReadInstalledPackagesCommunity(StoreCfg);
  if CommunityPath <> '' then
  begin
    Result := CommunityPath;
    Exit;
  end;

  // 2. Check UserCfg.opt (Steam Edition)
  SteamCfg := ExpandConstant('{userappdata}\Microsoft Flight Simulator 2024\UserCfg.opt');
  CommunityPath := ReadInstalledPackagesCommunity(SteamCfg);
  if CommunityPath <> '' then
  begin
    Result := CommunityPath;
    Exit;
  end;

  // 3. Fallback to direct default paths
  StorePath := ExpandConstant('{localappdata}\Packages\Microsoft.Limitless_8wekyb3d8bbwe\LocalCache\Packages\Community');
  if DirExists(StorePath) then
  begin
    Result := StorePath;
    Exit;
  end;

  SteamPath := ExpandConstant('{userappdata}\Microsoft Flight Simulator 2024\Packages\Community');
  if DirExists(SteamPath) then
  begin
    Result := SteamPath;
    Exit;
  end;

  Result := '';
end;

procedure InitializeWizard;
begin
  CommunityDirPage := CreateInputDirPage(
    wpSelectTasks,
    'MSFS 2024 Community Folder',
    'Select where SkyWeave should install the in-sim toolbar Weather Bridge',
    'SkyWeave automatically checks your MSFS 2024 UserCfg.opt to locate Community. You may browse to a custom folder (e.g. Addons Linker) or clear this field to deploy later from Settings.',
    False,
    ''
  );
  CommunityDirPage.Add('MSFS 2024 Community folder path:');
  CommunityDirPage.Values[0] := GetMsfsCommunityDir('');
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (CommunityDirPage <> nil) and (PageID = CommunityDirPage.ID) and (not WizardIsTaskSelected('installbridge'));
end;

function GetSelectedCommunityDir(Param: string): string;
begin
  if CommunityDirPage <> nil then
    Result := RemoveBackslashUnlessRoot(Trim(CommunityDirPage.Values[0]))
  else
    Result := RemoveBackslashUnlessRoot(GetMsfsCommunityDir(''));
end;

function ShouldInstallBridge: Boolean;
var
  SelectedDir: string;
begin
  SelectedDir := GetSelectedCommunityDir('');
  Result := WizardIsTaskSelected('installbridge') and (SelectedDir <> '') and DirExists(SelectedDir);
end;
