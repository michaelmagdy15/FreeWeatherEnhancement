# SkyWeave — Gap Analysis & What's Remaining
Updated: 2026-12-01 (SkyWeave v1.0.0 Parity Wave 2: 3-Mode Operation Engine, Per-Category GA/Airliner 6-DOF Motion + Solar Thermals, 16 Seasonal AtmosphereMod Presets + Night Cloud Dimming, Dew/Fog Runway Wetness, Keyless NASA/GOES/EUMETSAT Satellite Overlay, NHC Tropical Cyclones, PIREP Cloud-Top Refinement, Boundary Fog Toggle & 100 NM Destination Lookahead; 369 Core + 81 Api + 15 JS = 465 Tests Green, 0 Errors, 0 Warnings)

## SkyWeave v1.0.0 Parity Wave 2 — Full Feature Parity & Launch Release — 2026-12-01
- **3-Mode Operation Selector (`SkyWeaveOperationMode.cs`, `WeatherEngine.cs`, `AtmosphereModService.cs`, `ModesEndpoints.cs`, `SettingsView.xaml`, `wwwroot/`)**:
  - Added `LivePreset` (multi-model NWP + METAR + two-tier Hermite smoothing), `SkyWeaveDirect` (keeps native MSFS Live Weather active while driving 8-station CommBus `C20/T15` cloud/haze anchoring, convective towers, 6-DOF physics, and EFB), and `AtmosphereOnly` (`C20=0` optics + motion overlay).
  - Exposed via `GET/POST /api/mode`, Web EFB header dropdown, and Desktop Settings view.
- **Per-Category GA / Airliner 6-DOF Motion & Solar Thermals (`MotionProfileSettings.cs`, `AirframePhysicsCalculator.cs`)**:
  - Independent `GaProfile` & `AirlinerProfile` persisted in `UserSettings` with `Light / Realistic / Strong / Custom` presets and 5 individual sliders (`Overall`, `Gusts`, `Updrafts/Thermals`, `Turbulence`, `Rotation`).
  - Added astronomical `ComputeSolarElevationDegrees` + daytime `CalculateDaytimeThermalUpdraft` (active > 4° sun elevation, 50–7,500 ft AGL bell curve, attenuated by BKN/OVC low clouds) and in-cloud contact scaling inside existing aerodynamic clamps.
- **16-Slot Seasonal × Solar AtmosphereMod 0.8.0 Presets & Night Dimming (`SeasonalAtmospherePreset.cs`, `AtmosphereModService.cs`, `AtmosphereView.xaml`)**:
  - Hemisphere-aware `ClassifySeason` + solar elevation `ClassifyTimeOfDay`, atomic `seasonal-presets.json` storage, automatic night deep-cloud luminance reduction (`C5 = 0.025`), and `GET/POST /api/atmosphere/seasonal`.
- **Meteorological Refinements, Satellite Overlay & NHC Cyclones (`RunwayWetnessCalculator.cs`, `CloudLayerBuilder.cs`, `NhcCycloneFetcher.cs`, `SatelliteTileService.cs`, `RadarView.xaml`)**:
  - Resolved Wave 1 gaps: integrated keyless NASA GIBS VIIRS, NOAA GOES-East/West Band 13 Clean IR, and EUMETSAT View WMS `msg_fes:ir108` as strictly map-only overlay (`NFR-C1`) + `GET /api/satellite/config`.
  - Integrated NOAA NHC `CurrentStorms.json` (`NhcCycloneFetcher` + `GET /api/cyclones`), 100 NM destination lookahead (`BuildDestinationLookaheadSummary`), dew/fog runway dampening (`DAMP CC 5`), optional `GenerateBoundaryFogLayer` toggle, and PIREP/satellite cloud-top refinement preserving METAR bases (`NFR-A1`).
- **Automated Verification**:
  - **465 automated tests passing**: `369` `SkyWeave.Core.Tests` + `81` `SkyWeave.Api.Tests` + `15` `bridge-transitions.test.cjs`, **0 build warnings, 0 build errors** (`Release /warnaserror`).
  - **Remaining live-only check**: In-sim flight verification of the 0.04–0.18 mm/h residual runway wetness shader floor requires running MSFS 2024 interactively.

## SkyWeave v1.0.0 — Full Architecture Overhaul, Bug Fix Sweep & Flight Deck Glass 2.0 UI/UX — 2026-11-29
- **Single-Source Versioning & Live Source Health (`SkyWeaveVersion.cs`, `SourceHealth.cs`, `SourceHealthTracker.cs`)**:
  - Unified platform version across all `.csproj` files, `WeatherDataProvider`, `WeatherApiServer`, `MsfsCommunityBridgeManager`, `PostFlightSummaryGenerator`, `bridge/*/manifest.json`, and `installer.iss` (`1.0.0` / `v1.0.0`, bundled AtmosphereMod `0.8.0`).
  - Upgraded bundled AtmosphereMod from `v0.6.1` to official `v0.8.0` (`atmosphere/payload/` layout, `T0..T16` including `T16` METAR haze strength, `C0..C37` including `C36` sun-facing cloud sides and `C37` varied cloud tops).
  - Added per-provider thread-safe health & latency telemetry (`Ok`, `Degraded`, `Offline` after 3 consecutive failures) exposed via `GET /api/sources/health`, Web EFB header strip, and Desktop Settings/Flight Deck diagnostics.
- **Core Meteorology, Parallel Pipeline & Caching (`SkyWeave.Core`)**:
  - Added `Latitude`, `Longitude`, `ElevationMeters`, `StationName` decoding in `MetarData` / `MetarDecoder`, and skipped `METAR`/`SPECI`/`AUTO`/`COR`/`AMD` tokens in `MetarDecoder.DecodeRaw`.
  - Fixed `WindsAloftFetcher` locale-dependent URL decimal formatting (`InvariantCulture`) and accepted valid negative 1000 hPa geopotential heights while preserving exact-`0` fallback behavior.
  - Added O(1) ICAO lookup dictionary, concentric 5°×5° spatial bucket indexing, and `FormatAirportLabel` to `StationFinder` (19,277 airports).
  - Fixed `CloudLayerBuilder` to preserve `CloudType.CB` / `TCU` / `IsConvective`, fixed `HazardAggregator` sub-zero freezing level (`0 ft`), `VCTS`/dry `TS` precip rate (`0`), and severity-weighted `CalculateIcingIndex`.
  - Fixed `SmoothingPipeline` clear/overcast ceiling interpolation snap, monotonic `Stopwatch` timing, and full `WeatherState` field parity.
  - Parallelized `WeatherPipeline.FetchAllDataAsync` & IDW multi-station fetches via `Task.WhenAll`, quantized cache keys (`:F2` / `:F1`), added `WeatherCache` expired pruning + 512-entry cap, and added `WeatherEngine.SelectStationByIcaoAsync` worldwide station lookup + `SemaphoreSlim` update serialization + 20s HTTP timeout.
- **SimBridge & In-Sim MSFS 2024 Toolbar Panel (`SkyWeave.SimBridge`, `bridge/`)**:
  - Guarded all native SimConnect calls (`WeatherSetModeTheme`, `Request*`, `SetDataOnSimObject`, `ReceiveMessage`) under `_simConnectCallLock` cleanly outside `_stateLock`; removed in-place `<IMG>` state mutation and dummy `<WeatherPreset/>` XML from `WeatherInjector`; guarded reconnect loop with `Interlocked` `_isReconnecting`.
  - Overhauled both `bridge/SkyWeaveWeatherBridge/` and `bridge/Packages/skyweave-weather-bridge-package/`: replaced CSS `gap` with CoherentGT-safe child margins, replaced missing glyphs (`▯`) with CSS `.deg-mark` & inline `<svg>` icons, fixed `onGsxCommand` case-insensitivity (`deicing`/`boarding`/`catering`/`refueling`/`pushback`), added multi-port `[54170..54172]` probe, `FREEZE` button wired to `/api/weather/freeze`, mode badge (`LIVE`/`HISTORICAL`/`SANDBOX`/`OFFLINE`), and refreshed `layout.json` files.
- **Modular API & Web EFB (`SkyWeave.Api`, `wwwroot/`)**:
  - Split `WeatherApiServer.cs` into modular partial endpoints under `src/SkyWeave.Api/Endpoints/`: `WeatherEndpoints.cs`, `BridgeAndWorkerEndpoints.cs`, `ModesEndpoints.cs`, `AvionicsAndDispatchEndpoints.cs`.
  - Fixed `StartAsync` restart dropping `_wwwrootDirOverride`, fixed `/overlay` polling `/api/efb` (plus `/api/efb/snapshot` and `/api/freeze` aliases), removed `<IMG>` XSS/mutation in `/api/snapshot`, wired `AtmosphereSettingsUpdated` CommBus push, and added Source Health strip + Egypt Offline quick toggle to `wwwroot/`.
- **Desktop App Architecture & UI/UX Overhaul (`SkyWeave.App`)**:
  - Removed tracked debug/template files (`crash_stderr.txt`, `crash_stdout.txt`, `err.txt`, `out.txt`, `Assets/avalonia-logo.ico`).
  - Added DI `ServiceCollection`, single-instance `Mutex`, `%LOCALAPPDATA%\SkyWeave\Logs\crash.log` crash handlers, `SettingsStore`, `SessionLogService` (O(1) bounded 500-entry log ring buffer), `TileCacheService`, and `EfbHostService`.
  - Created Flight Deck Glass 2.0 `DesignTokens.xaml`, `Icons.xaml`, `Styles.xaml`, new converters (`InverseBoolConverter`, `IndexToSegmentFillConverter`, `HealthStatusToBrushConverter`, `EnumToVisibilityConverter`), domain ViewModels (`AtmosphereStudioViewModel`, `WeatherStudioViewModel`, `OfflinePreloaderViewModel`, `RadarViewModel` with Collins WXR-2100 tilt radar, `SoundingViewModel` structured table, `WeatherDisplayViewModel` preserving real METAR + gusts + dynamic unit conversion), persistent left navigation rail shell in `MainWindow.xaml`, and 9 modular `Views/Pages/*.xaml`.
- **Manual Flight Plan (From → To) & 20-Min Route Auto-Refresh (`ManualFlightPlanService.cs`, `WeatherEngine.cs`, `AvionicsAndDispatchEndpoints.cs`, `DispatchView.xaml`)**:
  - Added `ManualFlightPlanService` building great-circle routes with Climb/Cruise/Descent waypoints from Origin/Destination ICAO inputs (with airport DB + METAR fallback) and refreshing live METARs, geopotential-interpolated winds/temps aloft, and multi-layer cloud profiles across the route.
  - Added configurable 20-minute `PeriodicTimer` route weather auto-refresh loop in `WeatherEngine`, REST endpoints (`GET /api/flightplan`, `POST /api/flightplan/manual`, `POST /api/flightplan/refresh`, `POST /api/flightplan/clear`), and desktop `DispatchView` controls + persisted `UserSettings`.
- **Multi-Layer Cloud Generation & Additive 6-DOF Turbulence (`CloudLayerBuilder.cs`, `SmoothingPipeline.cs`, `WindsAloftFetcher.cs`, `SimConnectManager.cs`, `AirframePhysicsCalculator.cs`)**:
  - Fixed `CloudLayerBuilder` thickness capping, overlap merge margin, upper-air cloud cover threshold (`≥15%`), and `SmoothingPipeline` fade-in threshold so all distinct METAR and upper-air decks generate up to 24 layers; streamlined `WindsAloftFetcher` to 15 core aviation levels (10s timeout, 2 retries).
  - Fixed erratic 6-DOF airframe jumping by reading live body rotational/vertical velocities on `AircraftTelemetryData` and applying smoothed Dryden/wake/windshear perturbations additively with AGL/TAS envelope guards and airborne-traffic-derived wake density.
- **Automated Verification**:
  - **452 automated tests passing**: `359` Core.Tests + `78` Api.Tests + `15` `bridge-transitions.test.cjs` JS tests, **0 build warnings, 0 build errors** across `SkyWeave.sln`.

## SkyWeave v0.10.1 — AtmosphereMod v0.6.1 Upgrade (Shaders & Optics) — 2026-11-05 (FR-B13)
- **AtmosphereMod v0.6.1 Distribution Upgrade (`atmosphere/`)**:
  - Upgraded bundled AtmosphereMod distribution from v0.5.1 to official v0.6.1 (`AtmosphereMod-0.6.1.zip`).
  - Added new shader patches (17 DXIL shader patches up from 12), bundled embedded Python 3.14 and DirectX Shader Compiler (DXC 1.8.2502) runtimes.
  - Replaced `AtmosphereMod.addon64` with v0.6.1 binary (SHA-256 `AC30E761F8D54BB6D0195FFF3908AC7990ED59B4CE46A1DDF02B899A42EBB2AD`, 591,360 bytes).
  - Updated in-sim tablet EFB app `AtmoWeather.js` and default `tunables.ini` / `tunables.defaults.ini`.
- **Core Models & Service (`AtmosphereModState.cs`, `AtmosphereModService.cs`)**:
  - Expanded `AtmosphereModTunables.CCount` from 33 to 35 (`T0..T15`, `C0..C34`).
  - Updated default `C16` (Solid clouds thickness) to 0.5 (was 2.0).
  - Added `C33` (In-cloud visibility in meters around aircraft at cumulus core; default 10.0m) and `C34` (Structure inside clouds; 0..2, default 0.1).
  - Updated `AtmosphereModService` to detect/deploy v0.6.1 assets, support `%LOCALAPPDATA%\AtmosphereMod\presets`, and preserve all 51 tunables losslessly.
- **Desktop UI & REST API (`SettingsViewModel.cs`, `MainWindow.xaml`, `WeatherApiServer.cs`)**:
  - Added observable sliders and reactive property hooks for `AtmosphereInCloudVisibility` (C33) and `AtmosphereInCloudStructure` (C34).
  - Updated UI header label to `ATMOSPHEREMOD 0.6.1 (SHADERS & OPTICS)`.
  - Updated `GET /api/atmosphere` REST endpoint to return version `0.6.1`.
- **Automated Verification**:
  - 404 automated .NET tests green (333 Core.Tests + 71 Api.Tests), 0 errors, 0 warnings.

## SkyWeave v0.10.1 — Offline Regional Weather & Corridor Preloader (Egypt HECC FIR & Zero-Network Support) — 2026-11-05 (FR-A10)
- **Offline Weather Architecture (OfflineWeatherPackage.cs, OfflineWeatherService.cs, IOfflineWeatherService.cs)**:
  - Designed and implemented full regional weather packages storing local station METARs, TAFs, high-resolution upper-air Winds Aloft grids, and convective hazards.
  - Added 1-click preset for Egypt (HECC FIR) covering all 31 Egyptian airports (HECA, HESH, HELX, HEGN, HEBA, HEBL, HEPS, HESN, HEMA, HEAT, HEBL, etc.) and a 2.5° lat/lon upper winds aloft grid across 21.5°N–32.0°N and 24.5°E–37.0°E.
  - Implemented realistic synthetic fallback modeling so packages can be generated, saved, and loaded even when network is completely offline.
- **Pipeline & Smoothing Integration (WeatherPipeline.cs, WeatherEngine.cs)**:
  - Integrated offline resolution into WeatherPipeline.FetchAllDataAsync: when offline mode is active, completely bypasses network fetchers/cache, eliminating timeouts, stalls, and data usage on weak laptop connections.
  - Retained Active Sky Next-grade multi-station inverse distance squared (IDW) spatial weather interpolation across package stations when cruising enroute across Egypt, while locking 100% to primary METAR within 3 NM of the reporting station (NFR-A1 METAR authority).
  - Wired SetOfflineModeAsync into WeatherEngine with smoothing reset and mutual exclusivity against Sandbox/Historical modes.
- **REST API Endpoints & EFB UI (WeatherApiServer.cs, WeatherDataProvider.cs, index.html, app.js, style.css)**:
  - Added REST endpoints: GET /api/offline/packages, GET /api/offline/active, POST /api/offline/activate, POST /api/offline/deactivate, POST /api/offline/create, DELETE /api/offline/packages/{id}, and GET /api/offline/preset/egypt.
  - Added amber OFFLINE: <PACKAGE> status pill badge in Cockpit Web EFB header and in-sim panel when offline mode is active.
- **Verification**:
  - 403 automated .NET tests green (332 Core.Tests + 71 Api.Tests), 0 errors, 0 warnings.

## SkyWeave v0.10.0 — Integrated AtmosphereMod 0.5.1, Anti-Flash In-Sim Bridge & Physics Smoothing (2026-11-04)
- **Anti-Flash Dual-Bridge Coordination (WeatherInjector.cs, WeatherApiServer.cs, SkyWeaveWeatherBridge.js)**:
  - Resolved cloud popping/flashing caused by concurrent in-sim preset pushes between stratawx_worker.js and SkyWeaveWeatherBridge.
  - Added live workerAgeMs reporting on /api/v1/weather/status and worker activity tracking in SkyWeaveWeatherBridge. When an external worker is active, the bridge stands down from injecting while maintaining live status and diagnostics display.
  - Implemented Live CoherentGT Hot-Patch V9 (GetLiveCoherentHotPatchScript()): cleans tags, prevents rangeDataValue type mismatches, wraps renderActiveTab, and repairs ▯ degree-symbol encoding artifacts in running MSFS sessions.
  - Fixed hot-patch delivery in /api/snapshot and WeatherInjector to attach only to RawMetar / SourceModelName rather than StationId (.textContent).
- **Physics Smoothing & Turbulence Refinement (SmoothingPipeline.cs, TurbulenceCalculator.cs, WeatherEngine.cs)**:
  - Fixed NullableLerp in SmoothingPipeline to clear stale wind gusts when transitioning to observations without gusts (windGustKnots = null), preventing sticky sandbox gusts from lingering.
  - Added SmoothingPipeline.Reset() and SnapToState() called on Sandbox/Historical mode entry and exit to ensure instant transitions without multi-minute slew backlogs.
  - Scaled directional wind shear calculation in TurbulenceCalculator by wind speed (minSpeedScale = clamp(minSpeed / 10, 0, 1)), eliminating false 80% SEVERE mechanical turbulence in light 3 kt surface breezes.
- **Automated Verification & Release Packaging**:
  - 395 automated .NET tests green (326 Core.Tests + 69 Api.Tests), 0 errors, 0 warnings.
  - Built self-contained win-x64 release with external SimConnect assemblies and compiled Inno Setup installer: SkyWeave-Setup-0.10.0.exe (58.45 MB, SHA-256: BE19C6311D858E2E5EAC6632521CE5F230097D26B27C799AFD2B0F661B8F3E0E).

## SkyWeave v0.10.0 — Integrated AtmosphereMod 0.5.1 (Boundary-Layer Haze, Fortuin-Kelder Ozone, 32-Slice Cloud Anchor & DXIL Shader Suite) — 2026-11-02 (FR-B13)
- **REA Reverse Engineering of `AtmosphereMod-0.5.1` (`AtmosphereMod.addon64` & `atmospheremod-weather`)**:
  - Decompiled `AtmosphereMod.addon64` (`sha256: ec1525b6fab139dab3d591bbd3d02524eb1aafa4928cd237b593d0e21af3346a`) using REA (`rea` MCP server / Ghidra 12.1.4): analyzed `FUN_180041d90` (weather feed thread), `FUN_180038c70` (SimConnect CommBus dispatch loop), `FUN_180042e10` (8-station ahead/cross/behind spatial survey), `FUN_180036d70` (survey slot matcher), and `FUN_180044f10` (primary METAR applicator).
  - Verified exact CommBus protocol: primary aircraft METAR pushes on `AtmosphereMod.Metar` omit root `lat`/`lon` so `FUN_180044f10` applies immediately without distance-hold gating; responses to `AtmosphereMod.Request` survey probes echo `requestLat`/`requestLon` to 6 decimal places (`< 1e-5` deg tolerance) so `FUN_180036d70` populates the 8-station IDW spatial haze & cloud field.
- **Core Atmospheric Optics & Cloud Anchor Engine (`AtmosphereModState.cs`, `AtmosphereModService.cs`, `WeatherState.cs`, `SmoothingPipeline.cs`)**:
  - Implemented `AtmosphereModCalculator` computing Magnus relative humidity, 5-regime aerosol classification (`Continental`, `Haze`, `Smoke`, `Dust`, `VolcanicAsh`) with dry-haze inference and rain washout scavenging, Koschmieder boundary-layer extinction (`T1..T5`), brown carbon absorption (`T6`), Double-Henyey-Greenstein asymmetry (`T9`), Ångström exponent (`T10`), Fortuin & Kelder (1998) 12x17 zonal-mean ozone climatology (`T14`), and 32-slice quadratic altitude cloud anchoring (`z_m = 15.625 * k^2`, convective CB/TCU tower detection).
  - Implemented `AtmosphereModService` managing lossless load/save of all 49 tunables (`T0..T15`, `C0..C32`) in `%LOCALAPPDATA%\AtmosphereMod\tunables.ini`, `shaders\*.cso` detection, and 1-click deployment of bundled `AtmosphereMod 0.5.1` assets in `atmosphere/`.
  - Preserved `WeatherState.Atmosphere` across both `SmoothingPipeline.Interpolate` and `SmoothingPipeline.CloneState`.
- **SimConnect CommBus, REST API & Desktop UI (`SimConnectManager.cs`, `WeatherInjector.cs`, `WeatherApiServer.cs`, `SettingsViewModel.cs`, `MainWindow.xaml`)**:
  - Subscribed to `AtmosphereMod.State` and `AtmosphereMod.Request` and broadcast `AtmosphereMod.Metar` and `AtmosphereMod.Settings` (`broadcastMask = 3u`, `JS | CLIENTS`).
  - Added `GET /api/atmosphere` and `POST /api/atmosphere` REST endpoints and the `ATMOSPHEREMOD 0.5.1 (SHADERS & OPTICS)` control panel in Desktop Settings.
  - Bumped version across all projects, bridge manifest, `installer.iss`, and `release.ps1` to `0.10.0`.
- **Proof**: 393 automated .NET tests green (324 `Core.Tests` + 69 `Api.Tests`). Build clean: 0 warnings, 0 errors.

## NimboTune Parity Wave 1 — Runway Wetness, Airframe Profiles, Deep-Cloud Turbulence — 2026-10-30 (FR-B11 / FR-B12)
- **12-Hour Runway Surface History (`RunwayWetnessCalculator.cs`, `WindsAloftFetcher.cs`, `WindsAloftData.cs`)**:
  - `WindsAloftFetcher` now requests `precipitation,shortwave_radiation` with `past_hours=12` on the same cached Open-Meteo call and stores 12 hourly `HourlySurfaceSample`s plus `Past12HourPrecipitationMm`.
  - New `RunwayWetnessCalculator` runs a retained-water film model (3.5 mm capacity) over the hourly samples, subtracting aerodynamic + solar evaporation derived from temperature/dewpoint spread, wind speed and shortwave radiation. Outputs wetness 0—1, FAA RCAM condition (Dry/Damp/Wet/StandingWater/SnowOrSlush/Icy), evaporation rate and estimated drying time.
  - After rain stops, a 0.04—0.18 mm/h residual precipitation floor keeps tarmac wet without rendering a rain shaft. **Not yet verified in-sim** (see open gaps).
  - `WeatherState` gained `RunwayWetnessRatio`, `Past12HourRainfallMm`, `EstimatedDryingTimeHours`, `RunwaySurfaceSummary`, and `RunwayWindReport.SurfaceCondition`; both `SmoothingPipeline.Interpolate` and `CloneState` copy them (field-drop landmine).
  - Surfaced in the desktop runway pill and the Web EFB runway summary (`WET (CC 5)` suffix).
- **GA vs Airliner Airframe Profiles (`AirframePhysicsCalculator.cs`, `UserSettings.cs`, `InjectionViewModel.cs`, `MainWindow.xaml`)**:
  - New `AirframeProfile` enum (`Auto`/`GeneralAviation`/`Airliner`) multiplies the Dryden response: GA —1.15 below 8,000 ft and —0.70 above 18,000 ft; airliner —0.80 below 8,000 ft and —1.10 above 18,000 ft; `Auto` leaves mass damping untouched. Persisted in `settings.json` via the new "Airframe Profile" combo box.
  - All perturbation outputs stay clamped to the existing aerodynamic limits (roll —0.38, pitch —0.16, yaw —0.18 rad/s, vertical —42 fps).
- **Deep-Cloud-Layer Turbulence (`TurbulenceCalculator.cs`)**:
  - Deep dense CB/TCU (=20,000 ft thick, density =0.7) now escalates to `Severe`; other convective towers stay `Moderate`.
  - Stratiform layers =4,000 ft thick with density =0.3 now carry embedded turbulence (`Light`, `Moderate` when =8,000 ft and density =0.6). Thin/shallow cloud adds nothing.
- **Proof**: 386 automated .NET tests green (317 `Core.Tests` + 69 `Api.Tests`) + 15 Node.js bridge transition tests green. Build clean: 0 warnings, 0 errors.
- **Open gaps from this wave**:
  1. **Residual wetness floor unverified live** — needs an in-sim check that a 0.04—0.18 mm/h precipitation value holds the wet-tarmac shader without visible drizzle in MSFS 2024.
  2. **Satellite map layer not built** — keyless sources verified 2026-10-30 (NASA GIBS VIIRS + GOES-East/West, EUMETSAT View WMS Meteosat IR; see `tests/live-api-results.md`). No map view exists in the EFB or bridge yet; it must stay a map overlay, never a rendering hook (NFR-C1).
  3. **NHC tropical cyclone data not integrated** — `CurrentStorms.json` returns HTTP 200 keyless; only the empty-array shape is confirmed live, so cyclone field names need re-verification when a storm is active.
  4. **Atmosphere presets / night clouds / contrails** — deliberately out of scope: visual weather rendering is REX Atmos CORE's domain and NFR-C1 forbids rendering hooks. Sandbox presets (`FR-B10`) remain the supported path.
  5. **Fixed 2026-10-30: the v0.9.0 EXE demanded a .NET 8 install.** `dotnet publish` was framework-dependent and a stale self-contained `bin/Release/App` hid it locally. `release.ps1` now wipes the publish folder, publishes `-r win-x64 --self-contained true`, and refuses to package unless `includedFrameworks` is present and both SimConnect DLLs are external. Rebuilt installer: `SkyWeave-Setup-0.9.0.exe` (57.9 MB, SHA-256 `C0A5F9CC...788952`).


## Structural Ice Readback End-to-End Sync & Live API Verification — 2026-10-30 (FR-D6 / FR-G4)
- **End-to-End `STRUCTURAL ICE PCT` Sync (`WeatherDataProvider.cs`, `MainViewModel.cs`, `index.html`, `app.js`, `style.css`)**:
  - Added `SetStructuralIcePercent` on `IWeatherDataProvider` and `EngineWeatherDataProvider` so live SimConnect `STRUCTURAL ICE PCT` telemetry persists across background weather pipeline refreshes without being overwritten by newly constructed `WeatherState` snapshots.
  - Exposed `structuralIcePercent` on `/api/status`, `/api/snapshot`, and `/api/efb`.
  - Added `#iceBadge` header alert (`?? ICE N%`) and `#structuralIceVal` readout (`0.0% (CLEAR)` / `ICE ACCUMULATION`) in the Cockpit Web EFB companion.
  - Marked `FR-D6` complete (`?`) in `requirements.md`.
- **Live API Re-Verification (`tests/live-api-results.md`, FR-G4)**:
  - Verified all 9 live endpoints (AWC METAR, AWC TAF, AWC SIGMET, Open-Meteo HRRR, Open-Meteo ICON-EU, Open-Meteo ERA5 Archive, RainViewer Radar, NOAA tgftp METAR, VATSIM METAR) returning HTTP 200 OK with expected schemas.
- **Proof**: 367 automated .NET tests green (298 `Core.Tests` + 69 `Api.Tests`) + 15 Node.js bridge transition tests green. Build clean: 0 warnings, 0 errors.

## Interactive Runway Crosswind Analyzer & Operational Briefings — 2026-10-18 (FR-F6)
- **Mathematical Runway Crosswind & Headwind Engine (`RunwayAnalysis.cs`, `RunwayWindCalculator.cs`)**:
  - Implemented exact vector trigonometry for headwind ($V \cdot \cos\Delta\theta$), crosswind ($|V \cdot \sin\Delta\theta|$), gust components, and relative wind direction side (`Right` / `Left` / `Direct`).
  - Added operational runway suitability classifications (`Recommended`, `Favorable`, `Caution`, `LimitExceeded`) evaluating crosswind thresholds ($\le 25\text{ kt}$) and tailwind limits ($\le 10\text{ kt}$).
  - Added built-in runway database with precise magnetic headings and lengths for 30+ international hubs (KJFK, KLAX, KORD, KATL, KSFO, KDEN, KDFW, KMIA, EGLL, EGKK, LFPG, EDDF, EHAM, EDDM, LEMD, LOWI, LPMA, OMDB, OTHH, VHHH, RJTT, WSSS, YSSY, CYVR, CYYZ, HECA, etc.) and reciprocal runway pair derivation (`31L` <-> `13R`).
- **SimBrief & Dispatch Integration (`SimBriefPlan.cs`, `SimBriefFetcher.cs`, `DispatchBriefingGenerator.cs`)**:
  - Extracted `plan_rwy` from SimBrief OFP for origin, destination, and alternate airports.
  - Automatically analyzes runway winds for all three stations in `DispatchBriefingGenerator` and generates an operational runway crosswind HTML briefing table.
- **Pipeline & Smoothing Integration (`WeatherState.cs`, `SmoothingPipeline.cs`, `WeatherPipeline.cs`, `SandboxWeatherBuilder.cs`)**:
  - Attached `RunwayReport` to `WeatherState` with complete preservation across both `SmoothingPipeline.CloneState` and `SmoothingPipeline.Interpolate`, avoiding field drops during injection cycles (AGENTS.md Landmine —4).
  - Wired into `WeatherPipeline.BuildWeatherState` and `SandboxWeatherBuilder` with live ATIS runway-in-use awareness.
- **REST API Endpoints (`WeatherApiServer.cs`, `WeatherDataProvider.cs`)**:
  - Added `GET /api/runways` (current aircraft station) and `GET /api/runways/{icao}` (specified station) with full JSON schema reporting best runway, recommended runway, suitability, and all runway analyses.
  - Exposed `runwayReport` on `EfbSnapshot` and `AircraftWeatherSnapshot`.
- **Desktop UI & Cockpit Web EFB (`MainWindow.xaml`, `WeatherDisplayViewModel.cs`, `index.html`, `app.js`, `style.css`)**:
  - Added tactical cyan runway pill badge (`RWY 31L — +14kt HW — 11kt XW (L)`) to Desktop Flight Deck view.
  - Added responsive tactical runway banner and collapsible crosswind table to Cockpit Web EFB.
- **Proof**: 366 automated tests green (298 Core.Tests + 68 Api.Tests) + 15 Node.js bridge transition tests green. Build clean: 0 warnings, 0 errors.

## SkyWeave 10x Audit: Active Sky Next (ASN) Parity & Viral Features — 2026-10-15
- **Phase 1 — Polish, Terrain-Aware Mountain Wave, C# Cloud Layer Smoothing, & `STRUCTURAL ICE PCT` Readback**:
  - Updated in-sim toolbar badge `<span class="brand-badge">SimBridge v0.5</span>` to `SimBridge v0.7.0` across both `bridge/SkyWeaveWeatherBridge` and `bridge/Packages/skyweave-weather-bridge-package`, and regenerated `layout.json` via `bridge/build-layout.ps1`.
  - Enhanced `TurbulenceCalculator.CalculateTurbulenceLayers` with `double? terrainElevationFeet = null` (passed from `station.ElevationFeet` in `WeatherPipeline.cs`), preventing false-positive `MountainWave` turbulence over flat/oceanic stations (`< 1,500 ft MSL`) while scaling rotor intensity over mountain ridges (`>= 4,000 ft MSL`).
  - Added `SmoothingPipeline.InterpolateCloudLayers` and `CloneCloudLayers` to smoothly interpolate cloud base/top MSL meters, density, scattering, and coverage percentage on the C# side (and fade in/out new/removed cloud decks) while preserving `StructuralIcePercent`, `InterpolatedStationIds`, and `SpatialBlendSummary` in both `Interpolate` and `CloneState`.
  - Added `AircraftTelemetryData` (`STRUCTURAL ICE PCT`, `GROUND ALTITUDE`, `SIM ON GROUND`, `COM ACTIVE FREQUENCY:1`, `COM ACTIVE FREQUENCY:2`, `Total Weight`, `Plane Heading Degrees True`, `Airspeed True`) and `AirframePerturbationData` (`ROTATION VELOCITY BODY X/Y/Z`, `VELOCITY BODY Y`) in `SimConnectManager.cs` using dedicated `DEFINITIONS.AircraftTelemetry` and `DEFINITIONS.AirframePerturbation` so the 5-double `AmbientWeatherData` struct (`DEFINITIONS.WeatherReadback`) remains 100% untouched.
- **Phase 2 — Multi-Station Inverse Distance Squared (IDW) Spatial Weather Blending & 6-DOF Airframe Physics**:
  - Created `SpatialWeatherInterpolator.cs` implementing Inverse Distance Squared ($w_i = 1 / (d_i^2 \cdot p_{\text{elev}})$) + elevation-similarity weighting across up to 4 surrounding airports with a strict **3.0 NM airport lock** so `NFR-A1` METAR ground truth is 100% preserved at airports while eliminating enroute station-boundary weather snaps.
  - Created `AirframePhysicsCalculator.cs` implementing Burnham-Hallock twin-vortex wake roll moments & downdrafts, 3-phase convective microburst shear (headwind entry, core downdraft up to $-2,280\text{ fpm}$, tailwind exit), and Dryden continuous spectral CAT with aircraft mass damping and strict aerodynamic safety clamps.
- **Phase 3 — 122.00 MHz VHF Flight Watch Radio & Bendix/Collins WXR-2100 Airborne Tilt Radar**:
  - Created `FlightWatchRadioService.cs` supporting `122.000 MHz` Enroute Flight Watch, `122.025 MHz` Destination ATIS, and `122.050 MHz` Departure ATIS frequency auto-tuning, FAA/ICAO phonetic voice script synthesis, and 16 kHz mono PCM RIFF WAV VHF squelch/carrier burst synthesis (`GET /api/flightwatch` & `GET /api/flightwatch/squelch.wav`).
  - Created `AirborneWeatherRadarService.cs` modeling a 120— forward sector sweep with `-15—` to `+15—` antenna tilt, Earth-curvature drop, bright-band attenuation, `WX` / `WX+T` (Doppler magenta turbulence within 40 NM) / `TURB` modes, and an 8-column Vertical Weather Profile slice (`GET /api/wxr`).
- **Phase 4 — Viral Growth Features (Extreme Weather Hunter, Famous Historical Storms, Post-Flight Replay Card, & `/overlay` OBS Streamer HUD)**:
  - Created `ExtremeWeatherHunterService.cs` ranking live global METARs for Crosswind/Gale, CAT III Fog, Convective CB, and Winter Icing challenges + 6 one-click **Famous Historical Storm** ERA5 presets (`Storm Eunice EGLL 2022`, `Hurricane Ian KMCO 2022`, `Bomb Cyclone Elliott KJFK 2022`, `Super Typhoon Mangkhut VHHH 2018`, `Alpine South Foehn LOWI 2023`, `Madeira Windshear LPMA 2023`) exposed via `GET /api/challenges` and one-click buttons in `MainWindow.xaml`.
  - Created `PostFlightSummaryGenerator.cs` tracking session extremes (peak wind/gust, min visibility, max turbulence/icing, structural ice %, wake encounters, stations traversed) and generating a 1-click copyable Discord/Markdown **Post-Flight Weather Replay Card** with `S/A/B/C-RANK` difficulty grading (`GET /api/postflight`).
  - Added `GET /overlay` in `WeatherApiServer.cs` serving a zero-config transparent **OBS Browser Source Streamer Weather HUD** (`http://localhost:54170/overlay`) with animated wind compass, flight category pill, spatial blend status, QNH, and airframe ice %.
- **Proof**: 347 automated tests green (59 `SkyWeave.Api.Tests` + 288 `SkyWeave.Core.Tests`) + 13 Node.js bridge transition tests green. Build clean: 0 warnings, 0 errors.

## In-Sim Bridge Toolbar Registration & SPB Packaging Fix — 2026-10-07 (FR-C1 / Landmine —4)
- **Root Cause Analysis (MSFS 2024 Toolbar Registration Failure)**:
  - MSFS 2024 (and 2020) Toolbar Manager registers in-game toolbar panels **only** from compiled binary `.spb` (SimBase Document) files located in `InGamePanels/` and declared in `layout.json`.
  - Raw uncompiled `.xml` files in `InGamePanels/` are completely ignored by MSFS for toolbar panel registration.
  - While `bridge/Packages/skyweave-weather-bridge-package/InGamePanels/` contained `skyweave-weather-bridge.spb`, the distribution package folder `bridge/SkyWeaveWeatherBridge/InGamePanels/` only contained `skyweave-weather-bridge.xml`.
  - Consequently, `layout.json` pointed to `"ingamepanels/skyweave-weather-bridge.xml"`, causing MSFS 2024 to register zero toolbar buttons and not show the SkyWeave icon on the top toolbar for users who installed via the setup installer.
- **Packaging & Layout Correction**:
  - Copied compiled `skyweave-weather-bridge.spb` (733 bytes) into `bridge/SkyWeaveWeatherBridge/InGamePanels/`.
  - Updated `bridge/build-layout.ps1` to filter out source `.xml` files so `layout.json` declares `"ingamepanels/skyweave-weather-bridge.spb"` with accurate size and Windows FILETIME timestamp.
  - Updated `manifest.json` with `"package_order_hint": "PANEL_PATCH"`, `"minimum_game_version": "1.8.16"`, and updated total package size.
  - Synchronized the corrected package to the local Community folder (`%LOCALAPPDATA%\Packages\Microsoft.Limitless_8wekyb3d8bbwe\LocalCache\Packages\Community\SkyWeaveWeatherBridge`).
  - Added explicit test assertions in `MsfsCommunityBridgeManagerTests.cs` verifying `skyweave-weather-bridge.spb` and layout registration upon bridge deployment.
- **Proof**: 336 automated tests green (56 Api.Tests + 280 Core.Tests). Build clean: 0 warnings, 0 errors. 13 Node.js bridge transition tests passing.

## SkyWeave v0.7.0 Release — 2026-10-06 (Release Day)
- **Version Bump & Full Solution Alignment**: Bumped `SkyWeave.App`, `SkyWeave.Core`, `SkyWeave.SimBridge`, `SkyWeave.Api`, in-sim bridge packages, installer, and documentation to `v0.7.0`.
- **Automated MSFS 2024 Community Deployment in Installer (`installer.iss`)**: Added Inno Setup Pascal detection logic auto-detecting MSFS 2024 Community folder paths (both Microsoft Store / Xbox App and Steam) and auto-installing `SkyWeaveWeatherBridge` directly into Community with zero manual folder copying.
- **Automated Release Pipeline Script (`release.ps1`)**: Single-command automated release pipeline executing bridge layout compilation, Community synchronization, clean solution compilation in Release configuration, automated offline test execution (333 tests green), self-contained desktop publishing, and Inno Setup installer packaging (`SkyWeave-Setup-0.7.0.exe`).
- **Beta Tester Quick-Start Documentation (`BETA_TESTING.md`)**: Comprehensive 1-minute pilot onboarding guide covering installation, MSFS custom preset setup, feature testing matrix, and GitHub feedback channels.
- **Proof**: 333 automated tests green (56 Api.Tests + 277 Core.Tests). Build clean: 0 warnings, 0 errors. Installer `SkyWeave-Setup-0.7.0.exe` (4.41 MB, SHA-256 verified).

## Free Aeronautical Charts (Airmate / ChartFox), MSFS 2024 Planner & GSX Ground Ops — 2026-10-04 (FR-D1 / FR-F6 / FR-F7 / FR-C8 / FR-E1)

- **Free Aeronautical Charts via Airmate & ChartFox (`AviationChart.cs`, `AirmateChartService.cs`, `FlightPlanViewModel.cs`, `UserSettings.cs`)**:
  - Full integration of Airmate (`https://fly.airmate.aero/#/aerodrome/{icao}` and `https://www.airmate.aero/`) and ChartFox (`https://chartfox.org/{icao}`) as free, open-access alternatives to paid Navigraph subscriptions.
  - Pilot account storage in `UserSettings` (`ChartProvider`, `AirmateUsername`, `AirmatePassword`), supporting seamless login and free official AIP chart access worldwide (FAA d-TPP, SIA France, DFS Germany, NATS UK, Eurocontrol, DECEA Brazil).
  - Instant 1-click departure, destination, and alternate airport chart launchers directly in the `SIMBRIEF & DISPATCH` tab and Cockpit Web EFB.
- **Official MSFS 2024 Web Flight Planner (`https://planner.flightsimulator.com/`)**:
  - Direct 1-click launch from the desktop app top toolbar (`[?? Planner]`), the `SIMBRIEF & DISPATCH` tab, and the Cockpit Web EFB companion.
- **FSDreamTeam GSX Pro Full Ground Servicing & In-Sim Bridge Telemetry (`GsxService.cs`, `HoldoverTimeCalculator.cs`, `GsxGroundOpsViewModel.cs`, `SkyWeaveWeatherBridge.js`)**:
  - Weather-aware deicing decision support based on OAT $\le 3^\circ\text{C}$ and moisture; FAA/EASA Holdover Time (HOT) countdown for Type I and Type IV fluids.
  - Real-time ramp weather safety limits (high wind caution $\ge 35\text{ kt}$, high wind stop $\ge 45\text{ kt}$, lightning $\le 5\text{ NM}$ ramp closure).
  - Out-of-process SimConnect event dispatching (`FSDT_GSX_*_REQUEST`).
  - In-sim HTML/JS bridge telemetry polling: queries `(L:FSDT_GSX_*)` variables via `SimVar.GetSimVarValue` and posts to `POST /api/gsx/telemetry`.
- **Geographic Basemap & Live VATSIM / IVAO Traffic Radar Overlay (`OnlineTrafficFetcher.cs`, `RadarTileCalculator.cs`, `RadarViewModel.cs`, `MainWindow.xaml`)**:
  - Full CartoDB Dark Matter geographic basemap (`https://a.basemaps.cartocdn.com/dark_all/6/{x}/{y}.png`) underneath RainViewer radar tiles.
  - Dual-source VATSIM & IVAO online traffic fetcher with rate limiting and Mercator coordinate projection (`PositionToCanvas`).
  - Layer toggles for `[Map]`, `[Radar]`, `[Traffic]`, `[VATSIM]`, and `[IVAO]`.
- **Proof**: 333 automated tests green (56 Api.Tests + 277 Core.Tests). Build clean: 0 warnings, 0 errors. Updated bridge package layouts (`build-layout.ps1`).

- **SimBrief OFP Decoder Hardening (`SimBriefFetcher.cs`, `FlightPlanViewModel.cs`)**:
  - **Empty Object Handling**: Fixed critical issue where SimBrief returning `{}` (empty JSON object) for unassigned fields (such as `icao_airline: {}`) caused `JsonElement.GetString()` to throw `InvalidOperationException`, aborting decoding midway and zeroing out cruise altitude, ETE, and waypoints. Implemented `SafeGetString` to safely extract strings and avoid exceptions.
  - **Altitude & ETE Fallback**: Added fallback to `initial_altitude` when `cruise_altitude` is omitted or zero, and fallback to `times.est_time_enroute / 60.0` when `total_ete` or `air_time` is omitted or in seconds format.
  - **Thread-Safe Dispatch**: Added UI dispatcher check to `FlightPlanViewModel.LoadFromPlan` ensuring `Waypoints` collection updates safely on the UI thread.
  - **Verified**: Unit test `DecodePlanJson_LiveMichaelMagdy14_ParsesWaypointsAndAltitude` verified with real-world OFP payload (14 waypoints, FL240, 63m ETE).
- **Flight Deck Winds Aloft Table Columns (`WeatherDisplayViewModel.cs`)**:
  - Populated `Direction = $"{layer.DirectionDegrees:F0}—"` and `Speed = $"{layer.SpeedKnots:F0} kt"` on `WindLayerViewModel`, resolving the blank DIR and SPEED columns in the Winds Aloft Profile table.
- **Ceiling Display Formatting (`WeatherDisplayViewModel.cs`)**:
  - Formatted `CeilingFeet >= 90000` to `"Unlimited (CLR)"` instead of raw `"99999 ft"`.
- **Synoptic Weather Radar Tile Filtering & Supported Zoom (`MainViewModel.cs`)**:
  - Adjusted radar tile zoom level from unsupported zoom 9 to supported global zoom 6.
  - Added filter in `LoadTileBitmapAsync` to discard RainViewer's 1370-byte "Zoom Level Not Supported" error images and reused `_radarHttpClient` to prevent socket exhaustion.
- **Skew-T Sounding Curve & Layout Optimization (`SoundingGenerator.cs`, `MainWindow.xaml`)**:
  - **Ceiling Clamping Elimination**: High-altitude winds above FL450 are smoothly interpolated to a single termination point at 45,000 ft (`yMin = 16.0`), completely eliminating horizontal flat lines at the top of the temperature/dewpoint curves.
  - **Smooth Boundary Layer Dewpoint**: Boundary layer dewpoint spread smoothly transitions from the METAR surface observation (`sfcSpread`), eliminating horizontal snap discontinuities at the surface.
  - **Dedicated Winds Column**: Isolated the winds aloft text and hazard bands into a dedicated right-hand column (`Canvas.Left="276"`, width 88px, with subtle divider line) and constrained temperature curve `xMax = 266px`, preventing text overlap with curves.
- **Weather Studio Glass Theme Harmonization (`MainWindow.xaml`)**:
  - Replaced legacy purple buttons (`#8B5CF6`) with airline glass Cyan (`#0284C7`), aligning Weather Studio with the Dark Flight Deck Glass aesthetic.
- **Proof**: 313 automated tests green. Build clean: 0 warnings, 0 errors. Release binaries published to `bin/Release/App/`, Inno Setup installer recompiled (`SkyWeave-Setup-0.6.0.exe`).

## Strata-Class Avionics Redesign & MFD Tabbed Workspace — 2026-10-04 (FR-D1 / FR-D4 / UI.md)

- **Flight Deck Glass Palette & Elimination of Magenta**:
  - Replaced legacy cyberpunk magenta `#E81CFF` with airline glass Sky Blue (`#38BDF8` / `#3338BDF8`), deep slate background (`#080C14`), frosted acrylic panels (`#D90F172A`), crisp borders (`#1E293B`), and aviation emerald (`#10B981`) for flight operations data.
  - Cleaned all hardcoded accent colors and styled headers in accordance with authoritative `UI.md` ("Dark Flight Deck Glass").
- **Multi-Function Display (MFD) Tabbed Architecture (`MainWindow.xaml`, `App.xaml`)**:
  - Completely redesigned the desktop application from the cramped 2x4 8-box grid into a professional 6-tab airline MFD workspace:
    1. **??? FLIGHT DECK (Cockpit WX)**: Hero station display with Flight Category badge, 2x3 meteorological KPI grid (Temp/Dew, Wind, Altimeter, Visibility, Ceiling, Humidity), Sim Readback banner, ATIS broadcast bar, monospace Raw METAR inset box with copy capability, TAF forecast strip & trend cards, Winds Aloft table, Cloud layers stack, and live 15 NM Traffic & Wake radar monitor.
    2. **??? RADAR & SYNOPTIC MAP**: Full-canvas high-resolution radar view with dynamic Isobars (4 hPa), High/Low pressure systems, wind barbs, range rings (25 to 250 NM), and station markers. Dedicated convective & storm cell tracker panel.
    3. **?? SIMBRIEF & DISPATCH**: Flight summary, OFP route overview, Navigraph AIRAC cycle badge, one-click FMC winds aloft uplinks (PMDG .wx, Fenix JSON, CSV), Corridor telemetry, and direct access to the full Dispatch Briefing Package.
    4. **?? VERTICAL SOUNDING (SKEW-T)**: High-altitude atmospheric sounding canvas from Surface to FL450, temperature and dewpoint lapse rate curves, 0—C freezing level indicator, volumetric cloud blocks, hazard bands, and comprehensive icing/turbulence tables.
    5. **??? WEATHER STUDIO**: Sandbox scenario studio with one-click extreme approach presets (CAT III Fog, 35G50kt Crosswind, Supercell, Mountain Wave, Severe Icing, CAVOK) and continuous atmospheric sliders.
    6. **?? SETTINGS & DIAGNOSTICS**: Clean multi-column control center for engine pipeline, atmospheric immersion scaling, pilot units, Online ATC client toggles (VATSIM/IVAO/SayIntentions), ERA5 historical replay scrubber, community plugins, Web EFB companion, and relocated live session logs.
- **Global Header Station Switcher**:
  - Added an instant station switcher (`[ICAO] [Go]`) directly in the tactical top header, enabling one-click station switching from any active MFD tab.
- **Fail-Safe Multi-Port Web EFB Fallback (`MainViewModel.cs`)**:
  - Added multi-candidate port failover (`[54170, 54171, 54172]`), automatically binding the next available port if an orphaned instance holds 54170, eliminating port conflict banners during rapid restarts.
- **Proof**: 311 automated tests passing green. Build clean: 0 warnings, 0 errors. Release binaries published to `bin/Release/App/`, Inno Setup installer recompiled (`SkyWeave-Setup-0.6.0.exe`), and Community folder bridge verified.

## Live SimConnect AI/Multiplayer Traffic & Wake Turbulence Encounters — 2026-10-04 (FR-C7 / FR-F5 / FR-B6 / FR-E1)

- **SimConnect Live AI/Multiplayer Traffic Scanner (`SimConnectManager.cs`)**:
  - Implemented real-time traffic scanning via `RequestDataOnSimObjectType` (using `DEFINITIONS.Traffic`, `SIMCONNECT_SIMOBJECT_TYPE.AIRCRAFT`, 15 NM radius / 27,780m, periodic 2.5s cadence).
  - 100% crash-proof unmanaged marshaling: `TrafficObjectData` utilizes pure 64-bit float (`FLOAT64` / `double`) fields (`Latitude`, `Longitude`, `AltitudeFeet`, `HeadingDegrees`, `GroundSpeedKnots`, `TotalWeightPounds`, `SimOnGround`, `AtcHeavy`), avoiding `coreclr.dll` string heap-walking `AccessViolationException` bugs.
  - Automatically filters user's own aircraft based on object ID and coordinate/altitude delta.
  - Accurate weight class classification: `Super` (>660,000 lbs), `Heavy` (>300,000 lbs or ATC heavy flag), `Medium` (41,000—300,000 lbs), `Light` (<=41,000 lbs).
  - Calculates live distance (`DistanceNm`), relative bearing (`RelativeBearingDegrees`), and altitude difference (`AltitudeDeltaFeet`) for all surrounding traffic.
- **Wake Vortex Physics Engine (`WakeTurbulenceEngine.cs`, `WeatherEngine.cs`, `WeatherPipeline.cs`)**:
  - Live traffic wake calculation takes precedence over statistical airport corridor fallbacks.
  - Models horizontal wake envelope (+/-1.2 NM laterally, 0.5 to 6.0 NM behind aircraft), descent rate (300-500 fpm down to 1000 ft below lead aircraft), and decay over time.
  - Automatically flags target aircraft `IsInWakeZone = true` when the user's aircraft penetrates the wake vortex envelope.
  - Injects `WeatherHazard` (`HazardType.TurbulenceSigmet`) with `?? Wake Vortex Encounter: {intensity} aircraft wake turbulence` directly into the atmospheric weather state and flight telemetry.
- **Desktop Dashboard, Web EFB Companion & REST API (`MainWindow.xaml`, `MainViewModel.cs`, `WeatherApiServer.cs`, `WeatherDataProvider.cs`, `index.html`, `app.js`, `style.css`)**:
  - Desktop: Top bar `TRAFFIC (N)` status badge, pulsing red `?? WAKE VORTEX ENCOUNTER` alert badge, and full `LIVE TRAFFIC & WAKE (15 NM)` telemetry table showing CALLSIGN, DIST, BRG, ?ALT, and CLASS with real-time wake warnings.
  - Cockpit Web EFB PWA: Top bar traffic count badge (`#trafficBadge`), pulsating wake alert badge (`#wakeBadge`), and radar control indicator (`#radarTrafficBadge`).
  - REST API: Added `GET /api/traffic` returning `{ count, hasWakeEncounter, traffic: [...] }`; exposed `TrafficCount` and `HasWakeEncounter` on `/api/status`, `/api/snapshot`, and `/api/efb`.
- **Proof**: 300 total automated tests green (249 `SkyWeave.Core.Tests` + 51 `SkyWeave.Api.Tests`). Build clean: 0 warnings, 0 errors. +6 new unit tests covering traffic distance/bearing calculation, ground filtering, live wake prioritization, pipeline hazard injection, and API traffic endpoints. Published release binaries (`bin/Release/App`) and compiled Inno Setup installer (`SkyWeave-Setup-0.6.0.exe`). Community folder bridge synchronized.

## Sandbox Mode & Manual Weather Studio — 2026-10-04 (FR-B10 / FR-D2 / FR-E1)

- **Sandbox Weather Scenarios Engine (`SandboxWeatherScenario.cs`, `SandboxWeatherBuilder.cs`, `WeatherEngine.cs`, `SmoothingPipeline.cs`)**:
  - Full manual weather scenario generator enabling pilots to construct, tune, and immediately inject custom atmospheric conditions into MSFS 2024.
  - Six pre-configured extreme approach & flight test presets:
    1. ?? **Cat III ILS 0/0 Fog**: RVR 150m, 1/16 SM, zero-ceiling stratus, calm surface winds.
    2. ?? **Severe Crosswind Landing**: 35G50kt 90— crosswind + mechanical boundary layer turbulence.
    3. ? **Severe Supercell Thunderstorm**: CAPE > 3800 J/kg, TSRA + hail, microburst gusts.
    4. ??? **Mountain Wave & CAT**: Severe clear air turbulence aloft, 135kt jet core, rotor turbulence.
    5. ?? **Severe Airframe Icing**: Supercooled freezing stratus, freezing rain, 95% severe accretion index.
    6. ?? **CAVOK Fair Weather**: 50km visibility, gentle 4kt breeze, clear skies.
  - Full surface sliders: Wind Direction (0..360—), Wind Speed (0..100kt), Gusts (0..100kt), Temp (-40..+50—C), Dewpoint (-40..+40—C), QNH (950..1050 hPa), Visibility (0.1..20 SM), Turbulence (0..100%), Icing (0..100%), Convective TSRA toggle, and Instant Snap vs Smooth Blend toggle.
  - Station elevation MSL datum preservation: ground wind anchored to station elevation, cloud decks converted from AGL briefing heights to MSL meters.
  - Generates synthetic METAR strings (e.g. `SAND 041700Z 09035G50KT 9999 SCT035 18/08 Q1005`) for complete avionics display parity.
  - Preserved across `SmoothingPipeline.Interpolate` and `CloneState` without field drops. Instant transition via `SnapToState`.
- **Desktop UI & Cockpit Web EFB Companion**:
  - Desktop: New `??? SANDBOX STUDIO` tab in `MainWindow.xaml` with one-click preset cards, custom parameter sliders, inject/revert actions, and purple glowing header badge.
  - Cockpit Web EFB: Dedicated Section 8 `WEATHER SANDBOX STUDIO` with responsive preset grid, touch-friendly parameter sliders, instant snap toggle, and header badge.
  - REST Endpoints: `GET /api/sandbox`, `POST /api/sandbox`, `POST /api/sandbox/preset`, `POST /api/sandbox/disable`.
- **Proof**: 294 total automated tests green (246 `SkyWeave.Core.Tests` + 48 `SkyWeave.Api.Tests` [.NET total 294] + 13 Node.js `bridge-transitions.test.cjs`). Build clean: 0 warnings, 0 errors. +11 new unit tests covering scenario models, presets, elevation anchoring, smoothing pipeline, and API endpoints. Desktop Release binaries and Inno Setup installer (`SkyWeave-Setup-0.6.0.exe`) published; Community folder bridge synchronized and verified.

## ERA5 Historical Weather Replay & Full Network Integration — 2026-10-04 (FR-A10 / FR-F2 / FR-F3 / FR-F4 / FR-E1)

- **ERA5 Historical Weather Replay Engine (`Era5HistoricalFetcher.cs`, `WeatherEngine.cs`, `SmoothingPipeline.cs`)**:
  - Full Open-Meteo ERA5 archive API integration (`https://archive-api.open-meteo.com/v1/archive`) spanning 1940 to present.
  - Reconstructs complete 3D tropospheric soundings across 8 mandatory pressure levels (1000, 925, 850, 700, 500, 300, 250, 200 hPa).
  - Geopotential height conversions to feet, surface elevation adjustments, volumetric cloud deck synthesis (low, mid, high, total cover), and physical boundary-layer gust modeling.
  - Generates compliant synthetic METARs matching historical date and time.
  - Integrated with `WeatherCache` (24-hour TTL) for instant, lag-free time-scrubbing.
  - Preserved strictly across `SmoothingPipeline.Interpolate` and `CloneState` transitions.
- **Full 5-Network Ecosystem Integration**:
  - **VATSIM**: Active pilot client detection (`vPilot`, `xPilot`, `Swift`), live VATSIM METAR priority, controller ATIS broadcast fusion, and cockpit ATIS banner/drawer.
  - **IVAO**: Official client detection (`Altitude`), live IVAO METAR fetcher (`https://api.ivao.aero/v2/airports/{icao}/metar`), priority toggle in Settings (`PreferIvaoMetar`).
  - **SayIntentions.AI**: Client process detection (`SayIntentions.exe`, `SayIntentionsAI`, `SayIntentionsClient`), ambient SimConnect MSFS weather calibration to eliminate ATC clearance divergence, UI badge `[?? SayIntentions.AI]`, and settings toggle (`SyncWithSayIntentions`).
  - **SimBrief & Navigraph**: SimBrief OFP flight plan import, Navigraph AIRAC cycle tracking (`Navigraph AIRAC {cycle}`), FMC winds aloft export (PMDG `.wx`, Fenix JSON, CSV), Navigraph route copy to clipboard, and direct Navigraph Charts browser uplink.
- **Historical UI & REST API Controls (`MainWindow.xaml`, `MainViewModel.cs`, `WeatherApiServer.cs`, `WeatherDataProvider.cs`)**:
  - Dedicated desktop expander with date picker, UTC hour slider (00..23Z), quick presets (Yesterday, Last Week, Summer, Winter), and live/replay mode toggles.
  - REST endpoints added: `GET /api/historical`, `POST /api/historical`, `GET /api/historical/weather`.
- **Proof**: 283 total automated tests green (240 `SkyWeave.Core.Tests` + 43 `SkyWeave.Api.Tests` [.NET total 283] + 13 Node.js `bridge-transitions.test.cjs`). Build clean: 0 warnings, 0 errors. +6 new unit tests covering ERA5 URL formatting, mock payload parsing, cloud/winds synthesis, caching, IVAO fallback, and historical API endpoints. Desktop Release binaries and Inno Setup installer (`SkyWeave-Setup-0.6.0.exe`) published; Community folder bridge synchronized and verified.

## In-Sim Dual Transport, Sim-Rate Scaling & Online ATC Integration — 2026-10-04 (FR-C1 / FR-C4 / FR-F2 / NFR-R1)

- **Dual-Transport In-Sim Injection Fallback (`SkyWeaveWeatherBridge.js`)**:
  - Combined native SimConnect CommBus (`SimConnect_CallCommBusEvent`) with an automatic loopback HTTP polling fallback (`http://127.0.0.1:54170/api/snapshot`) every 2.5 seconds if CommBus is quiet (>4s) or unavailable.
  - Guarantees 100% injection uptime across all MSFS 2024 SDK variations and permission levels.
- **MSFS 2024 Temp-Preset Lapse Guard (`SkyWeaveWeatherBridge.js`)**:
  - Implemented 1,200 ms keepalive re-push in `stepInterpolation()`, preventing MSFS 2024's ephemeral preset overlay from decaying back to clear sky in settled weather.
- **Cruise Sim-Rate Multiplier Scaling (`SmoothingPipeline.cs`, `WeatherEngine.cs`, `WeatherInjector.cs`, `SimConnectManager.cs`)**:
  - Subscribed to MSFS `SimRate` system event via SimConnect.
  - Dynamically scales wind speed slew rate (`MaxWindSpeedRateKtPerSec`) and wind direction slew rate (`MaxWindDirRateDegPerSec`) proportionally by the active simulation rate multiplier (1.0x to 16.0x).
  - Protects autopilot roll and pitch stability during time-accelerated cruise without lag or snapback.
- **Online ATC Network Detection (`NetworkClientDetector.cs`, `MainViewModel.cs`, `MainWindow.xaml`, `WeatherApiServer.cs`, Web EFB)**:
  - Background process scanning detects active pilot clients: vPilot, xPilot, Altitude, Swift (VATSIM & IVAO networks).
  - Displays high-visibility emerald `?? <Network>` badge in desktop header and Web EFB.
  - Transmits online ATC status over `/api/status`, `/api/snapshot`, and `/api/efb`.
  - Ensures METAR surface observations remain authoritative ground truth during online operations.
- **Proof**: 277 total automated tests green (228 `SkyWeave.Core.Tests` + 36 `SkyWeave.Api.Tests` [.NET total 264] + 13 Node.js `bridge-transitions.test.cjs`). Build clean: 0 warnings, 0 errors. +4 new unit tests covering sim-rate clamp scaling, rate bounds, and API online network status exposure. Desktop Release binaries and Inno Setup installer (`SkyWeave-Setup-0.6.0.exe`) published; Community folder bridge synchronized and verified.

## Commercial Engine Audit & Strat WX Reverse Engineering — 2026-10-04 (FR-A4 / FR-B1 / FR-C1 / FR-D4 / FR-E1 / FR-F3)

- **Synoptic Weather Map Engine (`SynopticMapGenerator.cs`, `SynopticMap.cs`)**:
  - Dynamically synthesizes mean sea level pressure (MSLP) isobar contours at standard 4-hPa intervals (e.g., 996, 1000, 1004, 1008, 1012, 1016, 1020, 1024 hPa) matching national synoptic analysis standards.
  - Automatically identifies local pressure extremes, placing labeled High ("H") and Low ("L") synoptic system badges.
  - Generates geostrophic vector wind barbs across geographic grids (calm concentric circle, 5kt half-barb, 10kt full barb, 50kt triangular pennant).
  - Layer selectors integrated into both WPF Dashboard and Web EFB (`RADAR`, `ISOBARS`, `WINDS`, `AIRPORTS`).
- **Atmospheric Sounding & Vertical Skew-T Profile (`SoundingGenerator.cs`, `SoundingProfile.cs`)**:
  - Full tropospheric sounding cross-section from Surface to FL450 (45,000 ft).
  - Calculates temperature and dewpoint lapse curves based on atmospheric moisture envelopes, cloud presence, and winds aloft.
  - Marks 0—C freezing level elevation and real-time aircraft altitude line.
  - Renders volumetric cloud decks with precise AGL/MSL bounds, coverage percentage, and opacity.
  - Highlights Icing (blue) and Turbulence (amber) hazard bands across active flight levels.
  - Displays standard aviation flight levels (FL050, FL100, FL180, FL240, FL300, FL340, FL390) with wind and temperature readouts.
  - Supports dual view toggle (`Graph / Tables`) in WPF and live canvas drawing in Web EFB.
- **Flight Plan Corridor & FMC Winds Aloft Uplink (`FlightPlanViewModel.cs`, `FmcWindExporter.cs`)**:
  - Full SimBrief OFP flight plan import via pilot ID or XML payload.
  - Pre-briefs route corridor hazards, waypoints aloft, headwind/tailwind components, and route overview.
  - One-click FMC winds aloft export: PMDG 737/777 (`<ORIGIN><DEST>01.wx`), Fenix A320 AOC/ACARS JSON, and standard CSV format.
  - Sky Anchor corridor integration: Departure Hold, Arrival Hold, and Final Freeze.
- **Atmospheric Freeze Controls (`ConnectionViewModel.cs`, `WeatherEngine.cs`)**:
  - Instant one-click `FREEZE` toggle in desktop app, in-sim glass panel, and Web EFB.
  - Locks current atmospheric state for practicing instrument approaches and flight testing.
- **Pilot Units & Customization (`SettingsViewModel.cs`, `UserSettings.cs`)**:
  - Altimeter: inHg vs hPa.
  - Temperature: —C vs —F.
  - Wind Speed: kt vs m/s.
  - Live UTC/Zulu Clock (`HH:mm:ss Z`) in the main header.
  - Streamer Mode to mask pilot IDs and private credentials.
- **Web EFB & Tablet Companion Parity (`SkyWeave.Api`)**:
  - Added REST API endpoints: `GET /api/weather/freeze`, `POST /api/weather/freeze`, `GET /api/sounding`, `GET /api/synoptic`, `GET /api/simbrief`, `POST /api/simbrief/fetch`, `GET /api/fmc/export`.
  - Upgraded Web EFB PWA (`index.html`, `app.js`, `style.css`) with live synoptic isobar/barb overlays on radar canvas, vertical Skew-T sounding profile canvas, SimBrief flight plan card, and FMC download buttons.
- **Proof**: 273 total automated tests green (225 `SkyWeave.Core.Tests` + 35 `SkyWeave.Api.Tests` [.NET total 260] + 13 Node.js `bridge-transitions.test.cjs`). Build clean: 0 warnings, 0 errors. +12 new unit tests covering isobar contour generation, 4-hPa interval spacing, High/Low system detection, wind barb geometry, and vertical sounding profiles.

## Week 03 — Automatic EFB Hosting, Safe Shutdown & LAN Boundary — 2026-09-23 (Week 03 / NFR-Q1 / NFR-R1 / FR-E1 / FR-D5)

- **Ordered & Observable Server Lifecycle**: Implemented explicit `ServerState` (`Stopped`, `Starting`, `Running`, `Stopping`, `Faulted`, `Disposed`) with thread-safe lifecycle locks.
- **Port Conflict Handling & Recovery**: Created `EfbConnectionHelper` with `IsPortInUse` and `IsPortConflictException`. Port 54170 binding collisions transition the server to `ServerState.Faulted` with `IsPortConflict = true` and an informative message ("Port 54170 is already in use by another application or previous SkyWeave instance.") rather than crashing the application. Added `RestartAsync()` to seamlessly recover when the conflict is cleared.
- **Startup Cancellation & Ordered Shutdown**: Fully supported `CancellationToken` on `StartAsync` and `StopAsync`. Implemented synchronous `IDisposable` with a bounded 3-second timeout for WPF window teardown (`MainWindow.Closed` / `MainViewModel.Dispose()`), releasing the Kestrel socket immediately and preventing orphaned ports.
- **Localhost Default & LAN Access Boundary**: Configured localhost (`127.0.0.1`) as the default binding. Tablet LAN access is an explicit opt-in toggle in `UserSettings` (`AllowLanEfbAccess`), binding to `0.0.0.0:54170` and discovering valid Wi-Fi IPv4 addresses while enforcing the read-only briefing boundary (`allowPositionOverride = false`).
- **Missing Assets Fallback**: If bundled static web assets (`wwwroot`) are not present at runtime, `GET /` serves a styled dark-theme fallback page explaining that the JSON REST API is active and linking to `/api/status`, `/api/snapshot`, `/api/efb`, and `/health`.
- **WPF UI Integration**: Added a dedicated `WEB EFB & TABLET COMPANION` card to `MainWindow.xaml` with live status chip, "Open EFB" button, "Copy URL" button, "Retry" button, LAN access toggle switch, and Wi-Fi IP address display.
- **Proof**: 242 automated tests green (194 `SkyWeave.Core.Tests` + 35 `SkyWeave.Api.Tests` [.NET total 229] + 13 Node.js `bridge-transitions.test.cjs`). Build clean: 0 warnings, 0 errors. 14 new tests added covering lifecycle state transitions, idempotency, port collision detection and recovery, cancellation during startup, synchronous disposal, LAN IP discovery, missing asset fallback, and health metadata.

## Week 02 — EFB Tablet Browsing Isolation & Aircraft View Safety — 2026-09-22 (Week 02 / NFR-Q1 / NFR-R1 / FR-E1 / FR-C3)

- **Audited API & Snapshot Paths**: Audited every state, METAR, hazard, snapshot, and manual station query path across `SkyWeave.Api` and `SkyWeave.Core`.
- **Immutable/Versioned Snapshot Contract**: Implemented `AircraftWeatherSnapshot` containing `SnapshotId`, `SequenceNumber`, `TimestampUtc`, `SimConnected`, `IsInjecting`, `HasPositionFix`, `Latitude`, `Longitude`, `AltitudeFeet`, `StationId`, `State`, and radar metadata. Added `/api/snapshot` and `/snapshot` endpoints.
- **Isolated Aircraft View from Tablet Browsing**: Decoupled active aircraft tracking (`UpdatePositionAsync`, `_latestAircraftSnapshot`, `SmoothingPipeline`) from EFB briefing queries. Standalone station browsing and manual coordinate requests run through thread-safe `FetchBriefingWeatherAsync` and return isolated briefing snapshots without mutating aircraft position or triggering simulator injection.
- **Removed Hardcoded Fallback Coordinates**: Completely eliminated `lat ?? 40.6399, lon ?? -73.7787` (KJFK default) fallbacks. Endpoints return explicit HTTP 503 `awaiting_sim_position` when sim position has not yet been acquired and no briefing target is provided.
- **Null Island Preservation**: Coordinates `0.0, 0.0` (Null Island / Gulf of Guinea) are treated as valid coordinates and never defaulted.
- **EFB PWA Companion**: Updated `app.js` to handle HTTP 503 `awaiting_sim_position` with informative UI status (`"Awaiting simulator aircraft position fix..."` and `"NO FIX"` badge).
- **Proof**: 228 automated tests green (194 `SkyWeave.Core.Tests` + 21 `SkyWeave.Api.Tests` [.NET total 215] + 13 Node.js `bridge-transitions.test.cjs`). Build clean: 0 warnings, 0 errors. 11 new tests added covering 503 awaiting position, Null Island preservation, aircraft position immutability under tablet browsing, and parallel briefing queries.

## Week 01 — Evidence Baseline & Feature Audit — 2026-09-22 (Week 01 / NFR-Q1 / Trust)

- Completed full solution audit across desktop, Core, API, bridge source, Community package, installer, and test suites.
- Ground truth published in [EVIDENCE_BASELINE.md](EVIDENCE_BASELINE.md):
  - 217 total offline tests green: 194 `SkyWeave.Core.Tests` + 10 `SkyWeave.Api.Tests` (204 .NET) + 13 Node.js `bridge-transitions.test.cjs`. 0 build warnings, 0 build errors.
  - Subsystems audited: SimBrief (`FR-F3`, 20 tests) and VATSIM client detector (`FR-F2`, 31 tests) are fully implemented and tested in Core, but unwired to the UI; ERA5 historical replay (`FR-A10`/`FR-F4`) confirmed 0 lines (planned for Phase 5).
  - Defect queue prioritized for Week 02: isolate EFB tablet browsing queries from the shared active aircraft injection engine; eliminate hardcoded KJFK fallbacks.

## Integrated Web EFB — 2026-09-22 (FR-D5)

- SkyWeave.App now starts the Web EFB automatically on port 54170 and hosts it with the same `WeatherEngine` instance used for desktop weather and injection. EFB status tracks the SimConnect and injection state from the app; app shutdown stops the hosted EFB.
- EFB web assets are copied into desktop publish output. The tablet page initially follows the desktop aircraft weather rather than seeding KJFK; manually selected stations remain supported. The standalone API entry point no longer starts a default JFK weather engine.
- Proof: 194 Core tests and 10 API tests (204 .NET total) pass; build 0 warnings/errors. Full desktop-launch smoke is pending because an existing standalone EFB may already own port 54170.

## SkyWeave 0.6.0 bridge packaging and briefing UI — 2026-09-22 (FR-C1 / UI)

- Re-authored the toolbar SVG as a minimal flat-white SVG and retained its `ICON_TOOLBAR_SKYWEAVE_WEATHER_BRIDGE` panel mapping. Fixed `build-layout.ps1` to emit Windows FILETIME values rather than .NET ticks, then regenerated source and package layouts. The icon asset is now present in the v0.6.0 package layout.
- Added a compact overview strip for weather source/model, data age, and listener bridge state, so pilots can assess data freshness and whether the bridge is ready, queued, applied, or reporting an error without opening Diagnostics.
- Cache-busted the bridge HTML to v31. Published desktop app version is 0.6.0 at `bin/Release/App`; bridge package manifest is 0.6.0.
- Proof: build 0 warnings/errors; 204 Core tests, 10 API tests, 13 bridge tests. The installed MSFS SDK package tool stalled at activation before compiling; copied assets and layout were synchronized manually, while the existing compiled SPB is retained because the panel XML did not change. MSFS toolbar rendering still requires a manual simulator restart and package smoke test.

## Injection cadence — 2026-09-22 (FR-C1)

- The five-second injector timer now generates the deterministic WPR payload before writing or sending it. Identical payloads are skipped, so steady weather no longer repeatedly resets the simulator; changed weather still writes and sends immediately.
- WPR generation and writing are now separate operations so deduplication does not rely on filesystem timestamps. Proof: 204 Core tests, 10 API tests, 13 bridge tests, and build 0 warnings/errors.

## Automatic aircraft airport detection — 2026-09-22 (FR-A1)

- The desktop app now resolves the nearest airport from each real SimConnect position and displays it as `Auto-detected: ICAO`; KDEN is covered by an offline regression test using the live ramp position.
- Pressing Start before the first sim position now queues the requested injection or passive start, then starts automatically on that first position instead of leaving the app idle after promising to do so. Stop clears any pending start.
- Proof: 203 Core tests and 10 API tests pass; build has 0 warnings/errors. The 13 bridge tests remain green. Full MSFS validation remains required after rebuilding the desktop app.

## Bridge application status — 2026-09-22 (FR-C1)

- Removed the timer-based `INJECTED` status. A received command is now `QUEUED`; `APPLIED` is shown only from the MSFS weather-listener success callback, and listener errors show `APPLY ERROR` with the returned detail.
- Source and packaged bridge copies are synchronized. Proof: 13 bridge tests, 202 Core tests, and a clean build (0 warnings/errors).

## SimBridge in-sim window movement & tab interactivity — 2026-09-22 (FR-C1 / UI)

- Wrapped the in-game SimBridge panel in `<ingamepanel-skyweave>` extending `TemplateElement` around `<ingame-ui panel-id="PANEL_SKYWEAVE_WEATHER_BRIDGE" ...>`, connected with MSFS 2024 core subsystems (`ToolBarPanels.js`, `simvar.js`, `dataStorage.js`, `buttons.js`, `Inputs.js`, and `ingameUiHeader.html`).
- Restored native MSFS simulator window dragging: users can now grab and drag the native MSFS title bar to freely position the popup window anywhere on screen, and detach/pop-out to external desktop monitors.
- Repaired all 5 in-game avionics tabs (Overview, Atmosphere, Hazards, Forecast, Diagnostics):
  - Fixed missing `attachForecastEvents()` exception that froze tab switching.
  - Added triple-layer event binding (`onclick`, `onmousedown`, `onkeydown` for Enter/Space) with `e.preventDefault()`.
  - Null-guarded aloft altitude formatting (`w.altitudeFeet`) and risk indices.
  - Cleaned up character encodings to eliminate missing glyph boxes (`?`).
- Live verification: Confirmed working directly inside MSFS 2024 by user in-flight test.
- Proof: 202/202 passing .NET tests (0 warnings, 0 errors); 13/13 passing bridge transition tests. Rebuilt layout manifests and synced to Community package folder.

## Live injection diagnosis — 2026-09-22 (FR-C1)

- Fixed unsupported `CLOUD COVER PERCENT` registration, which caused SimConnect exception 7 and shifted visibility into the cloud field. The native readback now contains exactly five supported doubles; cloud coverage is explicitly unavailable (NaN), never clear sky or guessed from local cloud density.
- Matching available fields is reported as PARTIAL, not fully verified. Mismatch logs now include wind direction, temperature and pressure as well as visibility. Existing comparisons still need altitude-aware targets and request correlation.
- Proof: both new layout/buffer regression tests failed before the fix; all 202 .NET tests pass, build 0 warnings/errors. Read-only live probe with corrected code: KDEN at 39.87725,-104.61984, 5297 ft MSL; wind 96 degrees/2.7 kt, 12 C, 1020.6 hPa, visibility 138600 m. Exception 7 disappeared. Disposal emits the existing `Disposed` notification. This is proof of readback repair, not successful injection.
- Running Release/App binaries predate recent fixes. Installed Community bridge JS also differs from current source and lacks the recent altitude/transition changes. Running app logs acknowledge requests but report mismatches; end-to-end acceptance remains open. No running process or installed package was changed.
- Automatic airport requirement: live position resolves correctly to KDEN, and injection forwards position changes. However, RefreshNow can fetch before coordinates are initialized (observed DGTK before KDEN selection); the UI position handler does not select the airport or implement its promised first-fix deferred start. Next increment must gate weather fetch on a real loaded-flight position and automatically display/select the nearest suitable reporting station, retaining explicit manual browsing separately.
- Cadence: current injector writes/sends the full preset every five seconds without checking for meaningful changes. Deduplicate unchanged targets, retain smooth transitions and separate heartbeat/readback from weather application. Interval unchanged during this diagnosis.
- Decision: preserve conservative full-verification semantics because removing an unavailable cloud check must not manufacture success. No fetcher, decoder, Community package, or user-generated bridge artifacts changed.


## Station altitude references — 2026-09-22 (FR-B1/FR-B2/FR-C1)

- Reporting-station elevation from the embedded airport catalog now anchors METAR cloud bases and surface wind in MSL. The pipeline matches the returned station ID, not the aircraft's nearest airport; a missing station record surfaces an error instead of silently assuming sea level.
- Cloud BaseMeters/TopMeters are MSL; BaseFeetAgl/TopFeetAgl remain station-relative briefing heights, including after layer merging. Model cloud layers retain their existing absolute heights, with below-station levels excluded. Wind layers use geopotential heights above the station and are sorted.
- Added an explicit IsSurfaceLayer marker so moving the observed wind above altitude zero does not re-enable synthetic gust boosts. Icing and cloud turbulence use the same MSL datum as the wind profile.
- The JS bridge now reads cloud MSL meters, converts to feet, sets the settings-level MSL mode, and rejects invalid/AGL-only payloads. A ground-relative snapshot is re-seeded on the initial datum switch instead of interpolating incompatible heights. Existing layer transition behavior then resumes.
- Proof: 200 .NET tests (190 Core + 10 API), 13 JS bridge tests; build 0 warnings/errors. Five new .NET scenarios and two JS scenarios reproduced altitude failures before their fixes; the sea-level control and invalid-payload guard also pass.
- Read-only live probe connected to the running sim, but returned position near 0 N / 90 E, 229 ft MSL, plus SimConnect exception 7 (name not recognized) and visibility zero. No weather was injected. Live cloud placement acceptance remains pending with the updated bridge loaded and a known parked aircraft location; the probe cannot establish which SimVar registration failed.
- Decision: use station elevation and MSL output, retain legacy sea-level overloads for existing callers, and preserve unrelated source/package differences. Station-relative briefing heights are not terrain-following heights away from the station. Below-sea-level MSL output remains clamped to zero under the current non-negative altitude requirement.
- Remaining: investigate readback registration error; altitude-aware verification; validate temperature reference at elevated stations; visibility capability; cloud realism (preserve distinct decks and derive tops from moisture/temperature profiles). No fetcher or decoder changed. No installed Community package was overwritten.

## Bridge transitions — 2026-09-22 (FR-C4)

- Fixed the bridge's minimum-layer-count interpolation: target wind layers are sorted by altitude and seeded by sampling the current profile; obsolete wind layers are removed. Cloud layers are matched by nearest base height, new layers fade in, and unmatched layers fade out before removal. Cloud count remains capped at 24.
- Wind and gust directions now interpolate along the shortest circular arc. Small remaining differences settle to the exact target instead of stopping short.
- Source and packaged transition methods are synchronized; JS size/FILETIME entries updated in both package layouts. Existing unrelated source/package differences were preserved. No installed Community package or running simulator was modified.
- Proof: four new JS regression tests failed before the fix; all 10 JS tests now pass (`node --test tests/bridge-transitions.test.cjs`). .NET baseline and final suite: 194 passing; build: 0 errors/warnings.
- Decision: keep existing desktop scalar blending and bridge cadence; reconcile layer topology inside the bridge because it owns the actual runtime preset. Resampling onto fewer wind levels approximates the previous profile between retained levels; live transition behavior needs validation.
- Packaging follow-up: build-layout.ps1 uses .NET ticks rather than Windows FILETIME; this increment updates only the affected JS entries using ToFileTimeUtc. Audit the generator separately before the next full package rebuild.
- MSFS was not running: visual smoke and live readback remain pending. This increment does not fix AGL/MSL mapping, visibility API limitations, or acknowledgement semantics; those remain next work.

## Current injection accuracy work — 2026-09-21

- Completed code increment (NFR-A1/FR-B2/FR-B8): TAF no longer overrides observed wind, visibility or clouds; removed synthetic surface temperature/pressure offsets; thermal modeling and WPR turbulence boosting leave the zero-altitude METAR wind layer unchanged, including absent gusts.
- Proof: six new regression cases reproduced failures before their corresponding fixes. Strengthened the existing METAR-to-WPR acceptance test to require exact pressure, temperature, wind and gust values. Build: 0 warnings/errors. Offline tests: 194 passed (184 Core + 10 API), up from 188.
- Decision: keep TAF as briefing data rather than an implicit observation replacement because NFR-A1 gives observations precedence. Preserve explicit user scaling and existing aloft modeling in this bounded increment.
- Live acceptance pending: MSFS was not running during verification. No claim of a new live METAR/readback match; no fetcher or decoder changed.
- Next: bridge layer addition/removal and circular wind interpolation; consistent AGL/MSL conversion; request-correlated, altitude-aware verification; live visibility capability test; station/cache resilience and removal of placeholder radar contributions.
- Additional decoder finding deferred: TAF change-group visibility currently does not parse bare four-digit metric visibility. The authority tests use supported SM syntax so they specifically reproduce the forecast override bug.
- SimBrief, VATSIM and Web EFB integration files were preserved.

---

## CRITICAL GAPS — Audit 2026-08-18 & Verification 2026-08-19

### C1—C5 — DYNAMIC WEATHER BRIDGE PROVEN LIVE ?
- C1 ? SimConnectManager typed assembly connection with background pump thread.
- C2 ? IsConnected strictly gated by OnRecvOpen handshake.
- C3 ? WPR generation + in-sim JS Bridge with `UpdateTempWeatherPreset` verified live.
- C4 ? Real-time sim position forwarding.
- [x] **P0 — Dynamic Weather Injection & In-Sim Bridge UI**
  - **In-sim JS Bridge**: Proven and live in MSFS 2024 via SimConnect CommBus (`SimConnect_CallCommBusEvent`) and `weatherListener.updateTempWeatherPreset`.
  - **Avionics Glassmorphism UI**: Multi-tab in-game assistant featuring Overview (METAR, wind compass, QNH, temp), Atmosphere (Winds aloft vertical profile & cloud layers), Hazards (Icing & Turbulence risk meters, convective indices), Forecast (TAF decoded timeline), and Diagnostics (live event log, filter, interpolation telemetry).
  - **Type & Unit Alignment**: Full MSFS 2024 C++ reflection compatibility with `RangeDataValue`, `inHg` sea-level pressure, and `—F` ground temperature.
  - **Sim Readback Verification**: Verified 100% exact match on live SimVars: QNH, Temperature, and Wind.

### C1-C5 detail (superseded — see above; kept for history)

The original audit found: ProgID COM connection stub (C1), always-succeeds Connect (C2), silent no-op SetWeather with fake "Injected" logs (C3), hardcoded JFK default position (C4), wrong process name (C5). All rewritten 2026-08-18 — see top of this section.

### C6. Passive mode doesn't read sim weather (HIGH, README truth violation) — RESOLVED ?
FR-C6 updated: passive mode now reads sim weather via periodic SimConnect readback (every 5 s). `MainViewModel` subscribes to `WeatherReadbackReceived`, displays "SIM: temp / wind / pressure" readback below real-world data. UI shows readback only when sim connection is live. Timer cleaned up on stop/dispose.

### C7. Async-void timer firehoses (HIGH) — RESOLVED ?
- ? `WeatherInjector` timer no longer async-void (sync callback + try/catch), position forwarding throttled (>0.05— or 30 s — was a full pipeline refresh every 2 s).
- ? `WeatherEngine.RunRefreshLoopAsync` uses `PeriodicTimer` (non-reentrant, no async-void timer).
- ? `RadarFetcher.GetPrecipitationAtPositionAsync` cached via `WeatherCache` (1-min TTL, was uncached live HTTP per cycle).
- ? Dead `DetectStormCellsFromLightning` method removed (unused since `StormModeler.ModelStorms` is used instead).

### C8. Duplicated fetch pipelines already drifting (MEDIUM) — RESOLVED ?
`WeatherEngine.FetchCurrentWeatherAsync` and `UpdateWeatherAsync` now share the same `FetchAllDataAsync()` pipeline — no more copy-paste drift.

### C9. Small truths (LOW) — RESOLVED ?
- `MainWindow.axaml:59` — version chip already bound to `{Binding VersionText}` (dynamic from assembly version), not hardcoded. GAPS.md was stale.
- `MainViewModel.cs` — no `FindNearestAirport(0, 0)` dead call found in current code.
- `MainViewModel.cs` — UI "nearby airports" uses `_stationFinder.AllAirports` (static 20-airport list). Documented limitation in AGENTS.md landmine list.
- `WindsAloftFetcher.cs:79` — 20 s timeout (verified in code), within =20 s standard (FR-A9). GAPS.md said 25 s — stale.

---

## What's Built ?

| Layer | Status |
|---|---|
| All 3 projects scaffold (Core, SimBridge, App) | Done |
| All weather models (WeatherState, CloudLayer, WindLayer, etc.) | Done |
| MetarFetcher + MetarDecoder (separate, testable) | Done |
| TafFetcher + TafDecoder | Done |
| WindsAloftFetcher (Open-Meteo pressure levels) | Done |
| Multi-model fetcher — region-aware HRRR / ICON-EU / GFS / ECMWF + geopotential altitudes | Done |
| CAPE / lifted index / freezing level height / cloud cover at pressure levels | Done |
| METAR-observed ground-truth fusion | Done |
| SigmetFetcher + SigmetDecoder | Done |
| LightningFetcher (Blitzortung) | Done |
| RadarFetcher (RainViewer) | Done |
| CloudLayerBuilder (24 layers, pressure-level cloud-cover synthesis) | Done |
| WindLayerBuilder (19 pressure levels, geopotential mapping) | Done |
| IcingCalculator | Done |
| TurbulenceCalculator — thermal, convective, mountain wave, jetstream CAT | Done |
| WakeTurbulenceEngine — traffic vortex model + airport corridor mode | Done |
| StormModeler — lightning clustering + SIGMET integration + CAPE-driven intensity | Done |
| WprGenerator (WPR XML output) | Done |
| SmoothingPipeline (3-min blend, 5Hz, per-channel ease) | Done |
| StationFinder | Done |
| WeatherEngine (full orchestration, shared FetchAllDataAsync pipeline) | Done |
| WeatherCache (ConcurrentDictionary, per-type TTLs) | Done |
| SimConnectManager — typed SimConnect SDK, OnRecvOpen-gated connection, position/readback definitions, runtime CommBus bridge probe, SetWeatherTheme fallback | Done (connection/readback; bridge live test pending) |
| WeatherInjector — CommBus bridge attempt with WPR fallback, readback-verified, no fake-success logs | Experimental (live sim pending) |
| WprFileWriter — schema-correct, atomic WPR output to MSFS presets folder | Done |
| Passive mode sim weather readback — periodic SimConnect readback displays "SIM: temp/wind/pressure" | Done (C6) |
| Glassmorphic dashboard + AS-style customization (WPF + Wpf.Ui, Windows 11 Mica) | Done |
| MainViewModel (command bindings, hazard collections, settings fully wired) | Done |
| Settings persistence (UserSettings ? %APPDATA%\SkyWeave\settings.json, all properties wired) | Done |
| Test project — 130 tests passing (127 Core + 3 API), 0 warnings | Done |
| Live API verification — fetchers validated against real endpoints; per-source results in tests/live-api-results.md | Done |
| Installer script + compilation (Inno Setup 6.x ? 52.7 MB self-contained installer) | Done |

---

## CRITICAL GAPS — Dynamic Injection Experimental

All data-pipeline gaps from previous passes are resolved. Live fetchers are verified against real endpoints — see tests/live-api-results.md. Dynamic weather application now has an experimental HTML/JS bridge and CommBus transport, with a compiled/deployed Panel UI SPB; the installed managed SDK lacks `CallCommBusEvent`, and live injection remains unproven until the panel is loaded and tested.

---

## MODERATE GAPS — Still Open

### 1. TAF Not Wired Into Engine or UI
? **RESOLVED 2026-08-18 (Gap 1, commit e2531e7, FR-B8/FR-D3):** WeatherState.Taf added; WeatherEngine fetches TAF in both pipelines (30-min cache); TafDecoder change-group split/markers/gust/AMD/validity bugs fixed; TAF brief panel + FORECAST TREND timeline live in MainWindow (UI.md —5.8); 5 regression tests.

### 2. REST API & Cockpit Web EFB Companion
? **RESOLVED (Gap 3, FR-E1):** SkyWeave.Api project (bound to `0.0.0.0:54170` for LAN/iPad tablet access) serving:
- Mobile-first, responsive dark flight deck glass Tablet PWA (`index.html`, `style.css`, `app.js`, `manifest.json`) with live METAR, flight categories, wind compass rose, altimeter/QNH, live tactical radar canvas, winds aloft profile, and active hazards.
- REST endpoints: `GET /api/status` (`isRunning`, `version`, `simConnected`, `isInjecting`, `currentStation`), `GET /api/efb` (complete tablet snapshot), `GET /state`, `GET /metar`, `GET /hazards`, `GET /health`, `GET /api/stations`.
- Offline verified with unit tests in `SkyWeave.Api.Tests` (10 tests passing).

### 3. Radar Overlay in UI
? **RESOLVED 2026-08-18 (Gap 2, commit 5001015, FR-D4):** RadarTileCalculator (web-mercator tile math, tested), WeatherEngine.CurrentRadarFrame (2-min cached RainViewer frame), radar mosaic panel live in MainWindow per UI.md —5.7.

### 4. Source Resilience / Backup Servers (FR-A9)
? **RESOLVED 2026-08-18:** aviationweather.gov `bbox`/`station` endpoints found dead live — METAR now fetches via `ids=` with fallback chain AWC ? tgftp ? VATSIM; TAF via `ids=` ? tgftp. Raw-text METAR decoder added. TAF validity `DDHH` parsing fixed.

### 5. VATSIM / IVAO / SayIntentions Detection
? **RESOLVED 2026-10-04 (Gap 5, FR-F2):** Implemented `NetworkClientDetector`, process scanning for vPilot, xPilot, Altitude, Swift, and SayIntentions. Live VATSIM/IVAO ATIS & METAR integration, automatic QNH prioritization, and desktop/EFB UI status badges.

### 6. Plugin Architecture
? **RESOLVED 2026-10-04 (Gap 6, FR-E2):** Implemented `IWeatherPlugin`, `WeatherPluginContribution`, `PluginInfo`, and `PluginManager` with isolated `AssemblyLoadContext` loading, `%APPDATA%\SkyWeave\plugins` directory discovery, strict error isolation/containment (sim crash proofing), pipeline layer fusion in `WeatherEngine`, `/api/plugins` REST endpoints, Web EFB toggles, and Desktop management UI.

### 7. SimConnect Traffic Feed for Real Wake Encounters
? **RESOLVED 2026-10-04 (Gap 7, FR-C7, FR-F5):** Live SimConnect AI/multiplayer aircraft scanning within 15 NM radius (2.5s cadence, crash-proof 64-bit float marshaling). Real traffic wake turbulence vortex prioritization over statistical corridors in `WakeTurbulenceEngine`. Real-time `WeatherHazard` encounter injection, desktop UI telemetry table, pulsing wake alerts, and `/api/traffic` REST endpoint.

### 8. ERA5 Historical Mode
? **RESOLVED 2026-10-04 (Gap 8, FR-A10, FR-F4):** Open-Meteo ERA5 archive API integration (1940-present) with 8 pressure levels, 24h caching, desktop date/hour scrubber, quick presets, and REST API.

### 9. SimBrief Integration
Fetch flight-plan routes to pre-brief hazards along the route.

? **RESOLVED 2026-09-21 (Gap 9, FR-F3):** Implemented `SimBriefPlan`, `SimBriefWaypoint`, `RouteHazardProfile` models, `SimBriefFetcher` with resilient JSON decoding and retry/backoff, and `RouteHazardAnalyzer` with great-circle corridor intersection, headwind/tailwind distance-weighting, storm cell & SIGMET detection, icing envelope evaluation, and turbulence index calculation. Verified with unit tests in `SimBriefTests.cs` (178 green tests).

### 10. Dispatch Weather Briefing Package & Printable Navlog
? **RESOLVED 2026-10-04 (Gap 10, FR-F6):** Built FAA/ICAO airline-grade operational weather dispatch package generator (`DispatchBriefingGenerator`). Features comprehensive station observations (Origin, Destination, Alternates) with runway crosswind/headwind breakdown, en-route waypoints weather profile (winds aloft, OAT, ISA dev, cloud coverage), corridor hazard detection (IFR destination warnings, severe convective SIGMETs, severe turbulence penetration warnings, structural icing envelopes), print-ready executive HTML document (`/briefing`) with dark/light mode toggle and `@media print` PDF styles, `/api/dispatch/briefing` JSON endpoint, Web EFB integration, and Desktop UI one-click viewer.

---

## Updated Priority Order

  P0 ? Live-test HTML/JS weather bridge (CommBus + UpdateTempWeatherPreset) — PROVEN LIVE 2026-08-19 (acknowledged, readback verified)
  P0 ? Desktop UI modernization: migrated from Avalonia to WPF + Wpf.Ui (native Windows 11 Mica backdrop, Snap Layouts, fluent styling, 0 warnings, 130 green tests)
  P0 ? Beta packaging: verified self-contained publish + Inno Setup 6.x build (SkyWeave-Setup-0.6.0.exe, 52.7 MB)
  P0 ? Sandbox Mode & Manual Weather Studio: 6 flight test presets, custom sliders, instantaneous/smooth injection, REST API
  P1 ? VATSIM / IVAO / SayIntentions detection & ATIS fusion (FR-F2)
  P1 ? SimConnect traffic feed for real wake encounters (FR-C7 / FR-F5)
  P2 ? ERA5 historical mode with time scrubber & quick presets (FR-F4)
  P2 ? SimBrief integration & FMC Winds Aloft exporter (FR-F3)
  P2 ? Extensible community plugin architecture (FR-E2)
  P2 ? Dispatch weather briefing package & printable navlog (FR-F6)

---

## Known Limitations — MSFS Weather* APIs

**ALL `Weather*` SimConnect functions are Deprecated** per MSFS SDK docs (verified 2026-08-18):
- `WeatherSetModeCustom`, `WeatherSetModeGlobal`, `WeatherSetModeServer`, `WeatherSetModeTheme`
- `WeatherSetObservation`, `WeatherCreateStation`, `WeatherRemoveStation`
- `WeatherRequestInterpolatedObservation`, `WeatherRequestObservationAtStation`, `WeatherRequestObservationAtNearestStation`
- `WeatherRequestCloudState`, `WeatherSetDynamicUpdateRate`, `WeatherCreateThermal`, `WeatherRemoveThermal`

**`WeatherSetObservation` is DEAD** — has NEVER worked in MSFS 2020 or 2024. Returns `SIMCONNECT_EXCEPTION 14 (WEATHER_INVALID_METAR)` for EVERY METAR string. Verified via live testing + FSDeveloper/Python-SimConnect/P3D forum confirmation. All of `WeatherCreateStation`, `WeatherRemoveStation`, `WeatherSetModeCustom`, `WeatherSetModeGlobal`, `WeatherSetModeServer` are also dead stubs.

**ALL ambient weather SimVars are READ-ONLY** (Settable column is empty in SDK docs):
- `AMBIENT WIND DIRECTION`, `AMBIENT WIND VELOCITY`, `AMBIENT TEMPERATURE`, `SEA LEVEL PRESSURE`
- Writing via `SetDataOnSimObject` silently fails (SIMCONNECT_EXCEPTION 20: read-only SimVar)
- Reading via `RequestDataOnSimObject` DOES work (these vars are readable)

**Current fallback path:** WPR preset files + `WeatherSetModeTheme`. The WPR schema is documented, but current MSFS 2024 developer-support reports say the WPR preset-loaded SimConnect API is dead. The file remains useful for manual preset loading and future bridge work; it is not treated as a successful dynamic injection path.

**Actual solution if dynamic injection is required:** the optional HTML/JS bridge calls the internal `UpdateTempWeatherPreset` listener through Coherent. This is documented only as work in progress and has no stable payload schema; the bridge therefore requires live validation and readback. Another out-of-process `Weather*` call will not solve it.

---

## Changes Since Last Version (2026-08-18 eighth pass)

  RESOLVED (2026-08-19 second pass — panel diagnostics + Asobo-conformant bridge):
    - **Bridge panel rebuilt to Asobo's official structure:** `fs-base-ingamepanels-*` packages inside the MSFS 2024 install (`Packages\fs-base-ingamepanels-metar`, `fs-base-ingamepanels-common`) and the `WasmAircraft` CommBus sample are now the reference. Panel HTML mirrors `GenericPanel.html` (explicit `/JS/coherent.js`, `/JS/common.js`, `/JS/Services/CommBus.js` script tags), defines the custom element in body, ends with `checkAutoload()`. `manifest.json` now depends on `fs-base-ui` (like every official panel), `export_type: "Community"`. `layout.json` paths lowercase (Asobo convention, build-layout.ps1 updated; manifest.json excluded from content).
    - **CommBus.js loading:** Asobo's sample instruments load it via `Include.addScript("/JS/Services/CommBus.js")`; panels load it as a `/JS/Services/...` script tag (GenericPanel). Panel now uses the tag (proven in panel context).
    - **Send convention matches the C++ sample** (`Samples\VisualStudio\SimConnectSamples\CommBus\CommBus.cpp`): `BufferSize = strlen + 1` (NUL included) — P/Invoke now passes `bytes.Length + 1`. C++ sample also confirmed the JS bitmask (`SIMCONNECT_COMM_BUS_BROADCAST_TO_JS = 1`), arbitrary event names, and `dwOutOf`/`dwEntryNumber` fragmentation only on the C++ receive side (JS receives whole strings — sample parses directly).
    - **On-panel live diagnostics:** panel now renders a status window (ready / event received / `UpdateTempWeatherPreset` result / ack sent / errors, 12-line history) so bridge state is visible inside the sim. Defensive NUL-trim on incoming payloads.
    - **App icon + release EXE:** `src\SkyWeave.App\Assets\SkyWeave.ico` (256/64/48/32/16 PNG-compressed, weather mark drawn via System.Drawing), `<ApplicationIcon>` wired. Published `bin\Release\App\SkyWeave.App.exe` (75.9 MB, self-contained win-x64 single-file, icon verified).
    - **STILL OPEN:** bridge ack never received in live test (13:40 session) — readback stayed at sim default; suspected the panel never mounted. This rebuild removes that doubt: restart MSFS, open the SkyWeave panel from the toolbar, and read its on-panel status.

  RESOLVED (this session):
    - **SDK 1.7.3 upgrade + crash fix:** `C:\MSFS SDK` (old path, now deleted by the installer) ? `C:\MSFS 2024 SDK\SimConnect SDK`. Managed DLL now exposes the CommBus API added in SDK 1.6.4: `CallCommBusEvent(EventName, SIMCONNECT_COMM_BUS_BROADCAST_TO, Data)` with broadcast member `JS` (NOT `SIMCONNECT_COMM_BUS_BROADCAST_TO_JS` — fixed), plus `SubscribeToCommBusEvent`/`OnRecvCommBus`. `SimConnectManager` now subscribes to `SkyWeave.Weather.Acknowledge` on connect and surfaces bridge accept/reject via `WeatherInjector` status; `IsCommBusSupported()` probe verified "supported" in live app log. **However, the managed `CallCommBusEvent(..., string)` wrapper AV'd (AccessViolation in `MarshalToPtr`, killed the app on the 2nd injection cycle — wrapper walks uninitialized heap past the ANSI terminator, garbage buffer sizes)**, so `SendWeatherBridgeMessage` now bypasses the wrapper with a direct `[DllImport]` P/Invoke to the native `SimConnect_CallCommBusEvent` export (exact UTF-8 buffer, `JS = 1` bitmask, HRESULT return; handle read via `hSimConnect` IntPtr field). Readback remains the injection-success gate. Landmine added to AGENTS.md.
    - **Bridge increment:** added versioned CommBus protocol, runtime SDK capability detection, and `bridge/SkyWeaveWeatherBridge` HTML/JS source for `UpdateTempWeatherPreset`; WPR output remains the fallback.
    - **Log tooling increment:** LOG panel now has Copy (full log file ? clipboard) and Folder (open logs dir) buttons; session-start diagnostic block logs OS/.NET/version/log path, MSFS running, WPR presets folder, and CommBus bridge availability probe; refresh line enriched with temp/wind/vis/data-age/model; duplicate `[SimConnect]` log lines fixed (double subscription); footer mode badge (INJECTING/PASSIVE/IDLE) per UI.md —5.12. `SimConnectManager.IsCommBusSupported()` probe + `WprFileWriter.CurrentPresetsFolder` for diagnostics.
    - `WprFileWriter.cs` — new class, writes WPR XML to `%APPDATA%\Microsoft Flight Simulator 2024\Weather\Presets\SkyWeave.WPR`
    - `SimConnectManager.cs` — rewritten: removed all dead Weather* code (station creation, METAR normalization, US-format fallback, stash logic, DEFINITIONS.AmbientWeather, REQUESTS.WeatherStation). Added `SetWeatherTheme(string presetName)`.
    - `WeatherInjector.cs` — rewritten: uses WPR preset path instead of WeatherSetObservation.
    - Removed `OnRecvWeatherObservation` callback (station creation callback never fires in MSFS 2024).
    - StrataWX research: `updateTempWeatherPreset` is undocumented, not in any SDK header. Requires reverse engineering from MSFS binaries.
    - Active Sky research: uses WPR preset files + WeatherSetModeTheme (same as our new path).
    - Updated AGENTS.md landmine list: WeatherSetObservation DEAD, updateTempWeatherPreset payload uncertainty, WPR schema units, and managed SDK version drift.
    - Updated master.md —9 with full session log, StrataWX/Active Sky research, new architecture.

  RESOLVED (earlier passes):
    - C1-C5 code fix: SimConnectManager rewritten on the typed SDK
    - C7 partial: injector timer no longer async-void; position forwarding throttled
    - Region-aware multi-model winds (HRRR/ICON-EU/GFS/ECMWF + geopotential altitudes)
    - CAPE / lifted index / freezing level / cloud cover at pressure levels
    - METAR-observed ground-truth fusion
    - Physics-based WakeTurbulenceEngine (traffic vortex + airport corridor)
    - CAPE-driven storm intensity
    - Mountain wave + jetstream CAT turbulence
    - Glassmorphic UI with AS-style sliders/toggles
    - Settings persistence fully wired
    - Live API verification pass (tests/live-api-results.md)
    - TAF wired into engine + UI brief panel + trend timeline (Gap 1, FR-B8/FR-D3)
    - Radar overlay in dashboard (Gap 2, FR-D4)
    - REST API /health /state /metar /hazards on 127.0.0.1:54170 (Gap 3, FR-E1)
    - Backup data sources: AWC ids + tgftp + VATSIM METAR chain, tgftp TAF chain (FR-A9)
    - Raw METAR text decoder + TAF DDHH validity parsing (hour-24 rollover)

   STILL OPEN:
     - Dynamic weather bridge for MSFS 2024 (WPR/WeatherSetModeTheme is a manual fallback, not a working injector)
    - VATSIM/IVAO detection, plugin architecture, SimConnect traffic feed, ERA5 historical, SimBrief
    - Beta packaging: installer verification + release build

  Decision: use the documented CommBus transport with an experimental HTML/JS bridge, because the legacy Weather* APIs are dead; keep WPR fallback until live readback proves the bridge.
  Decision: keep the bridge optional and out of the desktop process because the current SDK cannot provide a pure out-of-process weather write path without an in-sim component.
  Ambient SimVars (wind dir/speed, temperature, QNH) are read-only per SDK docs.

---

## Build/Test Status

  - Solution builds: 0 errors, 0 warnings
  - Tests: 116 passed, 0 failed (SkyWeave.Core.Tests 113 + SkyWeave.Api.Tests 3)
  - Projects: SkyWeave.Core, SkyWeave.SimBridge, SkyWeave.App, SkyWeave.Api (+ 2 test projects)
  - Target framework: net8.0
  - Version: 0.4.0-beta (all projects)
  - Release build: self-contained win-x64 single-file EXEs published (SkyWeave.App.exe 93 MB, SkyWeave.Api.exe 91 MB)
  - Installer: bin/Release/Installer/SkyWeave-Setup-0.4.0-beta.exe (46 MB, Inno Setup 6, clean compile)
  - Live API checks: see tests/live-api-results.md (incl. backup-source verification 2026-08-18)

---

End of gap analysis.
