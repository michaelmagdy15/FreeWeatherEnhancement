# SkyWeave ✈️

<p align="center">
  <img src="src/SkyWeave.App/Assets/skyweave-logo-refined.svg" alt="SkyWeave Logo" width="96" height="96" />
</p>

<h3 align="center">The Premier Free, Open-Source Real-Weather Engine for Microsoft Flight Simulator 2024</h3>

<p align="center">
  <b>3 Operation Modes (SkyWeave Direct · Live Preset · Atmosphere Only) · AtmosphereMod 0.8.0 · 6-DOF Motion · Airline MFD & Web EFB</b>
</p>

<p align="center">
  <a href="https://skyweave.mitrixo.com"><img src="https://img.shields.io/badge/Website-skyweave.mitrixo.com-0EA5E9" alt="Official Website" /></a>
  <a href="https://www.youtube.com/@FSMADNESSPILOT"><img src="https://img.shields.io/badge/YouTube-FSMADDNESSPILOT-EF4444?logo=youtube" alt="FSMADDNESSPILOT YouTube" /></a>
  <a href="https://github.com/michaelmagdy15/FreeWeatherEnhancement/releases/tag/v1.0.0"><img src="https://img.shields.io/github/v/release/michaelmagdy15/FreeWeatherEnhancement?color=38BDF8&label=Latest%20Release" alt="Latest Release" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-38BDF8.svg" alt="License: MIT" /></a>
  <img src="https://img.shields.io/badge/Tests-466%20Passing-10B981.svg" alt="Tests: 466 Passing" />
  <img src="https://img.shields.io/badge/Platform-MSFS%202024-0284C7.svg" alt="MSFS 2024 Ready" />
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4.svg" alt=".NET 8" />
  <img src="https://img.shields.io/badge/Cost-100%25%20Free%20Forever-10B981.svg" alt="Free Forever" />
</p>

> 🌐 **Official Website:** [skyweave.mitrixo.com](https://skyweave.mitrixo.com) · 🎬 **YouTube Channel:** [FSMADDNESSPILOT](https://www.youtube.com/@FSMADNESSPILOT) · **100% Free Gift to the MSFS Community (MIT)**

---

## 🌟 Introduction

**SkyWeave** is a free, MIT-licensed, out-of-process real-weather injection engine and comprehensive flight deck operations companion specifically engineered for **Microsoft Flight Simulator 2024**.

Commercial weather addons like **Active Sky FS (€24.99+VAT)** and **StrataWX ($29.99)** frequently suffer from immersion-breaking visual glitches: sudden cloud snapping, 1-FPS atmospheric lighting stutters, and abrupt wind shears that disengage airliner autopilots. 

SkyWeave completely eliminates these limitations through an innovative **Two-Tier Continuous Smoothing Engine** that marries multi-model numerical weather prediction (HRRR, ICON-EU, GFS, and ECMWF) with real-world METAR observations and direct in-memory simulator mutation.

```
                              THE SKYWEAVE PROMISE
   ┌────────────────────────────────────────────────────────────────────────┐
   │  100% Free Forever  ·  No Accounts  ·  No API Keys  ·  No Subscriptions │
   │  Out-of-Process     ·  Zero Sim Crash Risk  ·  Native In-Game Bridge   │
   └────────────────────────────────────────────────────────────────────────┘
```

---

## ⚡ The SkyWeave Advantage: Why We Don't Pop or Stutter

Other weather addons inject weather by repeatedly rewriting preset files (`.WPR`) to disk and commanding MSFS to reload the weather theme every 30–60 seconds. In MSFS 2024, this tears down the volumetric atmosphere, wipes GPU raymarched shadow maps, flashes the lighting at 1 FPS, and pops cloud decks into existence.

### SkyWeave's 2-Tier Smoothing Architecture:

```mermaid
flowchart LR
    A["Raw Forecasts & Observations<br/>(HRRR / ICON / GFS / METAR)"] --> B["Tier 1: Core Physics Slew Clamping<br/>(SmoothingPipeline.cs)"]
    B -->|"SmoothStep Cubic Hermite (3m)<br/>Wind Speed Clamp (max 5 kt/s)<br/>Wind Dir Clamp (max 7.5°/s)"| C["WeatherInjector (CommBus)"]
    C --> D["Tier 2: In-Sim Memory Bridge<br/>(SkyWeaveWeatherBridge.js)"]
    D -->|"Continuous 1Hz Preset Lerp<br/>RegisterWeatherListener().updateTempWeatherPreset"| E["MSFS 2024 Atmosphere<br/>(Zero Pops · Zero Stutters)"]
```

1. **Tier 1 (Core Physical Clamping):** Weather changes are passed through cubic Hermite easing curves (`SmoothStep`) over a 3-minute blending duration. Wind speed shifts are strictly clamped to a maximum of **5.0 kt/s** and direction swings to **7.5°/s** along the shortest circular arc (scaled automatically with sim-rate acceleration up to 16x). Autopilots stay rock-solid.
2. **Tier 2 (In-Sim Memory Mutation):** SkyWeave's in-sim Community toolbar panel communicates directly with MSFS 2024's internal JavaScript weather listener (`updateTempWeatherPreset`). At 1Hz, it smoothly morphs existing cloud decks to target altitudes, densities, and coverages without ever forcing MSFS to re-instantiate its volumetric lighting solver.

---

## 📊 Feature Comparison Matrix

| Feature | SkyWeave (current build) | Active Sky FS | StrataWX | Default Live WX |
|:---|:---:|:---:|:---:|:---:|
| **Price** | **Free (MIT License)** | €24.99 + VAT | $29.99 | Included |
| **High-Res Multi-Model Engine** | **HRRR (3km) + ICON-EU + GFS + ECMWF** | GFS / Proprietary | GFS / MeteoBlue | MeteoBlue |
| **Multi-Station Spatial Blending** | **4-Station IDW + 3 NM Airport Lock** | Yes | Single Station | Grid |
| **Continuous Smoothing** | **2-Tier (Cubic Hermite + 1Hz Bridge)** | Stepped Preset Reload | Stepped Preset Reload | Server Cadence |
| **6-DOF Airframe Physics** | **Burnham-Hallock Wake + Microburst + Dryden CAT** | Basic Turbulence | ❌ None | Basic |
| **3-Mode Operation Engine** | **SkyWeave Direct (MSFS Live + Anchoring) · Live Preset · Atmosphere Only** | Direct / Preset | Basic Preset | Live Only |
| **GA / Airliner 6-DOF Motion** | **Independent GA & Airliner presets (`Light/Realistic/Strong/Custom`) + 5 axis sliders + Solar Thermals** | Basic sliders | ❌ None | Basic |
| **AtmosphereMod 0.8.0 Shaders & Presets** | **METAR Haze, Fortuin-Kelder O₃, 32-Slice Cloud Anchor, 16 Seasonal × Solar Presets & Night Cloud Dimming** | ❌ None (Requires Paid Addon) | ❌ None | Stock Only |
| **12-Hour + Dew/Fog Runway Wetness** | **Rain history + dew/fog dampening + solar/wind drying + RCAM code** | ❌ None | ❌ None | Resets in seconds |
| **Keyless Satellite & NHC Cyclones** | **NASA GIBS VIIRS, GOES-East/West, EUMETSAT IR + NOAA NHC Tropical Cyclones + 100 NM Destination Lookahead** | Basic radar | ❌ None | ❌ None |
| **PIREP / Boundary Fog Cloud Control** | **PIREP cloud-top refinement preserving METAR bases + optional Boundary Fog toggle** | Basic | ❌ None | ❌ None |
| **VHF 122.00 MHz Flight Watch** | **COM1/COM2 Auto-Tune + VHF Squelch Audio** | Voice ATIS | ❌ None | Built-in ATIS |
| **Airborne Tilt Weather Radar** | **WXR-2100 (-15°..+15° Tilt, WX+T Magenta, VWP)** | Radar Gauge | ❌ None | Basic |
| **Free Worldwide AIP Charts** | **Airmate & ChartFox (No Navigraph Req.)** | ❌ None | ❌ None | ❌ None |
| **MSFS 2024 Web Flight Planner** | **1-Click Integrated Launcher** | ❌ None | ❌ None | ❌ None |
| **FSDreamTeam GSX Pro Integration** | **Deicing HOT Calculator & Telemetry** | ❌ None | ❌ None | ❌ None |
| **Live Virtual Traffic Radar** | **VATSIM & IVAO + CartoDB Basemap** | ❌ None | ❌ None | ❌ None |
| **Live AI Traffic Wake Turbulence** | **15 NM Scan + Wake Vortex Physics** | Historical Corridor | ❌ None | None |
| **Famous Historical Storm Presets** | **1-Click Eunice, Ian, Elliott, Mangkhut, Foehn** | Historical | ❌ None | ❌ None |
| **OBS Streamer Weather Overlay** | **Built-in Transparent HUD (`/overlay`)** | ❌ None | ❌ None | ❌ None |
| **Post-Flight Weather Replay Card** | **1-Click Shareable S/A/B/C-Rank Card** | ❌ None | ❌ None | ❌ None |
| **Offline Regional Weather Preloader** | **1-Click FIR Pre-Download (Egypt HECC 31-Airports) · Zero-Network Flight** | ❌ None | ❌ None | ❌ None |
| **Mobile/Tablet Cockpit Web EFB** | **Built-in Local PWA (:54170)** | Basic Web Page | Companion App | ❌ None |
| **SimBrief OFP & FMC Wind Uplinks** | **PMDG, Fenix, CSV + Corridor Briefing** | Basic .wx | ❌ None | None |
| **Installation** | **Automated Community Auto-Deploy** | Manual Setup | Manual Setup | Built-in |

---

## 🖥️ Strata-Class Airline MFD Glass Workspace

SkyWeave features a dark flight deck glass interface built with native Windows 11 Mica, frosted acrylic panels (`#D90F172A`), deep slate styling (`#080C14`), and airline cyan accents (`#38BDF8`).

### The 6 Flight Deck MFD Tabs:

1. **🛰️ FLIGHT DECK (Cockpit Weather):**
   - Hero station card with automated Flight Category badges (VFR, MVFR, IFR, LIFR).
   - 2x3 Meteorological KPI grid: Temp/Dewpoint, Wind Vector & Gusts, Altimeter (QNH/inHg), Visibility, Ceiling, and Relative Humidity.
   - Real-time SimConnect Readback verification banner.
   - Live ATIS controller broadcast bar and 1-click copyable raw METAR and TAF forecast cards.
   - 19-level Winds Aloft table, synthesized volumetric Cloud Stack, and 15 NM Traffic & Wake Radar monitor.

2. **🗺️ RADAR & SYNOPTIC MAP:**
   - Real-time RainViewer global radar mosaic overlaid on high-contrast **CartoDB Dark Matter** geographic tiles.
   - Dynamic Mean Sea Level Pressure (MSLP) **Isobar contours** at standard 4-hPa intervals with High ("H") and Low ("L") pressure centers.
   - Meteorological vector wind barbs (calm circles, 5kt half-barbs, 10kt barbs, 50kt pennants).
   - Live virtual traffic markers from **VATSIM and IVAO** networks with customizable layer toggles (`[Map]`, `[Radar]`, `[Traffic]`, `[VATSIM]`, `[IVAO]`).

3. **✈️ SIMBRIEF, MANUAL ROUTE & DISPATCH:**
   - **Manual Flight Plan (From → To) & 20-Minute Route Auto-Sync:** Enter Origin & Destination ICAO codes (plus optional Cruise Altitude, Alternate & VIA airports) to build a great-circle route without SimBrief; automatically refreshes Origin/Destination METARs, upper-air winds/temperatures, and multi-layer cloud decks along the corridor every **20 minutes** (configurable 5–120 min, with REST API `/api/flightplan/*`).
   - Full SimBrief OFP flight plan import: departure, destination, alternate, cruise altitude, ETE, block fuel, and routing.
   - **Free Worldwide Aeronautical Charts:** 1-click direct aerodrome chart links for Origin, Destination, and Alternates via **Airmate** and **ChartFox** (free AIP charts including FAA d-TPP, SIA France, DFS Germany, NATS UK, Eurocontrol, DECEA Brazil).
   - **MSFS 2024 Web Flight Planner:** 1-click launch for the official Microsoft cloud flight planner (`planner.flightsimulator.com`).
   - Navigraph AIRAC cycle tracking verifying cycle parity between injected weather and aircraft FMCs.
   - 1-click FMC wind uplink exports: **PMDG 737/777 (`.wx`)**, **Fenix A320 AOC/ACARS (`.json`)**, and universal CSV.

4. **📈 VERTICAL SOUNDING (SKEW-T):**
   - High-altitude atmospheric sounding canvas from Surface to FL450.
   - Thermodynamic temperature and dewpoint lapse rate curves.
   - 0°C freezing level indicator line, volumetric cloud deck representations, and dedicated winds aloft hazard column.
   - Comprehensive icing severity bands (Light, Moderate, Severe, Extreme) and clear-air turbulence (CAT) indicators.

5. **🛠️ WEATHER STUDIO (SANDBOX):**
   - Custom scenario practice studio for pilots, flight testers, and streamers.
   - 6 instant extreme flight test presets:
     - 🌁 **Cat III ILS 0/0 Fog**: RVR 150m, 1/16 SM, zero ceiling stratus.
     - 💨 **Severe Crosswind Landing**: 35G50kt 90° crosswind + boundary layer mechanical turbulence.
     - ⚡ **Severe Supercell Thunderstorm**: CAPE > 3800 J/kg, TSRA + hail, microburst gusts.
     - 🏔️ **Mountain Wave & CAT**: Severe clear-air turbulence aloft, 135kt jet core, rotor turbulence.
     - ❄️ **Severe Airframe Icing**: Supercooled freezing stratus, freezing rain, 95% accretion index.
     - ☀️ **CAVOK Fair Weather**: 50km visibility, gentle 4kt breeze, clear skies.
   - Continuous parameter sliders (Wind, Gusts, Temp, Dewpoint, QNH, Visibility, Turbulence, Icing, Convection) with synthetic METAR generation.

6. **⚙️ SETTINGS & DIAGNOSTICS:**
   - **Integrated AtmosphereMod 0.8.0 (Shaders & Optics) Control Center:** Live air-mass aerosol classification (`Continental`, `Haze`, `Smoke`, `Dust`, `VolcanicAsh`), Magnus relative humidity, Koschmieder boundary-layer extinction (`T1..T5`), Ångström exponent (`T10`), Fortuin & Kelder (1998) zonal ozone climatology (`T14`), METAR haze strength (`T16`), in-cloud core visibility (`C33`), cloud interior structure (`C34`), sun-facing cloud sides (`C36`), varied cloud tops (`C37`), 32-slice METAR cloud anchoring (`C20`), and 1-click in-app download of tomwhoca's official `AtmosphereMod` release directly from GitHub (not bundled) + `%LOCALAPPDATA%\AtmosphereMod\tunables.ini` synchronization.
   - Online ATC network integration toggles (**VATSIM**, **IVAO**, **SayIntentions.AI**).
   - Sky Anchor Corridor configuration (Climb-Out Hold up to 4,000 ft AGL, Arrival Hold within 30 NM, Final Freeze within 5 NM and <= 1,000 ft AGL).
   - ERA5 Historical Weather Replay time scrubber.
   - Community Plugin manager (`IWeatherPlugin`) with sandboxed dynamic loading.
   - Live session telemetry logs and Web EFB network configuration.

---

## 📱 Mobile & Tablet Cockpit Web EFB Companion

SkyWeave automatically hosts a local Progressive Web App (PWA) EFB companion whenever the desktop application is running:

```
http://localhost:54170   (on your PC)
http://<your-lan-ip>:54170  (on your iPad, iPhone, Android, or tablet)
```

- **Touch-Friendly Flight Deck:** Live hero METAR KPIs, wind rose compass, altimeter, cloud stacks, and active weather alerts.
- **Tactical Map:** Dynamic radar canvas with synoptic isobar contours and online traffic.
- **Vertical Skew-T Profile:** Full graphical sounding canvas on your tablet.
- **SimBrief Dispatch & Charts:** View your briefing, copy your route, and launch Airmate/ChartFox charts directly from the cockpit tablet.
- **GSX Ground Operations:** Monitor deicing holdover timers from your phone during pushback.

---

## 📦 Offline Regional Weather & Corridor Preloader (Zero-Network Flight)

Flying on a laptop, on travel, or with spotty/weak Wi-Fi? SkyWeave's **Offline Regional Weather Preloader** lets you pre-download full regional or flight-corridor weather packages before takeoff and fly with 100% authentic weather without making a single network call in flight:

- **1-Click Egypt (`HECC` FIR) Preset:** Automatically packages observations for all 31 Egyptian airports (Cairo `HECA`, Sharm El Sheikh `HESH`, Luxor `HELX`, Hurghada `HEGN`, Borg El Arab `HEBA`, Aswan `HESN`, Marsa Alam `HEMA`, etc.) and a high-resolution upper-air Winds Aloft grid (21.5°N–32.0°N, 24.5°E–37.0°E).
- **Custom Regions & Corridors:** Preload any FIR or bounding box via ICAO prefix (e.g. `EG`, `LF`, `ED`, `K`, `OM`), airport lists, or bounding coordinates.
- **Zero Network Traffic & Zero Stalls:** When Offline Mode is activated, SkyWeave completely bypasses external APIs. No connection timeouts, no sim lag, and zero cellular/hotspot data usage.
- **Enroute Spatial IDW Interpolation:** Full multi-station inverse distance squared (IDW) interpolation continues enroute across package stations, while locking 100% to METARs within 3 NM of airports.
- **REST Endpoints:** Manage packages via `/api/offline/packages`, `/api/offline/active`, `/api/offline/activate`, `/api/offline/deactivate`, and `/api/offline/preset/egypt`.

---

## 🚀 Quick Start (Under 1 Minute)

1. Download **[`SkyWeave-Setup-1.0.0.exe`](https://github.com/michaelmagdy15/FreeWeatherEnhancement/releases/download/v1.0.0/SkyWeave-Setup-1.0.0.exe)** (self-contained Windows x64 installer — **no separate .NET runtime download required**) or the **[portable ZIP (`SkyWeave-1.0.0-win-x64-portable.zip`)](https://github.com/michaelmagdy15/FreeWeatherEnhancement/releases/download/v1.0.0/SkyWeave-1.0.0-win-x64-portable.zip)** from the [v1.0.0 Releases page](https://github.com/michaelmagdy15/FreeWeatherEnhancement/releases/tag/v1.0.0) (with [`SHA256SUMS.txt`](https://github.com/michaelmagdy15/FreeWeatherEnhancement/releases/download/v1.0.0/SHA256SUMS.txt)).
2. Run the installer:
   - The setup wizard **automatically reads MSFS 2024 `UserCfg.opt`** (both Microsoft Store / Game Pass and Steam editions, or custom Addons Linker folders) to install the in-sim toolbar panel (`SkyWeaveWeatherBridge`) directly into `Community`.
3. Start **Microsoft Flight Simulator 2024** and choose your preferred mode in **SkyWeave Settings**:
   - **Live Preset:** Select **Custom** (or the **SkyWeave** preset) in MSFS weather for full 2-tier Hermite-smoothed HRRR/ICON/GFS/ECMWF + METAR weather injection.
   - **SkyWeave Direct:** Keep **MSFS Live Weather ON** while running AtmosphereMod 0.8.0 regional METAR haze/cloud anchoring (`C20/T15`), lightning/CB towers, and 6-DOF motion physics.
   - **Atmosphere Only:** Keep existing sim or 3rd-party weather untouched while running custom AtmosphereMod optical shaders and seasonal×solar lighting presets.
4. Click **AtmosphereMod v0.8.0 -> Download Official Mod** inside SkyWeave to download and run **tomwhoca**'s official release directly from GitHub (not bundled with SkyWeave) if you want the optical DXIL shader & cloud/haze anchoring upgrade.

*For detailed guidance, see the [Beta Tester Quick-Start Guide](BETA_TESTING.md).*

---

## 🛠️ System Architecture

SkyWeave is built cleanly with .NET 8 and WPF with strict adherence to out-of-process isolation:

```
┌────────────────────────────────────────────────────────────────────────┐
│                          SkyWeave Architecture                         │
├────────────────────────────────────────────────────────────────────────┤
│  SkyWeave.Core       │ Meteorological data models, multi-model fetchers│
│                      │ (HRRR/ICON/GFS/ECMWF), WPR generator, Hermite   │
│                      │ smoothing pipeline, wake physics, and plugins. │
├──────────────────────┼─────────────────────────────────────────────────┤
│  SkyWeave.SimBridge  │ Out-of-process SimConnect client, native CommBus│
│                      │ P/Invoke dispatcher, and traffic object scanner.│
├──────────────────────┼─────────────────────────────────────────────────┤
│  SkyWeave.App        │ Dark flight deck glass desktop UI (Wpf.Ui,      │
│                      │ Windows 11 Mica, 6-tab airline MFD workspace). │
├──────────────────────┼─────────────────────────────────────────────────┤
│  SkyWeave.Api        │ Kestrel REST API & Cockpit Web EFB PWA tablet  │
│                      │ companion running locally on port 54170.        │
├──────────────────────┼─────────────────────────────────────────────────┤
│  SkyWeaveWeather-    │ MSFS 2024 in-game toolbar panel (HTML/CSS/JS)   │
│  Bridge (Community)  │ mutates live preset memory via internal listener│
│                      │ (RegisterWeatherListener().updateTempPreset).   │
└──────────────────────┴─────────────────────────────────────────────────┘
```

---

## 🌐 Open Data Sources (Zero Paid Keys)

SkyWeave utilizes exclusively open, high-reliability public meteorological and geospatial APIs:
- **Aviation Weather Center (NOAA / AWC) & NOAA TGFTP:** Global METAR, TAF, SIGMETs, AIRMETs, and PIREPs.
- **NOAA National Hurricane Center (NHC):** Live active tropical cyclone tracking (`CurrentStorms.json`).
- **Open-Meteo (CC BY 4.0):** High-resolution regional and global models (HRRR 3 km, ICON-EU 7 km, GFS 0.11°, ECMWF IFS) across 19 pressure levels, plus ERA5 historical reanalysis archives.
- **NASA GIBS & EUMETSAT:** Keyless VIIRS True Color, GOES-East, GOES-West, and Meteosat IR satellite map overlay tiles.
- **RainViewer:** Global radar precipitation tile mosaics.
- **CARTO & OpenStreetMap:** Dark Matter geographic basemap tiles (ODbL).
- **VATSIM & IVAO:** Live online virtual traffic and air traffic control ATIS broadcasts.
- **SimBrief (Navigraph), Airmate Aero & ChartFox:** Flight plans and free worldwide official Aeronautical Information Publication (AIP) charts.

---

## 🙏 Credits & Third-Party Attributions

SkyWeave builds upon the generous work of independent simulator creators, scientists, and open-source maintainers (see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for complete license notices):

- **AtmosphereMod (`v0.8.0`) — Created by [tomwhoca](https://github.com/tomwhoca/AtmosphereMod):**  
  Full credit for the AtmosphereMod DXIL shader patcher (`AtmosphereMod.addon64`), METAR boundary-layer haze, 32-slice cloud anchoring, volumetric cloud lighting, fly-through cloud optics, `tunables.ini` architecture, and the AtmosphereMod EFB companion app goes entirely to **tomwhoca** (AtmosphereMod Freeware Licence v1.0).
- **ReShade Add-on API — [Patrick Mours (crosire)](https://github.com/crosire/reshade):** BSD 3-Clause shader hook framework (`ReShade64` with full add-on support) hosting AtmosphereMod.
- **Ozone Climatology Dataset — J.P.F. Fortuin & H. Kelder (1998) / [KNMI TEMIS](https://www.temis.nl/data/fortuin.html):** Zonal-mean total column ozone measurements (`J. Geophys. Res. 103(D24), 31709-31734`).
- **Desktop & MVVM Libraries:** [**WPF-UI**](https://github.com/lepoco/wpfui) by **Lepo.co (Leszek Pomianowski & contributors)** (MIT) and [**CommunityToolkit.Mvvm**](https://github.com/CommunityToolkit/dotnet) by the **.NET Foundation & Microsoft** (MIT).
- **Physics Formulations:** **D.C. Burnham & J.N. Hallock (1982)** wingtip wake vortex circulation model and **NASA Dryden / MIL-F-8785C** spectral turbulence model.
- **Toolchain & SDK Components:** Microsoft Flight Simulator 2024 SimConnect SDK, .NET 8 / ASP.NET Core (Microsoft & .NET Foundation), Microsoft DirectX Shader Compiler (DXC, LLVM License), and Python Software Foundation Embeddable Runtime.
- **Website Photography:** **Jakec** (`CC BY-SA 3.0`) and **Thomas Bresson** (`CC BY 3.0`), Wikimedia Commons.

---

## 🤝 Contributing & Community

SkyWeave is created by **Michael Magdy Mitry** ([MITRIXO](https://mitrixo.com) / [FSMADDNESSPILOT](https://www.youtube.com/@FSMADNESSPILOT)) as an open-source project licensed under the **[MIT License](LICENSE)** (original SkyWeave code). Contributions, pull requests, and feedback are warmly welcomed!

- 🐛 **Report a Bug or Feedback:** [GitHub Issues](https://github.com/michaelmagdy15/FreeWeatherEnhancement/issues)
- 💡 **Request a Feature:** [GitHub Discussions / Issues](https://github.com/michaelmagdy15/FreeWeatherEnhancement/issues)
- 📄 **Third-Party Credits & Notices:** [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
- 🧪 **Beta Testing:** See [BETA_TESTING.md](BETA_TESTING.md)

---

<p align="center">
  <sub>SkyWeave is an independent community project by MITRIXO / FSMADDNESSPILOT and is not affiliated with or endorsed by tomwhoca (AtmosphereMod), Microsoft, Asobo Studio, ReShade, Active Sky, or StrataWX.</sub><br/>
  <b>Fly the real skies. Free forever.</b>
</p>
