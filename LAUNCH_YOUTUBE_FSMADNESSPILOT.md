# FSMADDNESSPILOT — SkyWeave Launch Kit

**Channel:** [FSMADDNESSPILOT](https://www.youtube.com/@FSMADNESSPILOT)  
**Product Website:** https://skyweave.mitrixo.com  
**Repository & Free Download:** https://github.com/michaelmagdy15/FreeWeatherEnhancement  
**License:** 100% Free & Open Source (MIT) — Zero Accounts, Zero Subscriptions, Zero API Keys

---

## 1. Comeback YouTube Script — *"A Free Gift to the MSFS Community"*

### Title Options (Pick 1)
1. **Why Pay $30 for MSFS Weather? I Built a Better One for Free (SkyWeave)**
2. **I'm Back After a Year — My Free Gift to the MSFS 2024 Community (SkyWeave)**
3. **Free MSFS 2024 Live Weather, Optics & 6-DOF Turbulence Engine | SkyWeave Release**

### Thumbnail Concepts
- **Split Frame:** Left half washed-out stock MSFS horizon; right half rich **SkyWeave Direct + AtmosphereMod 0.8.0** sunset haze. Bold concise text: `FREE FOREVER` (top) / `$0 vs PAYWARE` (corner).
- **Clean Aircraft Shot:** Airliner wing/flight deck entering crisp overcast layer with badge `SKYWEAVE · 100% FREE`.

### Video Chapters & Talking Points (~6–8 minutes)
- **`00:00` — Honest Comeback Hook (30s)**
  - *"Hey pilots, welcome back to FSMADDNESSPILOT. It's been over a year since my last upload, and I didn't want to come back with just another flight video. Instead, I built something for every single person flying Microsoft Flight Simulator 2024."*
- **`00:45` — Why SkyWeave Exists ($0 Gift to the Community)**
  - Tired of watching payware add-ons charge $20–$35 for weather injection, turbulence tweaks, or atmospheric shaders that should belong to the whole sim community.
  - SkyWeave is completely free, MIT open-source, runs out-of-process so it can never CTD your sim, and requires **zero subscriptions and zero API keys**.
- **`01:45` — Three Ways to Fly (Direct, Live Preset, Atmosphere Only)**
  - **SkyWeave Direct:** Keep MSFS 2024's own Live Weather active while SkyWeave drives 8-station regional METAR cloud & haze anchoring (`AtmosphereMod 0.8.0`), storm towers, and 6-DOF physics over SimConnect CommBus.
  - **SkyWeave Live Preset:** Full 4-model NWP fusion (`HRRR 3km + ICON-EU + GFS + ECMWF`) blended around you with 4-station IDW and 2-tier smooth transitions (no cloud popping).
  - **Atmosphere Only:** Keep your favorite weather preset or third-party injector untouched and layer seasonal optics + physics on top.
- **`03:15` — Real Airframe Motion: GA vs Airliner + Daytime Thermals**
  - Show Settings -> separate saved profiles for **General Aviation** vs **Airliners**, `Light / Realistic / Strong` presets, 5 individual sliders (`Overall`, `Gusts`, `Thermals`, `Turbulence`, `Rotation`), plus **Burnham-Hallock wake vortices** behind live VATSIM/IVAO/AI traffic and solar-angle daytime thermals.
- **`04:30` — AtmosphereMod 0.8.0 & 16 Seasonal Presets**
  - Show Atmosphere Studio -> **Fortuin & Kelder (1998)** ozone climatology, Magnus relative humidity haze, 16 `Season × Time of Day` optics slots, and automatic night cloud dimming (`C5 = 0.025`) so night skies actually stay dark.
- **`05:30` — Flight Deck Companion & Radar/EFB**
  - Briefly tour the Tablet **Web EFB** (`:54170`), **Collins WXR-2100** tilt radar, keyless **NASA GIBS / GOES / EUMETSAT** satellite overlay, **NOAA NHC** cyclones, dew/fog + 12-hour **wet runway** tracking, and **Airmate/ChartFox** free AIP charts.
- **`06:30` — Setup & Call to Action**
  - Head to **[skyweave.mitrixo.com](https://skyweave.mitrixo.com)**, download the installer, and drop your first flight report in the comments. Subscribe to **FSMADDNESSPILOT** — lots more free community builds coming.

### Video Description Template
```text
After a year away, I'm back with a 100% free, open-source gift for the MSFS 2024 community: SkyWeave.
Download free at: https://skyweave.mitrixo.com
Source code (MIT): https://github.com/michaelmagdy15/FreeWeatherEnhancement

What SkyWeave gives you for $0:
- 3 Operation Modes: SkyWeave Direct (MSFS Live + regional anchoring), Live Preset (HRRR/ICON/GFS/ECMWF), Atmosphere Only
- GA vs Airliner 6-DOF motion profiles + Burnham-Hallock wake vortices + solar daytime thermals
- AtmosphereMod 0.8.0 integration + 16 Seasonal x Solar presets + night cloud dimming
- Keyless NASA GIBS / GOES / EUMETSAT satellite overlay + NHC tropical cyclone tracking
- Dew/fog + 12h wet runway drying model, Collins WXR-2100 scope, VATSIM/IVAO/SayIntentions match, and Web EFB tablet app

Credits & Attributions:
- AtmosphereMod created by tomwhoca: https://github.com/tomwhoca/AtmosphereMod
- ReShade by Patrick Mours (crosire): https://reshade.me
- Ozone Climatology: Fortuin & Kelder (1998) / KNMI TEMIS
- Open data: NOAA AWC & NHC, Open-Meteo (CC BY 4.0), NASA GIBS, EUMETSAT, RainViewer, CARTO/OSM, VATSIM, IVAO
- Full notices: https://github.com/michaelmagdy15/FreeWeatherEnhancement/blob/master/THIRD-PARTY-NOTICES.md

Built by Michael Magdy Mitry (MITRIXO / FSMADDNESSPILOT). Fly free.
```

---

## 2. Exact MSFS 2024 Screenshot Capture Checklist

Drop high-resolution `.jpg` captures (`2560x1440` or `1920x1080`) into:
`C:\Users\Mi5a\FreeWeatherEnhancement\website\public\captures\`

Once placed there and rebuilt/deployed, `skyweave.mitrixo.com` automatically swaps the live library/simulator stage frames with your real in-sim captures using these exact filenames:

| Exact Filename | Scene to Capture in MSFS 2024 | Where Used on `skyweave.mitrixo.com` |
|---|---|---|
| `hero-dusk.jpg` | Airport apron or terminal at golden hour / dusk, low sun rays through scattered clouds | Optional hero backdrop / gallery |
| `compare-direct.jpg` | Overcast/misty airport tarmac with **SkyWeave Direct + AtmosphereMod 0.8.0 ON** (same camera angle as `compare-msfs.jpg`) | Hero interactive slider (Left / SkyWeave side) |
| `compare-msfs.jpg` | Exact same airport spot and UTC time with **Stock MSFS Standard Weather / Optics** | Hero interactive slider (Right / Stock MSFS side) |
| `atmo-horizon-before.jpg` | High-altitude or airport horizon view with default haze & sky extinction | AtmosphereMod before/after preview (Before) |
| `atmo-horizon-after.jpg` | Exact same horizon camera with **AtmosphereMod 0.8.0 Autumn/Dusk** active | AtmosphereMod showcase / `data-slot="atmosphere"` |
| `wet-runway.jpg` | Glossy post-rain / fog-dampened tarmac reflecting sunlight | Runway & Meteorology feature preview |
| `final-approach.jpg` | Wing or cockpit view descending under broken cloud deck on short final | Motion & Physics preview |
| `cloud-shadows.jpg` | Crisp broken cumulus cloud shadows across valley or city terrain | Cloud Anchoring showcase |

**Tip:** Park on the ramp with Active Pause enabled (`Pause` key) and drone camera fixed in one spot so the Left/Right comparison slider aligns pixel-for-pixel!

---

## 3. OpenMotion Storyboard (`Motion.md`) for Launch Graphics

Save this into your video workspace as `Motion.md` and run it with the newly installed `openmotion` Antigravity skill:

```markdown
# Motion.md — SkyWeave Launch Video Graphics (1920x1080, 60fps)

## Scene 1: Channel Return Bumper (4s)
- Deep midnight-slate background matching skyweave.mitrixo.com.
- Subtle horizontal radar sweep line + altitude tape ticks resolving smoothly from center.
- Center typography: "FSMADDNESSPILOT" fades cleanly, then settles below: "PRESENTS · SKYWEAVE".

## Scene 2: Three Modes Card Reveal (6s)
- 3 minimal glass-free dark tiles slide up 12px sequentially (stagger 120ms):
  1. "SkyWeave Direct" — MSFS Live Weather + 8-Station METAR Anchoring
  2. "Live Preset" — HRRR · ICON-EU · GFS · ECMWF + Two-Tier Smoothing
  3. "Atmosphere Only" — 55 Shaders + 16 Seasonal Solar Presets
- Top-right corner tag stays persistent: "$0 · MIT OPEN SOURCE".

## Scene 3: Lower Third Callouts (3s each, alpha transparent WebM/MOV)
- Clean amber bar reveal (4px) + "METAR Cloud Anchoring · Zero Cloud Popping"
- Clean amber bar reveal (4px) + "GA vs Airliner 6-DOF · Daytime Solar Thermals"
- Clean amber bar reveal (4px) + "Download Free · skyweave.mitrixo.com"
```
