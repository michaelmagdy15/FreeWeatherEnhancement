"use strict";
(() => {
  var __defProp = Object.defineProperty, __defProps = Object.defineProperties;
  var __getOwnPropDescs = Object.getOwnPropertyDescriptors;
  var __getOwnPropSymbols = Object.getOwnPropertySymbols;
  var __hasOwnProp = Object.prototype.hasOwnProperty, __propIsEnum = Object.prototype.propertyIsEnumerable;
  var __defNormalProp = (obj, key, value) => key in obj ? __defProp(obj, key, { enumerable: !0, configurable: !0, writable: !0, value }) : obj[key] = value, __spreadValues = (a, b) => {
    for (var prop in b || (b = {}))
      __hasOwnProp.call(b, prop) && __defNormalProp(a, prop, b[prop]);
    if (__getOwnPropSymbols)
      for (var prop of __getOwnPropSymbols(b))
        __propIsEnum.call(b, prop) && __defNormalProp(a, prop, b[prop]);
    return a;
  }, __spreadProps = (a, b) => __defProps(a, __getOwnPropDescs(b));

  // src/defaults.ts
  var DEFAULTS = {
    T0: 1,
    T1: 1.5,
    T2: 0.15,
    T3: 4,
    T4: 0.6,
    T5: 2.5,
    T6: 0.05,
    T7: 0.1,
    T8: 1,
    T9: 0.7,
    T10: 1.3,
    T11: 1,
    T12: 1,
    T13: 1,
    T14: 0,
    T15: 1,
    T16: 1,
    C0: 1,
    C1: 0.9,
    C2: 0.5,
    C3: 0.4,
    C4: 0.4,
    C5: 0.12,
    C6: 0.5,
    C7: 150,
    C8: 0,
    C9: 0.5,
    C10: 4,
    C11: 0.08,
    C12: 0.4,
    C16: 0.5,
    C17: 0.33,
    C18: 0,
    C19: 1.5,
    C20: 1,
    C21: 50,
    C22: 1,
    C23: 1,
    C24: 0.6,
    C25: 0.5,
    C26: 0.4,
    C27: 0.3,
    C28: 1,
    C29: 300,
    C30: 0,
    C31: 600,
    C32: 0,
    C33: 10,
    C34: 0.1,
    C36: 0,
    C37: 2
  };

  // src/specs.ts
  var clamp = (x, lo, hi) => Math.min(Math.max(x, lo), hi);
  var identity = (x) => x;
  function percent(key, label, tip, scale, extra = {}) {
    return __spreadProps(__spreadValues({
      kind: "slider",
      key,
      label,
      tip,
      min: 0,
      max: 100,
      step: 5
    }, extra), {
      toDisplay: (raw) => raw / scale * 100,
      toRaw: (d) => d / 100 * scale,
      format: (d) => `${Math.round(d)} %`
    });
  }
  function plain(key, label, tip, min, max, step, digits, extra = {}) {
    return __spreadValues({
      kind: "slider",
      key,
      label,
      tip,
      min,
      max,
      step,
      toDisplay: identity,
      toRaw: identity,
      format: (d) => d <= 0 && min <= 0 ? "off" : d.toFixed(digits)
    }, extra);
  }
  var LOBE_DEG = 0.77 * (180 / Math.PI), GLORY_DEG_UM = 24, SIM_DEEP_LIGHT = 0.033, SIM_GLARE = 0.8, GLARE_LO = 0.5, GLARE_HI = 0.85, HAZE_COLOURS = [[0, "grey"], [0.3, "humid white"], [1.3, "continental blue"], [2, "smoke"]], TABS = [
    {
      name: "",
      settings: [
        {
          kind: "switch",
          key: "T0",
          label: "Mod Atmosphere",
          tip: `Real air is never perfectly clear. A layer of haze near the ground softens the distance and turns far hills blue-grey, the sky above it deepens to blue, and its colours shift through the day with the sun.
This switch turns on the mod's atmosphere: haze that follows the weather reports as you fly, or your own values below, and real-world sky colours from light scattering through the whole atmosphere, with ozone by season and region. Off, you see the sim's own haze and sky, exactly as without the mod.`
        }
      ]
    },
    {
      name: "Haze",
      settings: [
        {
          kind: "switch",
          key: "T13",
          label: "Haze from METAR",
          needs: "T0",
          tip: `Weather stations report how far you can see and why: humid mist, a dry continental haze, dust or smoke. Together, these reports describe the haze over a whole region.
The haze follows these reports (METARs) from the sim's live or historical weather, blended between the stations around you as you fly: how much there is, how high it reaches and what kind it is. Off, your own values under Manual Haze apply.`
        },
        {
          kind: "slider",
          key: "T16",
          label: "Haze strength",
          min: 0,
          max: 200,
          step: 5,
          metarOnly: !0,
          needs: "T0",
          tip: `A report's visibility is measured at one spot near the ground, so the haze drawn from it can look a little stronger or weaker than the view you know from that place.
Scales the reported haze: 100 % is as reported, 50 % about doubles the visibility, 200 % about halves it. The sim's own fog and mist stay as they are.`,
          toDisplay: (raw) => raw * 100,
          toRaw: (d) => d / 100,
          format: (d) => `${Math.round(d)} %`
        },
        {
          kind: "switch",
          key: "T11",
          label: "Distant clouds fade creamy, not grey",
          needs: "T0",
          tip: `Far-off clouds don't just turn grey: the haze between you and them scatters their blue light out of view, so they take on a warm, creamy tint with distance.
Draws distant clouds that way. Off, they dim to grey as in the sim.`
        },
        {
          kind: "slider",
          key: "T9",
          label: "Sun glare in haze",
          min: 0,
          max: 100,
          step: 5,
          needs: "T0",
          tip: `Looking toward the sun through haze, you see a bright glow around it, because haze particles scatter sunlight mostly forward, toward you.
Higher values make the glow brighter and tighter; the sim's own is about 85 %. With Haze from METAR, the reported haze adds to it.`,
          toDisplay: (raw) => (clamp(raw > 0 ? raw : SIM_GLARE, GLARE_LO, GLARE_HI) - GLARE_LO) / (GLARE_HI - GLARE_LO) * 100,
          toRaw: (d) => GLARE_LO + d / 100 * (GLARE_HI - GLARE_LO),
          format: (d) => `${Math.round(d)} %`
        }
      ]
    },
    {
      name: "Manual Haze",
      settings: [
        plain(
          "T3",
          "Haze near the ground",
          `Most haze sits in the lowest one or two kilometres of the air, where dust, moisture and pollution collect: thin on a clear mountain day, thick over humid or polluted lowlands.
How hazy that layer is, as a multiple of the sim's own haze: about \xD74 on a clear day in the mountains, \xD78\u201314 over hazy or polluted lowlands.`,
          1,
          15,
          0.5,
          1,
          { format: (d) => `\xD7${d.toFixed(1)}`, needs: "T0", manualHaze: !0 }
        ),
        plain(
          "T1",
          "Haze layer top",
          `The hazy layer has a top. Climb through it and the air suddenly clears and the sky turns deep blue, while below you the haze lies like a flat sheet with a sharp line on the horizon.
Where that top is, in km above sea level: often 1\u20132 km, higher on a hot summer afternoon.`,
          0.5,
          4,
          0.1,
          1,
          { format: (d) => `${d.toFixed(1)} km`, needs: "T0", manualHaze: !0 }
        ),
        plain(
          "T4",
          "Haze above the layer",
          `Above the hazy layer the air is much cleaner, though a thin haze remains and fades with height.
How hazy it is up there, as a multiple of the sim's own: lower gives clearer views and a deeper blue sky at altitude.`,
          0,
          2,
          0.1,
          1,
          { format: (d) => `\xD7${d.toFixed(1)}`, needs: "T0", manualHaze: !0 }
        ),
        plain(
          "T6",
          "Brown haze (pollution)",
          `Soot and smog don't just scatter light, they absorb it, which gives polluted air its dark, brownish tint.
How much of that light-absorbing haze is in the layer near the ground: 0 is none, 0.15\u20130.3 suits polluted lowlands.`,
          0,
          0.4,
          0.01,
          2,
          { needs: "T0", manualHaze: !0 }
        ),
        plain(
          "T10",
          "Haze colour",
          `Haze takes its colour from its particles: the large droplets of humid air make it white or grey, tiny dry particles scatter more blue and make it bluish, and smoke turns it ochre-brown.
Sets that colour: grey (0), humid or sea air (0.3), continental (1.3), smoke (2).`,
          0,
          2,
          0.1,
          1,
          {
            needs: "T0",
            manualHaze: !0,
            format: (d) => {
              let nearest = HAZE_COLOURS.reduce((a, b) => Math.abs(b[0] - d) < Math.abs(a[0] - d) ? b : a);
              return `${d.toFixed(1)} ${nearest[1]}`;
            }
          }
        )
      ]
    },
    {
      name: "Colours",
      settings: [
        {
          kind: "switch",
          key: "T8",
          label: "Real-world sky colours",
          needs: "T0",
          tip: `The sky's colours come from sunlight scattered by the air, colour by colour across the whole spectrum. At sunset the low sun turns orange, while the ozone layer keeps the sky overhead blue.
Draws the sky with colours fitted to a sky computed across the whole spectrum, closest to the real one at low sun and dusk, with the ozone layer by season and latitude. Off, the sim's own colours.`
        },
        {
          kind: "switch",
          key: "C22",
          label: "Daylight white balance",
          needs: "T0",
          tip: `Your eyes adapt to daylight, so sunlit clouds look pure white to you. The sim's sun has the colour of sunlight above the atmosphere, which looks slightly warm on a screen, so sunlit clouds look cream.
Balances the picture to sunlight, as your eyes do. Sky, clouds and ground shift alike, and a low sun still glows orange. Off, the sim's own balance.`
        }
      ]
    },
    {
      name: "",
      settings: [
        {
          kind: "switch",
          key: "C0",
          label: "Mod Clouds",
          tip: `Real clouds owe their look to how sunlight travels through them and to how dense they are: rims that light up near the sun, a coloured ring around your shadow, a soft glow from within, solid cores and thick fog when you fly into one.
This switch turns on the mod's way of drawing clouds: their light (silver linings, glory, shadow and the rest) and their shape (solid clouds, cloud types, bases, edges and the fog inside). Off, the sim draws its own clouds, exactly as without the mod. The cloud layers from the METARs and the thunderstorms stay either way.`
        }
      ]
    },
    {
      name: "Sunlight",
      settings: [
        percent(
          "C2",
          "Silver lining strength",
          `When a cloud drifts in front of the sun, its thin edges light up in a bright rim: the silver lining. Water droplets pass most of the light they catch only slightly onward, so the rim glows only near the sun.
Raise it for brighter rims; clouds farther from the sun give up a little light in return. 0 % keeps the sim's own.`,
          0.5,
          { needs: "C0" }
        ),
        {
          kind: "slider",
          key: "C1",
          label: "Silver lining size",
          min: 1,
          max: 7,
          step: 0.1,
          needs: "C2",
          tip: `A real silver lining hugs the sun and fades within a degree or two of it, because cloud droplets are far larger than the wavelength of light.
Small angles give the tight, intense rim of real clouds; larger ones spread a softer glow over more of the cloud.`,
          toDisplay: (raw) => clamp((1 - raw) * LOBE_DEG, 1, 7),
          toRaw: (d) => 1 - d / LOBE_DEG,
          format: (d) => `${d.toFixed(1)}\xB0`
        },
        plain(
          "C9",
          "Glory",
          `Fly above clouds with the sun at your back and you may spot a small rainbow ring around your aircraft's shadow on the cloud tops, blue inside and red outside. This is the glory, made by light the droplets send straight back toward the sun.
Sets how vivid the rings are; 0 switches the glory off.`,
          0,
          2,
          0.1,
          1,
          { needs: "C0" }
        ),
        {
          kind: "slider",
          key: "C10",
          label: "Glory ring size",
          min: 1.5,
          max: 8,
          step: 0.5,
          needs: "C9",
          tip: `How big a glory looks depends on the droplets: the smaller they are, the wider its rings.
Set as the angle from the centre to the first red ring.`,
          toDisplay: (raw) => clamp(GLORY_DEG_UM / (raw > 0 ? raw : 10), 1.5, 8),
          toRaw: (d) => GLORY_DEG_UM / d,
          format: (d) => `${d.toFixed(1)}\xB0`
        },
        percent(
          "C12",
          "Your aircraft's shadow on clouds",
          `Above sunlit clouds your aircraft throws its shadow onto them, right in the middle of the glory. It's crisp when you're close and blurs as you climb away, because the sun is a disc, not a point: an airliner's shadow loses its sharp core at about 400 m.
Sets how dark the shadow's core is; 0 % hides it.`,
          1,
          { needs: "C0" }
        ),
        percent(
          "C3",
          "Bounced light at cloud edges",
          `Light that enters a cloud bounces between droplets many times before it escapes, so a cloud's sunlit side glows softly all over, not only where the sun strikes it.
More bounced light brightens cloud sides when the sun is off to one side, and takes the same share from the silver lining.`,
          1,
          { needs: "C0" }
        ),
        percent(
          "C36",
          "Sun-facing cloud sides",
          `Seen from the side, a thick cumulus is brightest where it faces the sun, white as a sunlit wall, and much darker on its shaded flanks.
Sets how bright the sun-facing sides get; 0 % is off. It uses a larger version of the cloud shader, which costs a little performance, and it clashes with the Powder effect: set that to 0 % while you use this.`,
          1,
          { needs: "C0" }
        ),
        {
          kind: "slider",
          key: "C5",
          label: "Light deep inside clouds",
          min: 1,
          max: 6,
          step: 0.1,
          needs: "C0",
          tip: `Light keeps scattering deep into thick clouds, so their bases and cores glow a luminous grey instead of turning dark.
A multiple of the sim's own: higher values brighten bases and interiors, while sunlit edges stay as they are.`,
          toDisplay: (raw) => clamp((raw > 0 ? raw : SIM_DEEP_LIGHT) / SIM_DEEP_LIGHT, 1, 6),
          toRaw: (d) => d * SIM_DEEP_LIGHT,
          format: (d) => `\xD7${d.toFixed(1)}`
        },
        percent(
          "C6",
          "Powder effect (grey rims, sun behind you)",
          `With the sun behind you, cumulus turrets can look dusted with powder. Light needs a few metres inside a cloud to build up, so thin edges turn grey and dense cores bright white, setting each turret apart from the next.
Sets how strong the effect is. It fades out toward the sun and leaves silver linings untouched.`,
          1,
          { needs: "C0" }
        )
      ]
    },
    {
      name: "Shape",
      settings: [
        plain(
          "C16",
          "Solid clouds",
          `Real clouds are dense: a cumulus is opaque, its base is a solid grey floor, and an overcast hides the sun completely. The sim's clouds are far thinner, so their bases and edges are see-through and the sun glows through an overcast.
Sets how dense clouds get, measured at a cumulus core: 1 matches the sim's core, higher is denser. Together with Cloud bases it fills in the thin bases and edges. Only what you see changes, not the light, so clouds become more solid without turning darker.`,
          0,
          4,
          0.25,
          2,
          { needs: "C0", format: (d) => d <= 0 ? "the sim's" : d.toFixed(2) }
        ),
        {
          kind: "slider",
          key: "C17",
          label: "Cloud bases: soft to solid",
          min: 0,
          max: 1,
          step: 0.05,
          needs: "C16",
          tip: `A real cloud is dense from its base up, so from below it shows a solid underside. In the sim, density builds up over 3 km above the base, which leaves bases and thin decks nearly transparent.
\u201CReal\u201D makes clouds solid from the base up; toward \u201Cthe sim's\u201D they keep the slow build-up.`,
          toDisplay: (raw) => clamp((1 - (raw > 0 ? raw : 1)) / 0.67, 0, 1),
          toRaw: (d) => 1 - 0.67 * d,
          format: (d) => d <= 0.01 ? "the sim's" : d >= 0.99 ? "real" : `${Math.round(d * 100)} %`
        },
        plain(
          "C19",
          "High-cloud thickness",
          `High clouds are made of ice crystals, so cirrus and thin sheets stay delicate and translucent, with soft edges.
Toward 6,000 m the mod lets clouds return to the sim's translucent look, and this sets how visible they are there. Higher values show more cirrus, but thick icy layers at cruise altitude turn more fog-like.`,
          0.5,
          3,
          0.1,
          1,
          { format: (d) => `\xD7${d.toFixed(1)}`, needs: "C16" }
        ),
        percent(
          "C28",
          "Smooth cloud bases",
          `Cumulus have flat bases, where rising air reaches the height at which its moisture condenses, while their tops keep billowing.
Fades the sim's round puffs out toward each cloud's base, so the underside turns flat and the tops keep their shape. 0 % keeps the sim's rounded bases.`,
          1,
          { needs: "C0" }
        ),
        plain(
          "C8",
          "Crisper cloud edges",
          `Real cumulus have sharp, clean edges, but the sim fades every cloud's edge over 220 m or more, which makes them look soft.
1 halves that fade, 3 cuts it to a quarter. Clouds keep their size, and distant ones keep softer edges to avoid flicker. Very high values can make edges look grainy. With Cloud types on, cumulus get the crispness of 1 anyway and layered clouds keep the sim's soft edges, so only values above 1 make a difference.`,
          0,
          4,
          0.25,
          2,
          { needs: "C0" }
        ),
        percent(
          "C23",
          "Cloud types",
          `Clouds come in kinds: dense, crisp cumulus heaps; lumpy stratocumulus decks; flat, grey stratus; mid-level altocumulus patches; and veil-like altostratus. Each looks different up close.
Lets the mod tell them apart by height, depth and cover, and draw each its own way: cumulus dense and crisp, the others thinner and softer. 0 % draws every cloud like cumulus. Live weather only.`,
          1,
          { needs: "C0" }
        ),
        percent(
          "C24",
          "Stratocumulus thickness",
          `Stratocumulus are the lumpy grey-and-white low decks of a typical overcast day, with patches of blue between their rolls.
How solid they look, as a share of Solid clouds.`,
          1,
          { needs: "C23" }
        ),
        percent(
          "C25",
          "Stratus thickness",
          `Stratus is a flat, featureless grey layer close to the ground, like lifted fog.
How solid it looks, as a share of Solid clouds.`,
          1,
          { needs: "C23" }
        ),
        percent(
          "C26",
          "Altocumulus thickness",
          `Altocumulus are small white puffs and rolls at mid level, often in rows or patches.
How solid they look, as a share of Solid clouds.`,
          1,
          { needs: "C23" }
        ),
        percent(
          "C27",
          "Altostratus thickness",
          `Altostratus is a grey veil at mid level, through which the sun shows as if through frosted glass.
How solid it looks, as a share of Solid clouds.`,
          1,
          { needs: "C23" }
        ),
        plain(
          "C33",
          "Visibility inside clouds",
          `Inside a real cloud you can barely see your wingtips: visibility drops to 20\u2013150 m. The sim's clouds are so thin inside that you still see hundreds of metres.
Sets the visibility inside clouds, around your aircraft only, so clouds seen from outside keep their look. Ice clouds stay thin. It starts at the reported cloud base, because the sim's low decks can begin well below it. A hotkey can switch it off for a while (Keys page).`,
          0,
          200,
          10,
          0,
          { needs: "C0", format: (d) => d <= 0 ? "the sim's" : `${Math.round(d)} m` }
        ),
        percent(
          "C34",
          "Structure inside clouds",
          `A real cloud is never an even grey inside: you fly through denser and thinner patches, brighter where more sunlight gets through.
Sets how strong these patches are; 0 % is an even fog.`,
          1,
          { needs: "C33" }
        )
      ]
    },
    {
      name: "Weather",
      settings: [
        percent(
          "C20",
          "Clouds follow the METARs",
          `Weather stations report the cloud layers above them: the base, how much of the sky they cover, and towering cumulus or thunderclouds. The sim's live clouds often look different from what they report.
Near the stations, the sim's clouds take on the reported layers, blended between up to eight stations around you; new stations fade in over a few minutes. 100 % follows the reports fully within the station radius. Live weather only: weather presets and other weather add-ons keep their own clouds.`,
          1
        ),
        plain(
          "C21",
          "Station radius",
          `A weather report describes the sky around its station, and the farther you are from it, the less it tells you.
Each station's clouds apply fully within this distance and fade out over the same distance beyond, so the sim's own weather takes over at about twice the radius.`,
          10,
          100,
          5,
          0,
          { format: (d) => `${Math.round(d)} km` }
        ),
        {
          kind: "switch",
          key: "C32",
          label: "Thunderstorms",
          experimental: !0,
          tip: `A thunderstorm grows from a cumulus into a towering cumulonimbus that reaches the top of the weather layer, the tropopause, and spreads out there into a flat anvil.
Grows such storms where a station nearby reports thunder or CB/TCU, or where the sim's rain is very heavy; each lives 45\u201380 minutes. They're for the eyes only, with no turbulence or other effect on your flight. Live weather only.
Thunderstorms are a highly experimental feature. For now, they're just an experiment to see what's possible in cloud and weather depiction.`
        }
      ]
    }
  ];

  // src/presets.ts
  var PRESET_DEFAULT = "Default", PRESET_NAME_MAX = 40, PRESET_CHARS = /^[A-Za-z0-9 \-_().,+']*$/, presetChar = (c) => c.length === 1 && PRESET_CHARS.test(c);
  function presetName(raw) {
    let name = raw.replace(/^ +| +$/g, "");
    return name.length <= PRESET_NAME_MAX && PRESET_CHARS.test(name) && !name.startsWith(".") && !name.endsWith(".") ? name : "";
  }
  var sameName = (a, b) => a.toLowerCase() === b.toLowerCase(), NAME_RULE = `A name: letters, digits, spaces and - _ ( ) . , + ', up to ${PRESET_NAME_MAX} characters`, SETTING_NAMES = /* @__PURE__ */ new Map();
  TABS.forEach((t) => t.settings.forEach((s) => SETTING_NAMES.set(s.key, { label: s.label, order: SETTING_NAMES.size })));
  var MISSING_NAMED = 4;
  function settingsInWords(keys) {
    let shown2 = keys.filter((k) => SETTING_NAMES.has(k)).sort((a, b) => SETTING_NAMES.get(a).order - SETTING_NAMES.get(b).order).map((k) => SETTING_NAMES.get(k).label), hidden = keys.length - shown2.length;
    if (shown2.length === 0)
      return `${hidden} the app doesn't show`;
    let parts = shown2.slice(0, MISSING_NAMED);
    return shown2.length > MISSING_NAMED ? parts.push(`${keys.length - MISSING_NAMED} more`) : hidden > 0 && parts.push(`${hidden} the app doesn't show`), parts.length > 1 ? `${parts.slice(0, -1).join(", ")} and ${parts[parts.length - 1]}` : parts[0];
  }
  function missingText(name, keys) {
    let settings = `${keys.length} setting${keys.length === 1 ? "" : "s"}`;
    return keys.every((k) => !SETTING_NAMES.has(k)) ? `"${name}" has no value for ${settings} the app doesn't show.` : `"${name}" has no value for ${settings}: ${settingsInWords(keys)}.`;
  }

  // src/community.ts
  var COMMUNITY_URL = "https://atmospheremod-presets.tomwhoca.workers.dev", TIMEOUT_MS = 15e3, SORTS = [
    { by: "new", label: "Newest" },
    { by: "added", label: "Most added" },
    { by: "name", label: "A\u2013Z" }
  ], PER_PAGE = 10, QUERY_MAX = 60, MY_SHARES_KEY = "atmo-ui-shared";
  function mySharesOf(stored) {
    let out = {};
    try {
      let v = JSON.parse(stored || "{}");
      for (let id of Object.keys(v)) {
        let s = v[id] || {}, text = (x) => typeof x == "string" ? x : "";
        typeof s.key == "string" && s.key && text(s.id) === id && (out[id] = {
          id,
          key: s.key,
          name: text(s.name),
          author: text(s.author),
          description: text(s.description),
          local: text(s.local),
          at: typeof s.at == "number" ? s.at : 0
        });
      }
    } catch (e) {
      return {};
    }
    return out;
  }
  function listPath(query) {
    let parts = [`sort=${query.sort}`, `page=${Math.max(1, Math.floor(query.page))}`, `per=${PER_PAGE}`];
    query.versions.length && parts.push(`version=${query.versions.map(encodeURIComponent).join(",")}`);
    let q = query.q.trim().slice(0, QUERY_MAX);
    return q && parts.push(`q=${encodeURIComponent(q)}`), `/v1/presets?${parts.join("&")}`;
  }
  function pageCount(total, per) {
    return Math.max(1, Math.ceil(total / Math.max(1, per)));
  }
  async function call(method, path, body, pick) {
    let timer;
    try {
      let timeout = new Promise((_, reject) => {
        timer = setTimeout(() => reject(new Error("no answer")), TIMEOUT_MS);
      }), response = await Promise.race([
        fetch(`${COMMUNITY_URL}${path}`, body === void 0 ? { method } : { method, headers: { "Content-Type": "text/plain;charset=utf-8" }, body: JSON.stringify(body) }),
        timeout
      ]), data = await response.json();
      return data && data.ok === !0 ? { ok: !0, value: pick(data) } : {
        ok: !1,
        error: typeof data.error == "string" ? data.error : `the server answered ${response.status}`,
        status: response.status
      };
    } catch (e) {
      return { ok: !1, error: "Community Presets can't be reached right now" };
    } finally {
      timer !== void 0 && clearTimeout(timer);
    }
  }
  var WEB_COMMUNITY = {
    list: (query) => call("GET", listPath(query), void 0, (d) => ({
      presets: d.presets || [],
      total: Number(d.total) || 0,
      page: Number(d.page) || 1,
      per: Number(d.per) || PER_PAGE
    })),
    versions: () => call("GET", "/v1/versions", void 0, (d) => (d.versions || []).map((v) => ({
      version: String(v.version),
      count: Number(v.count) || 0,
      keys: Array.isArray(v.keys) ? v.keys.map(String) : []
    }))),
    share: (preset) => call("POST", "/v1/presets", preset, (d) => ({ id: String(d.id), key: String(d.key || "") })),
    update: (id, key, preset) => call(
      "POST",
      `/v1/presets/${encodeURIComponent(id)}/update`,
      __spreadProps(__spreadValues({}, preset), { key }),
      () => !0
    ),
    unshare: (id, key) => call("POST", `/v1/presets/${encodeURIComponent(id)}/unshare`, { key }, () => !0),
    added: async (id) => {
      await call("POST", `/v1/presets/${encodeURIComponent(id)}/download`, {}, () => !0);
    }
  }, OWN_KEYS = Object.keys(DEFAULTS).filter((k) => {
    let m = /^([TC])(\d+)$/.exec(k);
    return !!m && (m[1] === "T" || +m[2] < 13 || +m[2] > 15);
  });
  function settingsDiff(keys) {
    let theirs = {};
    keys.forEach((k) => {
      theirs[k] = !0;
    });
    let mine = {};
    return OWN_KEYS.forEach((k) => {
      mine[k] = !0;
    }), { lacks: OWN_KEYS.filter((k) => !theirs[k]), extra: keys.filter((k) => !mine[k]) };
  }
  var sameSettings = (d) => d.lacks.length === 0 && d.extra.length === 0, compatibleVersions = (versions) => versions.filter((v) => sameSettings(settingsDiff(v.keys))).map((v) => v.version), settingsCount = (n) => `${n} setting${n === 1 ? "" : "s"}`;
  function diffShort(d) {
    return [
      d.lacks.length ? `lacks ${settingsCount(d.lacks.length)} yours has` : "",
      d.extra.length ? `${settingsCount(d.extra.length)} yours doesn't have` : ""
    ].filter((x) => x).join(", ");
  }
  function diffNote(d) {
    return [
      d.lacks.length ? `Lacks ${settingsCount(d.lacks.length)} your version has (${settingsInWords(d.lacks)}): adding it sets ${d.lacks.length === 1 ? "it" : "them"} to the mod's defaults.` : "",
      d.extra.length ? `Has ${settingsCount(d.extra.length)} your version doesn't know: adding it leaves ${d.extra.length === 1 ? "it" : "them"} out.` : ""
    ].filter((x) => x).join(" ");
  }
  var SPECS = TABS.reduce((all, tab) => {
    for (let s of tab.settings)
      all.push({
        key: s.key,
        label: s.label,
        text: s.kind === "switch" ? (raw) => raw > 0 ? "on" : "off" : (raw) => s.format(s.toDisplay(raw))
      });
    return all;
  }, []);
  function changesFromDefault(values) {
    let differs = (key) => values[key] !== void 0 && DEFAULTS[key] !== void 0 && Math.abs(values[key] - DEFAULTS[key]) > 1e-6, lines = SPECS.filter((s) => differs(s.key)).map((s) => `${s.label}: ${s.text(values[s.key])}`), shown2 = new Set(SPECS.map((s) => s.key)), hidden = Object.keys(values).filter((k) => !shown2.has(k) && differs(k)).length;
    return { lines, hidden };
  }
  function changesFromCurrent(values, now, was = "now") {
    let own = {};
    OWN_KEYS.forEach((k) => {
      own[k] = !0;
    });
    let after = (k) => values[k] !== void 0 ? values[k] : DEFAULTS[k], lines = SPECS.filter((s) => own[s.key] && s.text(after(s.key)) !== s.text(now(s.key))).map((s) => `${s.label}: ${s.text(after(s.key))} (${was} ${s.text(now(s.key))})`), shown2 = new Set(SPECS.map((s) => s.key)), hidden = OWN_KEYS.filter((k) => !shown2.has(k) && Math.abs(after(k) - now(k)) > 1e-6 * Math.max(1, Math.abs(after(k)))).length;
    return { lines, hidden };
  }

  // src/ui/dom.ts
  var Value = class {
    constructor(value) {
      this.value = value;
      this.watchers = [];
    }
    get() {
      return this.value;
    }
    set(value) {
      if (value !== this.value) {
        this.value = value;
        for (let w of this.watchers.slice())
          w(value);
      }
    }
    /** Calls `watcher` now and on every change; returns the unsubscribe. */
    watch(watcher) {
      return this.watchers.push(watcher), watcher(this.value), () => {
        let i = this.watchers.indexOf(watcher);
        i >= 0 && this.watchers.splice(i, 1);
      };
    }
  };
  function units(css) {
    return css.replace(/(-?\d*\.?\d+)u\b/g, "calc($1px * var(--u))");
  }
  function h(tag, props, ...children) {
    let el = document.createElement(tag);
    if (props)
      for (let key of Object.keys(props)) {
        let value = props[key];
        value !== void 0 && (key === "class" ? el.className = String(value) : key === "style" ? el.setAttribute("style", units(String(value))) : key === "text" ? el.textContent = String(value) : key === "title" ? el.title = String(value) : key.indexOf("on") === 0 && typeof value == "function" && el.addEventListener(key.slice(2), value));
      }
    for (let c of children)
      c == null || c === !1 || el.appendChild(typeof c == "string" || typeof c == "number" ? document.createTextNode(String(c)) : c);
    return el;
  }
  var Scope = class {
    constructor() {
      this.drops = [];
    }
    add(drop2) {
      this.drops.push(drop2);
    }
    listen(target, type, listener) {
      target.addEventListener(type, listener), this.drops.push(() => target.removeEventListener(type, listener));
    }
    dispose() {
      for (; this.drops.length > 0; )
        this.drops.pop()();
    }
  };

  // src/report.ts
  var REPORT_URL = "https://script.google.com/macros/s/AKfycbx6rG_29Li6D5WJCxulXp8Ij1RXqy7qWbtUPwWPlwzhBoS5sM_UF55DsmQ9BrpwW1ju/exec", WEATHER = ["clear", "few or scattered clouds", "broken or overcast", "thunderstorms"], IMPRESSION = ["no noticeable difference", "noticeable but fine", "too slow to use"], STUTTERS = ["none", "occasional", "frequent"], LIMITED_BY = ["GPU", "main thread (CPU)", "don't know"];
  function weatherKind(metar) {
    let body = metar.replace(/\s(RMK|TEMPO|BECMG|NOSIG)\b.*$/, "");
    return /(^|\s)[+-]?(VC)?TS[A-Z]*(\s|$)/.test(body) || /\d{3}CB\b/.test(body) ? WEATHER[3] : /(^|\s)(BKN|OVC|VV)\d{3}/.test(body) ? WEATHER[2] : /(^|\s)(FEW|SCT)\d{3}/.test(body) ? WEATHER[1] : WEATHER[0];
  }
  function station(metar) {
    let m = /^(?:METAR\s+|SPECI\s+)?([A-Z][A-Z0-9]{3})\s/.exec(metar.trim() + " ");
    return m ? m[1] : "";
  }
  var CLOUD_QUALITY = ["Low", "Medium", "High", "Ultra"];
  function simSettings(report, vr) {
    var _a, _b;
    let cfg = (_b = (_a = report.system) == null ? void 0 : _a.sim.cfg) != null ? _b : {}, v = (key) => {
      var _a2;
      return (_a2 = cfg[key]) != null ? _a2 : "";
    }, vrKey = (key) => vr && cfg[`${key}VR`] !== void 0 ? v(`${key}VR`) : v(key), graphics = vr ? "GraphicsVR" : "Graphics";
    return {
      aa: vrKey("Video.AntiAliasing"),
      dlss: vrKey("Video.DLSSMode"),
      fsr: vrKey("Video.FSRMode"),
      frameGen: vrKey("Video.FrameGeneration"),
      frames: vr ? "" : v("Video.NBFramesToGenerate"),
      scaling: vrKey("Video.PrimaryScaling"),
      preset: v(`${graphics}.Preset`),
      clouds: v(`${graphics}.VolumetricClouds.Quality`),
      rtShadows: v(`${graphics}.RaytracedShadows.Enabled`)
    };
  }
  var round1 = (x) => (Math.round(x * 10) / 10).toString(), PASSES = [
    ["clouds", "Clouds", "clouds"],
    ["cloudGen", "CloudGen", "cloud generator"],
    ["sky", "Sky", "sky"],
    ["haze", "Haze", "haze"],
    ["shadows", "Shadows", "cloud shadows"]
  ];
  function passTimes(r) {
    var _a;
    if (!r.passes || r.gpuOn === void 0 || r.gpuOff === void 0) return [];
    let out = [], on = 0, off = 0;
    for (let [key, field, words] of PASSES) {
      let [a, b] = (_a = r.passes[key]) != null ? _a : [0, 0];
      out.push([field, words, a, b]), on += a, off += b;
    }
    return out.push(["Rest", "the rest", r.gpuOn - on, r.gpuOff - off]), out;
  }
  function reportFields(report, ctx, answers) {
    var _a, _b, _c, _d, _e, _f, _g, _h, _i, _j, _k;
    let pc = (_a = report.system) == null ? void 0 : _a.pc, sim = (_b = report.system) == null ? void 0 : _b.sim, reshade = (_c = report.system) == null ? void 0 : _c.reshade, r = report.result, s = simSettings(report, answers.vr), cfg = (_d = sim == null ? void 0 : sim.cfg) != null ? _d : {}, num1 = (x) => Math.round(x * 10) / 10, num2 = (x) => Math.round(x * 100) / 100, f = {
      kind: "performance-report",
      schema: 1,
      version: ctx.version,
      impression: answers.impression,
      stutters: answers.stutters,
      limitedBy: answers.limitedBy,
      weather: answers.weather,
      vr: answers.vr,
      modSettings: ctx.defaultPreset ? "Default preset" : ctx.changed.length > 0 ? ctx.changed.join(", ") : "defaults",
      station: station(ctx.metar),
      altitudeFt: Math.round(ctx.altitudeFt),
      aglFt: Math.round(ctx.aglFt),
      metar: ctx.metar,
      comment: answers.comment,
      contact: answers.contact
    };
    if (r) {
      Object.assign(f, {
        fpsOn: num1(r.fpsOn),
        fpsOff: num1(r.fpsOff),
        p99On: num1(r.p99On),
        p99Off: num1(r.p99Off),
        fpsOn1: num1(r.fpsOn1),
        fpsOn2: num1(r.fpsOn2),
        driftPct: num1(r.drift * 100),
        framesOn: r.framesOn,
        framesOff: r.framesOff
      }), r.gpuOn !== void 0 && r.gpuOff !== void 0 && Object.assign(f, {
        gpuMsOn: num2(r.gpuOn),
        gpuMsOff: num2(r.gpuOff),
        gpuMsOn1: num2((_e = r.gpuOn1) != null ? _e : 0),
        gpuMsOn2: num2((_f = r.gpuOn2) != null ? _f : 0),
        gpuFramesOn: (_g = r.gpuFramesOn) != null ? _g : 0,
        gpuFramesOff: (_h = r.gpuFramesOff) != null ? _h : 0
      }), r.modShaders !== void 0 && Object.assign(f, { modShaders: r.modShaders, modShaderRuns: num1((_i = r.modShaderRuns) != null ? _i : 0) });
      for (let [field, , on, off] of passTimes(r))
        f[`gpuMs${field}On`] = num2(on), f[`gpuMs${field}Off`] = num2(off);
    }
    if (pc && Object.assign(f, {
      gpu: pc.gpu,
      gpuVendor: pc.gpuVendor,
      vramGB: num1(pc.vramGB),
      driver: pc.driver,
      cpu: pc.cpu,
      threads: pc.threads,
      ramGB: pc.ramGB,
      windows: pc.windows
    }), sim) {
      let mode = /DLSS/i.test(s.aa) ? s.dlss : /FSR/i.test(s.aa) ? s.fsr : "", quality = parseInt(s.clouds, 10);
      Object.assign(f, {
        store: sim.store,
        simVersion: (_j = sim.version) != null ? _j : "",
        output: sim.output,
        antialiasing: [s.aa, mode].filter((x) => x !== "").join(" "),
        frameGeneration: s.frameGen === "" ? "" : /^(NONE|OFF|0)$/i.test(s.frameGen) ? "off" : `${s.frameGen}${s.frames ? ` x${s.frames}` : ""}`,
        vsync: answers.vr ? "" : cfg["Video.VSync"] === "1" ? "on" : cfg["Video.VSync"] === "0" ? "off" : "",
        frameLimiter: answers.vr ? "" : cfg["Video.FrameLimiter"] === "0" ? "off" : (_k = cfg["Video.FrameLimiter"]) != null ? _k : "",
        preset: s.preset,
        cloudQuality: quality >= 0 && quality < CLOUD_QUALITY.length ? CLOUD_QUALITY[quality] : "",
        rtShadows: s.rtShadows === "1" ? "on" : s.rtShadows === "0" ? "off" : "",
        packages: sim.packages.join(", "),
        simSettings: Object.entries(cfg).map(([k, v]) => `${k} ${v}`).join("; ")
      }), s.scaling !== "" && isFinite(parseFloat(s.scaling)) && (f.renderScaling = Math.round(parseFloat(s.scaling) * 100));
    }
    return reshade && Object.assign(f, {
      reshade: `${reshade.loader.toLowerCase() === "reshade64.dll" ? "OptiShade" : "ReShade"} ${reshade.version} (${reshade.loader})`,
      reshadeEffects: reshade.effectsOn,
      reshadeAddons: reshade.addons.length > 0 ? reshade.addons.join(", ") : "none",
      registerSpace: reshade.registerSpace
    }), f;
  }
  function detailsText(report, ctx, answers) {
    var _a, _b, _c, _d, _e, _f, _g, _h;
    let r = report.result, pc = (_a = report.system) == null ? void 0 : _a.pc, sim = (_b = report.system) == null ? void 0 : _b.sim, reshade = (_c = report.system) == null ? void 0 : _c.reshade, lines = [`AtmosphereMod ${ctx.version}, performance report from the EFB app`];
    if (r) {
      lines.push(`Measured: ${round1(r.fpsOn)} fps with the mod (${round1(r.fpsOn1)} and ${round1(r.fpsOn2)}), ${round1(r.fpsOff)} without; 99 % of frames under ${round1(r.p99On)} ms with the mod, ${round1(r.p99Off)} ms without; ${r.framesOn} + ${r.framesOff} frames; the two parts with the mod differ by ${Math.round(r.drift * 100)} %`), r.gpuOn !== void 0 && r.gpuOff !== void 0 && lines.push(`GPU time per frame: ${r.gpuOn.toFixed(2)} ms with the mod (${((_d = r.gpuOn1) != null ? _d : 0).toFixed(2)} and ${((_e = r.gpuOn2) != null ? _e : 0).toFixed(2)}), ${r.gpuOff.toFixed(2)} ms without; ${(_f = r.gpuFramesOn) != null ? _f : 0} + ${(_g = r.gpuFramesOff) != null ? _g : 0} frames`), r.modShaders !== void 0 && lines.push(`The mod's shaders: ${r.modShaders} different ones ran with the mod on, ${Math.round((_h = r.modShaderRuns) != null ? _h : 0)} times a frame`);
      let passes = passTimes(r);
      passes.length > 0 && lines.push("GPU time by pass, ms per frame with / without the mod: " + passes.map(([, words, on, off]) => `${words} ${on.toFixed(2)} / ${off.toFixed(2)}`).join(", "));
    }
    return pc && (lines.push(`GPU: ${pc.gpu} (${pc.gpuVendor}), ${round1(pc.vramGB)} GB, driver ${pc.driver}`), lines.push(`CPU: ${pc.cpu}, ${pc.threads} threads; ${pc.ramGB} GB RAM; ${pc.windows}`)), sim && (lines.push(`Sim: ${sim.store || "unknown"}${sim.version ? ` ${sim.version}` : ""}, picture ${sim.output}${answers.vr ? ", in VR" : ""}`), lines.push(`Sim settings: ${Object.entries(sim.cfg).map(([k, v]) => `${k.replace(/^Video\./, "")} ${v}`).join("; ")}`), sim.packages.length > 0 && lines.push(`Community: ${sim.packages.join(", ")}`)), reshade && lines.push(`ReShade: ${reshade.loader} ${reshade.version}, ${reshade.effectsOn} effect(s) on, add-ons: ${reshade.addons.length > 0 ? reshade.addons.join(", ") : "none"}, register space ${reshade.registerSpace}`), lines.push(`Mod settings: ${ctx.defaultPreset ? "the Default preset" : ctx.changed.length > 0 ? `changed from the defaults: ${ctx.changed.join(", ")}` : "the defaults"}`), lines.push(`Weather: ${ctx.weather || "no METAR yet"}${ctx.metar ? `; METAR ${ctx.metar}` : ""}`), lines.push(`Aircraft: ${Math.round(ctx.altitudeFt)} ft, ${Math.round(ctx.aglFt)} ft above the ground`), lines.join(`
`);
  }
  function postReport(url, body) {
    return new Promise((resolve) => {
      try {
        let xhr = new XMLHttpRequest();
        xhr.open("POST", url, !0), xhr.setRequestHeader("Content-Type", "text/plain;charset=utf-8"), xhr.timeout = 2e4, xhr.onload = () => {
          var _a;
          return resolve({ status: xhr.status, text: (_a = xhr.responseText) != null ? _a : "" });
        }, xhr.onerror = () => resolve({ status: 0, text: "" }), xhr.ontimeout = () => resolve({ status: 0, text: "" }), xhr.send(body);
      } catch (e) {
        resolve({ status: 0, text: "" });
      }
    });
  }
  function sendOutcome(result) {
    if (result.status === 0)
      return { ok: !1, why: "The sim's browser couldn't reach the sheet (no answer)." };
    let answer;
    try {
      answer = JSON.parse(result.text);
    } catch (e) {
      answer = void 0;
    }
    return (answer == null ? void 0 : answer.ok) === !0 ? { ok: !0, why: "" } : typeof (answer == null ? void 0 : answer.error) == "string" ? { ok: !1, why: `The sheet didn't take it: ${answer.error}.` } : { ok: !1, why: `The sheet didn't answer as expected (HTTP ${result.status}).` };
  }
  function confirmReport(url, id) {
    return new Promise((resolve) => {
      let name = `__atmoReport${id}`, global = window, script, timer = 0, done = (result) => {
        var _a;
        window.clearTimeout(timer), delete global[name], (_a = script == null ? void 0 : script.parentNode) == null || _a.removeChild(script), resolve(result);
      };
      try {
        global[name] = (answer) => done({ status: 200, text: JSON.stringify(answer) }), script = document.createElement("script"), script.src = `${url}?confirm=${encodeURIComponent(id)}&callback=${name}`, script.onerror = () => done({ status: 0, text: "" }), timer = window.setTimeout(() => done({ status: 0, text: "" }), 15e3), document.head.appendChild(script);
      } catch (e) {
        done({ status: 0, text: "" });
      }
    });
  }
  function newReportId(random = Math.random) {
    let chars = "abcdefghijklmnopqrstuvwxyz0123456789", id = "";
    for (let i = 0; i < 20; i++)
      id += chars[Math.floor(random() * chars.length) % chars.length];
    return id;
  }
  var WEB_TRANSPORT = {
    post: postReport,
    confirm: confirmReport,
    wait: (ms) => new Promise((resolve) => window.setTimeout(resolve, ms))
  };
  function summaryText(r) {
    let change = r.fpsOff > 0 ? Math.round((r.fpsOn / r.fpsOff - 1) * 100) : 0, s = `With the mod: ${round1(r.fpsOn)} fps. Without: ${round1(r.fpsOff)} fps (${change > 0 ? "+" : ""}${change} % with the mod).`;
    if (r.gpuOn !== void 0 && r.gpuOff !== void 0 && r.gpuOff > 0) {
      let ms = r.gpuOn - r.gpuOff, pct = Math.round((r.gpuOn / r.gpuOff - 1) * 100);
      s += ` The GPU works ${r.gpuOn.toFixed(1)} ms per frame with the mod, ${r.gpuOff.toFixed(1)} ms without (${ms >= 0 ? "+" : ""}${ms.toFixed(1)} ms, ${pct >= 0 ? "+" : ""}${pct} %).`, Math.abs(change) < 2 && (s += ` The frame rate was the same both ways (held at about ${Math.round(r.fpsOff)} fps), so the GPU time shows the mod's cost here.`);
    }
    return s + ` 99 % of frames take under ${round1(r.p99On)} ms with the mod, ${round1(r.p99Off)} ms without.`;
  }
  function reportWarning(r) {
    var _a, _b;
    let warnings = [];
    r.modShaders === 0 && warnings.push("None of the mod's shaders ran while it was on: the mod doesn't seem to be working on this PC, so the result shows no difference. Run the installer again (as after a sim update), then measure again.");
    let a = (_a = r.gpuOn1) != null ? _a : 0, b = (_b = r.gpuOn2) != null ? _b : 0, drift = Math.max(r.drift, a > 0 && b > 0 ? Math.abs(a - b) / ((a + b) / 2) : 0);
    return drift > 0.1 && warnings.push(`The view changed while measuring: the two parts with the mod differ by ${Math.round(drift * 100)} %. Measure again with the sim paused, if you can.`), warnings.join(" ");
  }
  var RUNNING = ["settleOn", "on", "settleOff", "off", "settleOn2", "on2"], START_WAIT_MS = 6e3, PerfReportModel = class {
    constructor(sendToAddon, getContext, transport = WEB_TRANSPORT, now = () => Date.now(), url = REPORT_URL) {
      this.sendToAddon = sendToAddon;
      this.getContext = getContext;
      this.transport = transport;
      this.now = now;
      this.url = url;
      this.open = new Value(!1);
      this.step = new Value("intro");
      this.progress = new Value(0);
      this.phase = new Value("");
      this.note = new Value("");
      /** The result in a line or two, and what will be sent, for the review. */
      this.summary = new Value("");
      this.warning = new Value("");
      this.details = new Value("");
      this.vr = new Value(!1);
      this.weather = new Value(WEATHER[0]);
      this.impression = new Value("");
      this.stutters = new Value("");
      this.limitedBy = new Value("");
      this.comment = new Value("");
      this.contact = new Value("");
      /** One per measurement: sending it again (Try again after a lost answer) doesn't make a second row. */
      this.reportId = "";
      this.startedAt = 0;
      this.sawRunning = !1;
      this.vr.watch(() => this.refresh()), this.weather.watch(() => this.refresh());
    }
    show() {
      (this.step.get() === "sent" || this.step.get() === "failed") && this.step.set("intro"), this.open.set(!0);
    }
    close() {
      this.step.get() === "measuring" && this.stop(), this.open.set(!1);
    }
    start() {
      this.note.set(""), this.startedAt = this.now(), this.sawRunning = !1, this.progress.set(0), this.phase.set(""), this.step.set("measuring"), this.sendToAddon({ measure: !0 });
    }
    stop() {
      this.sendToAddon({ measure: !1 }), this.step.set("intro");
    }
    /** Each state from the add-on (with or without a report). */
    onReport(report) {
      if (this.step.get() === "measuring") {
        if (report !== void 0 && RUNNING.includes(report.phase)) {
          this.sawRunning = !0, this.progress.set(report.progress), this.phase.set(report.phase);
          return;
        }
        if (this.sawRunning && (report == null ? void 0 : report.phase) === "done" && report.result !== void 0) {
          this.report = report, this.reportId = newReportId(), this.context = this.getContext(), this.weather.set(weatherKind(this.context.metar)), this.impression.set(""), this.refresh(), this.step.set("review");
          return;
        }
        if (this.sawRunning && (report == null ? void 0 : report.phase) === "stopped") {
          this.note.set("Stopped: the mod was switched during the measurement. Start again when you're ready."), this.step.set("intro");
          return;
        }
        !this.sawRunning && this.now() - this.startedAt > START_WAIT_MS && (this.note.set("The add-on in the sim doesn't have the performance report yet: install the mod again."), this.step.set("intro"));
      }
    }
    answers() {
      return {
        vr: this.vr.get(),
        weather: this.weather.get(),
        impression: this.impression.get(),
        stutters: this.stutters.get(),
        limitedBy: this.limitedBy.get(),
        comment: this.comment.get(),
        contact: this.contact.get()
      };
    }
    refresh() {
      let report = this.report, ctx = this.context;
      if ((report == null ? void 0 : report.result) === void 0 || ctx === void 0)
        return;
      let r = report.result;
      this.summary.set(summaryText(r)), this.warning.set(reportWarning(r)), this.details.set(detailsText(report, ctx, this.answers()));
    }
    async send() {
      if (this.report === void 0 || this.context === void 0)
        return;
      if (this.impression.get() === "") {
        this.note.set("Choose how the mod runs for you first.");
        return;
      }
      this.note.set(""), this.step.set("sending");
      let outcome = this.url === "" ? { ok: !1, why: "This version has no address to send to." } : await this.deliver(this.url);
      outcome.ok ? this.step.set("sent") : (this.note.set(outcome.why), this.step.set("failed"));
    }
    /** Posts the report; if its answer can't be read (the sim's browser), asks by its id what became of it, once more
     * a few seconds later if the script hasn't seen it yet. */
    async deliver(url) {
      this.reportId === "" && (this.reportId = newReportId());
      let id = this.reportId, body = JSON.stringify(__spreadProps(__spreadValues({}, reportFields(this.report, this.context, this.answers())), { id })), posted = await this.transport.post(url, body);
      if (readable(posted))
        return sendOutcome(posted);
      let confirmed = await this.transport.confirm(url, id);
      return !sendOutcome(confirmed).ok && /not received/.test(confirmed.text) && (await this.transport.wait(CONFIRM_RETRY_MS), confirmed = await this.transport.confirm(url, id)), confirmed.status === 0 && posted.status === 0 ? sendOutcome(posted) : sendOutcome(confirmed);
    }
  }, CONFIRM_RETRY_MS = 3e3;
  function readable(result) {
    try {
      return typeof JSON.parse(result.text).ok == "boolean";
    } catch (e) {
      return !1;
    }
  }
  var PHASE_TEXT = {
    settleOn: "The mod on: settling (1 of 3)",
    on: "The mod on: measuring (1 of 3)",
    settleOff: "The mod off: settling (2 of 3)",
    off: "The mod off: measuring (2 of 3)",
    settleOn2: "The mod on again: settling (3 of 3)",
    on2: "The mod on again: measuring (3 of 3)"
  };

  // src/whatsnew.ts
  var WHATS_NEW = {
    release: "0.8.0",
    title: "New in AtmosphereMod 0.8.0",
    items: [
      [
        "A new app",
        "As the mod grew, the first app became crowded and hard to find your way around in, so I redesigned it from scratch: a page each for the sky and haze, the clouds, presets, keys and tools, and a Home page that shows the weather as the mod draws it. The i next to a setting tells you what it does."
      ],
      [
        "Community Presets",
        "Sharing presets is now much easier. You can share yours with other pilots straight from the app, and add theirs to yours: you'll find the new section at the end of the Presets page."
      ],
      [
        "Performance",
        "Careful adjustments to the cloud rendering, some of them for AMD graphics cards in particular. I've measured them on my PC; now they need testing on yours. The performance report on the Tools page measures what the mod costs and, if you like, sends me the result. Reports from AMD users help most."
      ],
      [
        "Under the hood",
        "Many changes that prepare the mod for features to come."
      ]
    ]
  }, PREVIOUS = [
    {
      release: "0.7.3",
      items: [
        ["Hotkeys", "The mod's keys can be changed in the app."],
        ["In-cloud fog on/off", "A key of your choice switches the fog inside clouds off for now, and on again."],
        ["Historical weather", "The haze and the clouds follow historical weather too."],
        ["Installer", "No more stops at a read-only folder in Community, and it runs under Wine on Linux."]
      ]
    },
    {
      release: "0.7.2",
      items: [
        ["Low cloud bases", "The in-cloud fog starts at the reported cloud base, so a low overcast no longer fogs the air down to the runway."],
        ["Performance report", "Counts the mod's shaders that ran, asks for your username, and doesn't file the same report twice."]
      ]
    },
    {
      release: "0.7.1",
      items: [
        ["Performance report", "A button at the end of the app's page measures what the mod costs on your PC, with and without it, and, if you like, sends me the result."],
        ["What's new", "Also lists the changes in earlier versions, folded away."]
      ]
    },
    {
      release: "0.7.0",
      items: [
        ["Varied cloud tops", "Clouds in one layer no longer all end at the same height: where the air rises more, they grow taller. On by default (C37 in tunables.ini)."],
        ["Sun-facing cloud sides", "A slider in the Cloud lighting tab, off by default: light on the sides of clouds that face the sun. If you turn it on, set Powder effect to 0 %."],
        ["Haze strength", "A slider in the Haze tab, under Haze from METAR, for when the reported haze looks too strong or too weak. 100 % is as reported."],
        ["Smoother haze changes", "When a station's report changes between an open-ended visibility (9999, 10SM, CAVOK) and a number, the haze fades over 5 minutes instead of jumping."],
        ["With RenoDX", 'An installer parameter lets the two mods work together: see "With RenoDX" in the README.'],
        ["What's new", "This window, once after each update."]
      ]
    },
    {
      release: "0.6.1",
      items: [
        ["Sliders on narrow tablets", "Fixed: they collapsed to a lone thumb that couldn't be dragged."],
        ["Installer", "No more Windows freeze while patching. It also finds PowerShell when it isn't on the PATH, recognises ReShade's standard build, and puts the add-on where ReShade's AddonPath points."],
        ["METAR stations", "Near many stations the mod no longer keeps swapping the same ones every couple of minutes."]
      ]
    },
    {
      release: "0.6.0",
      items: [
        ["Presets", "The Presets tab saves all your settings under a name, loads them again, and imports presets others share."],
        ["Fly-through clouds", "Around your aircraft, liquid clouds get a real cloud's density, so the wingtips fade into the cloud (Visibility inside clouds, in the Clouds tab)."],
        ["Smoother in cloud", "The once-a-second stutter in cloudy weather is gone, and the tint on distant clouds is cheaper to draw."],
        ["Tablet layout", "Laid out for every tablet size and orientation, with larger text."],
        ["Solid clouds", "The default is 0.5 (was 2). An existing install kept its value: load Default on the Presets tab to get it."]
      ]
    },
    {
      release: "0.5.1",
      items: [
        ["OptiShade", "The installer accepts OptiShade's ReShade, and warns when it finds two ReShades."]
      ]
    },
    {
      release: "0.5.0",
      items: [
        ["Haze from the stations around you", "Every part of the view gets the haze of the METAR stations nearest to it, so the haze changes gradually from one area to the next."],
        ["Dust and smoke in colour", "Dust looks beige, smoke ochre-brown and dry haze neutral, instead of grey."],
        ["Cloud decks", "Altocumulus breaks up into finer cloudlets, stratocumulus into rows, and the sim's stratiform layers become decks with lumpy tops."]
      ]
    },
    {
      release: "0.4.0",
      items: [
        ["Thunderstorms (experimental)", "Off by default (Clouds tab): cumulonimbus with anvils grow where the weather shows a storm, and each lives 45 to 80 minutes."],
        ["Sky colours", "Fitted to the sky computed at 95 wavelengths: blue overhead at sunset, the right orange for a low sun, and ozone by season and latitude."],
        ["Explanations", "Hover over a setting's name for an explanation."],
        ["Cleaner clouds", "No small white puffs in clear air, no stripes on far layers, and no repeating pattern in cloud decks."]
      ]
    },
    {
      release: "0.3.0",
      items: [
        ["Cloud types", "Stratus, stratocumulus, altocumulus and altostratus are thinner with soft edges, while cumulus stay solid. Each layer's type comes from its height, depth and cover."]
      ]
    },
    {
      release: "0.2.0",
      items: [
        ["Settings on the tablet", "The main settings as switches and sliders, applied at once and saved to tunables.ini."],
        ["Fixes", "The mod no longer switches itself off when other software opens a graphics device of its own, and stations reporting a layer without its base no longer put clouds on the ground."]
      ]
    },
    {
      release: "0.1.1",
      items: [
        ["Installer", "Works on non-English Windows, finds more installations, and asks when it can't find the sim or the Community folder."]
      ]
    },
    {
      release: "0.1.0",
      items: [
        ["First release", "Haze with a top, set from the METARs; real-world sky colours; cloud lighting with silver linings, a glory and your aircraft's shadow; and clouds anchored to the METARs near stations."]
      ]
    }
  ], WHATS_NEW_KEY = "atmospheremod.whats-new-closed";
  function whatsNewDue(stored) {
    let closed;
    try {
      closed = stored === void 0 ? void 0 : JSON.parse(stored);
    } catch (e) {
      closed = stored;
    }
    return WHATS_NEW.items.length > 0 && closed !== WHATS_NEW.release;
  }
  var closedValue = () => JSON.stringify(WHATS_NEW.release);

  // src/ui/icons.ts
  var svg = (body) => `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">${body}</svg>`, ICONS = {
    overview: svg('<rect x="3.5" y="3.5" width="7" height="7" rx="1.8"/><rect x="13.5" y="3.5" width="7" height="7" rx="1.8"/><rect x="3.5" y="13.5" width="7" height="7" rx="1.8"/><rect x="13.5" y="13.5" width="7" height="7" rx="1.8"/>'),
    sky: svg('<circle cx="12" cy="9" r="3.5"/><path d="M12 2.5v1.5M5.6 5.1l1 1M18.4 5.1l-1 1M3.5 15h17M6 19h12"/>'),
    light: svg('<path d="M7.5 18.5h9.2a3.8 3.8 0 0 0 .4-7.6 5.2 5.2 0 0 0-10 .8 3.5 3.5 0 0 0 .4 6.8z"/><path d="M17 3.5v1.6M21 7.5h-1.6M19.8 4.7l-1.1 1.1"/>'),
    clouds: svg('<path d="M6.5 19h11a4 4 0 0 0 .5-8 5.5 5.5 0 0 0-10.6.9A3.6 3.6 0 0 0 6.5 19z"/>'),
    presets: svg('<path d="M6.5 3.5h11a1 1 0 0 1 1 1v16l-6.5-4.2-6.5 4.2v-16a1 1 0 0 1 1-1z"/>'),
    keys: svg('<rect x="2.5" y="6" width="19" height="12" rx="2"/><path d="M6.5 10h.01M10 10h.01M13.5 10h.01M17 10h.01M7.5 14h9"/>'),
    tools: svg('<path d="M4 18a8 8 0 1 1 16 0"/><path d="M12 18l4-6"/><circle cx="12" cy="18" r="1.3"/>'),
    link: svg('<path d="M10 14a4 4 0 0 0 5.66 0l3-3a4 4 0 0 0-5.66-5.66l-1.2 1.2"/><path d="M14 10a4 4 0 0 0-5.66 0l-3 3a4 4 0 0 0 5.66 5.66l1.2-1.2"/>'),
    lab: svg('<path d="M9.5 3.5h5M10.5 3.5v6l-5 8.6a1.6 1.6 0 0 0 1.4 2.4h10.2a1.6 1.6 0 0 0 1.4-2.4l-5-8.6v-6"/><path d="M7.6 15h8.8"/>'),
    minus: svg('<path d="M6 12h12"/>'),
    plus: svg('<path d="M12 6v12M6 12h12"/>'),
    reset: svg('<path d="M4 12a8 8 0 1 0 2.4-5.7"/><path d="M4 4v4.5h4.5"/>'),
    info: svg('<circle cx="12" cy="12" r="8.5"/><path d="M12 11v5M12 8h.01"/>'),
    down: svg('<path d="M6 9.5l6 6 6-6"/>'),
    up: svg('<path d="M6 14.5l6-6 6 6"/>'),
    coffee: svg('<path d="M5 9h11v4.5A5.5 5.5 0 0 1 10.5 19h0A5.5 5.5 0 0 1 5 13.5V9z"/><path d="M16 10.5h1.2a2.6 2.6 0 0 1 0 5.2H15.6M8.5 3.5c-.6 1 .6 1.6 0 2.8M12 3.5c-.6 1 .6 1.6 0 2.8"/>'),
    heart: svg('<path d="M12 19.5s-7-4.3-7-9.6A3.9 3.9 0 0 1 12 7.6a3.9 3.9 0 0 1 7 2.3c0 5.3-7 9.6-7 9.6z"/>'),
    close: svg('<path d="M6.5 6.5l11 11M17.5 6.5l-11 11"/>'),
    sun: svg('<circle cx="12" cy="12" r="4"/><path d="M12 3v2M12 19v2M3 12h2M19 12h2M5.6 5.6L7 7M17 17l1.4 1.4M5.6 18.4L7 17M17 7l1.4-1.4"/>'),
    haze: svg('<path d="M4 8h16M6.5 12h11M4 16h16M8.5 20h7"/>'),
    sliders: svg('<path d="M4.5 7h9M18.5 7h1M4.5 17h3M11.5 17h8"/><circle cx="16" cy="7" r="2.2"/><circle cx="9.5" cy="17" r="2.2"/>'),
    palette: svg('<path d="M12 3.5a8.5 8.5 0 1 0 0 17c1.4 0 1.9-1 1.4-2-.6-1.2.3-2.4 1.6-2.4h1.9a3.6 3.6 0 0 0 3.6-3.6C20.5 7.4 16.7 3.5 12 3.5z"/><circle cx="7.8" cy="11.5" r="1.1"/><circle cx="10.5" cy="7.6" r="1.1"/><circle cx="15.2" cy="8.2" r="1.1"/>'),
    rain: svg('<path d="M7 14.5h9.5a3.5 3.5 0 0 0 .4-7 5 5 0 0 0-9.6.8A3.2 3.2 0 0 0 7 14.5z"/><path d="M9 17.5l-1 2.5M13 17.5l-1 2.5M17 17.5l-1 2.5"/>'),
    contrast: svg('<circle cx="12" cy="12" r="8.5"/><path d="M12 3.5v17a8.5 8.5 0 0 0 0-17z" fill="currentColor"/>'),
    bug: svg('<rect x="8" y="6.5" width="8" height="13" rx="4"/><path d="M12 11v8.5M4.5 11.5H8M16 11.5h3.5M5.5 7l2.7 2M18.5 7l-2.7 2M5.5 18l2.7-1.8M18.5 18l-2.7-1.8M9.8 5.2L8.5 3.5M14.2 5.2l1.3-1.7"/>'),
    globe: svg('<circle cx="12" cy="12" r="8.5"/><path d="M3.5 12h17M12 3.5c2.4 2.5 3.5 5.3 3.5 8.5s-1.1 6-3.5 8.5c-2.4-2.5-3.5-5.3-3.5-8.5s1.1-6 3.5-8.5z"/>'),
    search: svg('<circle cx="10.5" cy="10.5" r="6"/><path d="M15 15l5 5"/>'),
    sort: svg('<path d="M4 7h9M4 12h6.5M4 17h4"/><path d="M17.5 5v14M14.5 16l3 3 3-3"/>'),
    filter: svg('<path d="M4 5.5h16l-6.2 7.3v5.4l-3.6 1.8v-7.2z"/>'),
    check: svg('<path d="M5.5 12.5l4 4 9-9"/>'),
    out: svg('<path d="M14 4.5h5.5V10M19.5 4.5L11 13"/><path d="M17.5 14v4.5a1.5 1.5 0 0 1-1.5 1.5H6a1.5 1.5 0 0 1-1.5-1.5V8.5A1.5 1.5 0 0 1 6 7h4.5"/>')
  };
  ICONS.brand = '<svg viewBox="0 0 26 27" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><circle cx="13" cy="10" r="5"/><path d="M3 17h20M5 21h16M8 25h10"/></svg>';
  function icon(name) {
    let span = document.createElement("span");
    return span.innerHTML = ICONS[name] || "", span.firstElementChild || span;
  }

  // src/ui/controls.ts
  var REPEAT_AFTER_MS = 400, REPEAT_MS = 90;
  function switchEl(scope, on, toggle) {
    let el = h("div", { class: "switch" });
    return scope.add(on.watch((v) => {
      el.className = `switch${v ? " on" : ""}`;
    })), scope.listen(el, "click", (e) => {
      e.stopPropagation(), toggle();
    }), el;
  }
  function button(scope, label, kind, onClick, enabled) {
    let el = h("div", { class: `btn ${kind}` });
    return typeof label == "string" ? el.textContent = label : scope.add(label.watch((t) => {
      el.textContent = t;
    })), enabled && scope.add(enabled.watch((on) => {
      el.className = `btn ${kind}${on ? "" : " inert"}`;
    })), scope.listen(el, "click", () => {
      (!enabled || enabled.get()) && onClick();
    }), el;
  }
  var chipIcon = (name) => h("span", { class: "chipicon" }, icon(name));
  function section(title, iconName, ...children) {
    return h(
      "div",
      { class: "card" },
      h("div", { class: "sec-head" }, chipIcon(iconName), h("h2", { text: title })),
      h("div", { class: "body" }, ...children)
    );
  }
  var tileLabel = (iconName, text, ...more) => h("div", { class: "tlabel" }, icon(iconName), h("span", { text }), ...more);
  function twoTaps(scope, label, armedText, kind, act, needed, enabled) {
    let text = new Value(label), armed = !1, timer, disarm = () => {
      armed = !1, text.set(label);
    }, el = button(scope, text, kind, () => {
      if (!needed() || armed) {
        timer && clearTimeout(timer), disarm(), act();
        return;
      }
      armed = !0, text.set(armedText), el.classList.add("armed"), timer = setTimeout(disarm, 4e3);
    }, enabled);
    return scope.add(text.watch((t) => {
      t === label && el.classList.remove("armed");
    })), scope.add(() => timer && clearTimeout(timer)), el;
  }
  function choice(scope, options, selected) {
    let row = h("div", { class: "choice" });
    for (let o of options) {
      let chip = h("div", { class: "chip", text: o });
      scope.listen(chip, "click", () => selected.set(o)), scope.add(selected.watch((s) => {
        chip.className = `chip${s === o ? " on" : ""}`;
      })), row.appendChild(chip);
    }
    return row;
  }
  function iconMenu(scope, iconName, title, items, chosen, normal) {
    let btn = h("div", { class: "tool", title }, icon(iconName)), menu = h("div", { class: "menu" }), wrap = h("div", { class: "drop" }, btn, menu), open = new Value(!1), rows = new Scope();
    scope.add(() => rows.dispose());
    let render = () => {
      rows.dispose(), rows = new Scope(), menu.innerHTML = "";
      for (let it of items.get()) {
        let on = it.id === chosen.get(), row = h(
          "div",
          { class: `item${on ? " on" : ""}` },
          h("span", { class: "tick" }, on ? icon("check") : null),
          h(
            "div",
            { class: "text" },
            h("div", { text: it.label }),
            it.sub ? h("div", { class: `sub${it.warn ? " warn" : ""}`, text: it.sub }) : null
          )
        );
        rows.listen(row, "click", () => {
          open.set(!1), chosen.set(it.id);
        }), menu.appendChild(row);
      }
    }, mark = () => {
      btn.className = `tool${open.get() ? " open" : ""}${chosen.get() !== normal ? " set" : ""}`, menu.style.display = open.get() ? "" : "none";
    };
    return scope.add(items.watch(render)), scope.add(chosen.watch(() => {
      render(), mark();
    })), scope.add(open.watch(mark)), scope.listen(btn, "click", () => open.set(!open.get())), scope.listen(document, "mousedown", (e) => {
      open.get() && !wrap.contains(e.target) && open.set(!1);
    }), wrap;
  }
  function textField(scope, host, o) {
    let input = h("input", { class: "field" });
    input.type = "text", input.placeholder = o.placeholder, o.max && (input.maxLength = o.max), scope.add(o.value.watch((v) => {
      input.value !== v && (input.value = v);
    }));
    let focused = !1, letGo = () => {
      focused && (focused = !1, host.textFocus(!1));
    };
    return scope.listen(input, "focus", () => {
      focused = !0, host.textFocus(!0, {
        text: (t) => {
          o.value.set(t), input.blur(), o.enter && o.enter();
        },
        outside: () => input.blur()
      });
    }), scope.listen(input, "blur", letGo), scope.listen(input, "input", () => o.value.set(input.value)), scope.listen(input, "keypress", (e) => {
      let k = e, code = k.charCode || k.keyCode;
      o.accepts && code >= 32 && !o.accepts(String.fromCharCode(code)) && e.preventDefault();
    }), scope.listen(input, "keydown", (e) => {
      let code = e.keyCode;
      code === 13 ? (e.preventDefault(), input.blur(), o.enter && o.enter()) : code === 27 && input.blur();
    }), scope.add(letGo), input;
  }
  function sheet(scope, title, close, ...children) {
    let x = h("div", { class: "icon-btn", title: "Close" }, icon("close"));
    scope.listen(x, "click", close);
    let body = h("div", { class: "sheet-body" }, ...children);
    return { el: h(
      "div",
      { class: "sheet" },
      h("div", { class: "sheet-card" }, h("div", { class: "sheet-head" }, h("h2", { text: title }), x), body)
    ), body };
  }
  function repeatButton(scope, name, act, done) {
    let el = h("div", { class: "sbtn", title: name === "minus" ? "Less" : "More" }, icon(name)), wait, every, stop = () => {
      (wait !== void 0 || every !== void 0) && (clearTimeout(wait), clearInterval(every), wait = every = void 0, document.removeEventListener("mouseup", stop), done());
    };
    return scope.listen(el, "mousedown", (e) => {
      e.preventDefault(), e.stopPropagation(), act(), wait = setTimeout(() => {
        every = setInterval(act, REPEAT_MS);
      }, REPEAT_AFTER_MS), document.addEventListener("mouseup", stop);
    }), scope.add(stop), el;
  }
  function valueBar(scope, value, r, change) {
    let fill = h("div", { class: "bfill" }), text = h("div", { class: "btext" }), onText = h("div", { class: "btext on" }), clip = h("div", { class: "bclip" }, onText), bar = h("div", { class: "bar" }, fill, text, clip), snap = (v) => +Math.max(r.min, Math.min(r.max, r.min + Math.round((v - r.min) / r.step) * r.step)).toFixed(6), shownPct = "", shownText = "", dragging = !1, place = (f) => {
      let pct = `${(f * 100).toFixed(2)}%`;
      pct !== shownPct && (shownPct = pct, fill.style.width = pct, clip.style.width = pct);
    }, show = (v) => {
      dragging || place(r.max > r.min ? Math.max(0, Math.min(1, (v - r.min) / (r.max - r.min))) : 0);
      let t = r.format(v);
      t !== shownText && (shownText = t, text.textContent = onText.textContent = t);
    };
    scope.add(value.watch(show));
    let at = (e) => {
      let b = bar.getBoundingClientRect(), f = b.width > 0 ? Math.max(0, Math.min(1, (e.clientX - b.left) / b.width)) : 0;
      return place(f), snap(r.min + f * (r.max - r.min));
    };
    scope.listen(bar, "mousedown", (down) => {
      down.preventDefault(), down.stopPropagation(), dragging = !0;
      let last = at(down);
      change(last, !1);
      let move = (m) => {
        let v = at(m);
        v !== last && (last = v, change(v, !1));
      }, up = () => {
        document.removeEventListener("mousemove", move), document.removeEventListener("mouseup", up), dragging = !1, change(last, !0), show(value.get());
      };
      document.addEventListener("mousemove", move), document.addEventListener("mouseup", up);
    });
    let step = (sign) => () => change(snap(value.get() + sign * r.step), !1), settle = () => change(value.get(), !0);
    return h(
      "div",
      { class: "stepper" },
      repeatButton(scope, "minus", step(-1), settle),
      bar,
      repeatButton(scope, "plus", step(1), settle)
    );
  }
  var SPECS2 = /* @__PURE__ */ new Map();
  TABS.forEach((t) => t.settings.forEach((s) => SPECS2.set(s.key, s)));
  function blocked(store, spec) {
    let need = spec.needs;
    if (need) {
      let other = SPECS2.get(need);
      if (!(store.raw(need) > 0)) {
        let name = other ? other.label : need, at = other && other.kind === "slider" ? other.format(other.toDisplay(0)) : "off";
        return `Has no effect while \u201C${name}\u201D is ${at === "off" ? "off" : `at ${at}`}`;
      }
      let why = other ? blocked(store, other) : "";
      if (why)
        return why;
    }
    return spec.kind === "slider" && spec.manualHaze && store.raw("T13") > 0 ? "Set by the METAR while \u201CHaze from METAR\u201D is on" : "";
  }
  function dependsOn(spec) {
    let keys = [], s = spec;
    for (; s && s.needs && keys.indexOf(s.needs) < 0; )
      keys.push(s.needs), s = SPECS2.get(s.needs);
    return spec.kind === "slider" && (spec.manualHaze || spec.metarOnly) && keys.push("T13"), keys;
  }
  function shown(store, spec) {
    return !(spec.kind === "slider" && spec.metarOnly && !(store.raw("T13") > 0));
  }
  function labelOf(spec) {
    let name = h("span", { text: spec.label });
    return spec.experimental ? h("span", { class: "named" }, name, h("span", { class: "exp", title: "Experimental" }, icon("lab"))) : name;
  }
  function setClass(el, cls) {
    el.className !== cls && (el.className = cls);
  }
  var openRow;
  function toggleTip(row) {
    let open = !row.classList.contains("open");
    open && openRow && openRow !== row && openRow.classList.remove("open"), open ? row.classList.add("open") : row.classList.remove("open"), openRow = open ? row : void 0;
  }
  function tipPanel(text, experimental = !1) {
    let paras = text.split(`
`), heads = paras.length === 2 || experimental && paras.length === 3 ? ["In reality", "This setting", "Experimental"] : [];
    return h("div", { class: "tip" }, ...paras.map((para, i) => h(
      "div",
      { class: "tpart" },
      heads[i] ? h("div", { class: `tk${i === 2 ? " tk-exp" : ""}`, text: heads[i] }) : null,
      h("p", { text: para })
    )));
  }
  function settingRow(scope, store, spec) {
    let tip = tipPanel(spec.tip, !!spec.experimental), info = h("div", { class: "icon-btn info", title: "What it does" }, icon("info")), reset = h("div", { class: "icon-btn reset", title: "Back to the default" }, icon("reset")), why = h("div", { class: "why" }), row = h(
      "div",
      { class: "row" },
      h("div", { class: "text" }, h("div", { class: "label" }, labelOf(spec), info, reset), why)
    );
    scope.listen(info, "click", () => toggleTip(row)), scope.listen(reset, "click", () => store.set(spec.key, store.defaultOf(spec.key))), scope.add(() => {
      openRow === row && (openRow = void 0);
    });
    let refresh = [];
    if (spec.kind === "switch") {
      let on = new Value(!1);
      row.appendChild(h(
        "div",
        { class: "control switchctl" },
        switchEl(scope, on, () => store.set(spec.key, on.get() ? 0 : 1))
      )), refresh.push(() => on.set(store.raw(spec.key) > 0));
    } else {
      let s = spec, display = new Value(s.toDisplay(store.raw(s.key))), dragging = !1, bar = valueBar(scope, display, { min: s.min, max: s.max, step: s.step, format: s.format }, (d, final) => {
        dragging = !final, display.set(d), store.set(s.key, s.toRaw(d), !final);
      });
      row.appendChild(h("div", { class: "control" }, bar)), refresh.push(() => {
        if (dragging)
          return;
        let weather = s.manualHaze && store.raw("T13") > 0 ? store.fromWeather(s.key) : void 0;
        display.set(s.toDisplay(weather !== void 0 ? weather : store.raw(s.key)));
      });
    }
    refresh.push(() => {
      let changed = Math.abs(store.raw(spec.key) - store.defaultOf(spec.key)) > 1e-6, reason = blocked(store, spec);
      setClass(reset, `icon-btn reset${changed && !reason ? "" : " faded"}`), setClass(row, `row${row.classList.contains("open") ? " open" : ""}${reason ? " off" : ""}`), why.textContent !== reason && (why.textContent = reason);
      let display = shown(store, spec) ? "" : "none";
      row.style.display !== display && (row.style.display = display);
    }), row.appendChild(tip);
    let run = () => refresh.forEach((f) => f());
    return scope.add(store.state.watch(run)), [spec.key, ...dependsOn(spec)].forEach((k) => scope.add(store.key(k).watch(run))), row;
  }

  // src/hotkeys.ts
  var HOTKEY_ACTIONS = [
    {
      name: "toggle",
      label: "Mod on/off",
      default: "Ctrl+Shift+F9",
      tip: "The whole mod on or off, as the switch at the top: the sim's own shaders, to compare."
    },
    {
      name: "cloudFog",
      label: "In-cloud fog on/off",
      default: "",
      tip: "Switches the fog inside clouds (Visibility inside clouds, in the Clouds tab) off for now, and on again: for when it shows just below a cloud. Your setting stays as it is, and the fog is on again at the next start. No key until you choose one."
    },
    {
      name: "pause",
      label: "Pause on/off",
      default: "",
      developer: !0,
      tip: "Development: the sim's full pause, on and off, for measuring. In any pause the mod's METAR changes wait until the sim runs again."
    },
    {
      name: "reload",
      label: "Reload tunables.ini",
      default: "Ctrl+Shift+F10",
      tip: "Reads tunables.ini and the mod's shaders again, as the button on each tab: after editing the file by hand."
    },
    {
      name: "capture",
      label: "Capture",
      default: "Ctrl+Shift+F11",
      tip: "Saves what the mod's shaders see in this frame, with a number in the mod's log: when I ask for one with a bug report."
    },
    {
      name: "gpuTimes",
      label: "GPU times",
      default: "Ctrl+Shift+F12",
      tip: "Saves the GPU time of each draw in the next frames: when I ask for them with a performance question."
    }
  ], DEFAULT_HOTKEYS = HOTKEY_ACTIONS.filter((a) => !a.developer).reduce((all, a) => __spreadProps(__spreadValues({}, all), { [a.name]: a.default }), {}), labelOf2 = (name) => {
    var _a, _b;
    return (_b = (_a = HOTKEY_ACTIONS.find((a) => a.name === name)) == null ? void 0 : _a.label) != null ? _b : name;
  }, KEYS_ALLOWED = "F1 to F12 with any of Ctrl, Shift and Alt, or a letter or digit with Ctrl or Alt";
  function hotkeyNoteText(note, hotkeys) {
    let colon = note.indexOf(":"), kind = colon < 0 ? note : note.slice(0, colon), arg = colon < 0 ? "" : note.slice(colon + 1);
    switch (kind) {
      case "set":
        return `${labelOf2(arg)}: ${hotkeys[arg] || "no key"}.`;
      case "cleared":
        return `${labelOf2(arg)}: no key now.`;
      case "timeout":
        return "No keys came within 15 seconds: nothing changed.";
      case "unusable":
        return `${arg} can't be a hotkey. Press others: ${KEYS_ALLOWED}.`;
      case "taken":
        return `Those keys already belong to ${labelOf2(arg)}: choose others, or clear that one first.`;
      default:
        return "";
    }
  }
  function hotkeyClashes(hotkeys, others) {
    var _a;
    let same = (a, b) => a !== "" && a.replace(/\s/g, "").toLowerCase() === b.replace(/\s/g, "").toLowerCase(), lines = [];
    for (let action of HOTKEY_ACTIONS) {
      let keys = (_a = hotkeys[action.name]) != null ? _a : "";
      for (let other of others)
        same(keys, other.keys) && lines.push(`${other.addon} uses ${keys} for ${other.what} too, so the key does both. Give ${action.label} other keys here, or change that add-on's in its own tab in the ReShade overlay.`);
    }
    return lines;
  }

  // src/ui/hotkeysPage.ts
  function hotkeysPage(scope, store) {
    let live = new Value(!1), keysNow = () => store.state.get() && store.state.get().hotkeys || DEFAULT_HOTKEYS, learning = () => store.state.get() && store.state.get().learning || "", rows = h("div"), refresh = [];
    for (let action of HOTKEY_ACTIONS) {
      let info = h("div", { class: "icon-btn info", title: "What it does" }, icon("info")), keys = h("div", { class: "keys" }), changeText = new Value("Change"), change = button(
        scope,
        changeText,
        "small",
        () => store.learnHotkey(learning() === action.name ? "" : action.name),
        live
      ), clear = button(scope, "Clear", "small", () => store.setHotkey(action.name, ""), live), dflt = action.default !== "" ? button(scope, "Default", "small", () => store.setHotkey(action.name, action.default), live) : null, row = h(
        "div",
        { class: "row hotkey" },
        h("div", { class: "text" }, h("div", { class: "label" }, h("span", { text: action.label }), info)),
        h("div", { class: "hk" }, keys, h("div", { class: "btns" }, change, clear, dflt)),
        tipPanel(action.tip)
      );
      scope.listen(info, "click", () => toggleTip(row)), refresh.push(() => {
        let all = keysNow(), waiting = learning() === action.name;
        keys.textContent = waiting ? "Press the new keys ..." : all[action.name] || "none", keys.className = `keys${waiting ? " learning" : all[action.name] ? "" : " none"}`, changeText.set(waiting ? "Cancel" : "Change"), row.style.display = action.developer && !(action.name in all) ? "none" : "";
      }), rows.appendChild(row);
    }
    let note = h("div", { class: "note" }), clashes = h("div", { class: "note warn lines" }), older = h("div", { class: "note", text: "Changing the hotkeys needs the add-on of this version: install the mod again." });
    scope.add(store.state.watch((s) => {
      live.set(!!s && s.hotkeys !== void 0), refresh.forEach((f) => f());
      let n = s ? hotkeyNoteText(s.hotkeyNote || "", keysNow()) : "";
      note.textContent = n, note.style.display = n ? "" : "none";
      let c = s ? hotkeyClashes(keysNow(), s.otherHotkeys || []).join(`
`) : "";
      clashes.textContent = c, clashes.style.display = c ? "" : "none", older.style.display = s && s.hotkeys === void 0 ? "" : "none";
    }));
    let toggleKey = h("div", { class: "big" });
    scope.add(store.state.watch(() => {
      toggleKey.textContent = keysNow().toggle || "No key";
    }));
    let hero = h("div", { class: "tiles" }, h(
      "div",
      { class: "tile aurora wide" },
      tileLabel("keys", "Keys in the Sim"),
      toggleKey,
      h("div", { class: "bigsub", text: "The whole mod on or off, to compare with the sim's own" }),
      h("p", { class: "tp", text: `Tap Change, then press the new keys in the sim within ${15} seconds: ${KEYS_ALLOWED}. The keys work while the sim's window is in front.` })
    ));
    return h("div", null, hero, section("Your Keys", "keys", rows, note, clashes, older));
  }

  // src/ui/model.ts
  var STATE_RETRY_MS = 3e3, SEND_EVERY_MS = 150, SETTLE_MS = 1500, REFRESH_MS = 1e3, Store = class _Store {
    constructor(host) {
      this.host = host;
      this.state = new Value(void 0);
      this.panel = new Value({ width: 0, height: 0, vertical: !0, size: 0 });
      this.metar = new Value("");
      this.link = new Value("");
      /** Changes made here the add-on hasn't confirmed yet: the settings show these. */
      this.pending = /* @__PURE__ */ new Map();
      /** Each setting's value as a Value of its own: a change redraws its row, not the page. */
      this.keys = /* @__PURE__ */ new Map();
      this.timers = /* @__PURE__ */ new Map();
      this.drops = [];
      this.askedAt = Date.now();
      /** When the app started (the add-on not answering for a while after it: Home's Add-on tile says so). */
      this.startedAt = Date.now();
      /** Loads preset `name`: the add-on writes its values into tunables.ini and reloads. Unless `discard`, only while
       * the settings are a preset's (the add-on checks: settings no preset has aren't replaced unasked). The settings it
       * lacks stay as they are, or with `fill` are first added to it: Default's values or the current ones. */
      // ---- Community Presets
      /** Grows with each preset shared from here: the Community Presets card loads again. */
      this.shared = new Value(0);
      this.drops.push(host.onState((s) => this.accept(s))), this.drops.push(host.onPanel((p) => {
        this.panel.set(p), this.state.get() !== void 0 && Date.now() - this.askedAt > REFRESH_MS && (this.askedAt = Date.now(), host.send({ get: !0 }));
      })), this.drops.push(host.onMetar((m) => this.metar.set(m))), this.drops.push(host.onLinkStatus((l) => this.link.set(l))), host.send({ get: !0 });
      let retry = setInterval(() => {
        this.state.get() === void 0 && host.send({ get: !0 });
      }, STATE_RETRY_MS);
      this.drops.push(() => clearInterval(retry));
    }
    /** The add-on's state: a value set here stays until the state has it (or it settled); then each setting's Value. */
    accept(s) {
      let now = Date.now();
      this.pending.forEach((p, key) => {
        let v = _Store.valueIn(s, key);
        (v !== void 0 && Math.abs(v - p.value) <= 1e-6 * Math.max(1, Math.abs(p.value)) || now - p.at > SETTLE_MS) && this.pending.delete(key);
      }), this.state.set(this.pending.size > 0 && s.presetSaved ? __spreadProps(__spreadValues({}, s), { presetSaved: !1 }) : s), this.keys.forEach((v, key) => v.set(this.raw(key)));
    }
    static valueIn(s, key) {
      let list = s && (key[0] === "C" ? s.C : key[0] === "T" ? s.T : void 0), v = list ? list[parseInt(key.slice(1), 10)] : void 0;
      return typeof v == "number" ? v : void 0;
    }
    /** A setting's value (raw), as a Value that changes with it: from here at once, from the add-on when it's not
     * one set here a moment ago. */
    key(key) {
      let v = this.keys.get(key);
      return v || (v = new Value(this.raw(key)), this.keys.set(key, v)), v;
    }
    dispose() {
      this.drops.forEach((d) => d()), this.timers.forEach((t) => clearTimeout(t));
    }
    get connected() {
      return this.state.get() !== void 0;
    }
    /** A setting's raw value (T3, C16, ...): the one just set here, else the add-on's, else its default. */
    raw(key) {
      let p = this.pending.get(key);
      if (p)
        return p.value;
      let v = _Store.valueIn(this.state.get(), key);
      return v !== void 0 ? v : this.defaultOf(key);
    }
    defaultOf(key) {
      return DEFAULTS[key] !== void 0 ? DEFAULTS[key] : 0;
    }
    /** What the weather makes of a setting the haze comes from (TE), if it does. */
    fromWeather(key) {
      let s = this.state.get();
      if (!s || !s.TE || key[0] !== "T")
        return;
      let v = s.TE[parseInt(key.slice(1), 10)];
      return typeof v == "number" ? v : void 0;
    }
    /** The settings that differ from the shipping defaults, as "C16 = 2 (0.5)" (the default in brackets). */
    changedFromDefaults() {
      return Object.keys(DEFAULTS).filter((k) => Math.abs(this.raw(k) - DEFAULTS[k]) > 1e-6).map((k) => `${k} = ${+this.raw(k).toPrecision(6)} (${DEFAULTS[k]})`);
    }
    /** Sets a setting: on screen now, to the add-on now or (`soon`, while dragging) within SEND_EVERY_MS. */
    set(key, value, soon = !1) {
      let raw = Math.round(value * 1e4) / 1e4;
      this.pending.set(key, { value: raw, at: Date.now() }), this.key(key).set(raw);
      let s = this.state.get();
      s && s.presetSaved !== !1 && this.state.set(__spreadProps(__spreadValues({}, s), { presetSaved: !1 }));
      let send = () => {
        this.timers.delete(key);
        let p = this.pending.get(key);
        this.host.send({ set: { [key]: p ? p.value : raw } });
      };
      if (soon)
        this.timers.has(key) || this.timers.set(key, setTimeout(send, SEND_EVERY_MS));
      else {
        let t = this.timers.get(key);
        t !== void 0 && clearTimeout(t), send();
      }
    }
    /** The settings back to the shipping defaults (those that differ), in one message. */
    reset(keys) {
      let values = {};
      for (let key of keys)
        DEFAULTS[key] !== void 0 && Math.abs(this.raw(key) - DEFAULTS[key]) > 1e-6 && (values[key] = DEFAULTS[key]);
      this.setMany(values);
    }
    /** Several settings at once, in one message (a reset; tools/shots.py through the developers' hook). */
    setMany(values) {
      let set = {};
      for (let key of Object.keys(values)) {
        let raw = Math.round(values[key] * 1e4) / 1e4;
        this.pending.set(key, { value: raw, at: Date.now() }), this.key(key).set(raw), set[key] = raw;
      }
      if (Object.keys(set).length > 0) {
        let s = this.state.get();
        s && s.presetSaved !== !1 && this.state.set(__spreadProps(__spreadValues({}, s), { presetSaved: !1 })), this.host.send({ set });
      }
    }
    /** The changes a drag hasn't sent yet, now (before a save or a load). */
    flush() {
      let keys = Array.from(this.timers.keys());
      if (this.timers.forEach((t) => clearTimeout(t)), this.timers.clear(), keys.length > 0) {
        let set = {};
        keys.forEach((k) => {
          set[k] = this.raw(k);
        }), this.host.send({ set });
      }
    }
    /** Changes made here the add-on hasn't confirmed yet (its presetSaved doesn't know them). */
    get unconfirmed() {
      return this.pending.size > 0 || this.timers.size > 0;
    }
    /** As Ctrl+Shift+F10: the add-on saves pending changes, then reloads tunables.ini and its shaders. */
    reload() {
      this.flush(), this.host.send({ reload: !0 });
    }
    /** The add-on opens a file dialog over the sim (the tablet can't open files) and adds the file chosen as a new
     * preset. */
    importPreset() {
      this.host.send({ importPreset: !0 });
    }
    /** The add-on takes the next keys pressed in the sim as the action's hotkey ("": it stops waiting). */
    learnHotkey(name) {
      let s = this.state.get();
      s && this.state.set(__spreadProps(__spreadValues({}, s), { learning: name })), this.host.send({ learnHotkey: name });
    }
    /** The action's hotkey as text ("Ctrl+Shift+F9"; "" for none). */
    setHotkey(name, keys) {
      this.host.send({ setHotkey: { [name]: keys } });
    }
    /** The in-cloud fog off for now, or on again (as its hotkey). */
    setCloudFogOff(off) {
      let s = this.state.get();
      s && this.state.set(__spreadProps(__spreadValues({}, s), { cloudFogOff: off })), this.host.send({ cloudFogOff: off });
    }
    setEnabled(on) {
      this.host.send({ enabled: on });
      let s = this.state.get();
      s && this.state.set(__spreadProps(__spreadValues({}, s), { enabled: on }));
    }
    // ---- presets
    get preset() {
      let s = this.state.get();
      return s && s.preset || "";
    }
    get presetSaved() {
      let s = this.state.get();
      return !s || s.presetSaved !== !1;
    }
    /** Whether the changes can be saved into the preset they were made to (not Default, not none). */
    get canSaveInPlace() {
      return this.preset !== "" && !sameName(this.preset, PRESET_DEFAULT);
    }
    saveInPlace() {
      this.canSaveInPlace && (this.flush(), this.host.send({ savePreset: this.preset }));
    }
    /** Saves the settings as preset `name` (replacing one of that name). */
    saveAs(name) {
      this.flush(), this.host.send({ savePreset: name });
    }
    /** The changes undone: the preset loaded again as it was saved. */
    undo() {
      this.preset !== "" && this.load(this.preset, !0);
    }
    /** The add-on can export and add shared presets (it sends presetExport, null or not). */
    get hasCommunity() {
      let s = this.state.get();
      return !!s && s.presetExport !== void 0;
    }
    /** Asks the add-on for preset `name`'s look, to share: the state's presetExport answers (its n grows). */
    exportPreset(name) {
      this.host.send({ exportPreset: name });
    }
    /** A shared preset added as a new preset of the user's (named `name`, or with " (2)" ...: none replaced). */
    addShared(name, values) {
      this.host.send({ addPreset: { name, values } });
    }
    load(name, discard, fill) {
      this.flush(), this.pending.clear(), this.host.send(__spreadValues(__spreadValues({ loadPreset: name }, discard ? { discard: !0 } : {}), fill ? { fill } : {}));
    }
    remove(name) {
      this.host.send({ deletePreset: name });
    }
  };

  // src/ui/about.ts
  var SUPPORT = {
    coffee: "https://buymeacoffee.com/tomwhoca",
    paypal: "https://www.paypal.com/donate/?hosted_button_id=CHZN2J8XPLNJU"
  }, ABOUT_TEXT = [
    "AtmosphereMod aims to bring you a more realistic experience in MSFS 2024 by improving the sim's atmospheric rendering. It's an experimental project that I develop in my free time, made possible by the community's engagement and support.",
    "If you enjoy it, a small donation helps me keep improving it, and it's much appreciated. Thank you!"
  ];
  function aboutTile(scope, openUrl) {
    let coffee = button(scope, "Buy me a coffee", "primary", () => openUrl(SUPPORT.coffee));
    coffee.insertBefore(icon("coffee"), coffee.firstChild);
    let paypal = button(scope, "PayPal", "", () => openUrl(SUPPORT.paypal));
    return paypal.insertBefore(icon("heart"), paypal.firstChild), h(
      "div",
      { class: "tile sun wide" },
      tileLabel("heart", "About This Mod"),
      ...ABOUT_TEXT.map((text) => h("p", { class: "about", text })),
      h("div", { class: "actions" }, coffee, paypal)
    );
  }

  // src/ui/metar.ts
  var CATEGORIES = ["LIFR", "IFR", "MVFR", "VFR"];
  function flightCategory(d) {
    let miles = d.visibilityM === void 0 ? void 0 : d.visibilityM / 1609.344, ceil = d.ceilingFt;
    if (miles === void 0 && ceil === void 0 && d.layers.length === 0 && !d.sky)
      return;
    let below = (ft, mi) => ceil !== void 0 && ceil < ft || miles !== void 0 && miles < mi;
    return below(500, 1) ? "LIFR" : below(1e3, 3) ? "IFR" : ceil !== void 0 && ceil <= 3e3 || miles !== void 0 && miles <= 5 ? "MVFR" : miles === void 0 ? void 0 : "VFR";
  }
  function categoryPosition(d) {
    let cat = flightCategory(d);
    if (!cat)
      return;
    let place = (x, limits) => {
      for (let i = 1; i < limits.length; i++)
        if (x < limits[i])
          return 25 * (i - 1 + Math.max(0, x - limits[i - 1]) / (limits[i] - limits[i - 1]));
      return 100;
    }, miles = d.visibilityM === void 0 ? void 0 : d.visibilityM / 1609.344, byVis = miles === void 0 ? 100 : place(miles, [0, 1, 3, 5, 1e4 / 1609.344]), byCeil = d.ceilingFt === void 0 ? 100 : place(d.ceilingFt, [0, 500, 1e3, 3e3, 5e3]), low = 25 * CATEGORIES.indexOf(cat);
    return Math.min(Math.max(Math.min(byVis, byCeil), low), low + (cat === "VFR" ? 25 : 24.9));
  }
  function hazeReading(line) {
    let m = /^\s*([A-Z0-9]{3,4})?(?:\s*\(\+(\d+)\))?\s*:\s*(.+)$/.exec(line || "");
    if (!m)
      return;
    let parts = m[3].split(/,\s*/), vis = parts.map((p) => /^visibility\s+(.+)$/.exec(p)).filter((x) => x)[0], hum = parts.map((p) => /^humidity\s+(.+)$/.exec(p)).filter((x) => x)[0];
    return {
      kind: parts[0],
      visibility: vis ? vis[1] : void 0,
      humidity: hum ? hum[1] : void 0,
      stations: 1 + (m[2] ? parseInt(m[2], 10) : 0)
    };
  }
  var COVER = { FEW: "few", SCT: "scattered", BKN: "broken", OVC: "overcast" }, INTENSITY = { "-": "light", "+": "heavy" }, DESCRIPTOR = {
    MI: "shallow",
    PR: "partial",
    BC: "patches of",
    DR: "low drifting",
    BL: "blowing",
    SH: "",
    TS: "",
    FZ: "freezing"
  }, PHENOMENON = {
    DZ: "drizzle",
    RA: "rain",
    SN: "snow",
    SG: "snow grains",
    IC: "ice crystals",
    PL: "ice pellets",
    GR: "hail",
    GS: "small hail",
    UP: "precipitation",
    BR: "mist",
    FG: "fog",
    FU: "smoke",
    VA: "volcanic ash",
    DU: "dust",
    SA: "sand",
    HZ: "haze",
    PY: "spray",
    PO: "dust whirls",
    SQ: "squalls",
    FC: "funnel cloud",
    SS: "sandstorm",
    DS: "duststorm"
  }, SKY = { NSC: "no significant cloud", NCD: "no cloud detected", CLR: "clear", SKC: "clear" }, WEATHER2 = new RegExp(`^(-|\\+|VC)?(${Object.keys(DESCRIPTOR).join("|")})?((?:${Object.keys(PHENOMENON).join("|")})*)$`), ordinal = (n) => `${n}${n % 10 === 1 && n !== 11 ? "st" : n % 10 === 2 && n !== 12 ? "nd" : n % 10 === 3 && n !== 13 ? "rd" : "th"}`, feet = (n) => `${String(Math.round(n)).replace(/\B(?=(\d{3})+(?!\d))/g, ",")} ft`, temp = (t) => t[0] === "M" ? -parseInt(t.slice(1), 10) : parseInt(t, 10);
  function weatherWords(token) {
    let m = WEATHER2.exec(token);
    if (!m || !m[2] && !m[3])
      return;
    let things = (m[3].match(/../g) || []).map((p) => PHENOMENON[p]).join(" and "), what = m[2] === "SH" ? things ? `${things} showers` : "showers" : m[2] === "TS" ? things ? `thunderstorm with ${things}` : "thunderstorm" : m[2] ? `${DESCRIPTOR[m[2]]} ${things}`.trim() : things;
    return m[1] === "VC" ? `${what} nearby` : m[1] ? `${INTENSITY[m[1]]} ${what}` : what;
  }
  function decode(metar) {
    let out = { weather: [], layers: [] }, tokens = metar.trim().split(/\s+/), i = 0;
    for ((tokens[i] === "METAR" || tokens[i] === "SPECI") && i++, /^[A-Z][A-Z0-9]{3}$/.test(tokens[i] || "") && (out.station = tokens[i++]); i < tokens.length; i++) {
      let t = tokens[i], m;
      if (t === "RMK" || t === "NOSIG" || t === "BECMG" || t === "TEMPO")
        break;
      if (m = /^(\d{2})(\d{2})(\d{2})Z$/.exec(t))
        out.time = `${ordinal(parseInt(m[1], 10))}, ${m[2]}:${m[3]} UTC`;
      else if (t === "AUTO")
        out.auto = !0;
      else if (m = /^(VRB|\d{3})(\d{2,3})(?:G(\d{2,3}))?(KT|MPS)$/.exec(t)) {
        let unit = m[4] === "KT" ? "kt" : "m/s", speed = parseInt(m[2], 10);
        out.wind = speed === 0 ? "calm" : `${m[1] === "VRB" ? "variable" : `${m[1]}\xB0`} ${speed} ${unit}${m[3] ? `, gusts ${parseInt(m[3], 10)} ${unit}` : ""}`;
      } else if ((m = /^(\d{3})V(\d{3})$/.exec(t)) && out.wind)
        out.wind += ` (varying ${m[1]}-${m[2]}\xB0)`;
      else if (t === "CAVOK")
        out.visibility = "10 km or more", out.visibilityM = 1e4, out.sky = "no cloud below 5,000 ft";
      else if ((m = /^(\d{4})(NDV)?$/.exec(t)) && out.visibility === void 0) {
        let n = parseInt(m[1], 10);
        out.visibility = n >= 9999 ? "10 km or more" : n >= 5e3 ? `${n / 1e3} km` : `${n} m`, out.visibilityM = n >= 9999 ? 1e4 : n;
      } else if ((m = /^(M)?(\d+)?(?:(\d)\/(\d))?SM$/.exec(t)) && out.visibility === void 0) {
        let whole = m[2] ? parseInt(m[2], 10) : 0, prev = /^\d+$/.test(tokens[i - 1] || "") ? parseInt(tokens[i - 1], 10) : 0, miles = whole + prev + (m[3] ? parseInt(m[3], 10) / parseInt(m[4], 10) : 0);
        out.visibility = `${m[1] ? "less than " : ""}${miles} mi${miles >= 10 ? " or more" : ""}`, out.visibilityM = miles * 1609.344 * (m[1] ? 0.99 : 1);
      } else {
        if (/^\d$/.test(t) && /SM$/.test(tokens[i + 1] || ""))
          continue;
        if (/^R\d{2}/.test(t))
          continue;
        if (m = /^(FEW|SCT|BKN|OVC)(\d{3}|\/\/\/)(CB|TCU|\/\/\/)?$/.exec(t)) {
          if (m[2] !== "///") {
            let ft = parseInt(m[2], 10) * 100;
            out.layers.push({ cover: COVER[m[1]], feet: ft, type: m[3] && m[3] !== "///" ? m[3] : void 0 }), (m[1] === "BKN" || m[1] === "OVC") && (out.ceilingFt === void 0 || ft < out.ceilingFt) && (out.ceilingFt = ft);
          }
        } else if (m = /^VV(\d{3})$/.exec(t))
          out.sky = `sky obscured, vertical visibility ${feet(parseInt(m[1], 10) * 100)}`, out.ceilingFt = Math.min(out.ceilingFt === void 0 ? 1 / 0 : out.ceilingFt, parseInt(m[1], 10) * 100);
        else if (SKY[t])
          out.sky = SKY[t];
        else if (m = /^(M?\d{2})\/(M?\d{2})?$/.exec(t))
          out.temperature = `${temp(m[1])} \xB0C${m[2] ? `, dew point ${temp(m[2])} \xB0C` : ""}`;
        else if (m = /^Q(\d{4})$/.exec(t))
          out.pressure = `${parseInt(m[1], 10)} hPa`;
        else if (m = /^A(\d{4})$/.exec(t))
          out.pressure = `${(parseInt(m[1], 10) / 100).toFixed(2)} inHg`;
        else {
          let w = weatherWords(t);
          w && out.weather.push(w);
        }
      }
    }
    return out;
  }
  function layersText(d) {
    return d.layers.length === 0 ? d.sky || "" : d.layers.map((l) => `${l.cover} ${feet(l.feet)}${l.type ? ` (${l.type})` : ""}`).join(", ");
  }

  // src/ui/update.ts
  var LATEST = "https://api.github.com/repos/tomwhoca/AtmosphereMod/releases/latest", RELEASE_PAGE = "https://github.com/tomwhoca/AtmosphereMod/releases/latest", TROUBLESHOOTING = "https://github.com/tomwhoca/AtmosphereMod#the-efb-app-says-no-answer", NEW_ISSUE = "https://github.com/tomwhoca/AtmosphereMod/issues/new";
  function bugReportUrl(info) {
    let body = [
      "### What happened",
      "",
      "",
      "### What you expected",
      "",
      "",
      "### How to see it",
      "<!-- Where and when (airport, time of day), the weather (live, historical or a preset), the preset or settings you use, and a screenshot if you can. -->",
      "",
      "",
      "---",
      `EFB app ${info.app} \xB7 add-on ${info.addon || "not connected"}${info.modOn === void 0 ? "" : ` \xB7 the mod ${info.modOn ? "on" : "off"}`}`
    ].join(`
`);
    return `${NEW_ISSUE}?body=${encodeURIComponent(body)}`;
  }
  var KEY = "atmo-ui-latest", DAY_MS = 24 * 3600 * 1e3, TIMEOUT_MS2 = 1e4;
  function parseVersion(text) {
    let m = /^v?\.?(\d+)\.(\d+)\.(\d+)/.exec((text || "").trim());
    return m ? [parseInt(m[1], 10), parseInt(m[2], 10), parseInt(m[3], 10)] : void 0;
  }
  function newer(latest, current) {
    let a = parseVersion(latest), b = parseVersion(current);
    if (!a || !b)
      return !1;
    for (let i = 0; i < 3; i++)
      if (a[i] !== b[i])
        return a[i] > b[i];
    return !1;
  }
  function latestRelease(host) {
    let out = new Value(void 0), kept;
    try {
      kept = JSON.parse(host.load(KEY) || "null") || void 0;
    } catch (e) {
      kept = void 0;
    }
    if (kept && typeof kept.tag == "string" && out.set(kept.tag), kept && Date.now() - kept.at < DAY_MS)
      return out;
    let timeout = new Promise((resolve) => setTimeout(() => resolve(void 0), TIMEOUT_MS2)), ask = fetch(LATEST, { headers: { Accept: "application/vnd.github+json" } }).then((r) => r.ok ? r.json() : void 0).then((j) => j && typeof j.tag_name == "string" ? j.tag_name : void 0).catch(() => {
    });
    return Promise.race([ask, timeout]).then((tag) => {
      tag && (host.save(KEY, JSON.stringify({ at: Date.now(), tag })), out.set(tag));
    }), out;
  }

  // src/ui/pages.ts
  var ADDON_WAIT_MS = 2e4, METAR_SOURCE = "the sim";
  function overviewPage(scope, store, go, latest) {
    let wxWhere = h("span", { class: "right" }), wxBig = h("div", { class: "big" }), wxSub = h("div", { class: "bigsub" }), cloudsV = h("div", { class: "lay" }), cloudsHow = h("div", { class: "how" }), clouds = h(
      "div",
      { class: "tline" },
      h("span", { class: "k", text: "Clouds" }),
      h("div", { class: "v" }, cloudsV, cloudsHow)
    ), wxStats = h("div", { class: "stats" }), lit = h("div", { class: "lit" }), segs = CATEGORIES.map((c) => h(
      "div",
      { class: `seg ${c.toLowerCase()}` },
      h("div", { class: "seglabel" }, h("span", { text: c }))
    )), scale = h(
      "div",
      { class: "fc" },
      h("div", { class: "fc-title", text: "Flight category, from the METAR" }),
      h("div", { class: "fcbar" }, h("div", { class: "base" }), lit),
      h("div", { class: "segs" }, ...segs)
    ), raw = h("div", { class: "traw" }), wxTile = h(
      "div",
      { class: "tile sky wide" },
      h("div", { class: "tlabel" }, icon("sky"), h("span", { text: "Weather Now" }), wxWhere),
      wxBig,
      wxSub,
      clouds,
      wxStats,
      scale,
      raw
    ), fill = () => {
      let m = store.metar.get(), d = m && /^(METAR|SPECI)?\s*[A-Z]/.test(m) ? decode(m) : void 0, drawn = depiction(store, d);
      if (wxWhere.textContent = d ? [d.station, d.time, d.auto ? "automatic" : ""].filter((x) => x).join(" \xB7 ") : "", wxBig.textContent = drawn.big, wxSub.textContent = drawn.sub, cloudsV.textContent = d ? layersText(d) || "None reported" : "", cloudsHow.textContent = drawn.clouds, clouds.style.display = d || drawn.clouds ? "" : "none", wxStats.innerHTML = "", d) {
        let stat = (k, v) => {
          v && wxStats.appendChild(h("div", { class: "stat" }, h("div", { class: "k", text: k }), h("div", { class: "v", text: v })));
        };
        stat("Wind", d.wind), stat("Temperature", d.temperature), stat("Pressure", d.pressure), stat("Weather", d.weather.join(", "));
      }
      let cat = d ? flightCategory(d) : void 0, at = d ? categoryPosition(d) : void 0;
      segs.forEach((el, i) => {
        el.className = `seg ${CATEGORIES[i].toLowerCase()}${CATEGORIES[i] === cat ? " on" : ""}`;
      }), lit.style.width = `${(at === void 0 ? 0 : at).toFixed(1)}%`, scale.style.display = cat ? "" : "none", raw.textContent = m || "", raw.style.display = m ? "" : "none";
    };
    scope.add(store.metar.watch(fill)), scope.add(store.state.watch(fill));
    let addonBig = h("div", { class: "big" }), addonSub = h("div", { class: "bigsub" }), updateText = h("span"), update = h("div", { class: "tlink", title: "The release on GitHub" }, updateText, icon("out"));
    scope.listen(update, "click", () => store.host.openUrl(RELEASE_PAGE));
    let help = button(scope, "Troubleshooting", "primary trail", () => store.host.openUrl(TROUBLESHOOTING));
    help.appendChild(icon("out"));
    let helpRow = h("div", { class: "actions" }, help), addonTile = h(
      "div",
      { class: "tile aurora" },
      h("div", { class: "tlabel" }, icon("tools"), h("span", { text: "Add-on" })),
      addonBig,
      addonSub,
      update,
      helpRow
    ), lateTimer;
    scope.add(() => lateTimer && clearTimeout(lateTimer));
    let showConn = () => {
      let s = store.state.get(), waited = Date.now() - store.startedAt, late = !s && waited >= ADDON_WAIT_MS;
      !s && !late && !lateTimer && (lateTimer = setTimeout(() => {
        lateTimer = void 0, showConn();
      }, ADDON_WAIT_MS - waited + 50)), addonTile.className = `tile ${s ? "aurora" : late ? "storm" : "sun"}`, addonBig.textContent = s ? "Connected" : late ? "No answer" : "Waiting", addonSub.textContent = s ? s.version ? `Version ${s.version}` : "In the sim" : late ? "The add-on in the sim isn't answering: most often ReShade didn't load it." : "for the add-on in the sim ...", helpRow.style.display = late ? "" : "none";
      let tag = latest.get(), ahead = !!s && newer(tag, s.version);
      updateText.textContent = ahead ? `Version ${(tag || "").replace(/^v\.?/, "")} is out` : "", update.style.display = ahead ? "" : "none";
    };
    scope.add(store.state.watch(showConn)), scope.add(latest.watch(showConn));
    let live = h("span", { class: "live" }), linkBig = h("span"), linkSub = h("div", { class: "bigsub" }), linkTile = h(
      "div",
      { class: "tile dusk", title: "The METAR link: the sim's weather reports to the add-on" },
      h("div", { class: "tlabel" }, icon("link"), h("span", { text: "METAR Link" })),
      h("div", { class: "big", style: "display: flex; align-items: center" }, live, linkBig),
      linkSub
    );
    scope.add(store.link.watch((l) => {
      let polling = /^running/.test(l) && !/failed/.test(l), failed = /failed: (.*)$/.exec(l) || /^(CommBus unavailable.*)$/.exec(l);
      linkTile.className = `tile ${polling ? "dusk" : failed ? "storm" : "sun"}`, live.style.display = polling ? "" : "none", linkBig.textContent = polling ? "Live" : failed ? "Failed" : "Not started", linkSub.textContent = polling ? `Pulling METARs from ${METAR_SOURCE}` : failed ? /^CommBus/.test(failed[1]) ? failed[1] : `Last poll: ${failed[1]}` : l || "";
    }));
    let chips = h("div", { class: "chips" }), more = h("div", { class: "chip ghost", title: "All your presets" });
    scope.listen(more, "click", () => go("presets"));
    let manage = h("div", { class: "chip ghost" }, icon("presets"), h("span", { text: "Manage presets" }));
    scope.listen(manage, "click", () => go("presets"));
    let shared = h("div", { class: "chip ghost" }, icon("globe"), h("span", { text: "Community Presets" }));
    scope.listen(shared, "click", () => go("presets", "community"));
    let presetEls = [], fit = () => {
      if (presetEls.forEach((el) => {
        el.style.display = "";
      }), more.style.display = "none", !chips.offsetParent)
        return !1;
      let rows = () => {
        let tops = [];
        for (let i = 0; i < chips.children.length; i++) {
          let el = chips.children[i];
          el.style.display !== "none" && !tops.some((y) => Math.abs(y - el.offsetTop) < 4) && tops.push(el.offsetTop);
        }
        return tops.length;
      }, hidden = 0;
      for (let i = presetEls.length - 1; i >= 0 && rows() > 2; i--)
        /\bon\b/.test(presetEls[i].className) || (presetEls[i].style.display = "none", hidden++, more.textContent = `${hidden} more`, more.style.display = "");
      return !0;
    }, fitTimer;
    scope.add(() => fitTimer && clearTimeout(fitTimer));
    let fitSoon = (tries = 20) => {
      fitTimer && clearTimeout(fitTimer), fitTimer = setTimeout(() => {
        fitTimer = void 0, !fit() && tries > 0 && fitSoon(tries - 1);
      }, tries === 20 ? 0 : 100);
    }, shownKey = "";
    scope.add(store.state.watch(() => {
      let s = store.state.get(), names = s && s.presets || [], key = JSON.stringify([names, store.preset, store.presetSaved, store.unconfirmed, s && s.presetsMissing]);
      key !== shownKey && (shownKey = key, chips.innerHTML = "", presetEls = names.map((name) => {
        let current = sameName(name, store.preset), chip = h("div", { class: `chip${current ? " on" : ""}`, text: name }), armed = !1;
        return scope.listen(chip, "click", () => {
          if (current)
            return;
          let st = store.state.get();
          if (st && st.presetsMissing && (st.presetsMissing[name] || []).length > 0) {
            go("presets");
            return;
          }
          if ((!store.presetSaved || store.unconfirmed) && !armed) {
            armed = !0, chip.className = "chip armed", chip.textContent = "Discard changes? Tap again", fitSoon();
            return;
          }
          store.load(name, !store.presetSaved || store.unconfirmed);
        }), chips.appendChild(chip), chip;
      }), chips.appendChild(more), chips.appendChild(manage), chips.appendChild(shared), fitSoon());
    })), scope.add(store.panel.watch(() => fitSoon()));
    let presetTile = h(
      "div",
      { class: "tile glow wide" },
      h(
        "div",
        { class: "tlabel" },
        icon("presets"),
        h("span", { text: "Presets" }),
        h("span", { class: "right", text: "Tap one to load it" })
      ),
      chips
    ), about = aboutTile(scope, (url) => store.host.openUrl(url));
    return h(
      "div",
      null,
      fogNotice(scope, store),
      h("div", { class: "tiles" }, wxTile, addonTile, linkTile, presetTile, about)
    );
  }
  function depiction(store, d) {
    let s = store.state.get(), reported = d ? d.visibility || "Visibility not given" : "No METAR yet";
    if (!d && !s)
      return { big: reported, sub: "The link polls the sim's weather every minute.", clouds: "" };
    let sims = (why) => ({
      big: reported,
      sub: `Reported visibility, in the sim's own haze: ${why}`,
      clouds: `The sim's own clouds: ${why}`
    });
    if (!s)
      return { big: reported, sub: "Reported visibility", clouds: "" };
    if (!s.enabled)
      return sims("the mod is off.");
    let radius = specValue("C21", store.raw("C21")), clouds = store.raw("C20") > 0 ? `Anchored to the reported layers near stations${radius ? `, within ${radius}` : ""} (live weather only).` : `The sim's own layers${store.raw("C0") > 0 ? ", in the mod's lighting" : ""}.`;
    if (!(store.raw("T0") > 0))
      return { big: reported, sub: "Reported visibility, in the sim's own haze: Mod Atmosphere is off.", clouds };
    if (!(store.raw("T13") > 0))
      return { big: reported, sub: "Reported visibility; the haze is your manual settings, not from the METAR.", clouds };
    let r = hazeReading(s.weather);
    if (!r || !r.visibility)
      return { big: reported, sub: "Reported visibility; the haze follows the METAR once the add-on has one.", clouds };
    let from = r.stations > 1 ? `from ${r.stations} stations' METARs` : "from the METAR", haze = `${r.kind}${r.humidity ? `, humidity ${r.humidity}` : ""}, ${from}`, hazeKm = parseFloat(r.visibility.replace(/[^0-9.]/g, "")), given = !!d && !!d.visibility;
    return (!given || /or more/.test(d.visibility || "")) && (!given || hazeKm >= 10) ? {
      big: r.visibility,
      sub: `Visibility in ${haze}${given ? ` (reported: ${d.visibility})` : ""}`,
      clouds
    } : { big: reported, sub: `Reported visibility \xB7 ${haze}`, clouds };
  }
  function specValue(key, raw) {
    for (let tab of TABS)
      for (let spec of tab.settings)
        if (spec.key === key && spec.kind === "slider")
          return spec.format(spec.toDisplay(raw));
    return "";
  }
  function settingsPage(scope, store, tabs, fog = !1) {
    let page = h("div");
    fog && page.appendChild(fogNotice(scope, store));
    for (let tab of tabs) {
      if (!tab.name && tab.settings.length === 1 && tab.settings[0].kind === "switch") {
        page.appendChild(h("div", { class: "tiles" }, masterTile(scope, store, tab.settings[0])));
        continue;
      }
      page.appendChild(section(
        tab.name,
        SECTION_ICON[tab.name] || "tools",
        ...tab.settings.map((s) => settingRow(scope, store, s))
      ));
    }
    let keys = tabs.reduce((all, t) => all.concat(t.settings.map((s) => s.key)), []), live = new Value(!1);
    return scope.add(store.state.watch((s) => live.set(!!s))), page.appendChild(h(
      "div",
      { class: "actions end" },
      twoTaps(
        scope,
        "Reset this page",
        "This page to the defaults? Tap again",
        "",
        () => store.reset(keys),
        () => !0,
        live
      )
    )), page;
  }
  function fogNotice(scope, store) {
    let text = h("span"), el = h("div", { class: "notice" }, text, button(scope, "Switch it on", "small", () => store.setCloudFogOff(!1)));
    return scope.add(store.state.watch((s) => {
      let key = s && s.hotkeys ? s.hotkeys.cloudFog : "";
      text.textContent = `The fog inside clouds is off for now${key ? ` (${key})` : ""}.`, el.style.display = s && s.cloudFogOff ? "" : "none";
    })), el;
  }
  var SECTION_ICON = {
    Haze: "haze",
    "Manual Haze": "sliders",
    Colours: "palette",
    Sunlight: "sun",
    Shape: "clouds",
    Weather: "rain"
  };
  function masterTile(scope, store, spec) {
    let sky = spec.key === "T0", on = new Value(!1), big = h("div", { class: "big" }), sub = h("div", { class: "bigsub" }), tip = h("div", { class: "ttip", style: "display: none" }, ...spec.tip.split(`
`).map((p) => h("p", { text: p }))), info = h("span", { class: "tinfo", title: "What it does" }, icon("info"));
    scope.listen(info, "click", () => {
      tip.style.display = tip.style.display === "none" ? "" : "none";
    });
    let show = () => {
      let s = store.state.get(), v = store.raw(spec.key) > 0;
      on.set(v), big.textContent = v ? "On" : "Off", sub.textContent = s ? s.enabled ? sky ? v ? store.raw("T13") > 0 ? "Haze from the METARs, and real-world sky colours." : "Your own haze settings, and real-world sky colours." : "The sim's own haze and sky." : v ? "The mod's cloud light, solidity, types and bases." : "The sim's own cloud light and shape." : "The whole mod is off: its switch is at the top." : "Waiting for the add-on ...";
    };
    return scope.add(store.state.watch(show)), scope.add(store.key(spec.key).watch(show)), h(
      "div",
      { class: `tile wide ${sky ? "sun" : "dusk"}` },
      tileLabel(sky ? "sky" : "clouds", spec.label, info),
      h("div", { class: "tmain" }, big, switchEl(scope, on, () => store.set(spec.key, on.get() ? 0 : 1))),
      sub,
      tip
    );
  }
  var SKY_TABS = () => TABS.slice(0, 4), CLOUD_TABS = () => TABS.slice(4);

  // src/ui/presetsPage.ts
  var ARMED_MS = 4e3, SEARCH_WAIT_MS = 700, COMPATIBLE = "compatible", ALL_VERSIONS = "all", SORT_PHRASE = { new: "Newest first", added: "Most added first", name: "A to Z" };
  function presetsPage(scope, store, focusName, community, share, jump) {
    let presets = () => store.state.get() && store.state.get().presets || [], missingOf = (name2) => {
      let s = store.state.get();
      return s && s.presetsMissing && s.presetsMissing[name2] || [];
    }, unsaved = () => !store.presetSaved || store.unconfirmed, live = new Value(!1), older = h("div", { class: "note", text: "Presets need the add-on of this version: install the mod again." });
    scope.add(store.state.watch((s) => {
      live.set(!!s && s.presets !== void 0), older.style.display = s && s.presets === void 0 ? "" : "none";
    }));
    let local = new Value(""), note = h("div", { class: "note" }), showNote = () => {
      let s = store.state.get(), added = /from Community Presets$/.test(s && s.presetNote || ""), t = local.get() || !added && s && s.presetNote || "";
      note.textContent = t, note.style.display = t ? "" : "none";
    };
    scope.add(store.state.watch(showNote)), scope.add(local.watch(showNote));
    let name = new Value(""), saveText = new Value("Save"), replacing = "", timer, disarm = () => {
      replacing = "", saveText.set("Save");
    };
    scope.add(name.watch(() => replacing && disarm())), scope.add(() => timer && clearTimeout(timer));
    let save = () => {
      let n = presetName(name.get());
      if (n === "") {
        local.set(NAME_RULE);
        return;
      }
      if (sameName(n, PRESET_DEFAULT)) {
        local.set(`"${PRESET_DEFAULT}" can't be changed: choose another name`);
        return;
      }
      let existing = presets().filter((p) => sameName(p, n))[0];
      if (existing && replacing !== existing) {
        replacing = existing, saveText.set(`Replace "${existing}"? Tap again`), timer && clearTimeout(timer), timer = setTimeout(disarm, ARMED_MS);
        return;
      }
      disarm(), local.set(""), store.saveAs(existing || n), name.set("");
    }, field = textField(scope, store.host, {
      placeholder: "A name for the settings as they are",
      value: name,
      accepts: presetChar,
      max: PRESET_NAME_MAX,
      enter: save
    }), saveBtn = button(scope, saveText, "primary", save, live);
    scope.add(saveText.watch((t) => {
      t === "Save" ? saveBtn.classList.remove("armed") : saveBtn.classList.add("armed");
    })), scope.add(focusName.watch((n) => {
      n > 0 && setTimeout(() => field.focus(), 0);
    }));
    let importBtn = button(scope, "Import from a file", "", () => {
      local.set(""), store.importPreset();
    }, live), saveCard = h("div", { class: "tiles" }, h(
      "div",
      { class: "tile glow wide" },
      tileLabel("presets", "Save Your Settings"),
      h("div", { class: "fieldrow" }, field, saveBtn),
      h("div", { class: "actions" }, h("span", { class: "muted", text: "Or a preset someone shared:" }), importBtn),
      note
    )), list = h("div"), asking = new Value(""), notYet = new Value(""), askedUnsaved = !1, listScope = new Scope();
    scope.add(() => listScope.dispose());
    let load = (n) => {
      if (local.set(""), missingOf(n).length > 0) {
        askedUnsaved = unsaved(), asking.set(n);
        return;
      }
      store.load(n, unsaved());
    }, answer = (n, fill) => {
      if (asking.set(""), unsaved() && !askedUnsaved) {
        load(n);
        return;
      }
      store.load(n, unsaved(), fill);
    }, shown2 = "", render = () => {
      let s = store.state.get(), mine = mySharesOf(store.host.load(MY_SHARES_KEY)), sharedFrom = Object.keys(mine).map((id) => mine[id].local), key = JSON.stringify([
        presets(),
        s && s.presetsMissing,
        store.preset,
        store.presetSaved,
        asking.get(),
        store.hasCommunity,
        notYet.get(),
        sharedFrom
      ]);
      if (key === shown2)
        return;
      shown2 = key, listScope.dispose(), listScope = new Scope();
      let ls = listScope;
      list.innerHTML = "", presets().length === 0 && list.appendChild(h("div", { class: "muted", text: s ? "No presets yet." : "Waiting for the add-on ..." }));
      for (let n of presets()) {
        let current = sameName(n, store.preset), missing = missingOf(n), tag = current ? h("span", {
          class: `tag${store.presetSaved ? "" : " unsaved"}`,
          text: store.presetSaved ? "ACTIVE" : "ACTIVE, UNSAVED"
        }) : null, sharedTag = sharedFrom.some((l) => sameName(l, n)) ? h("span", { class: "tag mine", text: "SHARED", title: "Shared from this PC: Share updates it" }) : null, lacks = missing.length > 0 ? h("div", { class: "tip-line", text: `No value for ${missing.length} newer setting${missing.length === 1 ? "" : "s"}` }) : null, actions = h(
          "div",
          { class: "btns" },
          current ? null : twoTaps(
            ls,
            "Load",
            "Discard changes? Tap again",
            "",
            () => load(n),
            () => unsaved() && missingOf(n).length === 0,
            live
          ),
          sameName(n, PRESET_DEFAULT) || !store.hasCommunity ? null : button(ls, "Share", "", () => {
            local.set(""), asking.set(""), missingOf(n).length > 0 ? notYet.set(n) : (notYet.set(""), share(n));
          }, live),
          sameName(n, PRESET_DEFAULT) ? null : twoTaps(ls, "Delete", "Delete? Tap again", "danger", () => {
            local.set(""), store.remove(n);
          }, () => !0, live)
        ), row = h(
          "div",
          { class: "row preset-row" },
          h(
            "div",
            { class: "text" },
            h("div", { class: "label" }, h("span", { class: "pn", text: n }), tag, sharedTag),
            lacks
          ),
          actions
        );
        if (list.appendChild(row), asking.get() === n) {
          let them = missing.length === 1 ? "it" : "them";
          list.appendChild(h(
            "div",
            { class: "ask" },
            h("div", { text: `${missingText(n, missing)}${askedUnsaved ? " Your unsaved changes will be lost." : ""} Fill ${them} in with the mod's defaults, or with your current values?` }),
            h(
              "div",
              { class: "btns" },
              button(ls, "Use defaults", "primary", () => answer(n, "defaults"), live),
              button(ls, "Keep current", "", () => answer(n, "current"), live),
              button(ls, "Cancel", "", () => asking.set(""))
            )
          ));
        }
        if (notYet.get() === n && missing.length > 0) {
          let count = `${missing.length} newer setting${missing.length === 1 ? "" : "s"}`, them = missing.length === 1 ? "it" : "them";
          list.appendChild(h(
            "div",
            { class: "ask" },
            h("div", { text: `\u201C${n}\u201D was saved before ${count} existed (${settingsInWords(missing)}). ` + (current ? `Save it to add ${them} as they are now, then share it.` : `Load it once and choose how to fill ${them} in, then share it.`) }),
            h(
              "div",
              { class: "btns" },
              current ? button(ls, "Save it now", "primary", () => {
                notYet.set(""), store.saveInPlace();
              }, live) : button(ls, "Load it", "primary", () => {
                notYet.set(""), load(n);
              }, live),
              button(ls, "Cancel", "", () => notYet.set(""))
            )
          ));
        }
      }
    };
    scope.add(store.state.watch(render)), scope.add(asking.watch(render)), scope.add(notYet.watch(render)), scope.add(store.shared.watch(render));
    let shared = communityCard(scope, store, community, presets, share);
    if (jump && jump.get() === "community") {
      jump.set("");
      let set = -1, tries = 0, timer2, bring = () => {
        let el = shared.parentElement;
        for (; el && !/\bscroll\b/.test(el.className); )
          el = el.parentElement;
        if (el) {
          if (set >= 0 && Math.abs(el.scrollTop - set) > 2)
            return;
          el.scrollTop = shared.getBoundingClientRect().top - el.getBoundingClientRect().top + el.scrollTop - 4, set = el.scrollTop;
        }
        ++tries < 20 && (timer2 = setTimeout(bring, 100));
      };
      timer2 = setTimeout(bring, 0), scope.add(() => timer2 && clearTimeout(timer2));
    }
    return h("div", null, saveCard, section("Your Presets", "presets", list), older, shared);
  }
  function communityCard(scope, store, api, presets, share) {
    let mine = {}, forget = (id) => {
      let all = mySharesOf(store.host.load(MY_SHARES_KEY));
      delete all[id], store.host.save(MY_SHARES_KEY, JSON.stringify(all));
    }, list = h("div", { class: "shared-list" }), note = h("div", { class: "note" }), showNote = (t) => {
      note.textContent = t, note.style.display = t ? "" : "none";
    };
    showNote(""), scope.add(store.state.watch((s) => {
      let n = s && s.presetNote || "";
      /from Community Presets$/.test(n) && showNote(`${n}: load it under Your Presets.`);
    }));
    let alive = !0;
    scope.add(() => {
      alive = !1;
    });
    let canAdd = new Value(!1), older = h("div", { class: "note", text: "Adding and sharing presets need the add-on of this version: install the mod again." });
    scope.add(store.state.watch((s) => {
      canAdd.set(store.hasCommunity), older.style.display = s && !store.hasCommunity ? "" : "none";
    }));
    let search = new Value(""), sortBy = new Value(SORTS[0].by), versionPick = new Value(COMPATIBLE), versions = new Value(void 0), page = 1, wantedVersions = () => {
      let pick = versionPick.get();
      if (pick === ALL_VERSIONS)
        return [];
      if (pick !== COMPATIBLE)
        return [pick.slice(2)];
      let vs = versions.get();
      return vs ? compatibleVersions(vs) : null;
    }, searchOpen = new Value(!1), field = textField(scope, store.host, {
      placeholder: "Search names, authors and descriptions",
      value: search,
      max: QUERY_MAX,
      enter: () => fresh()
    }), closeSearch = h("div", { class: "tool", title: "Close the search" }, icon("close")), searchRow = h("div", { class: "searchrow" }, field, closeSearch), searchBtn = h("div", { class: "tool", title: "Search" }, icon("search")), markSearch = () => {
      searchRow.style.display = searchOpen.get() ? "" : "none", searchBtn.className = `tool${searchOpen.get() ? " open" : ""}${search.get().trim() ? " set" : ""}`;
    };
    scope.add(searchOpen.watch(markSearch)), scope.add(search.watch(markSearch)), scope.listen(searchBtn, "click", () => {
      searchOpen.set(!searchOpen.get()), searchOpen.get() ? setTimeout(() => field.focus(), 0) : (field.blur(), search.set(""), fresh());
    }), scope.listen(closeSearch, "click", () => {
      field.blur(), searchOpen.set(!1), search.set(""), fresh();
    });
    let sortItems = new Value(SORTS.map((s) => ({ id: s.by, label: s.label }))), versionItems = new Value([]);
    scope.add(versions.watch((vs) => {
      let same = vs ? compatibleVersions(vs) : [], items = [
        {
          id: COMPATIBLE,
          label: "Compatible versions",
          sub: vs ? same.length ? `The same settings as yours: ${same.map((v) => `v${v}`).join(", ")}` : "None shared with the same settings as yours yet" : "Loading ..."
        },
        { id: ALL_VERSIONS, label: "All versions", sub: "Also those with other settings" }
      ];
      for (let v of vs || []) {
        let d = settingsDiff(v.keys), count = `${v.count} preset${v.count === 1 ? "" : "s"}`;
        items.push({
          id: `v:${v.version}`,
          label: `v${v.version}${v.version === store.host.version ? " (yours)" : ""}`,
          sub: sameSettings(d) ? count : `${count}: ${diffShort(d)}`,
          warn: !sameSettings(d)
        });
      }
      versionItems.set(items);
    }));
    let tools = h(
      "div",
      { class: "tools" },
      searchBtn,
      iconMenu(scope, "sort", "Sort", sortItems, sortBy, SORTS[0].by),
      iconMenu(scope, "filter", "Versions", versionItems, versionPick, COMPATIBLE)
    ), status = h("div", { class: "muted status" }), showStatus = () => {
      let pick = versionPick.get(), q = search.get().trim();
      status.textContent = [
        SORT_PHRASE[sortBy.get()] || "",
        pick === ALL_VERSIONS ? "all versions" : pick === COMPATIBLE ? "compatible versions" : `v${pick.slice(2)} only`,
        q ? `\u201C${q}\u201D` : ""
      ].filter((x) => x).join(" \xB7 ");
    };
    scope.add(sortBy.watch(showStatus)), scope.add(versionPick.watch(showStatus)), scope.add(search.watch(showStatus));
    let pagerText = h("span", { class: "muted" }), hasPrev = new Value(!1), hasNext = new Value(!1), prev = button(scope, "Previous", "small", () => turn(-1), hasPrev), next = button(scope, "Next", "small", () => turn(1), hasNext), pager = h("div", { class: "pager", style: "display: none" }, prev, pagerText, next), head = h(
      "div",
      { class: "card-head" },
      h("div", { class: "sec-title" }, chipIcon("globe"), h("h2", { text: "Community Presets" })),
      tools
    ), topInView = () => {
      let el = list.parentElement;
      for (; el && !(el.scrollHeight > el.clientHeight && /auto|scroll/.test(getComputedStyle(el).overflowY || "")); )
        el = el.parentElement;
      if (el) {
        let top = head.getBoundingClientRect().top - el.getBoundingClientRect().top + el.scrollTop;
        top < el.scrollTop && (el.scrollTop = Math.max(0, top - 8));
      }
    }, listScope = new Scope();
    scope.add(() => listScope.dispose());
    let instead = (text, again) => {
      listScope.dispose(), listScope = new Scope(), list.innerHTML = "", pager.style.display = "none", list.appendChild(h("div", { class: "muted", text })), again && list.appendChild(h("div", { class: "actions" }, button(listScope, "Try again", "", again)));
    }, loadVersions = () => {
      instead("Loading ..."), api.versions().then((r) => {
        if (alive) {
          if (!r.ok) {
            instead(`${r.error}.`, loadVersions);
            return;
          }
          versions.set(r.value), wanted = "", fresh();
        }
      });
    }, asked = 0, load = (turned) => {
      let n = ++asked, vs = wantedVersions();
      if (vs === null)
        return;
      if (vs.length === 0 && versionPick.get() === COMPATIBLE) {
        instead((versions.get() || []).length ? "None shared with the same settings as your version yet. The versions icon above lists the others: their presets work too, with some settings at the mod's defaults." : "Nothing shared yet: share one of yours with its Share button above.");
        return;
      }
      let qy = { sort: sortBy.get(), versions: vs, q: search.get().trim(), page };
      list.childNodes.length === 0 ? list.appendChild(h("div", { class: "muted", text: "Loading ..." })) : pagerText.textContent = "Loading ...", api.list(qy).then((r) => {
        if (!alive || n !== asked)
          return;
        if (!r.ok) {
          instead(`${r.error}.`, () => load(!1));
          return;
        }
        let v = r.value;
        if (v.presets.length === 0 && v.total > 0 && page > 1) {
          page = pageCount(v.total, v.per), load(turned);
          return;
        }
        listScope.dispose(), listScope = new Scope(), list.innerHTML = "", v.total === 0 && list.appendChild(h("div", { class: "muted", text: qy.q ? `Nothing found for \u201C${qy.q}\u201D.` : versionPick.get() !== ALL_VERSIONS && versionPick.get() !== COMPATIBLE ? `None made with v${versionPick.get().slice(2)} any more.` : "Nothing shared yet: share one of yours with its Share button above." })), mine = mySharesOf(store.host.load(MY_SHARES_KEY)), v.presets.forEach((p) => list.appendChild(entry(listScope, p)));
        let pages = pageCount(v.total, v.per);
        page = v.page, hasPrev.set(page > 1), hasNext.set(page < pages), pagerText.textContent = `Page ${page} of ${pages} \xB7 ${v.total} preset${v.total === 1 ? "" : "s"}`, pager.style.display = v.total > v.per ? "" : "none", turned && topInView();
      });
    }, turn = (by) => {
      page = Math.max(1, page + by), load(!0);
    }, wanted = "", fresh = () => {
      searchTimer && (clearTimeout(searchTimer), searchTimer = void 0);
      let key = JSON.stringify([sortBy.get(), wantedVersions(), versionPick.get(), search.get().trim()]);
      key !== wanted && (wanted = key, page = 1, load(!1));
    }, searchTimer;
    scope.add(() => searchTimer && clearTimeout(searchTimer)), scope.add(search.watch(() => {
      searchTimer && clearTimeout(searchTimer), searchTimer = setTimeout(fresh, SEARCH_WAIT_MS);
    })), scope.add(sortBy.watch(fresh)), scope.add(versionPick.watch(fresh));
    let entry = (ls, p) => {
      let details = h("div", { class: "details", style: "display: none" }), changesText = h("span"), compare = () => {
        let live = store.connected, c = live ? changesFromCurrent(p.values, (k) => store.raw(k)) : changesFromCurrent(p.values, (k) => store.defaultOf(k), "default"), lines = c.lines.concat(c.hidden ? [`And ${c.hidden} the app doesn't show.`] : []), text = lines.length ? lines.join(`
`) : live ? "The same as your current settings." : "The same as the mod's defaults.", label = `What it changes ${live ? "in your settings" : "from the defaults"} (${c.lines.length + c.hidden})`;
        details.textContent !== text && (details.textContent = text), changesText.textContent !== label && (changesText.textContent = label);
      };
      ls.add(store.state.watch(compare));
      let chevron = h("span", null, icon("down")), toggle = h("div", { class: "more" }, changesText, chevron);
      ls.listen(toggle, "click", () => {
        let open = details.style.display === "none";
        details.style.display = open ? "" : "none", chevron.innerHTML = "", chevron.appendChild(icon(open ? "up" : "down"));
      });
      let meta = h("div", { class: "meta", text: [
        p.version ? `Made with v${p.version}` : "Version unknown",
        p.downloads ? `added ${p.downloads}\xD7` : "not added yet"
      ].join(" \xB7 ") }), differs = diffNote(settingsDiff(Object.keys(p.values))), add = button(ls, "Add to my presets", "primary small", () => {
        showNote(""), store.addShared(p.name, p.values), api.added(p.id);
      }, canAdd), own = mine[p.id], update = own ? button(ls, "Update", "small", () => {
        let from = presets().filter((n) => sameName(n, own.local))[0];
        from ? share(from, own.id) : showNote(`\u201C${own.local}\u201D, the preset it was shared from, isn't in Your Presets any more: use Share on one of your presets and choose Update \u201C${own.name}\u201D there.`);
      }) : null, unshare = own ? twoTaps(ls, "Unshare", "Unshare? Tap again", "danger small", () => {
        api.unshare(own.id, own.key).then((r) => {
          alive && (r.ok || r.status === 404 || r.status === 403 ? (forget(own.id), showNote(r.ok ? `Unshared: \u201C${own.name}\u201D is out of Community Presets.` : `\u201C${own.name}\u201D was unshared or removed already.`), store.shared.set(store.shared.get() + 1)) : showNote(`Not unshared: ${r.error}.`));
        });
      }, () => !0) : null;
      return h(
        "div",
        { class: "shared" },
        h(
          "div",
          { class: "label" },
          h("span", { class: "pn", text: p.name }),
          h("span", { class: "by", text: `by ${p.author}` }),
          own ? h("span", { class: "tag mine", text: "YOURS", title: "Shared from this PC" }) : null
        ),
        meta,
        p.description ? h("div", { class: "shared-desc", text: p.description }) : null,
        differs ? h("div", { class: "differs", text: differs }) : null,
        toggle,
        details,
        h("div", { class: "btns" }, add, update, unshare)
      );
    }, shares = store.shared.get();
    return scope.add(store.shared.watch((n) => {
      n !== shares && (shares = n, loadVersions());
    })), loadVersions(), h(
      "div",
      { class: "card community" },
      head,
      h(
        "div",
        { class: "body" },
        h("div", { class: "muted intro", text: "Presets other pilots share. Add one to your presets, then load it there; share yours with the Share button above." }),
        older,
        searchRow,
        status,
        list,
        pager,
        note
      )
    );
  }

  // src/ui/sheets.ts
  var AUTHOR_KEY = "atmo-ui-author", EXPORT_WAIT_MS = 6e3;
  function whatsNewSheet(scope, close, openUrl) {
    let items = WHATS_NEW.items.map(([head, text]) => h("div", { class: "news-item" }, h("div", { class: "news-head", text: head }), h("div", { class: "news-text", text }))), box = h("div", { style: "display: none" }, ...PREVIOUS.map((v) => h(
      "div",
      { class: "news-version" },
      h("div", { class: "news-release", text: v.release }),
      ...v.items.map(([head, text]) => h(
        "div",
        { class: "news-line" },
        h("span", { class: "news-label", text: `${head}: ` }),
        text
      ))
    ))), chevron = h("span", null, icon("down")), toggle = h("div", { class: "more" }, h("span", { text: "Changes in previous versions" }), chevron);
    return scope.listen(toggle, "click", () => {
      let open = box.style.display === "none";
      box.style.display = open ? "" : "none", chevron.innerHTML = "", chevron.appendChild(icon(open ? "up" : "down"));
    }), sheet(
      scope,
      WHATS_NEW.title,
      close,
      ...items,
      toggle,
      box,
      h("div", { class: "tiles news-about" }, aboutTile(scope, openUrl)),
      h("div", { class: "actions end" }, button(scope, "Got it", "", close))
    );
  }
  function reportSheet(scope, store, model) {
    let at = (el, ...steps) => (scope.add(model.step.watch((s) => {
      el.style.display = steps.indexOf(s) >= 0 ? "" : "none";
    })), el), p = (text, cls = "news-text") => h("div", { class: cls, text }), label = (text) => h("div", { class: "q", text }), intro = at(h(
      "div",
      null,
      p("This measures what AtmosphereMod costs on your PC and sends me the result, with your PC's and the sim's settings, so I can see where the mod runs well and where it needs work."),
      h(
        "ol",
        { class: "steps" },
        h("li", { text: "Find a view with clouds (most of the mod's cost is in them) and hold it still: pause the sim or slew. Keep other windows off the sim meanwhile. A frame-rate cap is fine: the GPU's time per frame shows the cost anyway." }),
        h("li", { text: "Tap Start. For about 36 seconds the mod switches itself on, off and on again while the frames are timed. Don't touch anything meanwhile; you can close the tablet." }),
        h("li", { text: "Check what will be sent, add how the mod runs for you, and tap Send. Nothing is sent before." })
      ),
      h(
        "div",
        { class: "actions" },
        button(scope, "Start", "primary", () => model.start()),
        button(scope, "Close", "", () => model.close())
      )
    ), "intro"), phase = p("");
    scope.add(model.phase.watch((ph) => {
      phase.textContent = PHASE_TEXT[ph] || "Starting";
    }));
    let fill = h("div");
    scope.add(model.progress.watch((v) => {
      fill.style.width = `${Math.round(v * 100)}%`;
    }));
    let measuring = at(h(
      "div",
      null,
      phase,
      h("div", { class: "progress" }, fill),
      h("div", { class: "actions" }, button(scope, "Stop", "", () => model.stop()))
    ), "measuring"), summary = h("div", { class: "news-head" });
    scope.add(model.summary.watch((t) => {
      summary.textContent = t;
    }));
    let warning = h("div", { class: "note warn" });
    scope.add(model.warning.watch((t) => {
      warning.textContent = t, warning.style.display = t ? "" : "none";
    }));
    let details = h("div", { class: "details" });
    scope.add(model.details.watch((t) => {
      details.textContent = t;
    }));
    let sending = p("Sending ...");
    at(sending, "sending");
    let review = at(h(
      "div",
      null,
      summary,
      warning,
      label("The weather in the view (from the METAR: change it if the view differs)"),
      choice(scope, WEATHER, model.weather),
      h(
        "div",
        { class: "row" },
        h("div", { class: "text" }, h("div", { class: "label", text: "Flying in VR" })),
        switchEl(scope, model.vr, () => model.vr.set(!model.vr.get()))
      ),
      label("How does the mod run for you? (needed)"),
      choice(scope, IMPRESSION, model.impression),
      label("Stutters with the mod (optional)"),
      choice(scope, STUTTERS, model.stutters),
      label("The sim's FPS counter says it's limited by (optional)"),
      choice(scope, LIMITED_BY, model.limitedBy),
      h("div", { class: "fieldrow" }, textField(scope, store.host, {
        placeholder: "Anything else (optional)",
        value: model.comment
      })),
      label("Your username on GitHub or flightsim.to (optional). If I asked you for a report, it's how I find yours, and I can ask you about it."),
      h("div", { class: "fieldrow" }, textField(scope, store.host, { placeholder: "Username", value: model.contact })),
      label("What will be sent, besides your answers above:"),
      details,
      p(
        "It goes to a Google Sheet I keep for these reports. Google gets your IP address with it, as any website does, but it isn't saved in the sheet. Apart from the username you type, no names or file paths are in it.",
        "news-text small"
      ),
      at(
        h(
          "div",
          { class: "actions" },
          button(scope, "Send", "primary", () => void model.send()),
          button(scope, "Measure again", "", () => model.start()),
          button(scope, "Close", "", () => model.close())
        ),
        "review"
      ),
      sending
    ), "review", "sending"), sent = at(h(
      "div",
      null,
      p("Sent. Thank you!"),
      h("div", { class: "actions" }, button(scope, "Close", "primary", () => model.close()))
    ), "sent"), failed = at(h(
      "div",
      null,
      p("It couldn't be sent (why is below). Try again in a moment: the measurement is kept until you close this."),
      h(
        "div",
        { class: "actions" },
        button(scope, "Try again", "primary", () => void model.send()),
        button(scope, "Close", "", () => model.close())
      )
    ), "failed"), note = h("div", { class: "note warn" });
    return scope.add(model.note.watch((t) => {
      note.textContent = t, note.style.display = t ? "" : "none";
    })), sheet(scope, "Performance Report", () => model.close(), intro, measuring, review, sent, failed, note);
  }
  function shareSheet(scope, store, preset, api, close, target = "") {
    let step = new Value("reading"), at = (el, ...steps) => (scope.add(step.watch((s) => {
      el.style.display = steps.indexOf(s) >= 0 ? "" : "none";
    })), el), name = new Value(preset), author = new Value(store.host.load(AUTHOR_KEY) || ""), description = new Value(""), mine = mySharesOf(store.host.load(MY_SHARES_KEY)), mineList = Object.keys(mine).map((id) => mine[id]).sort((a, b) => b.at - a.at), NEW = "A new preset", labelOf3 = (s) => `Update \u201C${s.name}\u201D`, first = mine[target] || mineList.filter((s) => sameName(s.local, preset))[0], mode = new Value(first ? labelOf3(first) : NEW), chosen = () => mineList.filter((s) => labelOf3(s) === mode.get())[0];
    scope.add(mode.watch(() => {
      let s = chosen();
      name.set(s ? s.name : preset), description.set(s ? s.description : ""), s && s.author && author.set(s.author);
    }));
    let remember = (s) => {
      let all = mySharesOf(store.host.load(MY_SHARES_KEY));
      all[s.id] = s, store.host.save(MY_SHARES_KEY, JSON.stringify(all));
    }, forget = (id) => {
      let all = mySharesOf(store.host.load(MY_SHARES_KEY));
      delete all[id], store.host.save(MY_SHARES_KEY, JSON.stringify(all));
    }, updated = new Value(!1), note = h("div", { class: "note warn" }), showNote = (t) => {
      note.textContent = t, note.style.display = t ? "" : "none";
    };
    showNote("");
    let before = store.state.get() && store.state.get().presetExport, n0 = before ? before.n : 0, values, changes = h("div", { class: "details" });
    scope.add(store.state.watch((s) => {
      let e = s && s.presetExport;
      if (step.get() === "reading" && e && e.n > n0 && sameName(e.name, preset)) {
        values = e.values;
        let c = changesFromDefault(values);
        changes.textContent = c.lines.length === 0 && c.hidden === 0 ? "The same as the mod's defaults." : c.lines.concat(c.hidden ? [`And ${c.hidden} the app doesn't show.`] : []).join(`
`), step.set("ready");
      }
    })), store.exportPreset(preset);
    let timer = setTimeout(() => step.get() === "reading" && step.set("missing"), EXPORT_WAIT_MS);
    scope.add(() => clearTimeout(timer));
    let send = async () => {
      showNote("");
      let n = presetName(name.get());
      if (n === "") {
        showNote(NAME_RULE);
        return;
      }
      if (author.get().trim() === "") {
        showNote("Your name or username, please: it's shown with the preset.");
        return;
      }
      store.host.save(AUTHOR_KEY, author.get().trim()), step.set("sending");
      let body = {
        name: n,
        author: author.get().trim(),
        description: description.get().trim(),
        version: store.host.version,
        values: values || {}
      }, s = chosen(), kept = (id, key) => ({
        id,
        key,
        name: n,
        author: body.author,
        description: body.description,
        local: preset,
        at: Date.now()
      });
      if (s) {
        let r2 = await api.update(s.id, s.key, body);
        if (r2.ok) {
          remember(kept(s.id, s.key)), updated.set(!0), step.set("sent"), store.shared.set(store.shared.get() + 1);
          return;
        }
        if (step.set("ready"), r2.status === 404 || r2.status === 403) {
          forget(s.id), showNote(`\u201C${s.name}\u201D can't be updated any more (it was unshared or removed): share it as a new preset instead.`);
          return;
        }
        showNote(r2.error.charAt(0).toUpperCase() + r2.error.slice(1) + ".");
        return;
      }
      let r = await api.share(body);
      r.ok ? (r.value.key && remember(kept(r.value.id, r.value.key)), step.set("sent"), store.shared.set(store.shared.get() + 1)) : (step.set("ready"), showNote(r.error.charAt(0).toUpperCase() + r.error.slice(1) + "."));
    }, label = (text) => h("div", { class: "q", text }), intro = h("div", { class: "news-text" });
    scope.add(mode.watch(() => {
      let s = chosen();
      intro.textContent = s ? `Update your shared \u201C${s.name}\u201D with the settings of \u201C${preset}\u201D. It keeps its place in the list and how often it was added.` : `Share \u201C${preset}\u201D with other pilots. It's public at once: anyone can add it to their presets.`;
    }));
    let sendText = new Value("Share");
    scope.add(mode.watch(() => sendText.set(chosen() ? "Update" : "Share")));
    let form = at(h(
      "div",
      null,
      mineList.length ? label("Share as") : null,
      mineList.length ? choice(scope, [NEW].concat(mineList.map(labelOf3)), mode) : null,
      intro,
      label("Name"),
      h("div", { class: "fieldrow" }, textField(scope, store.host, {
        placeholder: "The preset's name",
        value: name,
        accepts: presetChar,
        max: PRESET_NAME_MAX
      })),
      label("Author, shown with it (your name or a username, e.g. on flightsim.to)"),
      h("div", { class: "fieldrow" }, textField(scope, store.host, { placeholder: "Author", value: author, max: 40 })),
      label("Description (optional)"),
      h("div", { class: "fieldrow" }, textField(scope, store.host, {
        placeholder: "What it's for, in a sentence",
        value: description,
        max: 300
      })),
      label("What it changes from the mod's defaults (as saved)"),
      changes,
      h("div", { class: "news-text small", text: "Published: the name, author and description above, this preset's settings and the mod's version. Your IP address isn't stored." }),
      at(h(
        "div",
        { class: "actions" },
        button(scope, sendText, "primary", () => void send()),
        button(scope, "Close", "", close)
      ), "ready"),
      at(h("div", { class: "news-text", text: "Sending ..." }), "sending")
    ), "ready", "sending"), reading = at(h("div", { class: "news-text", text: "Reading the preset ..." }), "reading"), missing = at(h(
      "div",
      null,
      h("div", { class: "news-text", text: "The add-on in the sim didn't send the preset: sharing needs the add-on of this version. Install the mod again." }),
      h("div", { class: "actions" }, button(scope, "Close", "", close))
    ), "missing"), sentText = h("div", { class: "news-text" });
    scope.add(updated.watch((u) => {
      sentText.textContent = u ? "Updated: Community Presets has the new version now. Thank you!" : "Shared: it's in Community Presets now. Thank you! This PC can update or unshare it later.";
    }));
    let sent = at(h(
      "div",
      null,
      sentText,
      h("div", { class: "actions" }, button(scope, "Close", "primary", close))
    ), "sent");
    return sheet(scope, "Share a Preset", close, reading, missing, form, sent, note);
  }

  // src/ui/theme.ts
  var THEME_CHOICES = ["auto", "dark", "light"], UI_CSS = units(`
/* the palette (r, g, b, for rgb() and rgba()), the same in both variants */
.atmo-ui {
  --sky: 47, 128, 247; --sun: 255, 190, 46; --dusk: 124, 92, 255; --glow: 242, 78, 142; --aurora: 18, 194, 140;
  --storm: 235, 72, 72;
  /* the page's colour (pg-* below) and the text on it */
  --acc: var(--sky); --on-acc: #ffffff;
  /* what it means: working, waiting or unsaved, can't be undone, experimental */
  --ok: var(--aurora); --rose: var(--storm); --exp: var(--dusk); }
.atmo-ui.pg-sky { --acc: var(--sun); --on-acc: #2a1d00; }
/* (marks in the page's colour on a card: the golden one deepened to be seen on white) */
.atmo-ui { --acc-mark: var(--acc); }
.atmo-ui.light.pg-sky { --acc-mark: 206, 134, 8; }
.atmo-ui.pg-clouds { --acc: var(--dusk); }
.atmo-ui.pg-presets { --acc: var(--glow); }
.atmo-ui.pg-keys { --acc: var(--aurora); }

/* the variants: night (the default) and day */
.atmo-ui {
  --ground: #0c0f15; --card: #161a23; --fill: #212736; --field: #1b2030;
  --text: #f4f6fa; --text-2: #bac2cf; --muted: #7d8696; --icon-dim: #5a6375;
  --b1: rgba(255, 255, 255, 0.05); --b2: rgba(255, 255, 255, 0.08); --b3: rgba(255, 255, 255, 0.13);
  --b4: rgba(255, 255, 255, 0.22); --tick: rgba(255, 255, 255, 0.10);
  --card-shadow: 0 6u 18u rgba(0, 0, 0, 0.28); --menu-shadow: 0 10u 30u rgba(0, 0, 0, 0.5);
  --switch-off: #2c3243; --knob-off: #c7cedb;
  --ink: 244, 246, 250; --on-ink: #0c0f15;
  --dawn: 255, 190, 46;
  --scrim: rgba(4, 6, 10, 0.66);
  /* the open tab: a white pill */
  --tab-on: #f4f6fa; --tab-on-text: #0c0f15; --tab-shadow: none;
  /* the night sky: cerulean and violet overhead (behind the sim's status bar), an aurora's green low at the left,
     a last alpenglow low at the right, over the night's ink */
  --sky-glow: radial-gradient(ellipse 90% 34% at 0% 0%, rgba(47, 128, 247, 0.5) 0%, rgba(47, 128, 247, 0) 100%),
    radial-gradient(ellipse 80% 32% at 100% 0%, rgba(124, 92, 255, 0.48) 0%, rgba(124, 92, 255, 0) 100%),
    radial-gradient(ellipse 95% 30% at 15% 100%, rgba(18, 194, 140, 0.16) 0%, rgba(18, 194, 140, 0) 100%),
    radial-gradient(ellipse 70% 24% at 100% 100%, rgba(242, 78, 142, 0.1) 0%, rgba(242, 78, 142, 0) 100%),
    linear-gradient(180deg, #141c38 0u, #10152a 60u, #0c0f15 260u); }
.atmo-ui.light {
  --ground: #f1f2f5; --card: #ffffff; --fill: #eff1f4; --field: #f3f4f7;
  --text: #11141a; --text-2: #4b5363; --muted: #868e9c; --icon-dim: #b0b6c1;
  --b1: rgba(17, 20, 26, 0.05); --b2: rgba(17, 20, 26, 0.08); --b3: rgba(17, 20, 26, 0.12);
  --b4: rgba(17, 20, 26, 0.2); --tick: rgba(17, 20, 26, 0.08);
  --card-shadow: 0 1u 2u rgba(17, 20, 26, 0.04), 0 8u 22u rgba(17, 20, 26, 0.06);
  --menu-shadow: 0 12u 32u rgba(17, 20, 26, 0.16);
  --switch-off: #dce0e7; --knob-off: #ffffff;
  --ink: 17, 20, 26; --on-ink: #ffffff;
  /* (the golden hour's yellow, deepened to be read on white) */
  --dawn: 206, 134, 8;
  --scrim: rgba(17, 20, 26, 0.32);
  --tab-on: #ffffff; --tab-on-text: #11141a; --tab-shadow: 0 3u 10u rgba(17, 40, 90, 0.16);
  /* the day sky: cerulean and violet overhead, deep enough for the sim's white clock in the status bar, the
     alpenglow's pink and the golden hour's warmth below them, then the paper; a little of both again at the
     bottom */
  --sky-glow: radial-gradient(ellipse 90% 30% at 0% 0%, rgba(47, 128, 247, 0.9) 0%, rgba(47, 128, 247, 0) 100%),
    radial-gradient(ellipse 80% 28% at 100% 0%, rgba(124, 92, 255, 0.75) 0%, rgba(124, 92, 255, 0) 100%),
    radial-gradient(ellipse 70% 26% at 85% 24%, rgba(242, 78, 142, 0.18) 0%, rgba(242, 78, 142, 0) 100%),
    radial-gradient(ellipse 65% 24% at 10% 30%, rgba(255, 190, 46, 0.18) 0%, rgba(255, 190, 46, 0) 100%),
    radial-gradient(ellipse 90% 26% at 0% 100%, rgba(47, 128, 247, 0.12) 0%, rgba(47, 128, 247, 0) 100%),
    radial-gradient(ellipse 70% 22% at 100% 100%, rgba(255, 190, 46, 0.14) 0%, rgba(255, 190, 46, 0) 100%),
    linear-gradient(180deg, #5a8ff0 0u, #9ab9f2 45u, #dbe6f7 130u, #eef1f6 240u); }

.atmo-ui { position: absolute; left: 0; top: 0; right: 0; bottom: 0; overflow: hidden; color: var(--text);
  --f-light: Roboto-Light, Arial, sans-serif; --f-reg: Roboto-Regular, Arial, sans-serif;
  --f-med: Roboto-Medium, Arial, sans-serif; --f-bold: Roboto-Bold, Arial, sans-serif;
  font-family: var(--f-reg); font-weight: normal; font-size: 15u; line-height: 1.3;
  background: var(--ground); background-image: var(--sky-glow); }
.atmo-ui * { box-sizing: border-box; }
.atmo-ui svg { display: block; }
.atmo-ui ::-webkit-scrollbar { width: 4u; height: 4u; }
.atmo-ui ::-webkit-scrollbar-track { background: transparent; }
.atmo-ui ::-webkit-scrollbar-thumb { background: var(--b4); border-radius: 2u; }

/* the frame: the sim's status bar over the top strip; the bottom strip, where the dock button sits, stays empty as
   in the sim's own apps, in the EFB's own dock colour across the whole width (the user's wish, 2026-11-21: read
   from the EFB by app.ts; here as measured in the sim, rgb(21, 28, 38)) */
.atmo-ui { --efb-dock: #151c26; }
.atmo-ui::after { content: ""; position: absolute; left: 0; right: 0; bottom: 0; height: 47u; background: var(--efb-dock); }
.atmo-ui .nav, .atmo-ui .main { position: absolute; }
.atmo-ui.v .nav { top: 33u; left: 0; right: 0; height: 96u; }
/* (the bottom strip: 47u, the dock button's 46u rounded up to whole pixels at every size: 55 px for 54.9) */
.atmo-ui.v .main { top: 129u; left: 0; right: 0; bottom: 47u; }
.atmo-ui.h .nav { top: 33u; left: 0; bottom: 47u; width: 172u; }
.atmo-ui.h .main { top: 33u; left: 172u; right: 0; bottom: 47u; }

/* the brand and the mod's switch */
.atmo-ui .brand { display: flex; align-items: center; height: 44u; padding: 0 16u; }
/* (the mark: the EFB app's dock icon, a sun behind haze lines, white in a cerulean tile; the mod has no logo) */
.atmo-ui .brand .mark { display: flex; align-items: center; justify-content: center; width: 26u; height: 26u;
  margin-right: 10u; flex: 0 0 auto; border-radius: 8u; color: #ffffff; background: rgb(var(--sky)); }
.atmo-ui .brand .mark svg { width: 16u; height: 17u; }
.atmo-ui .brand .name { flex: 1 1 auto; font-family: var(--f-med); font-size: 16u; min-width: 0; }
.atmo-ui .modrow { display: flex; align-items: center; }
.atmo-ui .modrow .modlabel { flex: 1 1 auto; color: var(--muted); font-size: 13u; }
.atmo-ui .modrow .state { font-size: 13u; margin-right: 8u; color: var(--text-2); }
.atmo-ui.v .modrow { position: absolute; top: 0; right: 16u; height: 44u; }
.atmo-ui.v .modrow .modlabel { display: none; }
.atmo-ui.h .modrow { height: 40u; margin: 0 10u 8u; padding: 0 8u 0 14u; border-radius: 20u; background: var(--card);
  box-shadow: var(--card-shadow); }

/* navigation: a bar of tabs (vertical), a list (horizontal); the open one an ink pill */
.atmo-ui .tabs { display: flex; }
.atmo-ui.v .tabs { padding: 0 10u; height: 52u; }
.atmo-ui.h .tabs { flex-direction: column; padding: 2u 10u; }
.atmo-ui .tab { position: relative; display: flex; align-items: center; cursor: pointer; color: var(--text-2); }
.atmo-ui.v .tab { flex: 1 1 0; flex-direction: column; justify-content: center; font-size: 11u; margin: 2u 3u;
  border-radius: 16u; }
.atmo-ui.v .tab svg { width: 19u; height: 19u; margin-bottom: 3u; }
.atmo-ui.h .tab { height: 40u; padding: 0 14u; margin-bottom: 3u; font-size: 14u; border-radius: 20u; }
.atmo-ui.h .tab svg { width: 18u; height: 18u; margin-right: 11u; flex: 0 0 auto; }
.atmo-ui .tab:hover { color: var(--text); }
.atmo-ui .tab.on { color: var(--tab-on-text); background: var(--tab-on); box-shadow: var(--tab-shadow); }
.atmo-ui .tab.on svg { color: rgb(var(--acc)); }

/* a page: its head (the title at the left, the preset at the right), then what scrolls */
.atmo-ui .main { display: flex; flex-direction: column; }
.atmo-ui .head { flex: 0 0 auto; display: flex; align-items: center; padding: 8u 16u 10u; }
.atmo-ui .head .titles { flex: 1 1 auto; min-width: 0; padding-right: 12u; }
.atmo-ui .head h1 { margin: 0; font-family: var(--f-med); font-weight: normal; font-size: 24u; letter-spacing: -0.01em; }
.atmo-ui .head p { margin: 2u 0 0; color: var(--text-2); font-size: 13u; }
.atmo-ui .scroll { flex: 1 1 auto; min-height: 0; overflow-y: auto; overflow-x: hidden; padding: 2u 16u 14u; }

/* the preset, beside every page's title: its name and state, Undo and Save while it has unsaved changes */
.atmo-ui .preset { flex: 0 0 auto; display: flex; align-items: center; height: 44u; padding: 0 5u 0 16u;
  border-radius: 22u; border: 1px solid transparent; background: var(--card); box-shadow: var(--card-shadow); }
.atmo-ui .preset .pinfo { min-width: 0; margin-right: 6u; }
.atmo-ui .preset .plabel { font-size: 10u; letter-spacing: 0.08em; color: var(--muted); }
.atmo-ui .preset .pname { font-family: var(--f-med); font-size: 13u; white-space: nowrap; overflow: hidden;
  text-overflow: ellipsis; max-width: 170u; }
.atmo-ui .preset .pstate { font-size: 12u; color: var(--muted); margin: 0 6u; white-space: nowrap; }
.atmo-ui .preset.unsaved { border-color: rgba(var(--dawn), 0.7); }
.atmo-ui .preset.unsaved .pstate { color: rgb(var(--dawn)); }
.atmo-ui .preset .btn { height: 32u; padding: 0 13u; font-size: 13u; margin-left: 4u; border-radius: 16u; }
.atmo-ui .preset.saved .btn { display: none; }
.atmo-ui .preset.saved { padding-right: 16u; }

/* cards */
.atmo-ui .card { margin-bottom: 12u; border-radius: 20u; border: 1px solid var(--b1); background: var(--card);
  box-shadow: var(--card-shadow); }
.atmo-ui .card > h2 { margin: 0; padding: 14u 18u 2u; font-family: var(--f-med); font-weight: normal; font-size: 15u;
  color: var(--text); }
.atmo-ui .card .body { padding: 4u 18u 12u; }
/* a section's head: a round icon in the page's colour, the title */
.atmo-ui .card > .sec-head { display: flex; align-items: center; padding: 14u 18u 4u; }
.atmo-ui .sec-head h2, .atmo-ui .sec-title h2 { margin: 0; font-family: var(--f-med); font-weight: normal; font-size: 15u;
  color: var(--text); }
.atmo-ui .chipicon { display: flex; align-items: center; justify-content: center; flex: 0 0 auto; width: 32u; height: 32u;
  margin-right: 11u; border-radius: 16u; color: rgb(var(--acc-mark)); background: rgba(var(--acc), 0.16); }
.atmo-ui .chipicon svg { width: 17u; height: 17u; }
.atmo-ui .cols { display: flex; flex-wrap: wrap; margin: 0 -6u; }
.atmo-ui .cols > .card { margin-left: 6u; margin-right: 6u; flex: 1 1 240u; min-width: 0; }
.atmo-ui .muted { color: var(--muted); }
.atmo-ui .mono { font-size: 13u; letter-spacing: 0.02em; word-wrap: break-word; color: var(--text-2); }

/* Home's tiles: a colour each, with a glow from the top right; white text (dark on the golden one), large light
   numbers; pills and buttons on them in white */
.atmo-ui .tiles { display: flex; flex-wrap: wrap; margin: 0 -6u; }
.atmo-ui .tile { position: relative; overflow: hidden; flex: 1 1 150u; min-width: 0; margin: 0 6u 12u; padding: 14u 16u 12u;
  border-radius: 20u; color: #ffffff; background: rgb(var(--c)); --c: var(--sky);
  background-image: radial-gradient(circle at 88% 0%, rgba(255, 255, 255, 0.42) 0%, rgba(255, 255, 255, 0) 58%),
    linear-gradient(160deg, rgba(255, 255, 255, 0.12) 0%, rgba(255, 255, 255, 0) 45%, rgba(0, 0, 0, 0.14) 100%); }
.atmo-ui .tile.wide { flex: 1 1 100%; }
/* (two in a row at every size: Tools' tiles) */
.atmo-ui .tile.half { flex: 1 1 260u; }
.atmo-ui .tile.sky { --c: var(--sky); }
.atmo-ui .tile.sun { --c: var(--sun); color: #2a1d00; }
.atmo-ui .tile.dusk { --c: var(--dusk); }
.atmo-ui .tile.glow { --c: var(--glow); }
.atmo-ui .tile.aurora { --c: var(--aurora); }
/* (a failure: storm red; an icon after a button's text) */
.atmo-ui .tile.storm { --c: var(--storm); }
.atmo-ui .btn.trail svg { margin: 0 0 0 7u; }
.atmo-ui .tile .tlabel { display: flex; align-items: center; font-family: var(--f-med); font-size: 12u; opacity: 0.86; }
.atmo-ui .tile .tlabel svg { width: 15u; height: 15u; margin-right: 7u; }
.atmo-ui .tile .tlabel .right { margin-left: auto; font-family: var(--f-reg); }
.atmo-ui .tile .big { margin-top: 10u; font-family: var(--f-light); font-size: 32u; line-height: 1.05;
  letter-spacing: -0.01em; }
.atmo-ui .tile .bigsub { margin-top: 3u; font-size: 13u; opacity: 0.86; }
.atmo-ui .tile .stats { display: flex; flex-wrap: wrap; margin: 12u -8u 0; }
.atmo-ui .tile .stat { flex: 1 1 110u; min-width: 0; margin: 0 8u 4u; }
.atmo-ui .tile .stat .k { font-size: 11u; opacity: 0.75; }
.atmo-ui .tile .stat .v { font-family: var(--f-med); font-size: 14u; }
/* (the weather: the clouds and how they're drawn; the flight category's scale, LIFR to VFR, its ticks lit in the
   METAR's; the METAR as it came) */
.atmo-ui .tile .tline { display: flex; margin-top: 12u; font-size: 13u; line-height: 1.35; }
.atmo-ui .tile .tline .k { flex: 0 0 64u; font-family: var(--f-med); }
.atmo-ui .tile .tline .v { flex: 1 1 auto; min-width: 0; }
.atmo-ui .tile .tline .lay { font-family: var(--f-med); }
.atmo-ui .tile .tline .how { margin-top: 2u; font-size: 12u; opacity: 0.85; }
/* (the flight category's scale: white ticks, lit up to where the weather is; the labels in plain white, the
   METAR's own category alone in a pill of the charts' colour: LIFR magenta, IFR red, MVFR blue, VFR green) */
.atmo-ui .tile .fc { margin-top: 14u; }
.atmo-ui .tile .fc-title { font-family: var(--f-med); font-size: 11u; opacity: 0.85; margin-bottom: 6u; }
.atmo-ui .tile .segs { display: flex; }
.atmo-ui .tile .seg { flex: 1 1 0; min-width: 0; --k: 22, 163, 74; }
.atmo-ui .tile .seg.lifr { --k: 192, 38, 211; }
.atmo-ui .tile .seg.ifr { --k: 220, 38, 38; }
.atmo-ui .tile .seg.mvfr { --k: 37, 99, 235; }
.atmo-ui .tile .fcbar { position: relative; height: 18u; }
.atmo-ui .tile .fcbar .base, .atmo-ui .tile .fcbar .lit { position: absolute; left: 0; top: 0; bottom: 0;
  background-image: linear-gradient(90deg, #ffffff 0u, #ffffff 2u, rgba(255, 255, 255, 0) 2u);
  background-size: 7u 100%; background-repeat: repeat-x; }
.atmo-ui .tile .fcbar .base { right: 0; opacity: 0.3; }
.atmo-ui .tile .fcbar .lit { width: 0; }
.atmo-ui .tile .seglabel { margin-top: 6u; text-align: center; font-family: var(--f-med); font-size: 11u; }
.atmo-ui .tile .seglabel span { display: inline-block; padding: 1u 8u; border-radius: 9u; opacity: 0.85; }
.atmo-ui .tile .seg.on .seglabel span { opacity: 1; }
.atmo-ui .tile .seg.on .seglabel span { color: #ffffff; background: rgb(var(--k)); }
.atmo-ui .tile .traw { margin-top: 12u; font-size: 11u; line-height: 1.35; opacity: 0.72; word-wrap: break-word; }
.atmo-ui .tile .tlink { margin-top: 8u; font-family: var(--f-med); font-size: 13u; text-decoration: underline;
  cursor: pointer; display: inline-flex; align-items: center; }
.atmo-ui .tile .tlink svg { width: 13u; height: 13u; margin-left: 5u; }
.atmo-ui .tile .live { display: inline-block; width: 8u; height: 8u; border-radius: 4u; margin-right: 8u;
  background: #ffffff; -webkit-animation: atmo-pulse 1.6s ease-in-out infinite; animation: atmo-pulse 1.6s ease-in-out infinite; }
/* (a page's main switch on its tile: on or off in large, the switch beside it, its description on request) */
.atmo-ui .tile .tlabel .tinfo { display: flex; margin-left: 6u; cursor: pointer; opacity: 0.85; }
.atmo-ui .tile .tlabel .tinfo svg { margin-right: 0; }
.atmo-ui .tile .tmain { display: flex; align-items: center; justify-content: space-between; }
.atmo-ui .tile .tmain .switch { margin-top: 10u; }
.atmo-ui .tile .ttip p, .atmo-ui .tile .tp { margin: 8u 0 0; font-size: 13u; line-height: 1.4; opacity: 0.92; }
/* (switches, fields and notes on a tile) */
.atmo-ui .tile .switch { background: rgba(255, 255, 255, 0.32); }
.atmo-ui .tile .switch::after { background: #ffffff; }
.atmo-ui .tile .switch.on { background: #ffffff; }
.atmo-ui .tile .switch.on::after { background: rgb(var(--c)); }
.atmo-ui .tile.sun .switch { background: rgba(42, 29, 0, 0.2); }
.atmo-ui .tile.sun .switch.on { background: #11141a; }
.atmo-ui .tile .field { color: inherit; background: rgba(255, 255, 255, 0.24); border-color: transparent; }
.atmo-ui .tile .field:focus { border-color: #ffffff; }
.atmo-ui .tile .field::-webkit-input-placeholder { color: rgba(255, 255, 255, 0.78); }
.atmo-ui .tile .muted, .atmo-ui .tile .note { color: inherit; opacity: 0.88; }
/* (pills and buttons on a tile: white, the chosen one solid; on the golden tile, ink) */
.atmo-ui .tile .chips { margin-top: 8u; }
.atmo-ui .tile .chip { color: inherit; background: rgba(255, 255, 255, 0.2); }
.atmo-ui .tile .chip:hover { border-color: rgba(255, 255, 255, 0.6); }
.atmo-ui .tile .chip.on { color: #11141a; background: #ffffff; }
.atmo-ui .tile .chip.armed { color: inherit; border-color: #ffffff; background: rgba(0, 0, 0, 0.22); }
.atmo-ui .tile .chip.ghost { display: inline-flex; align-items: center; background: transparent;
  border-color: rgba(255, 255, 255, 0.55); }
.atmo-ui .tile .chip.ghost svg { width: 14u; height: 14u; margin-right: 6u; }
.atmo-ui .tile .about { color: inherit; opacity: 0.92; margin: 8u 0 0; }
.atmo-ui .tile .actions { margin-top: 12u; }
.atmo-ui .tile .btn { color: inherit; background: rgba(255, 255, 255, 0.22); }
.atmo-ui .tile .btn:hover { border-color: rgba(255, 255, 255, 0.6); }
.atmo-ui .tile .btn.primary { color: #11141a; background: #ffffff; }
.atmo-ui .tile.sun .btn { background: rgba(42, 29, 0, 0.1); }
.atmo-ui .tile.sun .btn:hover { border-color: rgba(42, 29, 0, 0.4); }
.atmo-ui .tile.sun .btn.primary { color: #ffffff; background: #11141a; }
.atmo-ui .tile .btn.chosen { color: #11141a; background: #ffffff; }
.atmo-ui .tile.sun .btn.chosen { color: #ffffff; background: #11141a; }
.atmo-ui .tile .btn.armed { color: inherit; border-color: #ffffff; background: rgba(0, 0, 0, 0.22); }
.atmo-ui .tile.sun .chip.ghost { border-color: rgba(42, 29, 0, 0.45); }
@-webkit-keyframes atmo-pulse { 0% { opacity: 1; } 50% { opacity: 0.25; } 100% { opacity: 1; } }
@keyframes atmo-pulse { 0% { opacity: 1; } 50% { opacity: 0.25; } 100% { opacity: 1; } }

/* a setting's row */
.atmo-ui .row { display: flex; flex-wrap: wrap; align-items: center; min-height: 46u; padding: 6u 0;
  border-top: 1px solid var(--b1); }
.atmo-ui .row:first-child { border-top: none; }
/* (the name takes what the control leaves: its own width never pushes the control to a line of its own) */
.atmo-ui .row .text { flex: 1 1 0; min-width: 0; padding-right: 10u; }
.atmo-ui .row .label { display: flex; align-items: center; }
/* its description, on request: below the whole row, a panel in the page's colour, "In reality" and "This setting" */
.atmo-ui .row > .tip { display: none; flex: 1 1 100%; margin: 8u 0 4u; padding: 12u 14u; border-radius: 14u;
  font-size: 13u; color: var(--text-2); background: rgba(var(--acc), 0.09); }
.atmo-ui .row.open > .tip { display: block; }
.atmo-ui .tip .tpart + .tpart { margin-top: 10u; }
.atmo-ui .tip .tk { margin-bottom: 3u; font-family: var(--f-med); font-size: 11u; letter-spacing: 0.04em;
  color: rgb(var(--acc-mark)); }
.atmo-ui .tip p { margin: 0; line-height: 1.45; }
/* (not .exp: that's the experimental mark beside a name, with its own margin) */
.atmo-ui .tip .tk.tk-exp { color: rgb(var(--exp)); }
.atmo-ui .row.open .icon-btn.info { color: rgb(var(--acc-mark)); background: rgba(var(--acc), 0.16); }
/* (the reset beside the info icon, only while the setting differs from its default) */
.atmo-ui .row .label .icon-btn.reset.faded { display: none; }
.atmo-ui .row.off { opacity: 0.42; }
/* why a greyed setting has no effect now (controls.ts blocked) */
.atmo-ui .row .why { font-size: 12u; color: var(--text-2); margin-top: 2u; }
.atmo-ui .row .why:empty { display: none; }
.atmo-ui .icon-btn { width: 26u; height: 26u; display: flex; align-items: center; justify-content: center;
  color: var(--icon-dim); cursor: pointer; flex: 0 0 auto; margin-left: 2u; border-radius: 13u; }
.atmo-ui .icon-btn svg { width: 15u; height: 15u; }
.atmo-ui .icon-btn:hover { color: var(--text-2); background: var(--fill); }
.atmo-ui .icon-btn.faded { opacity: 0; pointer-events: none; }
.atmo-ui .icon-btn.reset { color: rgb(var(--dawn)); }
.atmo-ui .spacer { flex: 0 0 auto; width: 8u; }
.atmo-ui .more { display: flex; align-items: center; cursor: pointer; min-height: 38u; color: var(--muted); font-size: 13u;
  border-top: 1px solid var(--b1); }
.atmo-ui .more svg { width: 15u; height: 15u; margin-left: 4u; }
.atmo-ui .more:hover { color: var(--text); }

/* controls */
.atmo-ui .switch { position: relative; width: 44u; height: 26u; border-radius: 13u; flex: 0 0 auto; cursor: pointer;
  background: var(--switch-off); }
.atmo-ui .switch::after { content: ""; position: absolute; left: 3u; top: 3u; width: 20u; height: 20u; border-radius: 10u;
  background: var(--knob-off); box-shadow: 0 1u 3u rgba(0, 0, 0, 0.2); }
.atmo-ui .switch.on { background: rgb(var(--acc)); }
.atmo-ui .switch.on::after { left: 21u; background: #ffffff; }
/* (the mod's own switch: always the sky's cerulean, whatever the page's colour) */
.atmo-ui .modrow .switch.on { background: rgb(var(--sky)); }
/* the value bar: minus | the bar, a pill filled to the value, the value written inside it, ticks behind | plus */
.atmo-ui .stepper { display: flex; align-items: center; justify-content: space-between; flex: 1 1 auto; min-width: 0;
  height: 32u; }
.atmo-ui .sbtn { width: 32u; height: 32u; display: flex; align-items: center; justify-content: center; flex: 0 0 auto;
  border-radius: 16u; cursor: pointer; color: var(--text-2); background: var(--fill); }
.atmo-ui .sbtn svg { width: 14u; height: 14u; }
.atmo-ui .sbtn:hover { color: var(--text); background: rgba(var(--acc), 0.18); }
/* (the bar as wide as its control leaves it: 256u less the two buttons and their margins; set here, so the
   copy of the text on the fill can be as wide without measuring: a folded section measured 0, and the engine rounds
   the fill to whole pixels, which a copy sized from the fill would multiply) */
.atmo-ui { --barw: 184u; }
.atmo-ui.h { --barw: 224u; }
.atmo-ui .bar { position: relative; flex: 0 0 auto; width: var(--barw); height: 32u; cursor: pointer; overflow: hidden;
  border-radius: 16u; background: var(--fill);
  background-image: linear-gradient(90deg, var(--tick) 0u, var(--tick) 1u, rgba(0, 0, 0, 0) 1u);
  background-size: 8u 100%; background-repeat: repeat-x; }
/* (its right end straight: the value's text changes colour exactly there) */
.atmo-ui .bfill { position: absolute; left: 0; top: 0; bottom: 0; border-radius: 16u 0 0 16u; background: rgb(var(--acc));
  background-image: linear-gradient(90deg, rgba(255, 255, 255, 0) 0%, rgba(255, 255, 255, 0.22) 100%); }
.atmo-ui .btext { position: absolute; left: 0; top: 0; bottom: 0; width: 100%; display: flex; align-items: center;
  justify-content: center; font-family: var(--f-med); font-size: 13u; color: var(--text); white-space: nowrap;
  pointer-events: none; }
.atmo-ui .btext.on { color: var(--on-acc); left: 0; width: var(--barw); }  /* (centred where the other is) */
.atmo-ui .bclip { position: absolute; left: 0; top: 0; bottom: 0; overflow: hidden; pointer-events: none; }
.atmo-ui .control { display: flex; align-items: center; flex: 0 0 auto; width: 256u; }
/* (a switch takes only its own width: the name has the rest) */
.atmo-ui .control.switchctl { justify-content: flex-end; width: auto; }
/* an experimental setting's mark */
.atmo-ui .named { display: inline-flex; align-items: center; }
.atmo-ui .exp { display: inline-flex; margin-left: 6u; color: rgb(var(--exp)); }
.atmo-ui .exp svg { width: 14u; height: 14u; }
.atmo-ui.h .control { width: 296u; }
.atmo-ui.h .control.switchctl { width: auto; }
/* buttons: pills; the main one ink, the others a soft fill */
.atmo-ui .btn { display: inline-flex; align-items: center; justify-content: center; height: 34u; padding: 0 16u;
  border-radius: 17u; cursor: pointer; font-family: var(--f-med); font-size: 13u; color: var(--text);
  border: 1px solid transparent; background: var(--fill); }
.atmo-ui .btn:hover { border-color: var(--b4); }
.atmo-ui .btn.primary { color: var(--on-ink); background: rgb(var(--ink)); }
.atmo-ui .btn.primary:hover { border-color: rgb(var(--acc)); }
.atmo-ui .btn.armed { color: rgb(var(--dawn)); border-color: rgba(var(--dawn), 0.7); background: rgba(var(--dawn), 0.1); }
.atmo-ui .btn.danger { color: rgb(var(--rose)); background: rgba(var(--rose), 0.1); }
.atmo-ui .btn.inert { opacity: 0.35; cursor: default; }
.atmo-ui .btn.chosen { color: var(--on-ink); background: rgb(var(--ink)); }
.atmo-ui .btn + .btn { margin-left: 6u; }
.atmo-ui .tag { display: inline-block; font-family: var(--f-med); font-size: 10u; letter-spacing: 0.05em;
  color: var(--text-2); padding: 2u 8u; border-radius: 9u; background: var(--fill); white-space: nowrap; }
.atmo-ui .tag.unsaved { color: rgb(var(--dawn)); background: rgba(var(--dawn), 0.14); }
/* (shared from this PC) */
.atmo-ui .tag.mine { margin-left: 6u; color: rgb(var(--acc-mark)); background: rgba(var(--acc), 0.14); }
.atmo-ui .dot { display: inline-block; width: 8u; height: 8u; border-radius: 4u; margin-right: 7u; flex: 0 0 auto; }
.atmo-ui .dot.ok { background: rgb(var(--ok)); }
.atmo-ui .dot.wait { background: rgb(var(--dawn)); }
.atmo-ui .field { width: 100%; height: 36u; padding: 0 16u; border-radius: 18u; font-family: var(--f-reg); font-size: 14u;
  color: var(--text); background: var(--field); border: 1px solid var(--b2); outline: none; }
.atmo-ui .field:focus { border-color: rgb(var(--acc)); }

/* the overview's preset chips: pills, the active one ink */
.atmo-ui .chips { display: flex; flex-wrap: wrap; margin: 4u -3u 0; }
.atmo-ui .chip { margin: 3u; padding: 7u 14u; border-radius: 17u; cursor: pointer; font-size: 13u;
  border: 1px solid transparent; color: var(--text-2); background: var(--fill); }
.atmo-ui .chip:hover { border-color: var(--b4); }
.atmo-ui .chip.on { color: var(--on-ink); background: rgb(var(--ink)); }
.atmo-ui .chip.armed { color: rgb(var(--dawn)); border-color: rgba(var(--dawn), 0.7); background: rgba(var(--dawn), 0.1); }


/* forms, notes and a page's actions */
.atmo-ui .fieldrow { display: flex; align-items: center; margin: 6u 0; }
.atmo-ui .fieldrow .field { flex: 1 1 auto; min-width: 0; }
.atmo-ui .fieldrow .btn { margin-left: 10u; flex: 0 0 auto; }
.atmo-ui .actions { display: flex; align-items: center; flex-wrap: wrap; margin-top: 12u; }
.atmo-ui .actions .muted { margin-right: 10u; font-size: 13u; }
.atmo-ui .actions .btn + .muted { margin: 0 0 0 10u; }
.atmo-ui .actions.end { justify-content: flex-end; }
.atmo-ui .btns { display: flex; flex: 0 0 auto; align-items: center; flex-wrap: wrap; justify-content: flex-end; }
.atmo-ui .btn svg { width: 15u; height: 15u; margin-right: 7u; flex: 0 0 auto; }
.atmo-ui .about { margin: 0 0 8u; font-size: 14u; line-height: 1.45; color: var(--text-2); }
.atmo-ui .btn.small { height: 28u; padding: 0 12u; font-size: 12u; border-radius: 14u; }
.atmo-ui .note { margin-top: 8u; font-size: 13u; color: var(--text-2); }
.atmo-ui .note.warn { color: rgb(var(--dawn)); }
.atmo-ui .lines { white-space: pre-wrap; }
.atmo-ui .intro { font-size: 13u; margin-bottom: 8u; }
.atmo-ui .notice { display: flex; align-items: center; justify-content: space-between; margin-bottom: 12u; padding: 10u 16u;
  border-radius: 18u; background: rgba(var(--dawn), 0.14); color: var(--text); font-size: 13u; }
.atmo-ui .notice .btn { margin-left: 10u; flex: 0 0 auto; }
.atmo-ui .choice { display: flex; flex-wrap: wrap; margin: 4u -3u 4u; }
/* presets: a preset's row, the question when it lacks settings */
.atmo-ui .preset-row .pn { margin-right: 10u; }
.atmo-ui .tip-line { font-size: 12u; color: var(--muted); margin-top: 2u; }
.atmo-ui .ask { margin: 2u 0 10u; padding: 12u 14u; border-radius: 16u; background: rgba(var(--dawn), 0.12);
  font-size: 13u; line-height: 1.4; color: var(--text-2); }
.atmo-ui .ask .btns { justify-content: flex-start; margin-top: 10u; }
/* Community Presets: an entry, its author line, its description */
.atmo-ui .shared { padding: 12u 0; border-top: 1px solid var(--b1); }
.atmo-ui .shared:first-child { border-top: none; }
.atmo-ui .shared .label { display: flex; align-items: baseline; flex-wrap: wrap; }
.atmo-ui .shared .pn { font-family: var(--f-med); font-size: 15u; color: var(--text); margin-right: 10u; }
.atmo-ui .shared .by { font-size: 12u; color: var(--muted); }
.atmo-ui .shared-desc { font-size: 13u; color: var(--text-2); margin-top: 4u; line-height: 1.4; }
.atmo-ui .shared .more { min-height: 30u; border-top: none; }
.atmo-ui .shared .btns { justify-content: flex-start; margin-top: 4u; }
.atmo-ui .shared .meta { margin-top: 3u; font-size: 12u; color: var(--muted); }
.atmo-ui .shared .differs { margin-top: 4u; font-size: 12u; line-height: 1.35; color: rgb(var(--dawn)); }
/* its heading's icons (search, sort, versions), their menus, the search field, what's shown; the pages */
.atmo-ui .card-head { display: flex; align-items: center; justify-content: space-between; padding: 6u 10u 0 0; }
.atmo-ui .card-head .sec-title { display: flex; align-items: center; padding: 8u 0 0 18u; }
.atmo-ui .tools { display: flex; align-items: center; flex: 0 0 auto; }
.atmo-ui .drop { position: relative; }
.atmo-ui .tool { display: flex; align-items: center; justify-content: center; width: 34u; height: 34u; margin-left: 4u;
  border-radius: 17u; cursor: pointer; color: var(--text-2); background: var(--fill); }
.atmo-ui .tool svg { width: 17u; height: 17u; }
.atmo-ui .tool:hover { color: var(--text); }
.atmo-ui .tool.set { color: var(--on-acc); background: rgb(var(--acc)); }
.atmo-ui .tool.open { color: var(--on-ink); background: rgb(var(--ink)); }
.atmo-ui .menu { position: absolute; top: 40u; right: 0; z-index: 10; width: 264u; padding: 6u; border-radius: 18u;
  border: 1px solid var(--b2); background: var(--card); box-shadow: var(--menu-shadow); }
.atmo-ui .menu .item { display: flex; align-items: flex-start; padding: 8u 12u 8u 8u; border-radius: 12u; cursor: pointer;
  font-size: 13u; color: var(--text-2); }
.atmo-ui .menu .item:hover { background: var(--fill); }
.atmo-ui .menu .item.on { color: var(--text); }
.atmo-ui .menu .tick { flex: 0 0 auto; width: 16u; height: 16u; margin-right: 8u; color: rgb(var(--acc)); }
.atmo-ui .menu .tick svg { width: 16u; height: 16u; }
.atmo-ui .menu .text { flex: 1 1 auto; min-width: 0; }
.atmo-ui .menu .sub { margin-top: 2u; font-size: 11u; line-height: 1.3; color: var(--muted); }
.atmo-ui .menu .sub.warn { color: rgb(var(--dawn)); }
.atmo-ui .searchrow { display: flex; align-items: center; margin: 4u 0 8u; }
.atmo-ui .searchrow .field { flex: 1 1 auto; min-width: 0; }
.atmo-ui .searchrow .tool { flex: 0 0 auto; margin-left: 6u; }
.atmo-ui .status { margin: 0 0 4u; font-size: 12u; }
.atmo-ui .pager { display: flex; align-items: center; justify-content: space-between; margin-top: 4u; padding-top: 10u;
  border-top: 1px solid var(--b1); }
.atmo-ui .pager .muted { flex: 1 1 auto; text-align: center; font-size: 12u; }
.atmo-ui .pager .btn { flex: 0 0 auto; }
/* hotkeys: the keys over the buttons, at the right */
.atmo-ui .hotkey .hk { flex: 0 0 auto; display: flex; flex-direction: column; align-items: flex-end; }
.atmo-ui .hotkey .keys { font-family: var(--f-med); font-size: 13u; margin-bottom: 6u; padding: 4u 11u;
  border-radius: 9u; color: var(--text); background: var(--fill); }
.atmo-ui .hotkey .keys.none { font-family: var(--f-reg); color: var(--muted); }
.atmo-ui .hotkey .keys.learning { color: rgb(var(--dawn)); }

/* a sheet over the app (What's new, the performance report): between the status bar and the dock button */
.atmo-ui .sheet { position: absolute; top: 33u; bottom: 47u; left: 0; right: 0; z-index: 20; background: var(--scrim); }
.atmo-ui .sheet-card { position: absolute; top: 12u; bottom: 12u; left: 12u; right: 12u; max-width: 640u; margin: 0 auto;
  display: flex; flex-direction: column; border-radius: 24u; border: 1px solid var(--b2); background: var(--card);
  box-shadow: var(--menu-shadow); overflow: hidden; }
.atmo-ui .sheet-head { flex: 0 0 auto; display: flex; align-items: center; justify-content: space-between;
  padding: 14u 12u 10u 20u; }
.atmo-ui .sheet-head h2 { margin: 0; font-family: var(--f-med); font-weight: normal; font-size: 18u; color: var(--text); }
.atmo-ui .sheet-head .icon-btn { width: 32u; height: 32u; border-radius: 16u; background: var(--fill); color: var(--text-2); }
.atmo-ui .sheet-body { flex: 1 1 auto; min-height: 0; overflow-y: auto; padding: 4u 20u 20u; }
.atmo-ui .news-item { margin-bottom: 14u; }
.atmo-ui .news-about { margin-top: 16u; }
.atmo-ui .news-head { font-family: var(--f-med); font-size: 15u; color: var(--text); margin-bottom: 4u; }
.atmo-ui .news-text { font-size: 14u; line-height: 1.45; color: var(--text-2); margin-bottom: 8u; }
.atmo-ui .news-text.small { font-size: 12u; color: var(--muted); }
.atmo-ui .news-version { margin: 12u 0; }
.atmo-ui .news-release { font-family: var(--f-med); font-size: 14u; color: var(--text); margin-bottom: 4u; }
.atmo-ui .news-line { font-size: 13u; line-height: 1.4; color: var(--text-2); margin-bottom: 4u; }
.atmo-ui .news-label { color: var(--text); }
.atmo-ui .q { font-size: 13u; color: var(--text-2); margin-top: 14u; }
.atmo-ui .steps { margin: 6u 0 0; padding-left: 20u; font-size: 14u; line-height: 1.45; color: var(--text-2); }
.atmo-ui .steps li { margin-bottom: 6u; }
.atmo-ui .details { margin: 4u 0 8u; padding: 10u 12u; border-radius: 12u; font-size: 11u; color: var(--text-2);
  white-space: pre-wrap; word-wrap: break-word; background: var(--fill); }

/* the performance report */
.atmo-ui .progress { height: 8u; border-radius: 4u; background: var(--fill); overflow: hidden; margin: 10u 0; }
.atmo-ui .progress > div { height: 100%; border-radius: 4u; background: rgb(var(--acc)); }

/* the Tools page's Settings and About cards: a name with a line under it, the button or the value at the right */
.atmo-ui .row.line { min-height: 48u; padding: 9u 0; }
.atmo-ui .row.line > .btn, .atmo-ui .row.line > .val { flex: 0 0 auto; }
.atmo-ui .row .rdesc { margin-top: 3u; font-size: 12u; line-height: 1.4; color: var(--text-2); }
.atmo-ui .row .val { display: flex; align-items: center; height: 28u; padding: 0 12u; border-radius: 14u;
  font-family: var(--f-med); font-size: 13u; color: var(--text); background: var(--fill); }
.atmo-ui .row .val.none { font-family: var(--f-reg); color: var(--muted); }
.atmo-ui .row .val.bad { color: rgb(var(--storm)); background: rgba(var(--storm), 0.12); }
.atmo-ui .row .val .dot { width: 7u; height: 7u; border-radius: 4u; margin-right: 7u; background: rgb(var(--aurora));
  -webkit-animation: atmo-pulse 1.6s ease-in-out infinite; animation: atmo-pulse 1.6s ease-in-out infinite; }
`);

  // src/ui/toolsPage.ts
  function toolsPage(scope, store, theme, open) {
    let live = new Value(!1);
    scope.add(store.state.watch((s) => live.set(!!s)));
    let look = (name, label) => {
      let b = button(scope, label, "", () => theme.set(name));
      return scope.add(theme.watch((t) => {
        b.className = `btn${t === name ? " chosen" : ""}`;
      })), b;
    }, appearance = h(
      "div",
      { class: "tile sun half" },
      tileLabel("contrast", "Appearance"),
      h("div", { class: "actions" }, look("auto", "Auto"), look("dark", "Dark"), look("light", "Light")),
      h("p", { class: "tp", text: "Auto: light by day in the sim, dark at dawn, dusk and night." })
    ), report = h(
      "div",
      { class: "tile sky half" },
      tileLabel("tools", "Performance Report"),
      h("div", { class: "big", text: "~1 minute" }),
      h("p", { class: "tp", text: "Measures what the mod costs on your PC, with it and without, and if you like sends me the result. Best in a view with clouds." }),
      h("div", { class: "actions" }, button(scope, "Open", "primary", () => open("report"), live))
    ), news = h(
      "div",
      { class: "tile dusk half" },
      tileLabel("info", "What's New"),
      h("div", { class: "big", text: `Version ${WHATS_NEW.release}` }),
      h("p", { class: "tp", text: "What this version brings, and the changes in earlier ones." }),
      h("div", { class: "actions" }, button(scope, "Open", "primary", () => open("news")))
    ), bug = h(
      "div",
      { class: "tile aurora half" },
      tileLabel("bug", "Report a Bug"),
      h("div", { class: "big", text: "On GitHub" }),
      h("p", { class: "tp", text: "Opens a new issue in your PC's browser, with the mod's versions filled in. You need a GitHub account. How to see it, and a screenshot, help most." }),
      h("div", { class: "actions" }, button(scope, "Open an issue", "primary", () => {
        let s = store.state.get();
        store.host.openUrl(bugReportUrl({
          app: store.host.version,
          addon: s ? s.version : void 0,
          modOn: s ? !!s.enabled : void 0
        }));
      }))
    ), line = (name, desc, end) => h("div", { class: "row line" }, h("div", { class: "text" }, h("div", { class: "label", text: name }), desc), end), reloadDesc = h("div", { class: "rdesc" });
    scope.add(store.state.watch((s) => {
      let k = s && s.hotkeys ? s.hotkeys.reload : "Ctrl+Shift+F10";
      reloadDesc.textContent = `After editing it by hand.${k ? ` Key: ${k}` : ""}`;
    }));
    let allKeys = TABS.reduce((all, t) => all.concat(t.settings.map((s) => s.key)), []), file = section(
      "Settings",
      "sliders",
      line("Reload tunables.ini", reloadDesc, button(scope, "Reload", "small", () => store.reload(), live)),
      line(
        "Reset all settings",
        h("div", { class: "rdesc", text: "Every setting back to its default." }),
        twoTaps(scope, "Reset", "Tap again", "small danger", () => store.reset(allKeys), () => !0, live)
      )
    ), appVal = h("div", { class: "val", text: store.host.version }), addonVal = h("div", { class: "val" });
    scope.add(store.state.watch((s) => {
      addonVal.textContent = s ? s.version || "An older one" : "Not connected", addonVal.className = `val${s && s.version ? "" : " none"}`;
    }));
    let linkVal = h("div", { class: "val" });
    scope.add(store.link.watch((l) => {
      let polling = /^running/.test(l) && !/failed/.test(l), failed = /failed: /.test(l) || /^CommBus unavailable/.test(l);
      linkVal.innerHTML = "", polling && linkVal.appendChild(h("span", { class: "dot" })), linkVal.appendChild(document.createTextNode(polling ? "Live" : failed ? "Failed" : "Not started")), linkVal.className = `val${polling ? "" : failed ? " bad" : " none"}`;
    }));
    let about = section(
      "About",
      "info",
      line("EFB app", null, appVal),
      line("Add-on", null, addonVal),
      line("METAR link", null, linkVal)
    );
    return h(
      "div",
      null,
      h("div", { class: "tiles" }, report, news, bug, appearance),
      h("div", { class: "cols" }, file, about)
    );
  }

  // src/ui/app.ts
  var STYLE_ID = "atmo-ui-style", PAGE_KEY = "atmo-ui-page", THEME_KEY = "atmo-ui-theme", AUTO_THEME_MS = 3e4, BASE_PX = 624, PAGES = [
    { id: "overview", title: "Overview", short: "Home", sub: "See the mod at a glance" },
    { id: "sky", title: "Sky & Haze", short: "Sky & Haze", sub: "Customize the haze and the sky's colours" },
    { id: "clouds", title: "Clouds", short: "Clouds", sub: "Change the clouds' lighting, shape and weather" },
    { id: "presets", title: "Presets", short: "Presets", sub: "Manage, share and discover presets" },
    { id: "keys", title: "Hotkeys", short: "Keys", sub: "Choose your own keys for the mod" },
    { id: "tools", title: "Tools", short: "Tools", sub: "Measure performance, report a bug and more" }
  ], ICON_OF = {
    overview: "overview",
    sky: "sky",
    clouds: "clouds",
    presets: "presets",
    keys: "keys",
    tools: "tools"
  }, DRAG_SLOP = 6;
  function dragToScroll(scope, el) {
    let startY = 0, startTop = 0, dragging = !1, down = !1, slop = () => DRAG_SLOP * (parseFloat(getComputedStyle(el).getPropertyValue("--u")) || 1), move = (e) => {
      let dy = e.clientY - startY;
      !dragging && Math.abs(dy) > slop() && (dragging = !0), dragging && (el.scrollTop = startTop - dy, e.preventDefault());
    }, up = () => {
      down = !1, document.removeEventListener("mousemove", move), document.removeEventListener("mouseup", up), dragging && setTimeout(() => {
        dragging = !1;
      }, 0);
    };
    scope.listen(el, "mousedown", (e) => {
      let m = e;
      m.button !== 0 || m.target.tagName === "INPUT" || (down = !0, dragging = !1, startY = m.clientY, startTop = el.scrollTop, document.addEventListener("mousemove", move), document.addEventListener("mouseup", up));
    });
    let swallow = (e) => {
      dragging && (e.stopPropagation(), e.preventDefault());
    };
    el.addEventListener("click", swallow, !0), scope.add(() => {
      el.removeEventListener("click", swallow, !0), down && up();
    });
  }
  function mount(root, host) {
    let scope = new Scope(), style = document.getElementById(STYLE_ID);
    style || (style = h("style"), style.id = STYLE_ID, document.head.appendChild(style)), style.textContent = UI_CSS;
    let store = new Store(host);
    scope.add(() => store.dispose());
    let devHook = setTimeout(() => {
      let w = window;
    }, 0);
    scope.add(() => {
      clearTimeout(devHook);
    });
    let saved = host.load(PAGE_KEY), page = new Value(PAGES.some((p) => p.id === saved) ? saved : "overview");
    scope.add(page.watch((p) => host.save(PAGE_KEY, p)));
    let focusName = new Value(0), latest = latestRelease(host), storedTheme = host.load(THEME_KEY), theme = new Value(storedTheme && THEME_CHOICES.indexOf(storedTheme) >= 0 ? storedTheme : "auto");
    scope.add(theme.watch((t) => host.save(THEME_KEY, t)));
    let variant = new Value("dark"), pickVariant = () => variant.set(theme.get() !== "auto" ? theme.get() : Number(host.simvar("E:TIME OF DAY", "enum")) === 1 ? "light" : "dark");
    scope.add(theme.watch(pickVariant));
    let dayTimer = setInterval(() => theme.get() === "auto" && pickVariant(), AUTO_THEME_MS);
    scope.add(() => clearInterval(dayTimer));
    let jump = new Value(""), go = (id, target = "") => {
      jump.set(target), page.set(id);
    }, sheetName = new Value(whatsNewDue(host.load(WHATS_NEW_KEY)) ? "news" : ""), report = new PerfReportModel((data) => host.send(data), () => {
      let s = store.state.get();
      return {
        version: host.version,
        metar: store.metar.get(),
        weather: s && s.weather || "",
        altitudeFt: host.simvar("PLANE ALTITUDE", "feet"),
        aglFt: host.simvar("PLANE ALT ABOVE GROUND", "feet"),
        changed: store.changedFromDefaults(),
        defaultPreset: sameName(store.preset, PRESET_DEFAULT) && store.presetSaved && !store.unconfirmed
      };
    }, host.reportTransport);
    scope.add(store.state.watch((s) => report.onReport(s ? s.report : void 0))), scope.add(report.open.watch((o) => {
      o ? sheetName.set("report") : sheetName.get() === "report" && sheetName.set("");
    }));
    let openSheet = (s) => {
      s === "report" ? report.show() : sheetName.set(s);
    }, community = host.communityApi || WEB_COMMUNITY, sharing = "", sharingTarget = "", openShare = (name, target = "") => {
      sharing = name, sharingTarget = target, sheetName.set("share");
    }, enabled = new Value(!1);
    scope.add(store.state.watch((s) => enabled.set(!!s && !!s.enabled)));
    let stateText = h("span", { class: "state" });
    scope.add(store.state.watch((s) => {
      stateText.textContent = s ? s.enabled ? "On" : "Off" : "waiting";
    }));
    let brand = h(
      "div",
      { class: "brand" },
      h("div", { class: "mark" }, icon("brand")),
      h("div", { class: "name", text: "AtmosphereMod" })
    ), modRow = h(
      "div",
      { class: "modrow" },
      h("span", { class: "modlabel", text: "Mod" }),
      stateText,
      switchEl(scope, enabled, () => store.setEnabled(!enabled.get()))
    );
    scope.add(store.state.watch((s) => {
      let key = s && s.hotkeys ? s.hotkeys.toggle : "Ctrl+Shift+F9";
      modRow.title = `The whole mod on or off${key ? ` (${key})` : ""}. Off: the sim's own shaders, to compare.`;
    }));
    let tabs = h("div", { class: "tabs" });
    for (let p of PAGES) {
      let tab = h("div", { class: "tab", title: p.title }, icon(ICON_OF[p.id]), h("span", { text: "" }));
      scope.listen(tab, "click", () => go(p.id)), scope.add(page.watch((cur) => {
        tab.className = `tab${cur === p.id ? " on" : ""}`;
      })), tabs.appendChild(tab);
    }
    let nav = h("div", { class: "nav" }, brand, modRow, tabs), title = h("h1"), sub = h("p"), scroll = h("div", { class: "scroll" }), pname = h("div", { class: "pname" }), pstate = h("span", { class: "pstate" }), unsaved = new Value(!1), undo = twoTaps(scope, "Undo", "Undo all? Tap again", "", () => store.undo(), () => !0, unsaved), saveLabel = new Value("Save"), save = button(scope, saveLabel, "primary", () => {
      store.canSaveInPlace ? store.saveInPlace() : (page.set("presets"), focusName.set(focusName.get() + 1));
    }), preset = h(
      "div",
      { class: "preset saved" },
      h("div", { class: "pinfo" }, h("div", { class: "plabel", text: "PRESET" }), pname),
      pstate,
      undo,
      save
    );
    scope.add(store.state.watch((s) => {
      let changed = !!s && s.presetSaved === !1;
      unsaved.set(changed), pname.textContent = s ? store.preset || "none" : "waiting for the add-on", pstate.textContent = !s || !store.preset ? "" : changed ? "Unsaved" : "Saved", saveLabel.set(store.canSaveInPlace ? "Save" : "Save as ..."), preset.className = `preset ${changed ? "unsaved" : "saved"}`;
    }));
    let main = h(
      "div",
      { class: "main" },
      h("div", { class: "head" }, h("div", { class: "titles" }, title, sub), preset),
      scroll
    ), pageScope, ui = h("div", { class: "atmo-ui" }, nav, main), render = () => {
      let def = PAGES.filter((p) => p.id === page.get())[0] || PAGES[0];
      pageScope && pageScope.dispose(), pageScope = new Scope(), title.textContent = def.title, sub.textContent = def.sub, scroll.innerHTML = "", scroll.scrollTop = 0;
      let ps = pageScope;
      scroll.appendChild(def.id === "overview" ? overviewPage(ps, store, go, latest) : def.id === "sky" ? settingsPage(ps, store, SKY_TABS()) : def.id === "clouds" ? settingsPage(ps, store, CLOUD_TABS(), !0) : def.id === "presets" ? presetsPage(ps, store, focusName, community, openShare, jump) : def.id === "keys" ? hotkeysPage(ps, store) : toolsPage(ps, store, theme, openSheet));
    };
    scope.add(page.watch(render)), dragToScroll(scope, scroll), scope.add(() => pageScope && pageScope.dispose());
    let sheetScope, shown2, closeNews = () => {
      host.save(WHATS_NEW_KEY, closedValue()), sheetName.set("");
    };
    scope.add(sheetName.watch((name) => {
      sheetScope && (sheetScope.dispose(), sheetScope = void 0), shown2 && shown2.el.parentNode && shown2.el.parentNode.removeChild(shown2.el), shown2 = void 0, name !== "" && (sheetScope = new Scope(), shown2 = name === "news" ? whatsNewSheet(sheetScope, closeNews, (url) => host.openUrl(url)) : name === "share" ? shareSheet(sheetScope, store, sharing, community, () => sheetName.set(""), sharingTarget) : reportSheet(sheetScope, store, report), dragToScroll(sheetScope, shown2.body), ui.appendChild(shown2.el));
    })), scope.add(() => sheetScope && sheetScope.dispose());
    let classes = () => {
      let p = store.panel.get();
      ui.className = `atmo-ui ${p.vertical ? "v" : "h"} s${p.size} ${variant.get()} pg-${page.get()}`;
    };
    scope.add(variant.watch(classes)), scope.add(page.watch(classes));
    let dockColour = () => {
      let dock = document.querySelector(".efb .dock"), c = dock ? getComputedStyle(dock).backgroundColor : "";
      c && c !== "transparent" && !/^rgba\(.*,\s*0\)$/.test(c) && ui.style.setProperty("--efb-dock", c);
    };
    return scope.add(store.panel.watch((p) => {
      let u = p.width > 0 ? Math.min(p.width, p.height) / BASE_PX : 1;
      ui.style.setProperty("--u", u.toFixed(4)), classes(), dockColour();
      for (let i = 0; i < PAGES.length; i++)
        tabs.children[i].lastChild.textContent = p.vertical ? PAGES[i].short : PAGES[i].title;
    })), root.appendChild(ui), () => {
      scope.dispose(), ui.parentNode && ui.parentNode.removeChild(ui);
    };
  }

  // src/ui/host.ts
  function sizeOf(width, height) {
    let short = Math.min(width, height);
    return short < 685 ? 0 : short < 805 ? 1 : 2;
  }

  // src/ui/sim.ts
  var EVENT_SETTINGS = "AtmosphereMod.Settings", EVENT_STATE = "AtmosphereMod.State", RELAYOUT_MS = 250, tablet = () => window, FIELD_ID = "atmo-ui-text", SimHost = class {
    constructor(bridge, area) {
      this.bridge = bridge;
      this.area = area;
      this.drops = [];
      this.states = [];
      this.panels = [];
      this.fromOs = (t) => this.text && this.text.text && this.text.text(String(t));
      this.outside = () => this.text && this.text.outside && this.text.outside();
      this.version = bridge.version, this.drops.push(bridge.listen(EVENT_STATE, (args) => {
        let s;
        try {
          s = JSON.parse(args);
        } catch (e) {
          return;
        }
        this.states.slice().forEach((cb) => cb(s));
      })), this.drops.push(bridge.onRelayout(() => this.relayout()));
    }
    /** The UI unmounted (or reloaded): every listener off, the keyboard given back. */
    dispose() {
      this.text && this.textFocus(!1), this.drops.forEach((d) => d()), this.drops.length = 0;
    }
    send(data) {
      this.bridge.send(EVENT_SETTINGS, data);
    }
    onState(callback) {
      return this.states.push(callback), () => drop(this.states, callback);
    }
    onMetar(callback) {
      return this.bridge.onAirport(callback);
    }
    onLinkStatus(callback) {
      return this.bridge.onStatus(callback);
    }
    onPanel(callback) {
      return this.panels.push(callback), callback(this.panel()), () => drop(this.panels, callback);
    }
    /** The tablet changed: the area again, now and once the EFB has laid it out. */
    relayout() {
      let tell = () => {
        let p = this.panel();
        this.panels.slice().forEach((cb) => cb(p));
      };
      tell(), setTimeout(tell, RELAYOUT_MS);
    }
    panel() {
      let g = tablet(), info = g.PanelInfo, area = this.area(), w = info ? info.size.width.get() : area ? area.offsetWidth : 0, h2 = info ? info.size.height.get() : area ? area.offsetHeight : 0, efb = g.EFB_API && g.EFB_API.efbSettingsManager, setting = efb ? Number(efb.getSetting("efbSize").get()) : NaN;
      return {
        width: w,
        height: h2,
        vertical: info ? info.orientation.get() === 0 : h2 >= w,
        size: setting >= 0 && setting <= 2 ? setting : sizeOf(w, h2)
      };
    }
    simvar(name, unit) {
      let sv = tablet().SimVar;
      return sv ? Number(sv.GetSimVarValue(name, unit)) : 0;
    }
    openUrl(url) {
      let c = tablet().Coherent;
      c && c.call && c.call("OPEN_WEB_BROWSER", url);
    }
    textFocus(focused, events) {
      let c = tablet().Coherent;
      !c || !c.trigger || (focused ? (this.text || (c.trigger("FOCUS_INPUT_FIELD", {
        title: "Title",
        description: "",
        default_text: "",
        is_numeric: !1,
        is_efb: !0
      }), c.on && (c.on("mousePressOutsideView", this.outside), c.on("SetInputTextFromOS", this.fromOs))), this.text = events || {}) : this.text && (this.text = void 0, c.trigger("UNFOCUS_INPUT_FIELD", FIELD_ID), c.off && (c.off("mousePressOutsideView", this.outside), c.off("SetInputTextFromOS", this.fromOs))));
    }
    load(key) {
      let get = tablet().GetStoredData, v = get ? get(key) : void 0;
      return typeof v == "string" && v !== "" ? v : void 0;
    }
    save(key, value) {
      let set = tablet().SetStoredData;
      set && set(key, value);
    }
  };
  function drop(list, item) {
    let i = list.indexOf(item);
    i >= 0 && list.splice(i, 1);
  }

  // src/ui/main.ts
  function mountInSim(root, bridge) {
    let host = new SimHost(bridge, () => root), unmount = mount(root, host);
    return () => {
      unmount(), host.dispose();
    };
  }
  window.AtmoUI = {
    mount,
    mountInSim,
    build: "2026-11-21T19:59:08.882Z"
  };
})();
