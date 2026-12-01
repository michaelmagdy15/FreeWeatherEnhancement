const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');
const source = fs.readFileSync(path.join(__dirname, '../bridge/SkyWeaveWeatherBridge/html_ui/InGamePanels/SkyWeaveWeatherBridge/SkyWeaveWeatherBridge.js'), 'utf8');
let Bridge;
test('packaged transition method matches the tested source', () => {
    const method = text => text.slice(text.indexOf('    stepInterpolation() {'), text.indexOf('    renderShell() {')).replace(/\r\n/g, '\n');
    assert.equal(method(fs.readFileSync(path.join(__dirname, '../bridge/Packages/skyweave-weather-bridge-package/html_ui/InGamePanels/SkyWeaveWeatherBridge/SkyWeaveWeatherBridge.js'), 'utf8')), method(source));
});
vm.runInNewContext(source, {
    HTMLElement: class {}, customElements: { define: (_, type) => { Bridge = type; } },
    document: { querySelector: () => true }
});
const dv = value => ({ value });
const wind = (alt, degrees, speed) => ({ dvAltitude: dv(alt), dvAngleRad: dv(degrees * Math.PI / 180), dvSpeed: dv(speed), gustWaveData: { dvAngleRad: dv(degrees * Math.PI / 180), dvSpeedMultiplier: dv(1) } });
const cloud = (alt, coverage = 1) => ({ dvAltitudeBot: dv(alt), dvAltitudeTop: dv(alt + 1000), dvCoverageRatio: dv(coverage), dvDensityMultiplier: dv(coverage), dvCloudScatteringRatio: dv(0.5) });
test('cloud payload uses MSL meters converted to feet, not briefing AGL heights', () => {
    const b = new Bridge();
    const preset = b.createWeatherPreset({ temperatureCelsius: 10, altimeterHpa: 1013,
        humidityPercent: 50, precipitationRate: 0, thunderstormIntensity: 0, aerosolDensity: 0,
        cloudLayers: [{ baseMeters: 6434 * 0.3048, topMeters: 8434 * 0.3048,
            baseFeetAgl: 1000, topFeetAgl: 3000, density: 0.7, coveragePercent: 0.7 }] });
    assert.ok(Math.abs(preset.tCloudLayers[0].dvAltitudeBot.value - 6434) < 1e-8);
    assert.equal(preset.oSettings.bIsAltitudeAMGL, false);
});
test('changing from ground-relative to MSL does not interpolate incompatible heights', () => {
    const b = setup({ oSettings: { bIsAltitudeAMGL: true }, tCloudLayers: [cloud(1000)], tWindLayers: [wind(0, 0, 10)] },
        { oSettings: { bIsAltitudeAMGL: false }, tCloudLayers: [cloud(6434)], tWindLayers: [wind(5434, 0, 10)] });
    b.stepInterpolation();
    assert.equal(b.currentPreset.tCloudLayers[0].dvAltitudeBot.value, 6434);
    assert.equal(b.currentPreset.oSettings.bIsAltitudeAMGL, false);
});
test('invalid or AGL-only cloud payloads fail explicitly', () => {
    assert.throws(() => new Bridge().createWeatherPreset({ cloudLayers: [{ baseFeetAgl: 1000, topFeetAgl: 3000 }] }), /MSL/);
});
function setup(current, target) {
    const b = new Bridge();
    b.currentPreset = current; b.targetPreset = target; b.smoothingFactor = 0.2;
    b.weatherListener = { updateTempWeatherPreset: () => {} };
    return b;
}
test('wind and gust cross north by the short arc in both directions', () => {
    for (const [from, to, expected] of [[350, 10, 354], [10, 350, 6]]) {
        const b = setup({ tWindLayers: [wind(0, from, 10)] }, { tWindLayers: [wind(0, to, 10)] });
        b.stepInterpolation();
        const result = b.currentPreset.tWindLayers[0];
        assert.ok(Math.abs(result.dvAngleRad.value * 180 / Math.PI - expected) < 1e-8);
        assert.ok(Math.abs(result.gustWaveData.dvAngleRad.value * 180 / Math.PI - expected) < 1e-8);
    }
});
test('additional wind layers start from the existing vertical profile', () => {
    const b = setup({ tWindLayers: [wind(0, 0, 10), wind(10000, 0, 30)] },
        { tWindLayers: [wind(0, 0, 10), wind(5000, 0, 40), wind(10000, 0, 30)] });
    b.stepInterpolation();
    assert.equal(b.currentPreset.tWindLayers.length, 3);
    assert.equal(b.currentPreset.tWindLayers[1].dvSpeed.value, 24);
});
test('obsolete wind layers disappear and target order is altitude order', () => {
    const b = setup({ tWindLayers: [wind(0, 0, 10), wind(5000, 0, 20), wind(10000, 0, 30)] },
        { tWindLayers: [wind(10000, 0, 30), wind(0, 0, 10)] });
    b.stepInterpolation();
    assert.deepEqual(Array.from(b.currentPreset.tWindLayers, w => w.dvAltitude.value), [0, 10000]);
});
test('new clouds fade in; removed clouds fade out then disappear', () => {
    const b = setup({ tCloudLayers: [] }, { tCloudLayers: [cloud(3000)] });
    b.stepInterpolation();
    assert.equal(b.currentPreset.tCloudLayers.length, 1);
    assert.equal(b.currentPreset.tCloudLayers[0].dvCoverageRatio.value, 0.2);
    b.targetPreset = { tCloudLayers: [] };
    b.stepInterpolation();
    assert.ok(b.currentPreset.tCloudLayers[0].dvCoverageRatio.value < 0.2);
    for (let i = 0; i < 60; i++) b.stepInterpolation();
    assert.equal(b.currentPreset.tCloudLayers.length, 0);
});
test('interpolation does not mutate the target preset', () => {
    const target = { tCloudLayers: [cloud(3000)], tWindLayers: [wind(0, 10, 20)] };
    const before = JSON.stringify(target);
    const b = setup({ tCloudLayers: [], tWindLayers: [] }, target);
    b.stepInterpolation();
    assert.equal(JSON.stringify(target), before);
});
test('inserting a low cloud preserves the existing high deck', () => {
    const b = setup({ tCloudLayers: [cloud(10000)] }, { tCloudLayers: [cloud(3000), cloud(10000)] });
    b.stepInterpolation();
    assert.equal(b.currentPreset.tCloudLayers[0].dvCoverageRatio.value, 0.2);
    assert.equal(b.currentPreset.tCloudLayers[1].dvAltitudeBot.value, 10000);
    assert.equal(b.currentPreset.tCloudLayers[1].dvCoverageRatio.value, 1);
});
test('reordered clouds retain altitude and the bridge caps clouds at 24', () => {
    const b = setup({ tCloudLayers: [cloud(10000), cloud(3000)] }, { tCloudLayers: [cloud(3000), cloud(10000)] });
    b.stepInterpolation();
    assert.deepEqual(Array.from(b.currentPreset.tCloudLayers, c => c.dvAltitudeBot.value), [3000, 10000]);
    b.targetPreset = { tCloudLayers: Array.from({ length: 30 }, (_, i) => cloud(i * 1000)) };
    b.stepInterpolation();
    assert.equal(b.currentPreset.tCloudLayers.length, 24);
});
test('structural changes are submitted even when numeric values already match', () => {
    const b = setup({ tWindLayers: [wind(0, 0, 10), wind(5000, 0, 10)] }, { tWindLayers: [wind(0, 0, 10)] });
    let calls = 0;
    b.weatherListener.updateTempWeatherPreset = () => { calls++; };
    b.stepInterpolation();
    assert.equal(calls, 1);
});
test('repeated steps converge to the full requested wind profile', () => {
    const b = setup({ tWindLayers: [wind(0, 350, 10)] }, { tWindLayers: [wind(0, 10, 20), wind(10000, 270, 50)] });
    for (let i = 0; i < 80; i++) b.stepInterpolation();
    assert.equal(b.currentPreset.tWindLayers.length, 2);
    assert.equal(b.currentPreset.tWindLayers[1].dvSpeed.value, 50);
    assert.equal(b.currentPreset.tWindLayers[1].dvAngleRad.value, 270 * Math.PI / 180);
});
test('created presets satisfy Coherent C++ UpdateTempWeatherPreset type contracts', () => {
    const b = new Bridge();
    const preset = b.createWeatherPreset({
        temperatureCelsius: 24, altimeterHpa: 1014, humidityPercent: 50,
        precipitationRate: 0, thunderstormIntensity: 0, aerosolDensity: 0,
        cloudLayers: [{ baseMeters: 1000, topMeters: 2000, density: 0.6, coveragePercent: 50 }],
        windsAloft: [{ altitudeFeet: 0, directionDegrees: 220, speedKnots: 7, gustSpeedKnots: 12, isSurfaceLayer: true }]
    });
    assert.equal(typeof preset.oSettings.dvMSLPressure.type, 'number');
    for (const c of preset.tCloudLayers) {
        assert.equal(typeof c.quality, 'number');
        assert.equal(typeof c.dvAltitudeBot.type, 'number');
    }
    for (const w of preset.tWindLayers) {
        assert.equal(typeof w.dvAltitude.type, 'number');
        assert.ok(w.gustWaveData.dvIntervalS);
        assert.equal(typeof w.gustWaveData.dvIntervalS.type, 'number');
    }
});
test('buildCoherentPreset converts ratios to 0..100, honors Hybrid m/s nativeSpdMax, and anchors MSL temperature', () => {
    const b = new Bridge();
    b.nativeSpdMax = 77.17; // MSFS Hybrid mode (labeled kt, internally m/s)
    const preset = b.createWeatherPreset({
        temperatureCelsius: 20, altimeterHpa: 1013.25, humidityPercent: 50,
        precipitationRate: 0, thunderstormIntensity: 0.4, aerosolDensity: 0.1,
        cloudLayers: [{ baseMeters: 1000, topMeters: 2000, density: 0.9, coveragePercent: 100 }],
        windsAloft: [{ altitudeFeet: 5000, altitudeMeters: 5000 * 0.3048, directionDegrees: 180, speedKnots: 20, gustSpeedKnots: 30, isSurfaceLayer: true }]
    });
    const coherent = b.buildCoherentPreset(preset);
    // Cloud coverage scaled 0..1 -> 0..100, and non-convective overcast density faded toward 0.55
    assert.equal(coherent.tCloudLayers[0].dvCoverageRatio.value, 100);
    assert.ok(Math.abs(coherent.tCloudLayers[0].dvDensityMultiplier.value - 0.55) < 1e-6);
    // Wind speed converted from 20 kt to m/s (20 * 0.514444) and max clamp lifted to 300
    assert.ok(Math.abs(coherent.tWindLayers[0].dvSpeed.value - 20 * 0.514444) < 1e-4);
    assert.equal(coherent.tWindLayers[0].dvSpeed.max, 300);
    // Gust excess multiplier (30 - 20) / 20 = 0.5
    assert.ok(Math.abs(coherent.tWindLayers[0].gustWaveData.dvSpeedMultiplier.value - 0.5) < 1e-6);
    // Sea-level temperature anchored: 20 C + 0.0065 * (5000 * 0.3048) = 29.906 C
    assert.ok(Math.abs(coherent.oSettings.dvMSLGLTemperature.value - (20 + 0.0065 * 5000 * 0.3048)) < 1e-4);
});
test('shouldApplySnapshotPreset honors 3-mode routing and skips preset overwrites in Direct/AtmoOnly', () => {
    const b = new Bridge();
    const state = { stationId: 'KJFK', temperatureCelsius: 18 };
    assert.equal(b.shouldApplySnapshotPreset({ state, isInjecting: true, operationMode: 'LivePreset' }), true);
    assert.equal(b.shouldApplySnapshotPreset({ state, isInjecting: true }), true);
    assert.equal(b.shouldApplySnapshotPreset({ state, isInjecting: true, operationMode: 'SkyWeaveDirect' }), false);
    assert.equal(b.shouldApplySnapshotPreset({ state, isInjecting: true, operationMode: 'AtmosphereOnly' }), false);
    assert.equal(b.shouldApplySnapshotPreset({ state, isInjecting: false, operationMode: 'LivePreset' }), false);
});



