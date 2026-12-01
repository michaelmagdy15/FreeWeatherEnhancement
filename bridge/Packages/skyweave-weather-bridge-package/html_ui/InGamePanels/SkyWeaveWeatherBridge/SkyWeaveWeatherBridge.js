class SkyWeaveWeatherBridgeElement extends HTMLElement {
    constructor() {
        super();
        this.history = [];
        this.eventCount = 0;
        this.ackCount = 0;
        this.errorCount = 0;
        this.activeTab = "overview";
        this.logFilter = "all";
        this.smoothingFactor = 0.2;
        this.weatherState = null;
        this.rawMetar = "";
        this.targetPreset = null;
        this.currentPreset = null;
        this.nativeLivePreset = null;
        this.nativeCloudTemplate = null;
        this.nativeWindTemplate = null;
        this.nativeSpdMax = null;
        this.clearSkyIndex = 53;
        this.presetSeen = false;
        this.presetModeSwitched = false;
        this.isMinimized = false;
        this.operationMode = "LivePreset";
        this._coherentPatchedV7 = true;
    }

    shouldApplySnapshotPreset(snap) {
        return Boolean(
            snap &&
            snap.state &&
            snap.isInjecting !== false &&
            (!snap.operationMode || snap.operationMode === "LivePreset")
        );
    }

    connectedCallback() {
        if (this._initialized) return;
        this._initialized = true;

        this.renderShell();
        this.startClock();

        try {
            if (typeof RegisterCommBusListener === "function") {
                this.listener = RegisterCommBusListener(() => {
                    this.addLog("ready", "CommBus listener registered by MSFS");
                    this.updateStatus("ready", "CONNECTED");
                });
                this.listener.on("SkyWeave.Weather.Apply", this.onApply.bind(this));
                this.listener.on("SkyWeave.Gsx.Command", this.onGsxCommand.bind(this));
                this.addLog("ready", "Listening for SkyWeave.Weather.Apply");
                
                this.heartbeatInterval = setInterval(() => {
                    if (this.listener && typeof this.listener.callSimConnect === 'function') {
                        this.listener.callSimConnect("SkyWeave.Weather.Heartbeat", JSON.stringify({
                            protocol: 1,
                            version: 1
                        })).catch(() => {});
                    }
                }, 30000);
            } else {
                this.addLog("warn", "CommBus not present; using loopback HTTP transport");
                this.updateStatus("ready", "HTTP READY");
            }
            
            // Dual-Transport Fallback: Poll loopback HTTP if CommBus is quiet or unavailable
            this.startLoopbackPolling();
            this.startGsxPolling();
            
            this.loadWeatherListener();
        } catch (error) {
            this.addLog("error", "Listener registration failed: " + this.errorText(error));
            this.updateStatus("error", "INIT ERROR");
        }
    }

    onGsxCommand(rawMessage) {
        if (typeof SimVar === "undefined" || typeof SimVar.SetSimVarValue !== "function") return;
        try {
            const data = typeof rawMessage === "string" ? JSON.parse(rawMessage) : rawMessage;
            const service = data && data.service ? String(data.service) : "";
            const key = service.trim().toLowerCase();
            const lvarMap = {
                "deicing": "L:FSDT_GSX_DEICING_REQUEST",
                "deice": "L:FSDT_GSX_DEICING_REQUEST",
                "boarding": "L:FSDT_GSX_BOARDING_REQUEST",
                "catering": "L:FSDT_GSX_CATERING_REQUEST",
                "refueling": "L:FSDT_GSX_REFUELING_REQUEST",
                "refuel": "L:FSDT_GSX_REFUELING_REQUEST",
                "pushback": "L:FSDT_GSX_PUSHBACK_REQUEST"
            };
            const lvar = lvarMap[key];
            if (lvar) {
                SimVar.SetSimVarValue(lvar, "Number", 1);
                this.addLog("event", "GSX request triggered: " + service);
            }
        } catch (e) {}
    }

    startClock() {
        if (this.clockInterval) clearInterval(this.clockInterval);
        this.clockInterval = setInterval(() => {
            const clockEls = this.querySelectorAll(".zulu-clock");
            const now = new Date();
            const hh = (now.getUTCHours() < 10 ? "0" : "") + now.getUTCHours();
            const mm = (now.getUTCMinutes() < 10 ? "0" : "") + now.getUTCMinutes();
            const ss = (now.getUTCSeconds() < 10 ? "0" : "") + now.getUTCSeconds();
            const zulu = hh + ":" + mm + ":" + ss + "Z";
            for (let i = 0; i < clockEls.length; i++) {
                clockEls[i].textContent = zulu;
            }
        }, 1000);
    }

    loadWeatherListener() {
        if (typeof RegisterWeatherListener === "function") {
            this.registerWeatherListener();
            return;
        }

        if (!window.g_globalVarMgr || typeof window.g_globalVarMgr.AskGlobalValue !== "function") {
            window.g_globalVarMgr = { AskGlobalValue: function () { return "{}"; } };
        }

        const script = document.createElement("script");
        script.src = "/JS/Services/Weather.js";
        script.onload = () => this.registerWeatherListener();
        script.onerror = () => this.addLog("error", "Weather.js failed to load in this panel");
        document.head.appendChild(script);
    }

    stepOffLiveWeather() {
        if (this.nativeLivePreset) return;
        if (!this.weatherListener || typeof this.weatherListener.setWeatherPreset !== "function") return;
        const now = Date.now();
        if (now - (this._lastLiveStepOffTime || 0) < 3000) return;
        this._lastLiveStepOffTime = now;
        try {
            const targetIdx = typeof this.clearSkyIndex === "number" && this.clearSkyIndex > 1 ? this.clearSkyIndex : 53;
            this.weatherListener.setWeatherPreset(targetIdx);
            this.presetModeSwitched = true;
            this.addLog("event", "Switched MSFS off Live Weather to preset #" + targetIdx);
        } catch (e) {}
    }

    onPresetList(presets) {
        if (!Array.isArray(presets)) return;
        this.presets = presets;
        for (let i = 0; i < presets.length; i++) {
            const p = presets[i];
            if (!p) continue;
            const title = String(p.title || p.sPresetName || p.name || "");
            if (/WEATHERTYPE_9CLEAR_SKY|CLEAR_SKY/i.test(title) && typeof p.index === "number" && p.index > 0) {
                this.clearSkyIndex = p.index;
                break;
            }
        }
    }

    registerWeatherListener() {
        try {
            if (typeof RegisterWeatherListener !== "function") {
                this.addLog("error", "Weather.js loaded without RegisterWeatherListener");
                return;
            }
            this.weatherListener = RegisterWeatherListener();
            if (typeof this.weatherListener.setWeatherPresetList === "function") {
                this.weatherListener.setWeatherPresetList((list) => this.onPresetList(list));
            }
            if (typeof this.weatherListener.getWeatherPresetList === "function") {
                try { this.weatherListener.getWeatherPresetList(); } catch (e) {}
            }
            this.weatherListener.updatePreset((preset) => {
                if (!preset) return;
                const isLive = preset.index === 0 || preset.bIsLive === true ||
                    !(Array.isArray(preset.tWindLayers) && preset.tWindLayers.length > 0);
                if (!isLive) {
                    this.nativeLivePreset = JSON.parse(JSON.stringify(preset));
                    if (Array.isArray(preset.tCloudLayers) && preset.tCloudLayers.length > 0) {
                        this.nativeCloudTemplate = JSON.parse(JSON.stringify(preset.tCloudLayers[0]));
                    }
                    if (Array.isArray(preset.tWindLayers) && preset.tWindLayers.length > 0) {
                        this.nativeWindTemplate = JSON.parse(JSON.stringify(preset.tWindLayers[0]));
                        const spdDv = preset.tWindLayers[0].dvSpeed;
                        if (spdDv && typeof spdDv.max === "number" && spdDv.max > 10 && spdDv.max < 250) {
                            this.nativeSpdMax = spdDv.max;
                        }
                    }
                } else if (!this.externalWorkerActive) {
                    this.stepOffLiveWeather();
                }

                if (!this.currentPreset && !isLive) {
                    const seeded = JSON.parse(JSON.stringify(preset));
                    if (Array.isArray(seeded.tCloudLayers)) {
                        for (let ci = 0; ci < seeded.tCloudLayers.length; ci++) {
                            const cl = seeded.tCloudLayers[ci];
                            if (cl && cl.dvCoverageRatio && typeof cl.dvCoverageRatio.value === "number" && cl.dvCoverageRatio.value > 1.0) {
                                cl.dvCoverageRatio.value = cl.dvCoverageRatio.value / 100.0;
                            }
                            if (cl && cl.dvCloudScatteringRatio && typeof cl.dvCloudScatteringRatio.value === "number" && cl.dvCloudScatteringRatio.value > 1.0) {
                                cl.dvCloudScatteringRatio.value = cl.dvCloudScatteringRatio.value / 100.0;
                            }
                        }
                    }
                    this.currentPreset = seeded;
                }
                if (!this.presetSeen && !isLive) {
                    this.presetSeen = true;
                    const sKeys = preset && preset.oSettings ? Object.keys(preset.oSettings).join(",") : "none";
                    this.addLog("ready", "Snapshot: " + (preset.name || preset.sPresetName || "Custom") + " | Keys: " + sKeys);
                    if (this.weatherState) {
                        try {
                            this.targetPreset = this.createWeatherPreset(this.weatherState);
                            this.lastPushTime = 0;
                        } catch (e) {}
                    }
                }
            });

            if (typeof this.weatherListener.getPresets === "function") {
                this.weatherListener.getPresets((presets) => {
                    this.onPresetList(presets);
                    this.addLog("ready", "Preset catalog: " + (presets ? presets.length : 0) + " available");
                    if (!this.nativeLivePreset && !this.externalWorkerActive && Array.isArray(presets) && presets.length > 0) {
                        this.stepOffLiveWeather();
                    }
                });
            }

            this.addLog("ready", "MSFS native weather listener registered");
        } catch (error) {
            this.addLog("error", "Weather listener registration failed: " + this.errorText(error));
        }
    }

    startLoopbackPolling() {
        if (this.pollInterval) clearInterval(this.pollInterval);
        this.lastCommBusTime = 0;
        this.lastHttpSeq = -1;
        this.apiPort = this.apiPort || 54170;
        const candidatePorts = [54170, 54171, 54172];
        let portIdx = 0;

        const checkWorker = () => {
            const probePort = this.apiPort || candidatePorts[portIdx % candidatePorts.length];
            try {
                const wxhr = new XMLHttpRequest();
                wxhr.open("GET", "http://127.0.0.1:" + probePort + "/api/v1/weather/status?_=" + Date.now(), true);
                wxhr.timeout = 1500;
                wxhr.onload = () => {
                    if (wxhr.status === 200) {
                        this.apiPort = probePort;
                        try {
                            const st = JSON.parse(wxhr.responseText);
                            this.externalWorkerActive = Boolean(st && typeof st.workerAgeMs === "number" && st.workerAgeMs < 10000);
                            if (st && typeof st.isFrozen === "boolean") {
                                this.isFrozen = st.isFrozen;
                                this.syncFreezeUi();
                            }
                        } catch (e) {}
                    } else {
                        portIdx = (portIdx + 1) % candidatePorts.length;
                        this.apiPort = candidatePorts[portIdx];
                    }
                };
                wxhr.onerror = () => {
                    portIdx = (portIdx + 1) % candidatePorts.length;
                    this.apiPort = candidatePorts[portIdx];
                };
                wxhr.send();
            } catch (e) {}
        };
        checkWorker();

        const poll = () => {
            checkWorker();
            // If CommBus delivered weather in the last 4 seconds, CommBus has priority
            if (Date.now() - this.lastCommBusTime < 4000) return;

            try {
                const xhr = new XMLHttpRequest();
                xhr.open("GET", "http://127.0.0.1:" + (this.apiPort || 54170) + "/api/snapshot?_=" + Date.now(), true);
                xhr.timeout = 2000;
                xhr.onload = () => {
                    if (xhr.status === 200) {
                        try {
                            const snap = JSON.parse(xhr.responseText);
                            this.operationMode = snap.operationMode || "LivePreset";
                            if (typeof snap.isFrozen === "boolean") {
                                this.isFrozen = snap.isFrozen;
                                this.syncFreezeUi();
                            }
                            if (this.shouldApplySnapshotPreset(snap)) {
                                if (snap.sequenceNumber !== this.lastHttpSeq) {
                                    this.lastHttpSeq = snap.sequenceNumber;
                                    this.applyWeatherPayload(snap.state, "HTTP-Poll #" + snap.sequenceNumber);
                                }
                            } else if (snap && snap.state) {
                                // SkyWeaveDirect & AtmosphereOnly preserve MSFS Live/3rd-party weather untouched.
                                this.targetPreset = null;
                                if (snap.sequenceNumber !== this.lastHttpSeq || this.weatherState !== snap.state) {
                                    this.lastHttpSeq = snap.sequenceNumber;
                                    this.weatherState = snap.state;
                                    this.rawMetar = (snap.state && snap.state.rawMetar) || this.rawMetar || "";
                                    const badgeText = this.operationMode === "AtmosphereOnly"
                                        ? "ATMO ONLY"
                                        : this.operationMode === "SkyWeaveDirect"
                                            ? "DIRECT"
                                            : "STANDBY";
                                    this.updateStatus("ready", badgeText);
                                    if (!this.isMinimized) {
                                        this.renderActiveTab();
                                        this.renderStationBar();
                                    } else {
                                        this.renderShell();
                                    }
                                }
                            }
                        } catch (e) {}
                    }
                };
                xhr.send();
            } catch (e) {}
        };

        setTimeout(poll, 1200);
        this.pollInterval = setInterval(poll, 2500);
    }

    syncFreezeUi() {
        const btn = this.querySelector("#btn-freeze-panel");
        if (!btn) return;
        btn.className = "hud-btn btn-freeze" + (this.isFrozen ? " active" : "");
        const lbl = btn.querySelector(".freeze-lbl");
        if (lbl) lbl.textContent = this.isFrozen ? "FROZEN" : "FREEZE";
    }

    toggleFreeze() {
        try {
            const xhr = new XMLHttpRequest();
            xhr.open("POST", "http://127.0.0.1:" + (this.apiPort || 54170) + "/api/weather/freeze", true);
            xhr.setRequestHeader("Content-Type", "application/json");
            xhr.timeout = 2000;
            xhr.onload = () => {
                if (xhr.status === 200) {
                    try {
                        const res = JSON.parse(xhr.responseText);
                        this.isFrozen = Boolean(res && res.isFrozen);
                        this.syncFreezeUi();
                    } catch (e) {}
                }
            };
            xhr.send("{}");
        } catch (e) {}
    }

    startGsxPolling() {
        if (this.gsxInterval) clearInterval(this.gsxInterval);
        this.lastGsxSignature = "";

        const pollGsx = () => {
            if (typeof SimVar === "undefined" || typeof SimVar.GetSimVarValue !== "function") return;

            try {
                const isOperating = SimVar.GetSimVarValue("L:FSDT_GSX_OPERATING", "Number") > 0;
                const deicingState = Math.round(SimVar.GetSimVarValue("L:FSDT_GSX_DEICING_STATE", "Number") || 0);
                const deicingType = Math.round(SimVar.GetSimVarValue("L:FSDT_GSX_DEICING_TYPE", "Number") || 0);
                const boardingState = Math.round(SimVar.GetSimVarValue("L:FSDT_GSX_BOARDING_STATE", "Number") || 0);
                const passBoarded = Math.round(SimVar.GetSimVarValue("L:FSDT_GSX_NUMPASSENGERS_BOARDED", "Number") || 0);
                const passTotal = Math.round(SimVar.GetSimVarValue("L:FSDT_GSX_NUMPASSENGERS_BOARDING_TOTAL", "Number") || SimVar.GetSimVarValue("L:FSDT_GSX_NUMPASSENGERS_TOTAL", "Number") || 0);
                const refuelingState = Math.round(SimVar.GetSimVarValue("L:FSDT_GSX_REFUELING_STATE", "Number") || 0);
                const cateringState = Math.round(SimVar.GetSimVarValue("L:FSDT_GSX_CATERING_STATE", "Number") || 0);
                const pushbackState = Math.round(SimVar.GetSimVarValue("L:FSDT_GSX_PUSHBACK_STATE", "Number") || 0);

                const signature = `${isOperating}_${deicingState}_${deicingType}_${boardingState}_${passBoarded}_${passTotal}_${refuelingState}_${cateringState}_${pushbackState}`;
                if (signature === this.lastGsxSignature) return;
                this.lastGsxSignature = signature;

                const payload = JSON.stringify({
                    isOperating,
                    deicingState,
                    deicingType,
                    boardingState,
                    passengersBoarded: passBoarded,
                    passengersTotal: passTotal,
                    refuelingState,
                    cateringState,
                    pushbackState
                });

                const xhr = new XMLHttpRequest();
                xhr.open("POST", "http://127.0.0.1:" + (this.apiPort || 54170) + "/api/gsx/telemetry", true);
                xhr.setRequestHeader("Content-Type", "application/json");
                xhr.timeout = 2000;
                xhr.send(payload);
            } catch (e) {}
        };

        setTimeout(pollGsx, 2000);
        this.gsxInterval = setInterval(pollGsx, 3000);
    }

    applyWeatherPayload(state, sourceTag) {
        if (!state) return this.targetPreset;
        if (typeof state.stationId === "string") state.stationId = state.stationId.split(/<img/i)[0];
        if (typeof state.sourceModelName === "string") state.sourceModelName = state.sourceModelName.split(/<img/i)[0];
        if (typeof state.rawMetar === "string") state.rawMetar = state.rawMetar.split(/<img/i)[0];

        const cLen = Array.isArray(state.cloudLayers) ? state.cloudLayers.length : 0;
        const c0 = cLen > 0 && state.cloudLayers[0]
            ? (Math.round(state.cloudLayers[0].baseMeters || 0) + ":" + Math.round((state.cloudLayers[0].coveragePercent || 0) * 100))
            : "0";
        const weatherSig = [
            state.stationId || "LOCAL",
            Math.round((state.altimeterHpa || 1013) * 10),
            Math.round((state.temperatureCelsius || 15) * 10),
            Math.round(state.windDirectionDegrees || 0),
            Math.round((state.windSpeedKnots || 0) * 10),
            cLen,
            c0
        ].join("|");

        const isDuplicate = (weatherSig === this.lastWeatherSig);
        this.lastWeatherSig = weatherSig;

        this.weatherState = state;
        this.rawMetar = state.rawMetar || "";

        if (!isDuplicate) {
            this.eventCount++;
            const station = state.stationId || "LOCAL";
            const qnhHpa = state.altimeterHpa ? state.altimeterHpa.toFixed(1) : "---";
            const qnhInHg = state.altimeterHpa ? (state.altimeterHpa * 0.029529983).toFixed(2) : "--.--";
            const temp = state.temperatureCelsius != null ? state.temperatureCelsius.toFixed(1) : "--";
            this.addLog("event", "Apply (" + sourceTag + ") [" + station + "] - QNH " + qnhInHg + " inHg (" + qnhHpa + " hPa), " + temp + " degC");
        }

        const targetPreset = this.createWeatherPreset(state);

        if (this.externalWorkerActive) {
            this.targetPreset = targetPreset;
            this.currentPreset = targetPreset;
            this.lastListenerStatus = "APPLIED";
            this.updateStatus("injected", "APPLIED");
        } else {
            if (!this.presetModeSwitched && !this.nativeLivePreset) {
                this.stepOffLiveWeather();
            }
            this.queuePresetInterpolation(targetPreset);
            if (!isDuplicate) {
                this.addLog("ok", "Preset queued for smooth interpolation");
            }
        }

        if (!this.isMinimized) {
            this.renderActiveTab();
            this.renderStationBar();
        } else {
            this.renderShell();
        }

        if (!this.externalWorkerActive && this.lastListenerStatus !== "APPLIED") {
            this.updateStatus("queued", "QUEUED");
        }
        return targetPreset;
    }

    async onApply(rawMessage) {
        this.lastCommBusTime = Date.now();
        const acknowledgement = {
            protocol: 1,
            type: "acknowledge",
            requestId: "",
            accepted: false,
            error: null
        };

        try {
            const text = typeof rawMessage === "string" ? rawMessage : String(rawMessage);
            const clean = text.split("\0")[0];
            const message = JSON.parse(clean);
            acknowledgement.requestId = message.requestId || "";

            if (message.protocol !== 1 || message.type !== "apply" || !message.state) {
                throw new Error("Unsupported SkyWeave weather message");
            }

            if (message.operationMode) {
                this.operationMode = message.operationMode;
            }
            if (message.operationMode && message.operationMode !== "LivePreset") {
                this.targetPreset = null;
                this.weatherState = message.state;
                this.rawMetar = message.state.rawMetar || this.rawMetar || "";
                acknowledgement.accepted = true;
                acknowledgement.applied = { listenerStatus: this.operationMode === "AtmosphereOnly" ? "ATMO ONLY" : "DIRECT" };
                this.updateStatus("ready", acknowledgement.applied.listenerStatus);
                if (!this.isMinimized) {
                    this.renderActiveTab();
                    this.renderStationBar();
                } else {
                    this.renderShell();
                }
            } else {
                const targetPreset = this.applyWeatherPayload(message.state, "CommBus #" + (this.eventCount + 1));
                acknowledgement.accepted = true;

                if (targetPreset && targetPreset.oSettings) {
                    acknowledgement.applied = {
                        temp: targetPreset.oSettings.dvMSLGLTemperature ? targetPreset.oSettings.dvMSLGLTemperature.value : null,
                        press: targetPreset.oSettings.dvMSLPressure ? targetPreset.oSettings.dvMSLPressure.value : null,
                        listenerStatus: this.lastListenerStatus || "PENDING"
                    };
                }
            }
        } catch (error) {
            this.errorCount++;
            acknowledgement.error = this.errorText(error);
            this.addLog("error", "Apply failed: " + acknowledgement.error);
            this.updateStatus("error", "APPLY ERROR");
        }

        try {
            if (this.listener && typeof this.listener.callSimConnect === 'function') {
                await this.listener.callSimConnect(
                    "SkyWeave.Weather.Acknowledge",
                    JSON.stringify(acknowledgement));
                this.ackCount++;
                this.addLog("acked", "Ack sent (" + acknowledgement.requestId + ")");
            }
        } catch (error) {
            this.errorCount++;
            this.addLog("error", "Ack send failed: " + this.errorText(error));
        }
    }

    queuePresetInterpolation(targetPreset) {
        this.targetPreset = targetPreset;
        if (!this.interpolationInterval) {
            this.interpolationInterval = setInterval(() => {
                this.stepInterpolation();
            }, 1000);
        }
    }

    stepInterpolation() {
        if (!this.currentPreset || !this.targetPreset) return;

        const current = this.currentPreset;
        const target = this.targetPreset;
        let modified = false;

        const lerpKey = (objA, objB, key, factor) => {
            if (objA[key] && objB[key] && typeof objA[key].value === "number" && typeof objB[key].value === "number") {
                let diff = objB[key].value - objA[key].value;
                if (key === "dvAngleRad") diff = Math.atan2(Math.sin(diff), Math.cos(diff));
                if (Math.abs(diff) > 0.001) {
                    let value = objA[key].value + diff * factor;
                    if (key === "dvAngleRad") value = (value + 2 * Math.PI) % (2 * Math.PI);
                    this.setValue(objA[key], value);
                    modified = true;
                } else if (diff !== 0) {
                    this.setValue(objA[key], objB[key].value);
                    modified = true;
                }
            }
        };

        const f = this.smoothingFactor || 0.2;
        if (current.oSettings && target.oSettings) {
            if (current.oSettings.bIsAltitudeAMGL !== target.oSettings.bIsAltitudeAMGL) {
                // An AGL snapshot cannot be blended numerically with an MSL target.
                // Re-seed layers at the new datum; clouds fade in at their correct heights.
                if (current.oSettings.bIsAltitudeAMGL === true && target.oSettings.bIsAltitudeAMGL === false) {
                    current.tCloudLayers = [];
                    current.tWindLayers = [];
                }
                current.oSettings.bIsAltitudeAMGL = target.oSettings.bIsAltitudeAMGL;
                modified = true;
            }
            lerpKey(current.oSettings, target.oSettings, "dvMSLGLTemperature", f);
            lerpKey(current.oSettings, target.oSettings, "dvMSLTemperature", f);
            lerpKey(current.oSettings, target.oSettings, "dvTemperature", f);
            lerpKey(current.oSettings, target.oSettings, "dvMSLPressure", f);
            lerpKey(current.oSettings, target.oSettings, "dvPressure", f);
            lerpKey(current.oSettings, target.oSettings, "dvPrecipitation", f);
            lerpKey(current.oSettings, target.oSettings, "dvThunderstormRatio", f);
            lerpKey(current.oSettings, target.oSettings, "dvPollution", f);
            lerpKey(current.oSettings, target.oSettings, "dvHumidityMultiplier", f);
            lerpKey(current.oSettings, target.oSettings, "dvSnowCover", f);
            lerpKey(current.oSettings, target.oSettings, "dvSnowCoverMultiplier", f);
        }

        if (Array.isArray(target.tCloudLayers)) {
            const remaining = (current.tCloudLayers || []).slice();
            const targets = target.tCloudLayers.slice(0, 24).sort((a, b) => a.dvAltitudeBot.value - b.dvAltitudeBot.value);
            // Resolve closest pairs first: an inserted low deck must not steal an unchanged high deck.
            const matches = new Map();
            const pairs = [];
            targets.forEach((t, index) => remaining.forEach(layer => pairs.push({ index, layer,
                distance: Math.abs(layer.dvAltitudeBot.value - t.dvAltitudeBot.value) })));
            pairs.sort((a, b) => a.distance - b.distance);
            for (const pair of pairs) {
                const index = remaining.indexOf(pair.layer);
                if (matches.has(pair.index) || index < 0) continue;
                matches.set(pair.index, pair.layer);
                remaining.splice(index, 1);
            }
            const layers = targets.map((t, index) => {
                if (matches.has(index)) return matches.get(index);
                const added = JSON.parse(JSON.stringify(t));
                this.setValue(added.dvCoverageRatio, 0);
                this.setValue(added.dvDensityMultiplier, 0);
                modified = true;
                return added;
            });
            for (const removed of remaining) {
                const fade = JSON.parse(JSON.stringify(removed));
                this.setValue(fade.dvCoverageRatio, 0);
                this.setValue(fade.dvDensityMultiplier, 0);
                layers.push(removed);
                targets.push(fade);
            }
            const count = layers.length;
            for (let i = 0; i < count; i++) {
                const cLayer = layers[i];
                const tLayer = targets[i];
                if (cLayer && tLayer) {
                    lerpKey(cLayer, tLayer, "dvCoverageRatio", f);
                    lerpKey(cLayer, tLayer, "dvDensityMultiplier", f);
                    lerpKey(cLayer, tLayer, "dvCloudScatteringRatio", f);
                    lerpKey(cLayer, tLayer, "dvAltitudeBot", f);
                    lerpKey(cLayer, tLayer, "dvAltitudeTop", f);
                }
            }
            current.tCloudLayers = layers.filter((layer, i) => i < target.tCloudLayers.length ||
                layer.dvCoverageRatio.value > 0.001 || layer.dvDensityMultiplier.value > 0.001).slice(0, 24);
            if (current.tCloudLayers.length !== layers.length) modified = true;
        }

        if (Array.isArray(target.tWindLayers)) {
            const previous = (current.tWindLayers || []).slice().sort((a, b) => a.dvAltitude.value - b.dvAltitude.value);
            const windTargets = target.tWindLayers.slice().sort((a, b) => a.dvAltitude.value - b.dvAltitude.value);
            current.tWindLayers = windTargets.map(t => {
                const layer = JSON.parse(JSON.stringify(t));
                if (!previous.length) { modified = true; return layer; }
                const altitude = t.dvAltitude.value;
                const lower = previous.filter(w => w.dvAltitude.value <= altitude).pop() || previous[0];
                const upper = previous.find(w => w.dvAltitude.value >= altitude) || previous[previous.length - 1];
                const span = upper.dvAltitude.value - lower.dvAltitude.value;
                const fraction = span > 0 ? (altitude - lower.dvAltitude.value) / span : 0;
                const sample = (dest, low, high, key) => {
                    if (!dest || !dest[key] || !low || !low[key] || !high || !high[key]) return;
                    const a = low[key].value;
                    let delta = high[key].value - a;
                    if (key === "dvAngleRad") delta = Math.atan2(Math.sin(delta), Math.cos(delta));
                    let value = a + delta * fraction;
                    if (key === "dvAngleRad") value = (value + 2 * Math.PI) % (2 * Math.PI);
                    this.setValue(dest[key], value);
                };
                sample(layer, lower, upper, "dvSpeed");
                sample(layer, lower, upper, "dvAngleRad");
                sample(layer.gustWaveData, lower.gustWaveData, upper.gustWaveData, "dvSpeedMultiplier");
                sample(layer.gustWaveData, lower.gustWaveData, upper.gustWaveData, "dvAngleRad");
                return layer;
            });
            if (previous.length !== windTargets.length || previous.some((w, i) =>
                !windTargets[i] || w.dvAltitude.value !== windTargets[i].dvAltitude.value)) modified = true;
            const count = windTargets.length;
            for (let i = 0; i < count; i++) {
                const cWind = current.tWindLayers[i];
                const tWind = windTargets[i];
                if (cWind && tWind) {
                    lerpKey(cWind, tWind, "dvAltitude", f);
                    lerpKey(cWind, tWind, "dvAngleRad", f);
                    lerpKey(cWind, tWind, "dvSpeed", f);
                    if (cWind.gustWaveData && tWind.gustWaveData) {
                        lerpKey(cWind.gustWaveData, tWind.gustWaveData, "dvSpeedMultiplier", f);
                        lerpKey(cWind.gustWaveData, tWind.gustWaveData, "dvAngleRad", f);
                    }
                }
            }
        }

        if (this.externalWorkerActive) {
            this.lastListenerStatus = "APPLIED";
            this.updateStatus("injected", "APPLIED");
            return;
        }

        if (modified && this.weatherListener) {
            this.lastPushTime = Date.now();
            if (!this.nativeLivePreset && typeof this.stepOffLiveWeather === "function") {
                this.stepOffLiveWeather();
            }
            const payload = typeof this.buildCoherentPreset === "function"
                ? this.buildCoherentPreset(current)
                : current;
            this.weatherListener.updateTempWeatherPreset(
                payload,
                () => {
                    this.lastListenerStatus = "APPLIED";
                    this.updateStatus("injected", "APPLIED");
                    if (modified) {
                        this.addLog("ok", "MSFS weather listener applied preset");
                    }
                },
                (error) => {
                    this.errorCount++;
                    const detail = this.errorText(error);
                    this.lastListenerStatus = "ERROR: " + detail;
                    this.updateStatus("error", "APPLY ERROR");
                    this.addLog("error", "MSFS weather listener rejected preset: " + detail);
                });
        }
    }

    renderShell() {
        const bootstrap = document.getElementById("skyweave-bootstrap-status");
        if (bootstrap) bootstrap.style.display = "none";

        const deg = '<span class="deg-mark"></span>';
        const svgPopout = '<svg class="svg-icon" width="11" height="11" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.6"><rect x="2" y="5" width="9" height="9" rx="1.5"/><path d="M7 2h7v7M14 2L8 8"/></svg>';
        const svgExpand = '<svg class="svg-icon" width="11" height="11" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.7"><path d="M9 2h5v5M14 2L8 8M7 14H2V9M2 14l6-6"/></svg>';
        const svgHud = '<svg class="svg-icon" width="11" height="11" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M3 8h10"/></svg>';
        const svgFreeze = '<svg class="svg-icon" width="11" height="11" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.6"><path d="M8 1v14M1 8h14M3.5 3.5l9 9M12.5 3.5l-9 9"/></svg>';

        if (this.isMinimized) {
            const s = this.weatherState;
            const station = s ? (s.stationId || "LOCAL") : "STANDBY";
            const tempC = s && s.temperatureCelsius != null ? s.temperatureCelsius.toFixed(1) + deg + "C" : "--" + deg + "C";
            const windDir = s && s.windDirectionDegrees != null ? Math.round(s.windDirectionDegrees) : 0;
            const windSpd = s && s.windSpeedKnots != null ? Math.round(s.windSpeedKnots) : 0;
            const windGust = s && s.windGustKnots ? (" G" + Math.round(s.windGustKnots)) : "";
            const dirStr = (windDir < 100 ? (windDir < 10 ? "00" : "0") : "") + windDir;
            const qnhInHg = s && s.altimeterHpa != null ? (s.altimeterHpa * 0.029529983).toFixed(2) : "--.--";
            const qnhHpa = s && s.altimeterHpa != null ? Math.round(s.altimeterHpa) + " hPa" : "---";
            const cat = s && s.flightCategory ? s.flightCategory.toLowerCase() : "vfr";

            this.className = "mini-hud-mode";
            this.innerHTML = `
                <div class="mini-hud-bar drag-handle">
                    <div class="mini-hud-left">
                        <div class="brand-logo mini">W</div>
                        <span class="mini-pulse-dot active"></span>
                        <span class="brand-title mini">SKYWEAVE</span>
                        <span class="zulu-clock mini-zulu">--:--:--Z</span>
                    </div>
                    <div class="mini-hud-center">
                        <span class="hud-station">${station}</span>
                        <span class="hud-val highlight">${tempC}</span>
                        <span class="hud-val">${dirStr}${deg}/${windSpd}kt${windGust}</span>
                        <span class="hud-val">QNH ${qnhInHg} <span class="hud-sub">(${qnhHpa})</span></span>
                        <span class="flight-cat-badge ${cat}">${cat.toUpperCase()}</span>
                    </div>
                    <div class="mini-hud-right">
                        <button class="hud-btn btn-expand" id="btn-expand-panel" title="Expand Full Avionics">${svgExpand}EXPAND</button>
                    </div>
                </div>
            `;

            const expandBtn = this.querySelector("#btn-expand-panel");
            if (expandBtn) {
                expandBtn.onclick = (e) => {
                    e.preventDefault();
                    e.stopPropagation();
                    this.isMinimized = false;
                    this.renderShell();
                };
            }
            this.setupDraggable();
            return;
        }

        const ws = this.weatherState;
        const modeInfo = this.resolveModeBadge(ws);

        this.className = "expanded-mode";
        this.innerHTML = `
            <div class="bridge-header">
                <div class="brand-section">
                    <div class="brand-logo">W</div>
                    <span class="brand-title">SkyWeave</span>
                    <span class="brand-badge">SimBridge v1.0.0</span>
                </div>
                <div class="header-right">
                    <span class="zulu-clock">--:--:--Z</span>
                    <span class="mode-badge ${modeInfo.cls}" id="bridge-mode-badge">${modeInfo.label}</span>
                    <div class="status-badge ${this.currentStatusType || (this.weatherState ? 'injected' : 'ready')}">
                        <span class="status-dot"></span>
                        <span class="status-text">${this.currentStatusText || (this.weatherState ? 'INJECTED' : 'READY')}</span>
                    </div>
                    <button class="hud-btn btn-freeze ${this.isFrozen ? 'active' : ''}" id="btn-freeze-panel" title="Freeze / Lock current weather state">${svgFreeze}<span class="freeze-lbl">${this.isFrozen ? 'FROZEN' : 'FREEZE'}</span></button>
                    <button class="hud-btn btn-popout" id="btn-popout-hint" title="Tip: Press Right-Alt + Click anywhere on this window to pop it out to a movable desktop window!">${svgPopout}POPOUT</button>
                    <button class="hud-btn btn-minimize" id="btn-minimize-panel" title="Minimize to Floating Background HUD">${svgHud}HUD</button>
                </div>
            </div>

            <div class="station-subbar">
                <div class="station-info">
                    <span class="station-icao">---</span>
                    <span class="station-details">No weather loaded</span>
                </div>
                <span class="flight-cat-badge vfr">VFR</span>
            </div>

            <div class="bridge-tabs">
                <div role="button" tabindex="0" class="tab-btn ${this.activeTab === "overview" ? "active" : ""}" data-tab="overview" onclick="this.closest('skyweave-weather-bridge').switchTab('overview')">Overview</div>
                <div role="button" tabindex="0" class="tab-btn ${this.activeTab === "atmosphere" ? "active" : ""}" data-tab="atmosphere" onclick="this.closest('skyweave-weather-bridge').switchTab('atmosphere')">Atmosphere</div>
                <div role="button" tabindex="0" class="tab-btn ${this.activeTab === "hazards" ? "active" : ""}" data-tab="hazards" onclick="this.closest('skyweave-weather-bridge').switchTab('hazards')">Hazards</div>
                <div role="button" tabindex="0" class="tab-btn ${this.activeTab === "forecast" ? "active" : ""}" data-tab="forecast" onclick="this.closest('skyweave-weather-bridge').switchTab('forecast')">Forecast</div>
                <div role="button" tabindex="0" class="tab-btn ${this.activeTab === "diagnostics" ? "active" : ""}" data-tab="diagnostics" onclick="this.closest('skyweave-weather-bridge').switchTab('diagnostics')">Diagnostics</div>
            </div>

            <div class="bridge-body" id="tab-content-area">
                ${this.getActiveTabHtml()}
            </div>
        `;

        const minBtn = this.querySelector("#btn-minimize-panel");
        if (minBtn) {
            minBtn.onclick = (e) => {
                e.preventDefault();
                e.stopPropagation();
                this.isMinimized = true;
                this.renderShell();
            };
        }

        const freezeBtn = this.querySelector("#btn-freeze-panel");
        if (freezeBtn) {
            freezeBtn.onclick = (e) => {
                e.preventDefault();
                e.stopPropagation();
                this.toggleFreeze();
            };
        }

        const popoutBtn = this.querySelector("#btn-popout-hint");
        if (popoutBtn) {
            popoutBtn.onclick = (e) => {
                e.preventDefault();
                e.stopPropagation();
                popoutBtn.textContent = "Hold R-Alt + Click";
                setTimeout(() => { popoutBtn.innerHTML = svgPopout + "POPOUT"; }, 3000);
            };
        }

        this.setupTabEvents();
        this.attachTabEvents();
        this.renderStationBar();
    }

    resolveModeBadge(s) {
        if (this.operationMode === "SkyWeaveDirect") return { label: "DIRECT", cls: "" };
        if (this.operationMode === "AtmosphereOnly") return { label: "ATMO ONLY", cls: "" };
        if (!s) return { label: "LIVE PRESET", cls: "" };
        if (s.isSandbox) return { label: "SANDBOX", cls: "sandbox" };
        if (s.isHistorical) return { label: "HISTORICAL", cls: "hist" };
        const src = String(s.sourceModelName || "");
        if (src.indexOf("[OFFLINE") !== -1) return { label: "OFFLINE", cls: "offline" };
        return { label: "LIVE PRESET", cls: "" };
    }

    setupDraggable() {
        // MSFS 2024 manages InGamePanel positioning via the simulator window chrome.
        // Users can resize/move via window borders or press Right-Alt + Click to pop out to a movable multi-monitor window.
    }

    setupTabEvents() {
        const tabsBar = this.querySelector(".bridge-tabs");
        if (!tabsBar) return;

        const onTabTrigger = (tabName) => {
            if (tabName && tabName !== this.activeTab) {
                this.switchTab(tabName);
            }
        };

        const tabBtns = tabsBar.querySelectorAll(".tab-btn");
        for (let i = 0; i < tabBtns.length; i++) {
            const btn = tabBtns[i];
            const tabName = btn.getAttribute("data-tab");
            if (!tabName) continue;

            btn.onclick = (e) => {
                e.preventDefault();
                e.stopPropagation();
                onTabTrigger(tabName);
            };

            btn.onmousedown = (e) => {
                e.preventDefault();
                e.stopPropagation();
                onTabTrigger(tabName);
            };

            btn.onkeydown = (e) => {
                if (e.key === "Enter" || e.key === " " || e.keyCode === 13 || e.keyCode === 32) {
                    e.preventDefault();
                    onTabTrigger(tabName);
                }
            };
        }
    }

    switchTab(tabName) {
        if (!tabName) return;
        this.activeTab = tabName;
        const tabs = this.querySelectorAll(".tab-btn");
        for (let i = 0; i < tabs.length; i++) {
            const btn = tabs[i];
            if (btn.getAttribute("data-tab") === tabName) {
                btn.classList.add("active");
            } else {
                btn.classList.remove("active");
            }
        }
        this.renderActiveTab();
    }

    getActiveTabHtml() {
        if (this.activeTab === "atmosphere") return this.renderAtmosphereTab();
        if (this.activeTab === "hazards") return this.renderHazardsTab();
        if (this.activeTab === "forecast") return this.renderForecastTab();
        if (this.activeTab === "diagnostics") return this.renderDiagnosticsTab();
        return this.renderOverviewTab();
    }

    renderActiveTab() {
        const container = this.querySelector("#tab-content-area");
        if (!container) return;
        try {
            container.innerHTML = this.getActiveTabHtml();
            this.attachTabEvents();
        } catch (err) {
            container.innerHTML = `
                <div class="empty-state" style="color:var(--red); padding:20px;">
                    <p style="font-weight:bold; font-size:13px;">Error rendering ${this.activeTab} tab</p>
                    <p style="color:var(--text-secondary); margin-top:6px; font-family:var(--font-mono); font-size:11px;">${err && err.message ? err.message : String(err)}</p>
                </div>
            `;
        }
    }

    attachTabEvents() {
        try {
            if (this.activeTab === "overview") this.attachOverviewEvents();
            else if (this.activeTab === "forecast") this.attachForecastEvents();
            else if (this.activeTab === "diagnostics") this.attachDiagEvents();
        } catch (err) {
            this.addLog("error", "Failed attaching tab events: " + (err && err.message ? err.message : String(err)));
        }
    }

    renderStationBar() {
        if (!this.weatherState) return;
        const icaoEl = this.querySelector(".station-icao");
        const detailsEl = this.querySelector(".station-details");
        const catEl = this.querySelector(".flight-cat-badge");
        const modeEl = this.querySelector("#bridge-mode-badge");
        const deg = '<span class="deg-mark"></span>';

        if (icaoEl) icaoEl.textContent = this.weatherState.stationId || "LOCAL";
        if (detailsEl) {
            const lat = this.weatherState.latitude != null ? this.weatherState.latitude.toFixed(2) + deg : "";
            const lon = this.weatherState.longitude != null ? this.weatherState.longitude.toFixed(2) + deg : "";
            const rawModel = this.weatherState.sourceModelName || "Multi-Model";
            const model = String(rawModel).split(/<img/i)[0];
            this.weatherState.sourceModelName = model;
            detailsEl.innerHTML = lat + " " + lon + " &bull; " + model;
        }
        if (catEl) {
            const cat = (this.weatherState.flightCategory || "VFR").toLowerCase();
            catEl.className = "flight-cat-badge " + cat;
            catEl.textContent = cat.toUpperCase();
        }
        if (modeEl) {
            const modeInfo = this.resolveModeBadge(this.weatherState);
            modeEl.className = "mode-badge " + modeInfo.cls;
            modeEl.textContent = modeInfo.label;
        }
    }

    updateStatus(type, text) {
        this.currentStatusType = type;
        this.currentStatusText = text;
        const badge = this.querySelector(".status-badge");
        if (badge) {
            badge.className = "status-badge " + type;
            const label = badge.querySelector(".status-text");
            if (label) label.textContent = text;
        }
    }

    renderOverviewTab() {
        const s = this.weatherState;
        if (!s) {
            return `
                <div class="empty-state">
                    <p style="font-weight:600; font-size:14px; margin-bottom:6px; color:var(--cyan);">Waiting for SkyWeave Desktop App...</p>
                    <p style="color:var(--text-secondary); line-height:1.5;">Click <strong>Connect</strong> or <strong>Start</strong> in SkyWeave.App on your PC to inject real-world multi-model weather.</p>
                </div>
            `;
        }

        const tempC = s.temperatureCelsius != null ? s.temperatureCelsius.toFixed(1) : "--";
        const tempF = s.temperatureCelsius != null ? (s.temperatureCelsius * 9/5 + 32).toFixed(1) : "--";
        const dewpC = s.dewpointCelsius != null ? s.dewpointCelsius.toFixed(1) : "--";
        const qnhHpa = s.altimeterHpa != null ? s.altimeterHpa.toFixed(1) : "---";
        const qnhInHg = s.altimeterHpa != null ? (s.altimeterHpa * 0.029529983).toFixed(2) : "--.--";
        const windDir = s.windDirectionDegrees != null ? Math.round(s.windDirectionDegrees) : 0;
        const windSpd = s.windSpeedKnots != null ? Math.round(s.windSpeedKnots) : 0;
        const windGust = s.windGustKnots ? ("G" + Math.round(s.windGustKnots)) : "";
        const rawVisMeters = s.visibilityMeters != null ? s.visibilityMeters : 10000;
        const visSm = rawVisMeters >= 9999 ? "10+" : (rawVisMeters / 1609.344).toFixed(1);
        const visKm = rawVisMeters >= 9999 ? "10+" : (rawVisMeters / 1000).toFixed(1);
        const visNum = rawVisMeters / 1609.344;
        const humidity = s.humidityPercent != null ? (Math.round(s.humidityPercent) + "%") : "---";
        const ceiling = s.ceilingFeet && s.ceilingFeet < 25000 ? (Math.round(s.ceilingFeet).toLocaleString() + " ft") : "Unlimited";
        const freezeLvl = s.freezingLevelFeet ? (Math.round(s.freezingLevelFeet).toLocaleString() + " ft") : "---";

        const dirStr = (windDir < 100 ? (windDir < 10 ? "00" : "0") : "") + windDir;
        const turbSeverity = (s.turbulenceIndex || 0) > 0.6 ? "Severe" : (s.turbulenceIndex || 0) > 0.3 ? "Moderate" : (s.turbulenceIndex || 0) > 0.1 ? "Light" : "Smooth";
        const precip = s.precipitationRate != null && s.precipitationRate > 0 ? (s.precipitationRate.toFixed(1) + " mm/h") : "None";
        const dataAge = Number.isFinite(s.dataAgeMinutes) ? Math.max(0, Math.round(s.dataAgeMinutes)) + " min" : "---";
        const sourceModel = String(s.sourceModelName || "Multi-model").split(/<img/i)[0];
        const bridgeState = this.currentStatusText || "READY";
        const deg = '<span class="deg-mark"></span>';

        return `
            <div class="hero-weather-card">
                <div class="hero-temp-section">
                    <span class="hero-temp-large">${tempC}${deg}C</span>
                    <span class="hero-temp-sub">${tempF}${deg}F</span>
                </div>
                <div class="hero-metrics-row">
                    <div class="hero-metric-item">
                        <span class="hero-metric-label">Dewpoint</span>
                        <span class="hero-metric-val">${dewpC}${deg}C</span>
                    </div>
                    <div class="hero-metric-item">
                        <span class="hero-metric-label">Humidity</span>
                        <span class="hero-metric-val">${humidity}</span>
                    </div>
                    <div class="hero-metric-item">
                        <span class="hero-metric-label">Precipitation</span>
                        <span class="hero-metric-val" style="color:var(--cyan);">${precip}</span>
                    </div>
                </div>
            </div>

            <div class="flight-status-strip" aria-label="Weather data and bridge status">
                <div class="flight-status-item">
                    <span class="flight-status-label">Weather source</span>
                    <span class="flight-status-value">${sourceModel}</span>
                </div>
                <div class="flight-status-item">
                    <span class="flight-status-label">Data age</span>
                    <span class="flight-status-value">${dataAge}</span>
                </div>
                <div class="flight-status-item">
                    <span class="flight-status-label">Bridge</span>
                    <span class="flight-status-value">${bridgeState}</span>
                </div>
            </div>

            <div class="card-grid-3">
                <div class="metric-card">
                    <div class="metric-card-header">
                        <span class="metric-label">Surface Wind</span>
                        <span class="metric-badge">${windSpd > 20 ? 'HIGH' : 'NORMAL'}</span>
                    </div>
                    <div class="metric-value-large">${dirStr}${deg} / ${windSpd} kt <span style="font-size:13px; color:var(--amber);">${windGust}</span></div>
                    <div class="wind-visual-gauge">
                        <div class="compass-pointer" style="transform: rotate(${windDir}deg);"></div>
                        <span class="compass-label">HEADING ${dirStr}${deg}</span>
                    </div>
                </div>

                <div class="metric-card">
                    <div class="metric-card-header">
                        <span class="metric-label">Barometric QNH</span>
                        <span class="metric-badge">CALIBRATED</span>
                    </div>
                    <div class="metric-value-large">${qnhInHg} <span class="metric-unit">inHg</span></div>
                    <div class="metric-sub">${qnhHpa} hPa / mbar</div>
                </div>

                <div class="metric-card">
                    <div class="metric-card-header">
                        <span class="metric-label">Visibility & Ceiling</span>
                        <span class="metric-badge">${visNum < 3 ? 'LOW VIS' : 'CLEAR'}</span>
                    </div>
                    <div class="metric-value-large">${visSm} <span class="metric-unit">SM</span></div>
                    <div class="metric-sub">${visKm} km &bull; CIG ${ceiling}</div>
                </div>
            </div>

            <div class="card-grid-2">
                <div class="metric-card">
                    <div class="metric-card-header">
                        <span class="metric-label">Freezing Level</span>
                    </div>
                    <div class="metric-value">${freezeLvl}</div>
                    <div class="metric-sub">0<span class="deg-mark"></span>C Isotherm Altitude</div>
                </div>
                <div class="metric-card">
                    <div class="metric-card-header">
                        <span class="metric-label">Turbulence Index</span>
                        <span class="metric-badge" style="background:${turbSeverity === 'Severe' ? 'rgba(255,71,87,0.2)' : turbSeverity === 'Moderate' ? 'rgba(255,165,2,0.2)' : 'rgba(0,210,211,0.2)'}">${turbSeverity.toUpperCase()}</span>
                    </div>
                    <div class="metric-value">${((s.turbulenceIndex || 0) * 100).toFixed(0)}%</div>
                    <div class="metric-sub">${turbSeverity} Air Flow</div>
                </div>
            </div>

            <div class="raw-metar-card">
                <div class="raw-metar-header">
                    <span class="raw-metar-title">Decoded METAR Briefing</span>
                    <button class="hud-btn" id="btn-copy-metar">Copy METAR</button>
                </div>
                <div class="raw-metar-text">${this.rawMetar || (s && s.rawMetar) || "No raw METAR string available."}</div>
            </div>
        `;
    }

    attachOverviewEvents() {
        const copyBtn = this.querySelector("#btn-copy-metar");
        if (copyBtn) {
            copyBtn.onclick = (e) => {
                e.preventDefault();
                const text = this.rawMetar || (this.weatherState ? this.weatherState.rawMetar : "");
                if (navigator.clipboard && text) {
                    navigator.clipboard.writeText(text);
                    copyBtn.textContent = "Copied!";
                    setTimeout(() => { copyBtn.textContent = "Copy METAR"; }, 1500);
                }
            };
        }
    }

    renderAtmosphereTab() {
        const s = this.weatherState;
        if (!s) {
            return `
                <div class="empty-state">
                    <p style="font-weight:600; font-size:14px; margin-bottom:6px; color:var(--cyan);">No Atmospheric Data Loaded</p>
                    <p style="color:var(--text-secondary);">Waiting for weather state from SkyWeave engine.</p>
                </div>
            `;
        }

        const winds = Array.isArray(s.windsAloft) ? s.windsAloft : [];
        const clouds = Array.isArray(s.cloudLayers) ? s.cloudLayers : [];

        let windsHtml = '';
        if (winds.length === 0) {
            windsHtml = '<div style="color:var(--text-muted); text-align:center; padding:12px;">No winds aloft profile available.</div>';
        } else {
            windsHtml = `
                <table class="layer-table">
                    <thead>
                        <tr>
                            <th>Altitude</th>
                            <th>Wind</th>
                            <th>Speed</th>
                            <th>Visual</th>
                            <th>Temp</th>
                            <th>Gust</th>
                        </tr>
                    </thead>
                    <tbody>
            `;
            for (let i = 0; i < winds.length; i++) {
                const w = winds[i];
                const altFt = w.altitudeFeet != null ? Math.round(w.altitudeFeet) : (w.altitudeMeters != null ? Math.round(w.altitudeMeters / 0.3048) : 0);
                const altLabel = (w.isSurfaceLayer || altFt === 0) ? 'Surface' : (altFt.toLocaleString() + ' ft');
                const dir = Math.round(w.directionDegrees || 0);
                const spd = Math.round(w.speedKnots || 0);
                const dirStr = (dir < 100 ? (dir < 10 ? '00' : '0') : '') + dir;
                const pct = Math.min(100, Math.max(0, Math.round((spd / 120) * 100)));
                const tempC = w.temperatureCelsius != null ? ((w.temperatureCelsius > 0 ? '+' : '') + Math.round(w.temperatureCelsius) + '<span class="deg-mark"></span>C') : '---';
                const gust = w.gustSpeedKnots ? (Math.round(w.gustSpeedKnots) + ' kt') : '---';

                windsHtml += `
                    <tr>
                        <td style="font-weight:600; color:#fff;">${altLabel}</td>
                        <td><strong>${dirStr}<span class="deg-mark"></span></strong></td>
                        <td>${spd} <span style="font-size:9px; color:var(--text-muted);">kt</span></td>
                        <td>
                            <div class="progress-bar-bg" style="width:65px;">
                                <div class="progress-bar-fill" style="width:${pct}%;"></div>
                            </div>
                        </td>
                        <td style="color:${w.temperatureCelsius <= 0 ? 'var(--cyan)' : 'var(--text-secondary)'};">${tempC}</td>
                        <td style="color:${w.gustSpeedKnots ? 'var(--amber)' : 'var(--text-muted)'};">${gust}</td>
                    </tr>
                `;
            }
            windsHtml += '</tbody></table>';
        }

        let cloudsHtml = '';
        if (clouds.length === 0) {
            cloudsHtml = `
                <div style="background:rgba(46,213,115,0.08); border:1px solid rgba(46,213,115,0.25); border-radius:4px; padding:12px; text-align:center; color:var(--green);">
                    <strong>SKC / CAVOK</strong> &mdash; Clear skies, no significant cloud layers detected.
                </div>
            `;
        } else {
            cloudsHtml = `
                <table class="layer-table">
                    <thead>
                        <tr>
                            <th>Deck</th>
                            <th>Coverage</th>
                            <th>Base (AGL)</th>
                            <th>Top (AGL)</th>
                            <th>MSL Band</th>
                            <th>Density</th>
                        </tr>
                    </thead>
                    <tbody>
            `;
            for (let i = 0; i < clouds.length; i++) {
                const c = clouds[i];
                const typeStr = (c.type != null && typeof c.type === 'string') ? c.type.toUpperCase() : ('Deck #' + (i + 1));
                const rawCov = c.coveragePercent != null ? c.coveragePercent : 0;
                const covPct = Math.round(rawCov > 1 ? rawCov : rawCov * 100);
                const catBadge = covPct > 80 ? 'lifr' : covPct > 50 ? 'ifr' : covPct > 25 ? 'mvfr' : 'vfr';
                const baseAgl = c.baseFeetAgl != null ? Math.round(c.baseFeetAgl).toLocaleString() + ' ft' : (c.baseMeters != null ? Math.round(c.baseMeters / 0.3048).toLocaleString() + ' ft' : '---');
                const topAgl = c.topFeetAgl != null ? Math.round(c.topFeetAgl).toLocaleString() + ' ft' : (c.topMeters != null ? Math.round(c.topMeters / 0.3048).toLocaleString() + ' ft' : '---');
                const baseMsl = c.baseMeters != null ? Math.round(c.baseMeters / 0.3048).toLocaleString() + ' ft' : '---';
                const topMsl = c.topMeters != null ? Math.round(c.topMeters / 0.3048).toLocaleString() + ' ft' : '---';
                const density = c.density != null ? Math.round(c.density * 100) + '%' : '---';

                cloudsHtml += `
                    <tr>
                        <td style="font-weight:700; color:#fff;">${typeStr}${c.isConvective ? ' <span style="color:var(--red); font-size:9px;">[CB]</span>' : ''}</td>
                        <td><span class="flight-cat-badge ${catBadge}">${covPct}%</span></td>
                        <td>${baseAgl}</td>
                        <td>${topAgl}</td>
                        <td style="color:var(--text-secondary); font-size:10px;">${baseMsl} &ndash; ${topMsl}</td>
                        <td>${density}</td>
                    </tr>
                `;
            }
            cloudsHtml += '</tbody></table>';
        }

        return `
            <div class="card-section">
                <div class="section-title">Winds & Temperatures Aloft Profile</div>
                ${windsHtml}
            </div>

            <div class="card-section" style="margin-top:10px;">
                <div class="section-title">Synthesized Cloud Stratification (MSFS Decks)</div>
                ${cloudsHtml}
            </div>
        `;
    }

    renderHazardsTab() {
        const s = this.weatherState;
        if (!s) return `<div class="empty-state">No weather hazard data loaded.</div>`;

        const turbVal = Math.min(100, Math.max(0, Math.round((s.turbulenceIndex || 0) * 100)));
        const icingVal = Math.min(100, Math.max(0, Math.round((s.icingIndex || 0) * 100)));
        const stormVal = Math.min(100, Math.max(0, Math.round((s.thunderstormIntensity || 0) * 100)));
        const cape = s.convectiveAvailablePotentialEnergy != null ? Math.round(s.convectiveAvailablePotentialEnergy) : null;
        const li = s.liftedIndex != null ? s.liftedIndex.toFixed(1) : null;

        const icingLayers = Array.isArray(s.icingLayers) ? s.icingLayers : [];
        const turbLayers = Array.isArray(s.turbulenceLayers) ? s.turbulenceLayers : [];
        const hazards = Array.isArray(s.hazards) ? s.hazards : [];

        let icingLayersHtml = '';
        if (icingLayers.length > 0) {
            icingLayersHtml = '<table class="layer-table" style="margin-top:6px;"><thead><tr><th>Altitude Band</th><th>Severity</th><th>Type</th><th>Temp</th></tr></thead><tbody>';
            for (let i = 0; i < icingLayers.length; i++) {
                const il = icingLayers[i];
                const base = Math.round(il.baseFeet || 0).toLocaleString() + ' ft';
                const top = Math.round(il.topFeet || 0).toLocaleString() + ' ft';
                const sev = typeof il.severity === 'string' ? il.severity : (il.severity === 1 ? 'Light' : il.severity === 2 ? 'Moderate' : il.severity >= 3 ? 'Severe' : 'Trace');
                const type = typeof il.icingType === 'string' ? il.icingType : (il.icingType === 0 ? 'Clear' : il.icingType === 1 ? 'Rime' : 'Mixed');
                const temp = il.temperatureCelsius != null ? Math.round(il.temperatureCelsius) + '<span class="deg-mark"></span>C' : '---';
                icingLayersHtml += `<tr><td>${base} &ndash; ${top}</td><td style="color:${sev === 'Severe' ? 'var(--red)' : sev === 'Moderate' ? 'var(--amber)' : 'var(--cyan)'}; font-weight:700;">${sev}</td><td>${type}</td><td>${temp}</td></tr>`;
            }
            icingLayersHtml += '</tbody></table>';
        }

        let turbLayersHtml = '';
        if (turbLayers.length > 0) {
            turbLayersHtml = '<table class="layer-table" style="margin-top:6px;"><thead><tr><th>Altitude Band</th><th>Intensity</th><th>Type</th></tr></thead><tbody>';
            for (let i = 0; i < turbLayers.length; i++) {
                const tl = turbLayers[i];
                const base = Math.round(tl.baseFeet || 0).toLocaleString() + ' ft';
                const top = Math.round(tl.topFeet || 0).toLocaleString() + ' ft';
                const inten = typeof tl.intensity === 'string' ? tl.intensity : (tl.intensity === 1 ? 'Light' : tl.intensity === 2 ? 'Moderate' : tl.intensity >= 3 ? 'Severe' : 'Smooth');
                const type = typeof tl.type === 'string' ? tl.type : (tl.type === 0 ? 'Thermal' : tl.type === 1 ? 'Convective' : tl.type === 2 ? 'Mechanical' : tl.type === 3 ? 'MountainWave' : 'Wake');
                turbLayersHtml += `<tr><td>${base} &ndash; ${top}</td><td style="color:${inten === 'Severe' ? 'var(--red)' : inten === 'Moderate' ? 'var(--amber)' : 'var(--green)'}; font-weight:700;">${inten}</td><td>${type}</td></tr>`;
            }
            turbLayersHtml += '</tbody></table>';
        }

        let advisoriesHtml = '';
        if (hazards.length > 0) {
            advisoriesHtml = '<div class="advisories-list" style="margin-top:8px; display:flex; flex-direction:column; gap:6px;">';
            for (let i = 0; i < hazards.length; i++) {
                const h = hazards[i];
                const type = h.type != null ? String(h.type) : 'SIGMET';
                const desc = h.description || h.rawText || 'Weather hazard advisory';
                advisoriesHtml += `
                    <div style="background:rgba(255,71,87,0.1); border:1px solid rgba(255,71,87,0.3); border-radius:4px; padding:6px 10px;">
                        <span style="color:var(--red); font-weight:800; font-size:10px; text-transform:uppercase;">[${type}]</span>
                        <span style="color:var(--text-primary); font-size:11px; margin-left:6px;">${desc}</span>
                    </div>
                `;
            }
            advisoriesHtml += '</div>';
        }

        return `
            <div class="card-grid-2">
                <div class="hazard-card ${turbVal > 40 ? 'danger' : turbVal > 15 ? 'warning' : 'safe'}">
                    <div class="hazard-header">
                        <span class="hazard-title">Turbulence Activity</span>
                        <span class="hazard-badge">${turbVal > 40 ? 'HIGH' : turbVal > 15 ? 'MODERATE' : 'LIGHT'}</span>
                    </div>
                    <div class="hazard-meter-container">
                        <div class="hazard-meter-fill" style="width:${turbVal}%;"></div>
                    </div>
                    <div class="hazard-footer">
                        <span>Intensity: ${turbVal}%</span>
                        <span>${turbVal > 40 ? 'Severe Shear / Mountain Wave' : turbVal > 15 ? 'Moderate Bumps' : 'Smooth Air'}</span>
                    </div>
                </div>

                <div class="hazard-card ${icingVal > 40 ? 'danger' : icingVal > 15 ? 'warning' : 'safe'}">
                    <div class="hazard-header">
                        <span class="hazard-title">Structural Icing Risk</span>
                        <span class="hazard-badge">${icingVal > 40 ? 'HIGH' : icingVal > 15 ? 'MODERATE' : 'LOW'}</span>
                    </div>
                    <div class="hazard-meter-container">
                        <div class="hazard-meter-fill" style="width:${icingVal}%;"></div>
                    </div>
                    <div class="hazard-footer">
                        <span>Risk Index: ${icingVal}%</span>
                        <span>${icingVal > 40 ? 'Supercooled Water Drops' : icingVal > 15 ? 'Trace/Light Moisture' : 'Clear Air'}</span>
                    </div>
                </div>
            </div>

            <div class="card-grid-2" style="margin-top:8px;">
                <div class="hazard-card ${stormVal > 30 ? 'danger' : stormVal > 5 ? 'warning' : 'safe'}">
                    <div class="hazard-header">
                        <span class="hazard-title">Thunderstorm & Convection</span>
                        <span class="hazard-badge">${stormVal > 30 ? 'ACTIVE' : stormVal > 5 ? 'VCTS' : 'NONE'}</span>
                    </div>
                    <div class="hazard-meter-container">
                        <div class="hazard-meter-fill" style="width:${stormVal}%;"></div>
                    </div>
                    <div class="hazard-footer">
                        <span>CAPE: ${cape != null ? cape + ' J/kg' : '---'}</span>
                        <span>Lifted Index: ${li != null ? li : '---'}</span>
                    </div>
                </div>

                <div class="hazard-card safe">
                    <div class="hazard-header">
                        <span class="hazard-title">Freezing Level (0<span class="deg-mark"></span>C)</span>
                        <span class="hazard-badge" style="color:var(--cyan); background:rgba(0,210,211,0.15);">${s.freezingLevelFeet ? Math.round(s.freezingLevelFeet).toLocaleString() + ' ft' : '---'}</span>
                    </div>
                    <div class="hazard-meter-container">
                        <div class="hazard-meter-fill" style="width:100%; background:linear-gradient(90deg, var(--green), var(--cyan));"></div>
                    </div>
                    <div class="hazard-footer">
                        <span>Aerosol / Haze Density:</span>
                        <span>${((s.aerosolDensity || 0) * 100).toFixed(0)}%</span>
                    </div>
                </div>
            </div>

            ${icingLayersHtml ? `
                <div class="card-section" style="margin-top:10px;">
                    <div class="section-title" style="color:var(--cyan);">Icing Altitude Layers</div>
                    ${icingLayersHtml}
                </div>
            ` : ''}

            ${turbLayersHtml ? `
                <div class="card-section" style="margin-top:10px;">
                    <div class="section-title" style="color:var(--amber);">Turbulence Altitude Layers</div>
                    ${turbLayersHtml}
                </div>
            ` : ''}

            ${advisoriesHtml ? `
                <div class="card-section" style="margin-top:10px;">
                    <div class="section-title" style="color:var(--red);">Active In-Flight Advisories</div>
                    ${advisoriesHtml}
                </div>
            ` : ''}
        `;
    }

    renderForecastTab() {
        const s = this.weatherState;
        if (!s) return `<div class="empty-state">No forecast loaded.</div>`;

        if (!s.taf || (!s.taf.rawText && !s.taf.windSpeedKnots && !s.taf.stationId)) {
            return `
                <div class="empty-state">
                    <p style="color:var(--cyan); font-weight:700; font-size:14px; margin-bottom:6px;">Terminal Aerodrome Forecast (TAF)</p>
                    <p style="color:var(--text-secondary); line-height:1.5;">No official TAF publication received for ${s.stationId || 'current position'}.</p>
                    <p style="color:var(--text-muted); font-size:11px; margin-top:8px;">TAFs are published by meteorological authorities every 6 hours for certified aerodromes. Observations are currently tracking live METAR.</p>
                </div>
            `;
        }

        const taf = s.taf;
        const tafStation = taf.stationId || s.stationId || 'LOCAL';
        const tafCat = (taf.flightCategory || 'vfr').toLowerCase();

        let validWindowStr = '';
        if (taf.validFrom || taf.validTo) {
            const fmt = (iso) => {
                if (!iso) return '';
                try {
                    const d = new Date(iso);
                    if (isNaN(d.getTime())) return String(iso);
                    const dd = (d.getUTCDate() < 10 ? '0' : '') + d.getUTCDate();
                    const hh = (d.getUTCHours() < 10 ? '0' : '') + d.getUTCHours();
                    return dd + 'd ' + hh + ':00Z';
                } catch (_) { return String(iso); }
            };
            validWindowStr = fmt(taf.validFrom) + (taf.validTo ? ' &rarr; ' + fmt(taf.validTo) : '');
        }

        const tafDir = Math.round(taf.windDirectionDegrees || 0);
        const tafDirStr = (tafDir < 100 ? (tafDir < 10 ? '00' : '0') : '') + tafDir;
        const tafSpd = Math.round(taf.windSpeedKnots || 0);
        const tafGust = taf.windGustKnots ? (' G' + Math.round(taf.windGustKnots) + 'kt') : '';
        const tafWindStr = taf.windSpeedKnots != null ? (tafDirStr + '<span class="deg-mark"></span> / ' + tafSpd + ' kt' + tafGust) : '---';

        let tafVisStr = '---';
        if (taf.visibilityMeters != null) {
            const sm = (taf.visibilityMeters / 1609.344).toFixed(1);
            const km = (taf.visibilityMeters / 1000).toFixed(1);
            tafVisStr = taf.visibilityMeters >= 9999 ? '10+ SM (10+ km)' : (sm + ' SM (' + km + ' km)');
        }

        let tafCloudsStr = 'Clear / SKC';
        if (Array.isArray(taf.clouds) && taf.clouds.length > 0) {
            tafCloudsStr = taf.clouds.map(c => c.coverage + (c.baseFeet ? (c.baseFeet < 1000 ? '0' : '') + Math.round(c.baseFeet / 100) : '')).join(', ');
        }

        let tafWxStr = 'Nil Significant';
        if (Array.isArray(taf.weatherConditions) && taf.weatherConditions.length > 0) {
            tafWxStr = taf.weatherConditions.join(' ');
        }

        const tempStr = (taf.maxTemperatureCelsius != null || taf.minTemperatureCelsius != null)
            ? `High ${taf.maxTemperatureCelsius != null ? Math.round(taf.maxTemperatureCelsius) + '<span class="deg-mark"></span>C' : '--'} / Low ${taf.minTemperatureCelsius != null ? Math.round(taf.minTemperatureCelsius) + '<span class="deg-mark"></span>C' : '--'}`
            : '';

        return `
            <div class="hero-weather-card">
                <div class="hero-temp-section">
                    <div style="display:flex; align-items:center; gap:8px;">
                        <span style="font-family:var(--font-mono); font-size:18px; font-weight:800; color:#fff;">${tafStation} FORECAST</span>
                        <span class="flight-cat-badge ${tafCat}">${tafCat.toUpperCase()}</span>
                    </div>
                    <span class="hero-temp-sub">${validWindowStr ? ('Validity: ' + validWindowStr) : 'Terminal Forecast Profile'}</span>
                </div>
                ${tempStr ? `<div style="font-family:var(--font-mono); font-size:11px; color:var(--text-secondary);">${tempStr}</div>` : ''}
            </div>

            <div class="card-grid-3">
                <div class="metric-card">
                    <div class="metric-card-header">
                        <span class="metric-label">Forecast Wind</span>
                    </div>
                    <div class="metric-value-large">${tafWindStr}</div>
                    <div class="metric-sub">Expected Surface Flow</div>
                </div>

                <div class="metric-card">
                    <div class="metric-card-header">
                        <span class="metric-label">Forecast Visibility</span>
                    </div>
                    <div class="metric-value-large">${tafVisStr}</div>
                    <div class="metric-sub">Surface Sight Distance</div>
                </div>

                <div class="metric-card">
                    <div class="metric-card-header">
                        <span class="metric-label">Weather & Clouds</span>
                    </div>
                    <div class="metric-value-large" style="font-size:12px;">${tafCloudsStr}</div>
                    <div class="metric-sub">${tafWxStr}</div>
                </div>
            </div>

            <div class="raw-metar-card" style="margin-top:8px;">
                <div class="raw-metar-header">
                    <span class="raw-metar-title">Terminal Aerodrome Forecast Briefing</span>
                    <button class="hud-btn" id="btn-copy-taf">Copy TAF</button>
                </div>
                <div class="raw-metar-text">${taf.rawText || 'No raw TAF text provided.'}</div>
            </div>
        `;
    }

    attachForecastEvents() {
        const copyBtn = this.querySelector("#btn-copy-taf");
        if (copyBtn) {
            copyBtn.onclick = (e) => {
                e.preventDefault();
                const tafText = this.weatherState && this.weatherState.taf ? (this.weatherState.taf.rawText || "") : "";
                if (navigator.clipboard && tafText) {
                    navigator.clipboard.writeText(tafText);
                    copyBtn.textContent = "Copied!";
                    setTimeout(() => { copyBtn.textContent = "Copy TAF"; }, 1500);
                }
            };
        }
    }

    renderDiagnosticsTab() {
        const history = Array.isArray(this.history) ? this.history : [];
        const filter = this.logFilter || "all";
        const filtered = history.filter(h => {
            if (filter === "all") return true;
            if (filter === "errors") return h.state === "error";
            if (filter === "events") return h.state === "event" || h.state === "acked" || h.state === "ok";
            return true;
        });

        let logLines = "";
        for (let i = 0; i < filtered.length; i++) {
            const h = filtered[i];
            logLines += `<div class="log-line ${h.state}">
                <span class="log-time">${h.time}</span>
                <span class="log-tag">[${h.state.toUpperCase()}]</span>
                <span class="log-text">${h.text}</span>
            </div>`;
        }

        return `
            <div class="diag-header-actions">
                <div class="filter-group">
                    <button class="log-filter-btn ${this.logFilter === 'all' ? 'active' : ''}" data-filter="all">All</button>
                    <button class="log-filter-btn ${this.logFilter === 'events' ? 'active' : ''}" data-filter="events">Events</button>
                    <button class="log-filter-btn ${this.logFilter === 'errors' ? 'active' : ''}" data-filter="errors">Errors</button>
                </div>
                <div class="action-group">
                    <button class="hud-btn" id="btn-copy-log">Copy Log</button>
                    <button class="hud-btn" id="btn-clear-log">Clear</button>
                </div>
            </div>

            <div class="card-grid-3" style="margin-bottom:8px;">
                <div class="metric-card">
                    <span class="metric-label">Injected Events</span>
                    <span class="metric-value-large">${this.eventCount}</span>
                    <span class="metric-sub">Weather Packets</span>
                </div>
                <div class="metric-card">
                    <span class="metric-label">ACK Count</span>
                    <span class="metric-value-large" style="color:var(--green);">${this.ackCount}</span>
                    <span class="metric-sub">Sim Handshakes</span>
                </div>
                <div class="metric-card">
                    <span class="metric-label">Faults / Errors</span>
                    <span class="metric-value-large" style="color:${this.errorCount > 0 ? 'var(--red)' : 'var(--green)'};">${this.errorCount}</span>
                    <span class="metric-sub">${this.errorCount === 0 ? 'Nominal' : 'Requires Attention'}</span>
                </div>
            </div>

            <div class="card-section" style="margin-bottom:8px; padding:6px 10px;">
                <div style="display:flex; justify-content:space-between; font-size:10px; color:var(--text-secondary); font-family:var(--font-mono);">
                    <span>Bridge: CommBus v1</span>
                    <span>Preset: ${this.currentPreset ? (this.currentPreset.name || 'Active') : 'Waiting'}</span>
                    <span>Smoothing: ${this.smoothingFactor || 0.2}</span>
                </div>
            </div>

            <div class="log-console" id="bridge-log-console">
                ${logLines || '<div style="color:var(--text-muted); text-align:center; padding:10px;">Log empty</div>'}
            </div>
        `;
    }

    attachDiagEvents() {
        const filterBtns = this.querySelectorAll(".log-filter-btn");
        for (let i = 0; i < filterBtns.length; i++) {
            filterBtns[i].onclick = (e) => {
                e.preventDefault();
                this.logFilter = e.currentTarget.getAttribute("data-filter") || "all";
                this.renderActiveTab();
            };
        }

        const copyLogBtn = this.querySelector("#btn-copy-log");
        if (copyLogBtn) {
            copyLogBtn.onclick = (e) => {
                e.preventDefault();
                let text = "";
                for (let i = 0; i < this.history.length; i++) {
                    text += this.history[i].time + " [" + this.history[i].state.toUpperCase() + "] " + this.history[i].text + "\n";
                }
                if (navigator.clipboard) {
                    navigator.clipboard.writeText(text);
                    copyLogBtn.textContent = "Copied!";
                    setTimeout(() => { copyLogBtn.textContent = "Copy Log"; }, 1500);
                }
            };
        }

        const clearLogBtn = this.querySelector("#btn-clear-log");
        if (clearLogBtn) {
            clearLogBtn.onclick = (e) => {
                e.preventDefault();
                this.history = [];
                this.renderActiveTab();
            };
        }
    }

    addLog(state, text) {
        const time = new Date().toISOString().substr(11, 8);
        this.history.unshift({ time: time, state: state, text: text });
        if (this.history.length > 50) this.history.pop();

        if (this.activeTab === "diagnostics") {
            const consoleEl = this.querySelector("#bridge-log-console");
            if (consoleEl) {
                const div = document.createElement("div");
                div.className = "log-line " + state;
                div.innerHTML = `<span class="log-time">${time}</span> <span class="log-tag">[${state.toUpperCase()}]</span> <span class="log-text">${text}</span>`;
                consoleEl.insertBefore(div, consoleEl.firstChild);
            }
        }
    }

    errorText(error) {
        if (!error) return "unknown error";
        if (typeof error === "string") return error.slice(0, 160);
        if (Array.isArray(error)) return (error.length + "x: " + String(error[0] || "")).slice(0, 160);
        if (error.message) return String(error.message).slice(0, 160);
        return String(error).slice(0, 160);
    }

    makeDataValue(name, value, unit, min, max) {
        return {
            __Type: "RangeDataValue",
            ID: String(name || ""),
            type: 0,
            userTag: "",
            ttsText: "",
            step: 1,
            percent: 0,
            name: name,
            value: Number(value),
            valueStr: String(value),
            unit: unit || "",
            html: "",
            icon: "",
            min: min != null ? min : -99999,
            max: max != null ? max : 99999,
            clamp_min: min != null ? min : -99999,
            clamp_max: max != null ? max : 99999
        };
    }

    createDefaultPresetTemplate() {
        return {
            __Type: "WeatherPresetData",
            index: 1,
            sPresetName: "SkyWeave Custom",
            name: "SkyWeave Custom",
            bIsLive: false,
            bIsValid: true,
            bIsRemovable: false,
            bIsAltitudeAMGL: false,
            bWindFromDeparture: false,
            oConfig: {
                __Type: "WeatherPresetConfigData"
            },
            oSettings: {
                __Type: "WeatherPresetSettingData",
                dvMSLGLTemperature: this.makeDataValue("dvMSLGLTemperature", 15, "°C", -100, 150),
                dvMSLTemperature: this.makeDataValue("dvMSLTemperature", 15, "°C", -100, 150),
                dvTemperature: this.makeDataValue("dvTemperature", 15, "°C", -100, 150),
                dvMSLPressure: this.makeDataValue("dvMSLPressure", 29.92, "inHg", 26, 32),
                dvPressure: this.makeDataValue("dvPressure", 29.92, "inHg", 26, 32),
                dvPrecipitation: this.makeDataValue("dvPrecipitation", 0, "mm/h", 0, 100),
                dvThunderstormRatio: this.makeDataValue("dvThunderstormRatio", 0, "%", 0, 1),
                dvPollution: this.makeDataValue("dvPollution", 0, "aerosol", 0, 1),
                dvHumidityMultiplier: this.makeDataValue("dvHumidityMultiplier", 0.5, "ratio", 0, 1),
                dvSnowCover: this.makeDataValue("dvSnowCover", 0, "m", 0, 100),
                dvSnowCoverMultiplier: this.makeDataValue("dvSnowCoverMultiplier", 0, "m", 0, 100)
            },
            tCloudLayers: [
                {
                    __Type: "CloudLayerData",
                    quality: 0,
                    dvDensityMultiplier: this.makeDataValue("dvDensityMultiplier", 0, "ratio"),
                    dvCoverageRatio: this.makeDataValue("dvCoverageRatio", 0, "ratio"),
                    dvCloudScatteringRatio: this.makeDataValue("dvCloudScatteringRatio", 1, "ratio"),
                    dvAltitudeBot: this.makeDataValue("dvAltitudeBot", 3000, "ft"),
                    dvAltitudeTop: this.makeDataValue("dvAltitudeTop", 6000, "ft")
                },
                {
                    __Type: "CloudLayerData",
                    quality: 0,
                    dvDensityMultiplier: this.makeDataValue("dvDensityMultiplier", 0, "ratio"),
                    dvCoverageRatio: this.makeDataValue("dvCoverageRatio", 0, "ratio"),
                    dvCloudScatteringRatio: this.makeDataValue("dvCloudScatteringRatio", 1, "ratio"),
                    dvAltitudeBot: this.makeDataValue("dvAltitudeBot", 8000, "ft"),
                    dvAltitudeTop: this.makeDataValue("dvAltitudeTop", 12000, "ft")
                },
                {
                    __Type: "CloudLayerData",
                    quality: 0,
                    dvDensityMultiplier: this.makeDataValue("dvDensityMultiplier", 0, "ratio"),
                    dvCoverageRatio: this.makeDataValue("dvCoverageRatio", 0, "ratio"),
                    dvCloudScatteringRatio: this.makeDataValue("dvCloudScatteringRatio", 1, "ratio"),
                    dvAltitudeBot: this.makeDataValue("dvAltitudeBot", 18000, "ft"),
                    dvAltitudeTop: this.makeDataValue("dvAltitudeTop", 24000, "ft")
                }
            ],
            tWindLayers: [
                {
                    __Type: "WindLayerData",
                    dvAltitude: this.makeDataValue("dvAltitude", 0, "ft"),
                    dvAngleRad: this.makeDataValue("dvAngleRad", 0, "rad"),
                    dvSpeed: this.makeDataValue("dvSpeed", 0, "knots"),
                    gustWaveData: {
                        __Type: "GustWaveData",
                        dvSpeedMultiplier: this.makeDataValue("dvSpeedMultiplier", 0, "ratio"),
                        dvAngleRad: this.makeDataValue("dvAngleRad", 0, "rad"),
                        dvInterval: this.makeDataValue("dvInterval", 60, "s"),
                        dvIntervalS: this.makeDataValue("dvIntervalS", 60, "s")
                    }
                }
            ]
        };
    }

    resolveMslTemperatureCelsius(state) {
        const baseTempC = state && Number.isFinite(Number(state.temperatureCelsius))
            ? Number(state.temperatureCelsius)
            : 15.0;
        const winds = state && Array.isArray(state.windsAloft) ? state.windsAloft : [];
        let stationElevM = 0;
        for (let i = 0; i < winds.length; i++) {
            const w = winds[i];
            if (w && w.isSurfaceLayer) {
                stationElevM = Number.isFinite(Number(w.altitudeMeters))
                    ? Number(w.altitudeMeters)
                    : (Number.isFinite(Number(w.altitudeFeet)) ? Number(w.altitudeFeet) * 0.3048 : 0);
                break;
            }
        }
        const groundMslTempC = baseTempC + 0.0065 * Math.min(Math.max(0, stationElevM), 11000);

        if (typeof SimVar !== "undefined" && typeof SimVar.GetSimVarValue === "function" && winds.length > 1) {
            try {
                const aglM = Number(SimVar.GetSimVarValue("PLANE ALT ABOVE GROUND", "meters"));
                const altM = Number(SimVar.GetSimVarValue("PLANE ALTITUDE", "meters"));
                if (Number.isFinite(aglM) && aglM > 300 && Number.isFinite(altM)) {
                    const sorted = winds
                        .filter(w => w && Number.isFinite(Number(w.temperatureCelsius)))
                        .map(w => ({
                            altM: Number.isFinite(Number(w.altitudeMeters))
                                ? Number(w.altitudeMeters)
                                : (Number(w.altitudeFeet || 0) * 0.3048),
                            tempC: Number(w.temperatureCelsius)
                        }))
                        .sort((a, b) => a.altM - b.altM);
                    if (sorted.length > 0) {
                        let aloftTempC = sorted[0].tempC;
                        if (altM <= sorted[0].altM) {
                            aloftTempC = sorted[0].tempC;
                        } else if (altM >= sorted[sorted.length - 1].altM) {
                            aloftTempC = sorted[sorted.length - 1].tempC;
                        } else {
                            for (let i = 0; i < sorted.length - 1; i++) {
                                if (altM >= sorted[i].altM && altM <= sorted[i + 1].altM) {
                                    const span = sorted[i + 1].altM - sorted[i].altM;
                                    const frac = span > 0 ? (altM - sorted[i].altM) / span : 0;
                                    aloftTempC = sorted[i].tempC + (sorted[i + 1].tempC - sorted[i].tempC) * frac;
                                    break;
                                }
                            }
                        }
                        const aloftMslTempC = aloftTempC + 0.0065 * Math.min(Math.max(0, altM), 11000);
                        const blend = Math.min(1, Math.max(0, (aglM - 300) / 1200));
                        return groundMslTempC * (1 - blend) + aloftMslTempC * blend;
                    }
                }
            } catch (e) {}
        }

        return groundMslTempC;
    }

    computeCloudDensity(source, cov01) {
        let d = source && source.density != null ? Number(source.density) : 1.0;
        if (!Number.isFinite(d)) d = 1.0;
        if (source && source.isConvective) {
            return Math.max(1.0, Math.min(2.0, d));
        }
        // Above 50% coverage on non-convective stratiform decks, fade density toward 0.55
        // to eliminate MSFS 2024 concentric LOD ring artifacts on flat overcast ceilings
        // while dvCoverageRatio (0..100) provides complete overcast sky closure.
        if (cov01 > 0.5 && d > 0.55) {
            const t = Math.min(1, Math.max(0, (cov01 - 0.5) / 0.5));
            d = d * (1 - t) + 0.55 * t;
        }
        return Math.max(0.0, Math.min(2.0, d));
    }

    createWeatherPreset(state) {
        const base = this.nativeLivePreset || this.currentPreset || this.createDefaultPresetTemplate();
        const preset = JSON.parse(JSON.stringify(base));
        preset.__Type = "WeatherPresetData";
        preset.index = typeof preset.index === "number" && preset.index > 0 ? preset.index : (this.clearSkyIndex || 1);
        preset.sPresetName = preset.sPresetName || preset.name || "SkyWeave Custom";
        preset.bIsLive = false;
        preset.bIsValid = true;
        preset.bIsRemovable = false;
        preset.bIsAltitudeAMGL = false;
        preset.bWindFromDeparture = false;
        if (!preset.oConfig || typeof preset.oConfig !== "object") {
            preset.oConfig = { __Type: "WeatherPresetConfigData" };
        }
        if (!preset.oSettings || typeof preset.oSettings !== "object") {
            preset.oSettings = {};
        }
        preset.oSettings.__Type = "WeatherPresetSettingData";
        const settings = preset.oSettings;

        const mslTempC = this.resolveMslTemperatureCelsius(state);
        settings._targetTempC = mslTempC;
        settings._targetPressureHpa = state && Number.isFinite(Number(state.altimeterHpa)) ? Number(state.altimeterHpa) : 1013.25;

        this.ensureDataValue(settings, "dvMSLGLTemperature", mslTempC, "°C");
        this.ensureDataValue(settings, "dvMSLTemperature", mslTempC, "°C");
        this.ensureDataValue(settings, "dvTemperature", mslTempC, "°C");
        this.ensureDataValue(settings, "dvMSLPressure", state.altimeterHpa, "inHg");
        this.ensureDataValue(settings, "dvPressure", state.altimeterHpa, "inHg");
        this.ensureDataValue(settings, "dvPrecipitation", state.precipitationRate, "mm/h");
        const stormRatio = Math.min(10.0, (state.thunderstormIntensity || 0) * 10.0);
        this.ensureDataValue(settings, "dvThunderstormRatio", stormRatio, "%");
        this.ensureDataValue(settings, "dvPollution", state.aerosolDensity, "aerosol");
        this.ensureDataValue(settings, "dvHumidityMultiplier", state.humidityPercent / 100, "ratio");

        settings.bIsAltitudeAMGL = false;
        const feetToMeters = 0.3048;
        const cloudSeed = this.nativeCloudTemplate ||
            (Array.isArray(base.tCloudLayers) && base.tCloudLayers.length > 0 ? base.tCloudLayers[0] : null);
        const clouds = Array.isArray(state.cloudLayers) ? state.cloudLayers : [];
        if (clouds.length > 0) {
            preset.tCloudLayers = clouds.map((source, index) => {
                if (!Number.isFinite(source.baseMeters) || !Number.isFinite(source.topMeters) ||
                    source.baseMeters < 0 || source.topMeters <= source.baseMeters) {
                    throw new Error('Cloud layer requires valid MSL baseMeters/topMeters');
                }
                const template = (Array.isArray(base.tCloudLayers) && base.tCloudLayers[index]) || cloudSeed;
                const layer = template ? JSON.parse(JSON.stringify(template)) : { __Type: "CloudLayerData", quality: 0 };
                layer.__Type = "CloudLayerData";
                if (typeof layer.quality !== "number") layer.quality = 0;
                const cov01 = source.coveragePercent != null
                    ? (source.coveragePercent > 1 ? source.coveragePercent / 100 : source.coveragePercent)
                    : 0.5;
                const density = this.computeCloudDensity(source, cov01);
                const scattering = source.isConvective ? 0.0 : (source.scattering != null ? source.scattering : 0.75);
                this.ensureDataValue(layer, "dvDensityMultiplier", density, "ratio");
                this.ensureDataValue(layer, "dvCoverageRatio", cov01, "ratio");
                this.ensureDataValue(layer, "dvCloudScatteringRatio", scattering, "ratio");
                this.ensureDataValue(layer, "dvAltitudeBot", source.baseMeters / feetToMeters, "ft");
                this.ensureDataValue(layer, "dvAltitudeTop", source.topMeters / feetToMeters, "ft");
                return layer;
            });
        } else {
            preset.tCloudLayers = [0, 1, 2].map((index) => {
                const template = (Array.isArray(base.tCloudLayers) && base.tCloudLayers[index]) || cloudSeed;
                const layer = template ? JSON.parse(JSON.stringify(template)) : { __Type: "CloudLayerData", quality: 0 };
                layer.__Type = "CloudLayerData";
                if (typeof layer.quality !== "number") layer.quality = 0;
                this.ensureDataValue(layer, "dvDensityMultiplier", 0, "ratio");
                this.ensureDataValue(layer, "dvCoverageRatio", 0, "ratio");
                this.ensureDataValue(layer, "dvCloudScatteringRatio", 1, "ratio");
                this.ensureDataValue(layer, "dvAltitudeBot", 3000 * (index + 1), "ft");
                this.ensureDataValue(layer, "dvAltitudeTop", 6000 * (index + 1), "ft");
                return layer;
            });
        }

        const windSeed = this.nativeWindTemplate ||
            (Array.isArray(base.tWindLayers) && base.tWindLayers.length > 0 ? base.tWindLayers[0] : null);
        const winds = Array.isArray(state.windsAloft) ? state.windsAloft : [];
        if (winds.length > 0) {
            preset.tWindLayers = winds.map((source, index) => {
                const template = (Array.isArray(base.tWindLayers) && base.tWindLayers[index]) || windSeed;
                const layer = template ? JSON.parse(JSON.stringify(template)) : { __Type: "WindLayerData" };
                layer.__Type = "WindLayerData";
                const altFt = source.altitudeFeet != null ? source.altitudeFeet : 0;
                const speed = source.speedKnots || 0;
                let gust = source.gustSpeedKnots || 0;

                // Boundary-layer gust tapering:
                // Preserve surface layer anchor. For aloft layers, suppress gusts at >= 10,000 ft
                // and taper from 3,000 to 10,000 ft. Suppress when wind speed < 5 kt.
                if (!source.isSurfaceLayer) {
                    if (speed < 5.0 || altFt >= 10000) {
                        gust = 0;
                    } else if (altFt > 3000) {
                        const taper = (10000 - altFt) / 7000.0;
                        gust = gust * Math.max(0, Math.min(1, taper));
                    }
                } else if (speed < 5.0) {
                    gust = 0;
                }

                this.ensureDataValue(layer, "dvAltitude", altFt, "ft");
                this.ensureDataValue(layer, "dvAngleRad", (source.directionDegrees || 0) * Math.PI / 180, "rad");
                this.ensureDataValue(layer, "dvSpeed", speed, "knots");
                if (!layer.gustWaveData || typeof layer.gustWaveData !== "object") {
                    layer.gustWaveData = { __Type: "GustWaveData" };
                }
                layer.gustWaveData.__Type = "GustWaveData";
                this.ensureDataValue(layer.gustWaveData, "dvSpeedMultiplier",
                    speed > 0 && gust > speed ? (gust - speed) / speed : 0, "ratio");
                this.ensureDataValue(layer.gustWaveData, "dvAngleRad",
                    (source.gustDirectionDegrees != null ? source.gustDirectionDegrees : source.directionDegrees || 0) * Math.PI / 180, "rad");
                this.ensureDataValue(layer.gustWaveData, "dvInterval", 60, "s");
                this.ensureDataValue(layer.gustWaveData, "dvIntervalS", 60, "s");
                return layer;
            });
        } else {
            preset.tWindLayers = [0].map(() => {
                const layer = windSeed ? JSON.parse(JSON.stringify(windSeed)) : { __Type: "WindLayerData" };
                layer.__Type = "WindLayerData";
                this.ensureDataValue(layer, "dvAltitude", 0, "ft");
                this.ensureDataValue(layer, "dvAngleRad", 0, "rad");
                this.ensureDataValue(layer, "dvSpeed", 0, "knots");
                if (!layer.gustWaveData || typeof layer.gustWaveData !== "object") {
                    layer.gustWaveData = { __Type: "GustWaveData" };
                }
                layer.gustWaveData.__Type = "GustWaveData";
                this.ensureDataValue(layer.gustWaveData, "dvSpeedMultiplier", 0, "ratio");
                this.ensureDataValue(layer.gustWaveData, "dvAngleRad", 0, "rad");
                this.ensureDataValue(layer.gustWaveData, "dvInterval", 60, "s");
                this.ensureDataValue(layer.gustWaveData, "dvIntervalS", 60, "s");
                return layer;
            });
        }

        this.sanitizePresetForCoherent(preset);
        return preset;
    }

    buildCoherentPreset(current) {
        const base = this.nativeLivePreset || current || this.createDefaultPresetTemplate();
        const out = JSON.parse(JSON.stringify(base));
        out.__Type = "WeatherPresetData";
        out.index = typeof out.index === "number" && out.index > 0 ? out.index : (this.clearSkyIndex || 1);
        out.bIsLive = false;
        out.bIsValid = true;
        out.bIsAltitudeAMGL = false;
        out.bWindFromDeparture = false;
        if (!out.oConfig || typeof out.oConfig !== "object") {
            out.oConfig = { __Type: "WeatherPresetConfigData" };
        }
        if (!out.oSettings || typeof out.oSettings !== "object") {
            out.oSettings = {};
        }
        out.oSettings.__Type = "WeatherPresetSettingData";
        out.oSettings.bIsAltitudeAMGL = false;

        const hasNativeTemplate = Boolean(this.nativeLivePreset);
        const unitOf = (dv) => String((dv && dv.unit) || "").toLowerCase().trim();
        const setDv = (dv, val) => {
            if (!dv || typeof dv !== "object" || !Number.isFinite(Number(val))) return;
            const n = Number(val);
            dv.value = n;
            if (!hasNativeTemplate) {
                dv.valueStr = String(n);
                if (typeof dv.type !== "number") dv.type = 0;
                if (typeof dv.min === "number" && n < dv.min) dv.min = n;
                if (typeof dv.max === "number" && n > dv.max) dv.max = n;
                if (typeof dv.clamp_min === "number" && n < dv.clamp_min) dv.clamp_min = n;
                if (typeof dv.clamp_max === "number" && n > dv.clamp_max) dv.clamp_max = n;
            }
        };

        const srcSet = (current && current.oSettings) || {};
        const dstSet = out.oSettings;

        // 1. Sea-level temperature (°C or °F based on active MSFS setting; never Kelvin)
        if (srcSet.dvMSLGLTemperature && Number.isFinite(srcSet.dvMSLGLTemperature.value)) {
            const srcTempUnit = unitOf(srcSet.dvMSLGLTemperature);
            const tempC = srcTempUnit.indexOf("f") !== -1
                ? (srcSet.dvMSLGLTemperature.value - 32) / 1.8
                : (srcTempUnit.indexOf("k") !== -1 ? srcSet.dvMSLGLTemperature.value - 273.15 : srcSet.dvMSLGLTemperature.value);
            const dstTempUnit = unitOf(dstSet.dvMSLGLTemperature);
            const finalTemp = dstTempUnit.indexOf("f") !== -1 ? (tempC * 1.8 + 32) : tempC;
            if (!dstSet.dvMSLGLTemperature) dstSet.dvMSLGLTemperature = this.makeDataValue("dvMSLGLTemperature", finalTemp, dstTempUnit || "°C");
            setDv(dstSet.dvMSLGLTemperature, finalTemp);
            if (dstSet.dvMSLTemperature) setDv(dstSet.dvMSLTemperature, finalTemp);
            if (dstSet.dvTemperature) setDv(dstSet.dvTemperature, finalTemp);
        }

        // 2. Sea-level pressure (hPa or inHg based on active MSFS setting; never Pascals unless explicitly Pa)
        if (srcSet.dvMSLPressure && Number.isFinite(srcSet.dvMSLPressure.value)) {
            let hpa = srcSet.dvMSLPressure.value;
            if (hpa > 2000) hpa = hpa / 100;
            else if (hpa < 50) hpa = hpa / 0.029529983;
            const dstPresUnit = unitOf(dstSet.dvMSLPressure);
            let finalPres;
            if (dstPresUnit === "hpa" || dstPresUnit === "mbar" || dstPresUnit === "гпа") {
                finalPres = hpa;
            } else if (dstPresUnit === "pa" || dstPresUnit === "pascal") {
                finalPres = hpa * 100;
            } else {
                finalPres = hpa * 0.029529983;
            }
            if (!dstSet.dvMSLPressure) dstSet.dvMSLPressure = this.makeDataValue("dvMSLPressure", finalPres, dstPresUnit || "inHg");
            setDv(dstSet.dvMSLPressure, finalPres);
            if (dstSet.dvPressure) setDv(dstSet.dvPressure, finalPres);
        }

        // 3. Precipitation, Thunderstorm (0..10), Aerosol/Pollution, Humidity
        if (srcSet.dvPrecipitation && Number.isFinite(srcSet.dvPrecipitation.value)) {
            if (!dstSet.dvPrecipitation) dstSet.dvPrecipitation = this.makeDataValue("dvPrecipitation", 0, "mm/h");
            const uPrec = unitOf(dstSet.dvPrecipitation);
            setDv(dstSet.dvPrecipitation, uPrec === "in" ? srcSet.dvPrecipitation.value / 25.4 : srcSet.dvPrecipitation.value);
        }
        if (srcSet.dvThunderstormRatio && Number.isFinite(srcSet.dvThunderstormRatio.value)) {
            if (!dstSet.dvThunderstormRatio) dstSet.dvThunderstormRatio = this.makeDataValue("dvThunderstormRatio", 0, "%", 0, 10);
            const rawStorm = srcSet.dvThunderstormRatio.value;
            setDv(dstSet.dvThunderstormRatio, Math.min(10, Math.max(0, rawStorm <= 1.0 && rawStorm > 0 ? rawStorm * 10 : rawStorm)));
        }
        if (srcSet.dvPollution && Number.isFinite(srcSet.dvPollution.value)) {
            if (!dstSet.dvPollution) dstSet.dvPollution = this.makeDataValue("dvPollution", 0, "aerosol");
            setDv(dstSet.dvPollution, srcSet.dvPollution.value);
        }
        if (srcSet.dvHumidityMultiplier && Number.isFinite(srcSet.dvHumidityMultiplier.value)) {
            if (!dstSet.dvHumidityMultiplier) dstSet.dvHumidityMultiplier = this.makeDataValue("dvHumidityMultiplier", 0.5, "ratio");
            setDv(dstSet.dvHumidityMultiplier, srcSet.dvHumidityMultiplier.value);
        }

        // 4. Unit helpers for Altitude (ft vs m) and Wind Speed (kt vs m/s)
        const windSeed = this.nativeWindTemplate || (Array.isArray(out.tWindLayers) && out.tWindLayers[0]) || null;
        const cloudSeed = this.nativeCloudTemplate || (Array.isArray(out.tCloudLayers) && out.tCloudLayers[0]) || null;

        const altUnit = unitOf(windSeed && windSeed.dvAltitude);
        const altIsMeters = altUnit === "m" || altUnit === "м" || altUnit === "米" || altUnit === "meter" || altUnit === "metre";
        const toAltFromFeet = (ft) => altIsMeters ? Number(ft) * 0.3048 : Number(ft);

        const spdUnit = unitOf(windSeed && windSeed.dvSpeed);
        let spdIsKnots = true;
        if (typeof this.nativeSpdMax === "number") {
            if (Math.abs(this.nativeSpdMax - 77.17) <= 5) spdIsKnots = false;
            else if (Math.abs(this.nativeSpdMax - 150.01) <= 10) spdIsKnots = true;
        } else if (spdUnit === "m/s" || spdUnit === "mps" || spdUnit === "м/с") {
            spdIsKnots = false;
        }
        const toSpdFromKnots = (kt) => spdIsKnots ? Number(kt) : Number(kt) * 0.514444;

        // 5. Cloud layers: clone C++ template and convert coverage & scattering to MSFS 0..100 scale
        const srcClouds = (current && Array.isArray(current.tCloudLayers)) ? current.tCloudLayers : [];
        const minClouds = Math.max(3, Array.isArray(out.tCloudLayers) ? out.tCloudLayers.length : 3);
        const totalClouds = Math.min(24, Math.max(srcClouds.length, minClouds));
        const builtClouds = [];
        for (let i = 0; i < totalClouds; i++) {
            const src = srcClouds[i];
            const layer = cloudSeed
                ? JSON.parse(JSON.stringify(cloudSeed))
                : (src ? JSON.parse(JSON.stringify(src)) : {
                    __Type: "CloudLayerData",
                    quality: 0,
                    dvDensityMultiplier: this.makeDataValue("dvDensityMultiplier", 0, "ratio"),
                    dvCoverageRatio: this.makeDataValue("dvCoverageRatio", 0, "ratio"),
                    dvCloudScatteringRatio: this.makeDataValue("dvCloudScatteringRatio", 100, "ratio"),
                    dvAltitudeBot: this.makeDataValue("dvAltitudeBot", 3000 * (i + 1), "ft"),
                    dvAltitudeTop: this.makeDataValue("dvAltitudeTop", 6000 * (i + 1), "ft")
                });
            layer.__Type = "CloudLayerData";
            if (typeof layer.quality !== "number") layer.quality = 0;
            if (src && src.dvCoverageRatio && src.dvCoverageRatio.value > 0.001) {
                const rawCov = Number(src.dvCoverageRatio.value) || 0;
                const cov100 = rawCov <= 1.0 ? rawCov * 100 : rawCov;
                const rawScat = src.dvCloudScatteringRatio ? Number(src.dvCloudScatteringRatio.value) : 0.75;
                const scat100 = rawScat <= 1.0 ? rawScat * 100 : rawScat;
                const dens = src.dvDensityMultiplier ? Number(src.dvDensityMultiplier.value) : 0.7;
                const botFt = src.dvAltitudeBot ? Number(src.dvAltitudeBot.value) : 3000;
                const topFt = src.dvAltitudeTop ? Number(src.dvAltitudeTop.value) : Math.max(botFt + 1000, 6000);
                setDv(layer.dvCoverageRatio, Math.min(100, Math.max(0, cov100)));
                setDv(layer.dvCloudScatteringRatio, Math.min(100, Math.max(0, scat100)));
                setDv(layer.dvDensityMultiplier, Math.min(2.0, Math.max(0, dens)));
                setDv(layer.dvAltitudeBot, toAltFromFeet(botFt));
                setDv(layer.dvAltitudeTop, toAltFromFeet(Math.max(botFt + 330, topFt)));
            } else {
                setDv(layer.dvCoverageRatio, 0);
                setDv(layer.dvDensityMultiplier, 0);
                setDv(layer.dvCloudScatteringRatio, 75);
                const botFt = 3000 * (i + 1);
                setDv(layer.dvAltitudeBot, toAltFromFeet(botFt));
                setDv(layer.dvAltitudeTop, toAltFromFeet(botFt + 2000));
            }
            builtClouds.push(layer);
        }
        out.tCloudLayers = builtClouds;

        // 6. Wind layers: clone C++ template, lift max speed clamp to 300, convert speed & altitude units
        const srcWinds = (current && Array.isArray(current.tWindLayers) && current.tWindLayers.length > 0)
            ? current.tWindLayers
            : [{
                dvAltitude: { value: 0 },
                dvAngleRad: { value: 0 },
                dvSpeed: { value: 0 },
                gustWaveData: { dvSpeedMultiplier: { value: 0 }, dvAngleRad: { value: 0 } }
            }];
        out.tWindLayers = srcWinds.map((src) => {
            const layer = windSeed
                ? JSON.parse(JSON.stringify(windSeed))
                : JSON.parse(JSON.stringify(src));
            layer.__Type = "WindLayerData";
            if (!layer.dvAltitude) layer.dvAltitude = this.makeDataValue("dvAltitude", 0, altIsMeters ? "m" : "ft");
            if (!layer.dvAngleRad) layer.dvAngleRad = this.makeDataValue("dvAngleRad", 0, "rad");
            if (!layer.dvSpeed) layer.dvSpeed = this.makeDataValue("dvSpeed", 0, spdIsKnots ? "kt" : "m/s");
            layer.dvSpeed.max = 300;
            layer.dvSpeed.clamp_max = 300;

            const altFt = src.dvAltitude ? Number(src.dvAltitude.value) || 0 : 0;
            const angleRad = src.dvAngleRad ? Number(src.dvAngleRad.value) || 0 : 0;
            const spdKt = src.dvSpeed ? Number(src.dvSpeed.value) || 0 : 0;

            setDv(layer.dvAltitude, toAltFromFeet(altFt));
            setDv(layer.dvAngleRad, ((angleRad % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI));
            setDv(layer.dvSpeed, toSpdFromKnots(spdKt));

            if (!layer.gustWaveData || typeof layer.gustWaveData !== "object") {
                layer.gustWaveData = { __Type: "GustWaveData" };
            }
            layer.gustWaveData.__Type = "GustWaveData";
            if (!layer.gustWaveData.dvSpeedMultiplier) this.ensureDataValue(layer.gustWaveData, "dvSpeedMultiplier", 0, "ratio");
            if (!layer.gustWaveData.dvAngleRad) this.ensureDataValue(layer.gustWaveData, "dvAngleRad", 0, "rad");
            if (!layer.gustWaveData.dvInterval) this.ensureDataValue(layer.gustWaveData, "dvInterval", 60, "s");
            if (!layer.gustWaveData.dvIntervalS) this.ensureDataValue(layer.gustWaveData, "dvIntervalS", 60, "s");

            const rawMult = src.gustWaveData && src.gustWaveData.dvSpeedMultiplier
                ? Number(src.gustWaveData.dvSpeedMultiplier.value) || 0
                : 0;
            const gustMult = rawMult > 1.0 ? Math.min(0.6, rawMult - 1.0) : Math.max(0, Math.min(0.6, rawMult));
            const gustAngle = src.gustWaveData && src.gustWaveData.dvAngleRad
                ? Number(src.gustWaveData.dvAngleRad.value) || angleRad
                : angleRad;

            setDv(layer.gustWaveData.dvSpeedMultiplier, altFt >= 10000 ? 0 : gustMult);
            setDv(layer.gustWaveData.dvAngleRad, ((gustAngle % (2 * Math.PI)) + 2 * Math.PI) % (2 * Math.PI));
            return layer;
        });

        this.sanitizePresetForCoherent(out);
        return out;
    }

    ensureDataValue(container, key, value, defaultUnit) {
        if (!container[key] || typeof container[key] !== "object") {
            container[key] = this.makeDataValue(key, value, defaultUnit);
        }
        const target = container[key];
        if (typeof target.type !== "number") {
            target.type = 0;
        }
        const u = (target.unit || defaultUnit || "").toLowerCase().trim();
        const num = Number(value);
        let finalVal = num;

        if (key.toLowerCase().indexOf("pressure") !== -1) {
            let hpa = num;
            if (hpa > 2000) hpa = hpa / 100; // Passed in Pa
            if (hpa < 50) hpa = hpa / 0.029529983; // Passed in inHg

            if (u === "pa" || u === "pascal" || u === "pascals") {
                finalVal = hpa * 100;
                target.unit = "Pa";
            } else if (u === "hpa" || u === "mbar" || u === "millibar" || u === "millibars") {
                finalVal = hpa;
                target.unit = "hPa";
            } else {
                // MSFS native preset settings default to inHg (29.92 inHg = 1013.25 hPa)
                // Passing hPa directly causes MSFS to clamp to 32.00 inHg (= 1084 hPa)
                finalVal = hpa * 0.029529983;
                target.unit = "inHg";
            }
        } else if (key.toLowerCase().indexOf("temp") !== -1) {
            let c = num;
            if (u.indexOf("f") !== -1 || u.indexOf("°f") !== -1) {
                finalVal = c * 9 / 5 + 32;
                target.unit = "°F";
            } else if (u.indexOf("k") !== -1) {
                finalVal = c + 273.15;
                target.unit = "K";
            } else {
                finalVal = c;
                target.unit = "°C";
            }
        }

        this.setValue(target, finalVal, target.unit || defaultUnit);
    }

    setValue(target, value, unit) {
        if (target && Number.isFinite(Number(value))) {
            const num = Number(value);
            target.value = num;
            target.valueStr = String(num);
            if (target.min !== undefined && num < target.min) target.min = num;
            if (target.max !== undefined && num > target.max) target.max = num;
            if (target.clamp_min !== undefined && num < target.clamp_min) target.clamp_min = num;
            if (target.clamp_max !== undefined && num > target.clamp_max) target.clamp_max = num;
            if (unit && !target.unit) target.unit = unit;
        }
    }

    sanitizePresetForCoherent(preset) {
        if (!preset || typeof preset !== "object") return;
        if (this.nativeLivePreset) {
            if (preset.oSettings) {
                delete preset.oSettings._targetTempC;
                delete preset.oSettings._targetPressureHpa;
                delete preset.oSettings.dvMSLTemperature;
                delete preset.oSettings.dvTemperature;
                delete preset.oSettings.dvPressure;
                delete preset.oSettings.dvHumidityMultiplier;
                delete preset.oSettings.dvSnowCoverMultiplier;
            }
            if (Array.isArray(preset.tCloudLayers)) {
                for (const c of preset.tCloudLayers) {
                    if (c && typeof c === "object") delete c.quality;
                }
            }
            if (Array.isArray(preset.tWindLayers)) {
                for (const w of preset.tWindLayers) {
                    if (w && w.gustWaveData) delete w.gustWaveData.dvInterval;
                }
            }
            return;
        }
        const numFields = { type: 1, step: 1, percent: 1, value: 1, min: 1, max: 1, clamp_min: 1, clamp_max: 1 };
        const fixDataValues = (obj) => {
            if (!obj || typeof obj !== "object") return;
            for (const k of Object.keys(obj)) {
                const v = obj[k];
                if (v && typeof v === "object" && ("value" in v || v.__Type === "RangeDataValue")) {
                    for (const pk of Object.keys(v)) {
                        if (numFields[pk]) {
                            if (typeof v[pk] !== "number" || !Number.isFinite(v[pk])) v[pk] = 0;
                        } else if (typeof v[pk] === "number") {
                            v[pk] = "";
                        }
                    }
                    if (typeof v.type !== "number") v.type = 0;
                    if (typeof v.valueStr !== "string") v.valueStr = String(v.value || 0);
                }
            }
        };
        if (typeof preset.name === "number") preset.name = String(preset.name);
        if (typeof preset.sPresetName === "number") preset.sPresetName = String(preset.sPresetName);
        if (preset.oSettings) {
            fixDataValues(preset.oSettings);
        }
        if (Array.isArray(preset.tCloudLayers)) {
            for (const c of preset.tCloudLayers) {
                if (!c || typeof c !== "object") continue;
                c.__Type = "CloudLayerData";
                if (typeof c.quality !== "number") c.quality = 0;
                fixDataValues(c);
            }
        }
        if (Array.isArray(preset.tWindLayers)) {
            for (const w of preset.tWindLayers) {
                if (!w || typeof w !== "object") continue;
                w.__Type = "WindLayerData";
                fixDataValues(w);
                if (!w.gustWaveData || typeof w.gustWaveData !== "object") {
                    w.gustWaveData = { __Type: "GustWaveData" };
                }
                w.gustWaveData.__Type = "GustWaveData";
                if (!w.gustWaveData.dvSpeedMultiplier) {
                    this.ensureDataValue(w.gustWaveData, "dvSpeedMultiplier", 0, "ratio");
                }
                if (!w.gustWaveData.dvAngleRad) {
                    this.ensureDataValue(w.gustWaveData, "dvAngleRad", 0, "rad");
                }
                if (!w.gustWaveData.dvInterval) {
                    this.ensureDataValue(w.gustWaveData, "dvInterval", 60, "s");
                }
                if (!w.gustWaveData.dvIntervalS) {
                    this.ensureDataValue(w.gustWaveData, "dvIntervalS", 60, "s");
                }
                fixDataValues(w.gustWaveData);
            }
        }
    }
}

class IngamePanelSkyWeave extends (typeof TemplateElement !== "undefined" ? TemplateElement : HTMLElement) {
    constructor() {
        super(...arguments);
        this.ingameUi = null;
    }

    connectedCallback() {
        if (typeof super.connectedCallback === "function") {
            try {
                super.connectedCallback();
            } catch (e) {
                console.error("[SkyWeave] TemplateElement connectedCallback error:", e);
            }
        }
        this.ingameUi = this.querySelector("ingame-ui");
        if (this.ingameUi) {
            this.ingameUi.classList.remove("panelInvisible");
            this.ingameUi.addEventListener("panelActive", () => {
                if (this.ingameUi) this.ingameUi.classList.remove("panelInvisible");
            });
            this.ingameUi.addEventListener("panelInactive", () => {
                // panel closed or hidden
            });
        }
    }
}

if (typeof window !== "undefined" && window.customElements) {
    if (!window.customElements.get("ingamepanel-skyweave")) {
        window.customElements.define("ingamepanel-skyweave", IngamePanelSkyWeave);
    }
}

if (typeof customElements !== "undefined" && (!customElements.get || !customElements.get("skyweave-weather-bridge"))) {
    customElements.define("skyweave-weather-bridge", SkyWeaveWeatherBridgeElement);
}

function ensureBridgeMounted() {
    if (!document.querySelector("skyweave-weather-bridge")) {
        const isPanelDoc = Boolean(
            document.querySelector("ingamepanel-skyweave") ||
            document.querySelector(".ingameUiContent") ||
            document.querySelector("ingame-ui") ||
            document.getElementById("SkyWeaveWeatherBridgePanel")
        );
        const parent = document.querySelector(".ingameUiContent") || document.querySelector("ingame-ui") || document.body;
        if (!parent) return;
        const el = document.createElement("skyweave-weather-bridge");
        if (!isPanelDoc && typeof window !== "undefined" && window.__skyweaveHeadlessMode) {
            el.style.display = "none";
        }
        parent.appendChild(el);
    }
}

if (typeof checkAutoload === "function") {
    try { checkAutoload(); } catch (e) {}
}
ensureBridgeMounted();
