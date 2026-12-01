// SkyWeave interactive controls and progressive MSFS capture loader

// 1. Before / After Slider + Fader Level Sync
const range = document.getElementById('heroCompareRange') as HTMLInputElement | null;
const clip = document.getElementById('heroCompareClip') as HTMLElement | null;
const divider = document.getElementById('heroCompareDivider') as HTMLElement | null;

if (range && clip && divider) {
  const syncCompare = () => {
    const val = Number(range.value);
    clip.style.clipPath = `inset(0 0 0 ${val}%)`;
    divider.style.left = `${val}%`;
  };
  range.addEventListener('input', syncCompare);
  syncCompare();
}

const setFader = (idSuffix: string, value: string, pct: number) => {
  const valEl = document.getElementById(`val${idSuffix}`);
  const barEl = document.getElementById(`bar${idSuffix}`) as HTMLElement | null;
  const capEl = document.getElementById(`cap${idSuffix}`) as HTMLElement | null;
  if (valEl) valEl.textContent = value;
  const clamped = Math.max(8, Math.min(92, pct));
  if (barEl) barEl.style.transform = `scaleY(${(clamped / 100).toFixed(3)})`;
  if (capEl) capEl.style.transform = `translate(-50%, -${Math.round(clamped * 1.12)}px)`;
};

setFader('Motion', '100', 62);
setFader('Haze', '3.8', 48);
setFader('Ozone', '340', 70);

// 2. Accessible Switcher Tabs (Operation Modes & Keyless Sources)
document.querySelectorAll<HTMLElement>('[data-switch]').forEach((block) => {
  const tabs = Array.from(block.querySelectorAll<HTMLButtonElement>('[role="tab"]'));
  const panels = Array.from(block.querySelectorAll<HTMLElement>('[role="tabpanel"]'));

  const activateTab = (tab: HTMLButtonElement) => {
    const targetId = tab.getAttribute('aria-controls');
    tabs.forEach((t) => {
      const selected = t === tab;
      t.setAttribute('aria-selected', String(selected));
      t.tabIndex = selected ? 0 : -1;
    });
    panels.forEach((p) => {
      p.hidden = p.id !== targetId;
    });

    if (block.dataset.switch === 'modes') {
      const heroTitle = document.getElementById('heroModeTitle');
      const heroMetar = document.getElementById('heroMetarCode');
      if (heroTitle && tab.dataset.mode) heroTitle.textContent = tab.dataset.mode;
      if (heroMetar && tab.dataset.metar) heroMetar.textContent = tab.dataset.metar;
      if (tab.dataset.motion) setFader('Motion', tab.dataset.motion, Number(tab.dataset.motion) * 0.55);
      if (tab.dataset.haze) setFader('Haze', tab.dataset.haze, Number(tab.dataset.haze) * 12);
      if (tab.dataset.ozone) setFader('Ozone', tab.dataset.ozone, (Number(tab.dataset.ozone) / 450) * 100);
    }
  };

  tabs.forEach((tab, idx) => {
    tab.addEventListener('click', () => activateTab(tab));
    tab.addEventListener('keydown', (e) => {
      let nextIdx = -1;
      if (e.key === 'ArrowRight') nextIdx = (idx + 1) % tabs.length;
      else if (e.key === 'ArrowLeft') nextIdx = (idx - 1 + tabs.length) % tabs.length;
      if (nextIdx >= 0) {
        e.preventDefault();
        tabs[nextIdx].focus();
        activateTab(tabs[nextIdx]);
      }
    });
  });
});

// 3. Interactive GA / Airliner Motion Profile Presets & Sliders
const motionState = {
  ga: { overall: 100, gusts: 110, thermals: 120, turbulence: 100, rotation: 105 },
  airliner: { overall: 85, gusts: 90, thermals: 65, turbulence: 95, rotation: 80 }
};
let activeCategory: 'ga' | 'airliner' = 'ga';

const presetScales: Record<string, Record<string, number>> = {
  light: { overall: 55, gusts: 65, thermals: 65, turbulence: 55, rotation: 65 },
  realistic: { overall: 100, gusts: 100, thermals: 100, turbulence: 100, rotation: 100 },
  strong: { overall: 145, gusts: 140, thermals: 150, turbulence: 145, rotation: 135 }
};

const syncSliders = () => {
  const vals = motionState[activeCategory];
  document.querySelectorAll<HTMLInputElement>('[data-axis]').forEach((input) => {
    const axis = input.dataset.axis as keyof typeof vals;
    if (axis && axis in vals) {
      input.value = String(vals[axis]);
      const out = input.parentElement?.querySelector('.slider-num');
      if (out) out.textContent = `${vals[axis]}%`;
    }
  });
};

document.querySelectorAll<HTMLButtonElement>('[data-cat]').forEach((btn) => {
  btn.addEventListener('click', () => {
    activeCategory = btn.dataset.cat === 'airliner' ? 'airliner' : 'ga';
    document.querySelectorAll<HTMLButtonElement>('[data-cat]').forEach((b) => {
      const on = b === btn;
      b.classList.toggle('is-active', on);
      b.setAttribute('aria-pressed', String(on));
    });
    syncSliders();
  });
});

document.querySelectorAll<HTMLButtonElement>('[data-preset]').forEach((btn) => {
  btn.addEventListener('click', () => {
    const key = btn.dataset.preset;
    if (!key || !presetScales[key]) return;
    motionState[activeCategory] = { ...presetScales[key] } as typeof motionState.ga;
    document.querySelectorAll<HTMLButtonElement>('[data-preset]').forEach((b) => b.classList.toggle('is-active', b === btn));
    syncSliders();
  });
});

document.querySelectorAll<HTMLInputElement>('[data-axis]').forEach((input) => {
  input.addEventListener('input', () => {
    const axis = input.dataset.axis as keyof typeof motionState.ga;
    const val = Number(input.value);
    if (axis) motionState[activeCategory][axis] = val;
    const out = input.parentElement?.querySelector('.slider-num');
    if (out) out.textContent = `${val}%`;
  });
});

syncSliders();

// 4. Seasonal Atmosphere Time-of-Day Switcher
const todReadouts: Record<string, string> = {
  dawn: 'Spring Dawn: BL Top 1.3 km, Haze 4.1x, Cloud Light C5 0.10',
  dusk: 'Autumn Dusk: BL Top 1.4 km, Haze 5.5x, Cloud Light C5 0.11',
  night: 'Winter Night: BL Top 0.8 km, Haze 2.7x, Night Cloud C5 0.025'
};

document.querySelectorAll<HTMLButtonElement>('[data-tod]').forEach((btn) => {
  btn.addEventListener('click', () => {
    const key = btn.dataset.tod;
    const readout = document.getElementById('atmoReadout');
    if (key && readout && todReadouts[key]) {
      readout.textContent = todReadouts[key];
      document.querySelectorAll<HTMLButtonElement>('[data-tod]').forEach((b) => b.classList.toggle('is-active', b === btn));
    }
  });
});

// 5. Auto-upgrade with real MSFS 2024 captures when dropped into /captures/
const baseImg = document.querySelector<HTMLImageElement>('.compare-img--base');
const topImg = document.querySelector<HTMLImageElement>('.compare-img--top');

const probeCapture = (url: string, onFound: (src: string) => void) => {
  const img = new Image();
  img.onload = () => {
    if (img.naturalWidth > 0) onFound(url);
  };
  img.src = url;
};

if (baseImg && topImg) {
  probeCapture('/captures/compare-msfs.jpg', (u) => { baseImg.src = u; });
  probeCapture('/captures/compare-direct.jpg', (u) => { topImg.src = u; });
}

probeCapture('/captures/atmo-horizon-after.jpg', (u) => {
  const slot = (window as unknown as { hallmarkSlots?: (m: Record<string, string>) => void }).hallmarkSlots;
  slot?.({ atmosphere: u });
});

// 6. Subtle nocturnal wind streaks on hero canvas
const canvas = document.getElementById('heroSkyCanvas') as HTMLCanvasElement | null;
if (canvas && !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
  const ctx = canvas.getContext('2d');
  if (ctx) {
    const streaks = Array.from({ length: 38 }, (_, i) => ({
      x: ((i * 97) % 100) / 100,
      y: ((i * 53) % 72) / 100,
      len: 18 + (i % 5) * 14,
      speed: 0.00018 + (i % 4) * 0.00009,
      alpha: 0.06 + (i % 3) * 0.04
    }));

    const resize = () => {
      canvas.width = canvas.clientWidth;
      canvas.height = canvas.clientHeight;
    };
    resize();
    window.addEventListener('resize', resize, { passive: true });

    let active = true;
    const io = new IntersectionObserver(([entry]) => {
      active = entry.isIntersecting;
    });
    io.observe(canvas);

    let last = performance.now();
    const tick = (now: number) => {
      const dt = Math.min(50, now - last);
      last = now;
      if (active) {
        const { width, height } = canvas;
        ctx.clearRect(0, 0, width, height);
        ctx.lineWidth = 1;
        for (const s of streaks) {
          s.x = (s.x + s.speed * dt) % 1.08;
          const x = s.x * width;
          const y = s.y * height;
          ctx.strokeStyle = `rgba(210, 224, 245, ${s.alpha})`;
          ctx.beginPath();
          ctx.moveTo(x, y);
          ctx.lineTo(x + s.len, y + s.len * 0.14);
          ctx.stroke();
        }
      }
      requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
  }
}
