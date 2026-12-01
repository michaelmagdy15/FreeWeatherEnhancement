# Third-Party Notices & Developer Credits

SkyWeave is an open-source (MIT) community project by **Michael Magdy Mitry** ([MITRIXO](https://mitrixo.com) / [FSMADDNESSPILOT](https://www.youtube.com/@FSMADNESSPILOT)).
This project stands on the work of independent flight simulator developers, atmospheric scientists, open-source maintainers, and open-data providers listed below.

---

## 1. Atmospheric Shaders, Optics & Rendering Mods

### AtmosphereMod (by tomwhoca)
- **Creator / Author:** **tomwhoca**
- **Repository:** https://github.com/tomwhoca/AtmosphereMod
- **License:** AtmosphereMod Freeware Licence v1.0 (`Copyright (c) 2026 tomwhoca. All rights reserved.`)
- **Full Attribution:** All AtmosphereMod shader patches (`AtmosphereMod.addon64`, DXIL cloud lighting / silver-linings / fly-through in-cloud visibility / boundary-layer haze / METAR 32-slice anchoring / twilight Chappuis ozone / varied cloud tops), the AtmosphereMod EFB companion app, and `tunables.ini` architecture are created by **tomwhoca**.
- **License & Non-Bundling Notice:** SkyWeave **does NOT bundle or redistribute** AtmosphereMod binaries or shader files. AtmosphereMod is governed by its own freeware license ([github.com/tomwhoca/AtmosphereMod](https://github.com/tomwhoca/AtmosphereMod), Section 2(a) prohibits public redistribution without tomwhoca's prior written permission). SkyWeave integrates with AtmosphereMod strictly through its public SimConnect CommBus / `tunables.ini` interface and downloads official releases directly from `tomwhoca/AtmosphereMod/releases` only when triggered by the user. SkyWeave is not affiliated with or endorsed by tomwhoca.
- **Support AtmosphereMod directly:** Visit [github.com/tomwhoca/AtmosphereMod/releases](https://github.com/tomwhoca/AtmosphereMod/releases) for official releases, issue tracking, and author support links.

### ReShade & ReShade Add-on API
- **Creator:** **Patrick Mours (crosire)**
- **Project:** https://reshade.me / https://github.com/crosire/reshade
- **License:** BSD 3-Clause License (`Copyright 2014 Patrick Mours. All rights reserved.`)
- **Attribution:** Required shader runtime host (`ReShade64` with full add-on support) used by AtmosphereMod.

---

## 2. Scientific & Meteorological Models / Research

- **Zonal-Mean Total Column Ozone Climatology (`T14`):**
  J.P.F. Fortuin and H. Kelder (1998), *"An ozone climatology based on ozonesonde and satellite measurements"*, *Journal of Geophysical Research*, 103(D24), 31709-31734, DOI: `10.1029/1998JD200008`, published via **KNMI TEMIS** (https://www.temis.nl/data/fortuin.html).
- **Wingtip Wake Vortex Circulation Model:**
  D.C. Burnham and J.N. Hallock (1982), *"Chicago Monostatic Acoustic Vortex Sensing System"*, Vol. IV: *Wake Vortex Decay*, U.S. DOT/FAA Report DOT-TSC-FAA-79-103.
- **Atmospheric Turbulence Spectral Formulation:**
  NASA Dryden / MIL-F-8785C Continuous Gust Power Spectral Density model.
- **Boundary-Layer Aerosol Optical Extinction & Humidity:**
  Koschmieder visual range relation and Magnus saturated vapor pressure formulation.

---

## 3. Open-Source Libraries & Toolchain Dependencies

- **WPF-UI (`WPF-UI` 4.3.0):** Created by **Lepo.co / Leszek Pomianowski & Contributors** — https://github.com/lepoco/wpfui (MIT License)
- **CommunityToolkit.Mvvm (`CommunityToolkit.Mvvm` 8.4.2):** Created by **.NET Foundation & Microsoft** — https://github.com/CommunityToolkit/dotnet (MIT License)
- **.NET 8 Desktop Runtime & ASP.NET Core:** **Microsoft Corporation & .NET Foundation** (MIT License)
- **Microsoft Flight Simulator 2024 SimConnect SDK & MSFS SDK:** **Microsoft Corporation / Asobo Studio** — used under the Microsoft Flight Simulator SDK License Terms
- **Microsoft DirectX Shader Compiler (DXC 1.8.2502):** University of Illinois/NCSA Open Source License / LLVM Release License (included within tomwhoca's separate official AtmosphereMod package, not bundled by SkyWeave)
- **Python Embeddable Package (`python-3.14.9-embed-amd64`):** Python Software Foundation License (included within tomwhoca's separate official AtmosphereMod package, not bundled by SkyWeave)

---

## 4. Open Weather, Satellite, Radar, Map & Aviation Providers

- **NOAA Aviation Weather Center (AWC) & NOAA TGFTP:** Global METAR, TAF, SIGMET/AIRMET, and PIREP feeds (Public Domain — U.S. Government Works)
- **NOAA National Hurricane Center (NHC):** Active Tropical Cyclone feed (`CurrentStorms.json`, Public Domain)
- **Open-Meteo:** HRRR (3 km), ICON-EU (7 km), GFS, ECMWF IFS forecasts and ERA5 historical reanalysis archives — https://open-meteo.com (CC BY 4.0)
- **NASA GIBS (Global Imagery Browse Services):** Keyless VIIRS True Color, GOES-East GeoColor, and GOES-West GeoColor map overlay tiles — https://earthdata.nasa.gov
- **EUMETSAT:** Meteosat Infrared (IR) View WMS keyless map overlay tiles — https://www.eumetsat.int
- **RainViewer:** Real-time global precipitation radar tile mosaics — https://www.rainviewer.com
- **CARTO & OpenStreetMap:** Dark Matter map tiles (CARTO) and OpenStreetMap contributors (ODbL)
- **VATSIM & IVAO:** Live online virtual ATC network traffic, flight plans, and controller ATIS feeds — https://www.vatsim.net / https://www.ivao.aero
- **Airmate Aero & ChartFox:** Free worldwide Aeronautical Information Publication (AIP) aerodrome charts — https://fly.airmate.aero / https://chartfox.org
- **SimBrief (Navigraph):** Operational Flight Plan (OFP) import integration — https://www.simbrief.com
- **FSDreamTeam (FSDT) GSX Pro:** Ground service L:Var status & request synchronization integration

---

## 5. Photography & Community Media Credits (Website)

- **Hero Cloud Horizon Photograph:** **Jakec** (`Cumulus_clouds_as_seen_from_an_airplane.JPG`), CC BY-SA 3.0, Wikimedia Commons — https://commons.wikimedia.org/wiki/File:Cumulus_clouds_as_seen_from_an_airplane.JPG
- **Valley Fog Dusk Photograph:** **Thomas Bresson** (`Vallee-brouillard.jpg`), CC BY 3.0, Wikimedia Commons — https://commons.wikimedia.org/wiki/File:Vallee-brouillard.jpg

---

## Non-Affiliation Notice

Microsoft Flight Simulator 2024 is a registered trademark of Microsoft Corporation. SkyWeave is an independent, non-commercial MIT community project and is not affiliated with, endorsed by, or sponsored by **tomwhoca**, Microsoft Corporation, Asobo Studio, the ReShade project, Active Sky, StrataWX, VATSIM, IVAO, or FSDreamTeam.
