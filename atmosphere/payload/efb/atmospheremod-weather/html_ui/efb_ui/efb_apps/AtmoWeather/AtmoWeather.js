"use strict";
(() => {
  var __create = Object.create;
  var __defProp = Object.defineProperty;
  var __getOwnPropDesc = Object.getOwnPropertyDescriptor;
  var __getOwnPropNames = Object.getOwnPropertyNames;
  var __getProtoOf = Object.getPrototypeOf, __hasOwnProp = Object.prototype.hasOwnProperty;
  var __name = (target, value2) => __defProp(target, "name", { value: value2, configurable: !0 });
  var __commonJS = (cb, mod) => function() {
    return mod || (0, cb[__getOwnPropNames(cb)[0]])((mod = { exports: {} }).exports, mod), mod.exports;
  };
  var __copyProps = (to, from, except, desc) => {
    if (from && typeof from == "object" || typeof from == "function")
      for (let key of __getOwnPropNames(from))
        !__hasOwnProp.call(to, key) && key !== except && __defProp(to, key, { get: () => from[key], enumerable: !(desc = __getOwnPropDesc(from, key)) || desc.enumerable });
    return to;
  };
  var __toESM = (mod, isNodeMode, target) => (target = mod != null ? __create(__getProtoOf(mod)) : {}, __copyProps(
    // If the importer is in node compatibility mode or this is not an ESM
    // file that has been converted to a CommonJS file using a Babel-
    // compatible transform (i.e. "__esModule" has not been set), then set
    // "default" to the CommonJS "module.exports" for node compatibility.
    isNodeMode || !mod || !mod.__esModule ? __defProp(target, "default", { value: mod, enumerable: !0 }) : target,
    mod
  ));

  // global-externals:@microsoft/msfs-sdk
  var require_msfs_sdk = __commonJS({
    "global-externals:@microsoft/msfs-sdk"(exports, module) {
      module.exports = msfssdk;
    }
  });

  // ../../../third_party/msfs_efb_sample/PackageSources/efb_api/dist/index.js
  var import_msfs_sdk = __toESM(require_msfs_sdk(), 1);
  var __defProp2 = Object.defineProperty, __defProps = Object.defineProperties, __getOwnPropDescs = Object.getOwnPropertyDescriptors, __getOwnPropSymbols = Object.getOwnPropertySymbols, __hasOwnProp2 = Object.prototype.hasOwnProperty, __propIsEnum = Object.prototype.propertyIsEnumerable, __defNormalProp = /* @__PURE__ */ __name((obj, key, value2) => key in obj ? __defProp2(obj, key, { enumerable: !0, configurable: !0, writable: !0, value: value2 }) : obj[key] = value2, "__defNormalProp"), __spreadValues = /* @__PURE__ */ __name((a, b) => {
    for (var prop in b || (b = {}))
      __hasOwnProp2.call(b, prop) && __defNormalProp(a, prop, b[prop]);
    if (__getOwnPropSymbols)
      for (var prop of __getOwnPropSymbols(b))
        __propIsEnum.call(b, prop) && __defNormalProp(a, prop, b[prop]);
    return a;
  }, "__spreadValues"), __spreadProps = /* @__PURE__ */ __name((a, b) => __defProps(a, __getOwnPropDescs(b)), "__spreadProps");
  var AppBootMode = /* @__PURE__ */ ((AppBootMode2) => (AppBootMode2[AppBootMode2.COLD = 0] = "COLD", AppBootMode2[AppBootMode2.WARM = 1] = "WARM", AppBootMode2[AppBootMode2.HOT = 2] = "HOT", AppBootMode2))(AppBootMode || {}), AppSuspendMode = /* @__PURE__ */ ((AppSuspendMode2) => (AppSuspendMode2[AppSuspendMode2.SLEEP = 0] = "SLEEP", AppSuspendMode2[AppSuspendMode2.TERMINATE = 1] = "TERMINATE", AppSuspendMode2))(AppSuspendMode || {}), uid = 0, _Container = class _Container {
    // eslint-disable-next-line @typescript-eslint/no-empty-function
    constructor() {
      this._uid = uid++, this._registeredAppsPromises = [], this._installedApps = import_msfs_sdk.ArraySubject.create();
    }
    /**
     * Static singleton instance of Efb container
     * @internal
     */
    static get instance() {
      return window.EFB_API = _Container._instance = window.EFB_API || _Container._instance || new _Container();
    }
    /** @internal */
    apps() {
      return this._installedApps;
    }
    /** @internal */
    allAppsLoaded() {
      return this._registeredAppsPromises.length === this._installedApps.length;
    }
    /**
     * Method used by the OS to share the bus to apps
     * @internal
     */
    setBus(bus) {
      return this.bus = bus, this;
    }
    /**
     * Method used by the OS to share the units settings manager to the apps
     * @internal
     */
    setUnitsSettingManager(unitsSettingManager) {
      return this.unitsSettingManager = unitsSettingManager, this;
    }
    /**
     * Method used by the OS to share the settings manager to the apps
     * @internal
     */
    setEfbSettingManager(efbSettingsManager) {
      return this.efbSettingsManager = efbSettingsManager, this;
    }
    setOnboardingManager(onboardingManager) {
      return this.onboardingManager = onboardingManager, this;
    }
    /**
     * Method used by the OS to share the notification manager to the apps
     * @internal
     */
    setNotificationManager(notificationManager) {
      return this.notificationManager = notificationManager, this;
    }
    /**
     * Load stylesheet
     * @param uri
     * @returns Promise which is resolved when stylesheet is loaded or rejected if an error occur.
     */
    async loadCss(uri) {
      if (document.querySelector(`link[href*="${uri}"]`))
        return Promise.reject(`${uri} already loaded.`);
      let linkTag = document.createElement("link");
      return linkTag.rel = "stylesheet", linkTag.href = uri, document.head.append(linkTag), new Promise((resolve, reject) => {
        linkTag.onload = () => resolve(), linkTag.onerror = reject;
      });
    }
    /**
     * Load script file
     * @param uri
     * @returns Promise which is resolved when script is loaded or rejected if an error occur.
     */
    async loadJs(uri) {
      if (document.querySelector(`script[src*="${uri}"]`))
        return Promise.reject(`${uri} already loaded.`);
      let scriptTag = document.createElement("script");
      return scriptTag.type = "text/javascript", scriptTag.src = uri, document.head.append(scriptTag), new Promise((resolve, reject) => {
        scriptTag.onload = () => resolve(), scriptTag.onerror = reject;
      });
    }
    /**
     * Register an app in EFB
     * @template T - App registration options
     * @param app The app you wan't to register
     * @param options Options you'r app might need when installing
     * @returns EFB instance
     * @throws Throw an error if App install went wrong.
     */
    use(app, ...options) {
      var _a13;
      try {
        if (!this.bus)
          throw new Error("Bus has not been initialized yet.");
        let appInstance = app instanceof App ? app : new app(), installProps = {
          bus: this.bus,
          unitsSettingManager: this.unitsSettingManager,
          efbSettingsManager: this.efbSettingsManager,
          notificationManager: this.notificationManager,
          onboardingManager: this.onboardingManager,
          options: Object.keys(options).filter((key) => key !== "isCoreApp").reduce((acc, key) => Object.assign(acc, options[key]), {})
        }, appInstaller = appInstance._install.apply(appInstance, [installProps]), name = appInstance.internalName;
        if (/\s/.test(name))
          throw new Error(`The App name can't have any whitespace character. "${name}"`);
        this._registeredAppsPromises.push(
          appInstaller.then(() => {
            this._installedApps.insert(appInstance);
          })
        );
      } catch (e) {
        throw (_a13 = document.currentScript) == null || _a13.remove(), console.error("App can't be installed", e), e;
      }
      return this;
    }
  };
  __name(_Container, "Container");
  var Container = _Container, Efb = Container.instance, EfbApiVersion = "1.0.3", _App = class _App {
    constructor() {
      this._isInstalled = !1, this._isReady = !1, this._favoriteIndex = -1, this.available = import_msfs_sdk.Subject.create(!0), this.BootMode = AppBootMode.COLD, this.SuspendMode = AppSuspendMode.SLEEP;
    }
    /**
     * @param props
     * @internal
     */
    async _install(props) {
      var _a13;
      return this._isInstalled ? Promise.reject("App already installed.") : (this._isInstalled = !0, this.bus = props.bus, this._unitsSettingsManager = props.unitsSettingManager, this._efbSettingsManager = props.efbSettingsManager, this._notificationManager = props.notificationManager, this._onboardingManager = props.onboardingManager, this._favoriteIndex = (_a13 = props.favoriteIndex) != null ? _a13 : -1, this.options = props.options, await this.install(props), this._isReady = !0, Coherent.trigger("EFB_APP_INSTALLED", this.name, this.internalName, EfbApiVersion, this.getVersion()), Promise.resolve());
    }
    /**
     * Install hook
     * @param props
     */
    async install(props) {
      return Promise.resolve();
    }
    /** Boolean to check if app is loaded and installed. */
    get isReady() {
      return this._isReady;
    }
    /**
     * Internal app name
     * @defaultValue > Class's name (`this.constructor.name`)
     */
    get internalName() {
      return this.constructor.name;
    }
    /**
     * EFB units settings manager
     * @returns a unique unitsSettingsManager instance
     */
    get unitsSettingsManager() {
      let unitsSettingsManager = this._unitsSettingsManager;
      if (!unitsSettingsManager)
        throw new Error("Units settings manager is not defined");
      return unitsSettingsManager;
    }
    /**
     * EFB settings manager
     * @returns a unique efbSettingsManager instance
     */
    get efbSettingsManager() {
      let efbSettingsManager = this._efbSettingsManager;
      if (!efbSettingsManager)
        throw new Error("EFB settings manager is not defined");
      return efbSettingsManager;
    }
    /**
     * EFB notification manager
     * @returns a unique efbNotificationManager instance
     */
    get notificationManager() {
      let notificationManager = this._notificationManager;
      if (!notificationManager)
        throw new Error("Notification manager is not defined");
      return notificationManager;
    }
    /** Onboarding manager */
    get onboardingManager() {
      let onboardingManager = this._onboardingManager;
      if (!onboardingManager)
        throw new Error("Onboarding manager is not defined");
      return onboardingManager;
    }
    /**
     * Aircraft models list compatible with the App. If not defined, the App is compatible with all aircraft models.
     * example: ['Cabri G2', 'H125']
     * @returns a list of aircraft models compatible with the App or undefined
     */
    get compatibleAircraftModels() {
    }
    /** @internal */
    get favoriteIndex() {
      return this._favoriteIndex;
    }
    /** @internal */
    set favoriteIndex(index2) {
      this._favoriteIndex = index2;
    }
    /**
     * @since 1.0.3
     * @returns True if the app is searchable (ie: app list)
     */
    getIsSearchable() {
      var _a13;
      return (_a13 = this.options.isSearchable) != null ? _a13 : !0;
    }
    /**
     * @since 1.0.3
     * @returns True if the app can be added to favorites
     */
    getIsFavoritable() {
      var _a13;
      return (_a13 = this.options.isFavoritable) != null ? _a13 : !0;
    }
    /**
     * @since 1.0.3
     * @returns Return app version
     */
    getVersion() {
      return "";
    }
  };
  __name(_App, "App");
  var App = _App;
  function isVNode(object) {
    return "instance" in object && "props" in object && "children" in object;
  }
  __name(isVNode, "isVNode");
  function toClassProp(classProp) {
    return classProp === void 0 ? classProp : Array.isArray(classProp) ? toClassProp(classProp.join(" ")) : typeof classProp != "string" ? classProp : classProp.split(" ").reduce(function(stack, el) {
      return __spreadProps(__spreadValues({}, stack), { [el]: !0 });
    }, {});
  }
  __name(toClassProp, "toClassProp");
  function mergeClassProp(baseProp, ...args) {
    let mergedClassProp = Object.assign({}, toClassProp(baseProp));
    for (let arg of args)
      Object.assign(mergedClassProp, toClassProp(arg));
    return mergedClassProp;
  }
  __name(mergeClassProp, "mergeClassProp");
  function where(value2) {
    return (input) => value2 === input;
  }
  __name(where, "where");
  function toString() {
    return (input) => input.toString();
  }
  __name(toString, "toString");
  var __FlightPhaseManager = class __FlightPhaseManager {
    // eslint-disable-next-line @typescript-eslint/no-empty-function
    constructor() {
      this._flightPhase = import_msfs_sdk.Subject.create(
        100
        /* UNKNOWN */
      ), this.flightPhase = this._flightPhase, this.isFlightOver = this._flightPhase.map(where(
        11
        /* FLIGHT_OVER */
      )), this.onFlightPhaseStateChangedSubscription = null;
    }
    /**
     * Static singleton instance of the Flight Phase Manager
     * @internal
     */
    static get instance() {
      return window.FLIGHT_PHASE_MANAGER = __FlightPhaseManager._instance = window.FLIGHT_PHASE_MANAGER || __FlightPhaseManager._instance || new __FlightPhaseManager();
    }
    /**
     * The bus is set once at EFB initialization from efb_ui.tsx
     * @internal
     */
    setBus(bus) {
      var _a13;
      (_a13 = this.onFlightPhaseStateChangedSubscription) == null || _a13.destroy(), this.onFlightPhaseStateChangedSubscription = bus.on("FlightPhaseChanged", (flightPhase) => {
        switch (flightPhase) {
          case "PREFLIGHT_RTC":
          case "PREFLIGHT":
          case "SKIP_TRANSITION_PREFLIGHT":
            this._flightPhase.set(
              0
              /* PREFLIGHT */
            );
            break;
          case "STARTUP":
            this._flightPhase.set(
              1
              /* STARTUP */
            );
            break;
          case "BEFORE_TAXI":
          case "TAXI":
          case "SKIP_TRANSITION_TAXI":
            this._flightPhase.set(
              3
              /* TAXI */
            );
            break;
          case "TAKEOFF":
            this._flightPhase.set(
              4
              /* TAKEOFF */
            );
            break;
          case "CLIMB":
            this._flightPhase.set(
              5
              /* CLIMB */
            );
            break;
          case "CRUISE":
          case "SKIP_TRANSITION_CRUISE":
            this._flightPhase.set(
              6
              /* CRUISE */
            );
            break;
          case "DESCENT":
            this._flightPhase.set(
              7
              /* DESCENT */
            );
            break;
          case "LANDING":
            this._flightPhase.set(
              8
              /* LANDING */
            );
            break;
          case "TAXITOGATE":
          case "SKIP_TRANSITION_TAXITOGATE":
            this._flightPhase.set(
              9
              /* TAXITOGATE */
            );
            break;
          case "SHUTDOWN":
            this._flightPhase.set(
              10
              /* SHUTDOWN */
            );
            break;
          case "RTC":
            break;
          case "MISSIONSUCCESS":
          case "MISSIONABORTED":
            this._flightPhase.set(
              11
              /* FLIGHT_OVER */
            );
            break;
          case "REACH BANNER APPROACH":
          case "HOOKBANNER":
          case "REACH PASS":
          case "PASS":
          case "CRUISEBACK":
          case "REACH DROP":
          case "DROP BANNER":
            break;
          case "WATERDROP":
            break;
          default:
            console.warn(`Received unknown flight phase '${flightPhase}'`), this._flightPhase.set(
              100
              /* UNKNOWN */
            );
        }
      });
    }
    /**
     * @description This function is used in order to verify if a given flight phase has been reached.
     * Always return true when the flight phase is unknown.
     * @param flightPhase The flight phase that has been reached or not
     * @returns A subscribable that returns whether the given flight phase has been reached
     */
    hasReachedFlightPhaseState(flightPhase) {
      return this.flightPhase.map(
        (currentFlightPhaseState) => currentFlightPhaseState >= flightPhase
      );
    }
  };
  __name(__FlightPhaseManager, "_FlightPhaseManager");
  var _FlightPhaseManager = __FlightPhaseManager, FlightPhaseManager = _FlightPhaseManager.instance;
  var __GameModeManager = class __GameModeManager {
    // eslint-disable-next-line @typescript-eslint/no-empty-function
    constructor() {
      this._gameMode = import_msfs_sdk.Subject.create(
        0
        /* UNKNOWN */
      ), this.gameMode = this._gameMode, this.isCareer = this._gameMode.map(where(
        1
        /* CAREER */
      )), this.isChallenge = this._gameMode.map(where(
        2
        /* CHALLENGE */
      )), this.isDiscovery = this._gameMode.map(where(
        3
        /* DISCOVERY */
      )), this.isFreeflight = this._gameMode.map(where(
        4
        /* FREEFLIGHT */
      )), this.isInMenu = import_msfs_sdk.Subject.create(!0), this.onGameModeChangedSubscription = null, this.onIsInMenuSubscription = null;
    }
    /**
     * Static singleton instance of the Game mode manager
     * @internal
     */
    static get instance() {
      return window.GAME_MODE_MANAGER = __GameModeManager._instance = window.GAME_MODE_MANAGER || __GameModeManager._instance || new __GameModeManager();
    }
    /**
     * The bus is set once at EFB initialization from efb_ui.tsx
     * @internal
     */
    setBus(bus) {
      var _a13, _b;
      (_a13 = this.onGameModeChangedSubscription) == null || _a13.destroy(), (_b = this.onIsInMenuSubscription) == null || _b.destroy(), this.onGameModeChangedSubscription = bus.on("GameModeChanged", (gameMode) => {
        switch (gameMode) {
          case "":
            this._gameMode.set(
              0
              /* UNKNOWN */
            );
            break;
          case "CAREER GAMEMODE":
            this._gameMode.set(
              1
              /* CAREER */
            );
            break;
          case "CHALLENGE GAMEMODE":
            this._gameMode.set(
              2
              /* CHALLENGE */
            );
            break;
          case "DISCOVERY GAMEMODE":
            this._gameMode.set(
              3
              /* DISCOVERY */
            );
            break;
          case "FREEFLIGHT GAMEMODE":
            this._gameMode.set(
              4
              /* FREEFLIGHT */
            );
            break;
          default:
            console.error(`Unknown game mode '${gameMode}'`), this._gameMode.set(
              0
              /* UNKNOWN */
            );
        }
      }), this.onIsInMenuSubscription = bus.on("IsInMenuUpdate", (isInMenu) => this.isInMenu.set(isInMenu));
    }
  };
  __name(__GameModeManager, "_GameModeManager");
  var _GameModeManager = __GameModeManager, GameModeManager = _GameModeManager.instance;
  Blob.prototype.arrayBuffer = function() {
    return new Promise((resolve, reject) => {
      let fileReader = new FileReader();
      fileReader.onload = function(event) {
        var _a13;
        let arrayBuffer = (_a13 = event.target) == null ? void 0 : _a13.result;
        if (typeof arrayBuffer == "string" || arrayBuffer === null || arrayBuffer === void 0) {
          reject("ArrayBuffer is null");
          return;
        }
        resolve(arrayBuffer);
      }, fileReader.readAsArrayBuffer(this), fileReader.result;
    });
  };
  var uint8 = new Uint8Array(4), uint32 = new Uint32Array(uint8.buffer);
  function isPromise(value2) {
    return value2 instanceof Promise;
  }
  __name(isPromise, "isPromise");
  function toPromise(value2) {
    return isPromise(value2) ? value2 : Promise.resolve(value2);
  }
  __name(toPromise, "toPromise");
  function checkUserSetting(setting, type) {
    Object.values(type).includes(setting.get()) || setting.resetToDefault();
  }
  __name(checkUserSetting, "checkUserSetting");
  var basicFormatter = import_msfs_sdk.NumberFormatter.create({
    maxDigits: 0,
    forceDecimalZeroes: !1,
    nanString: "-"
  });
  var _a, _UnitFormatter = (_a = class {
    /**
     * Creates a function which formats measurement units to strings representing their abbreviated names.
     * @param defaultString The string to output when the input unit cannot be formatted. Defaults to the empty string.
     * @param charCase The case to enforce on the output string. Defaults to `'normal'`.
     * @returns A function which formats measurement units to strings representing their abbreviated names.
     */
    static create(defaultString = "", charCase = "normal") {
      var _a13, _b;
      switch (charCase) {
        case "upper":
          return (_a13 = _a.UNIT_TEXT_UPPER) != null || (_a.UNIT_TEXT_UPPER = _a.createUpperCase()), (unit) => {
            var _a22, _b2;
            return (
              // eslint-disable-next-line @typescript-eslint/no-non-null-assertion
              (_b2 = (_a22 = _a.UNIT_TEXT_UPPER[unit.family]) == null ? void 0 : _a22[unit.name]) != null ? _b2 : defaultString
            );
          };
        case "lower":
          return (_b = _a.UNIT_TEXT_LOWER) != null || (_a.UNIT_TEXT_LOWER = _a.createLowerCase()), (unit) => {
            var _a22, _b2;
            return (
              // eslint-disable-next-line @typescript-eslint/no-non-null-assertion
              (_b2 = (_a22 = _a.UNIT_TEXT_LOWER[unit.family]) == null ? void 0 : _a22[unit.name]) != null ? _b2 : defaultString
            );
          };
        default:
          return (unit) => {
            var _a22, _b2;
            return (_b2 = (_a22 = _a.UNIT_TEXT[unit.family]) == null ? void 0 : _a22[unit.name]) != null ? _b2 : defaultString;
          };
      }
    }
    /**
     * Creates a record of lowercase unit abbreviated names.
     * @returns A record of lowercase unit abbreviated names.
     */
    static createLowerCase() {
      let lower = {};
      for (let family in _a.UNIT_TEXT) {
        let familyText = _a.UNIT_TEXT[family];
        lower[family] = {};
        for (let unit in familyText)
          lower[family][unit] = familyText[unit].toLowerCase();
      }
      return lower;
    }
    /**
     * Creates a record of uppercase unit abbreviated names.
     * @returns A record of uppercase unit abbreviated names.
     */
    static createUpperCase() {
      let upper = {};
      for (let family in _a.UNIT_TEXT) {
        let familyText = _a.UNIT_TEXT[family];
        upper[family] = {};
        for (let unit in familyText)
          upper[family][unit] = familyText[unit].toUpperCase();
      }
      return upper;
    }
    /**
     * Gets a mapping of unit family and name to text used by UnitFormatter to format units. The returned object maps
     * unit families to objects that map unit names within each family to formatted text.
     * @returns A mapping of unit family and name to text used by UnitFormatter to format units.
     */
    static getUnitTextMap() {
      return _a.UNIT_TEXT;
    }
  }, __name(_a, "_UnitFormatter"), _a);
  _UnitFormatter.UNIT_TEXT = {
    [import_msfs_sdk.UnitFamily.Distance]: {
      [import_msfs_sdk.UnitType.METER.name]: "M",
      [import_msfs_sdk.UnitType.FOOT.name]: "FT",
      [import_msfs_sdk.UnitType.KILOMETER.name]: "KM",
      [import_msfs_sdk.UnitType.NMILE.name]: "NM",
      [import_msfs_sdk.UnitType.MILE.name]: "SM"
    },
    [import_msfs_sdk.UnitFamily.Angle]: {
      [import_msfs_sdk.UnitType.DEGREE.name]: "\xB0",
      [import_msfs_sdk.UnitType.RADIAN.name]: "rad"
    },
    [import_msfs_sdk.UnitFamily.Duration]: {
      [import_msfs_sdk.UnitType.SECOND.name]: "SEC",
      [import_msfs_sdk.UnitType.MINUTE.name]: "MIN",
      [import_msfs_sdk.UnitType.HOUR.name]: "HR"
    },
    [import_msfs_sdk.UnitFamily.Weight]: {
      [import_msfs_sdk.UnitType.KILOGRAM.name]: "KG",
      [import_msfs_sdk.UnitType.POUND.name]: "LBS",
      [import_msfs_sdk.UnitType.LITER_FUEL.name]: "LT",
      [import_msfs_sdk.UnitType.GALLON_FUEL.name]: "GAL",
      [import_msfs_sdk.UnitType.IMP_GALLON_FUEL.name]: "IG"
    },
    [import_msfs_sdk.UnitFamily.Volume]: {
      [import_msfs_sdk.UnitType.LITER.name]: "L",
      [import_msfs_sdk.UnitType.GALLON.name]: "GAL"
    },
    [import_msfs_sdk.UnitFamily.Pressure]: {
      [import_msfs_sdk.UnitType.HPA.name]: "HPA",
      [import_msfs_sdk.UnitType.IN_HG.name]: "IN"
    },
    [import_msfs_sdk.UnitFamily.Temperature]: {
      [import_msfs_sdk.UnitType.CELSIUS.name]: "\xB0C",
      [import_msfs_sdk.UnitType.FAHRENHEIT.name]: "\xB0F"
    },
    [import_msfs_sdk.UnitFamily.TemperatureDelta]: {
      [import_msfs_sdk.UnitType.DELTA_CELSIUS.name]: "\xB0C",
      [import_msfs_sdk.UnitType.DELTA_FAHRENHEIT.name]: "\xB0F"
    },
    [import_msfs_sdk.UnitFamily.Speed]: {
      [import_msfs_sdk.UnitType.KNOT.name]: "KT",
      [import_msfs_sdk.UnitType.KPH.name]: "KM/H",
      [import_msfs_sdk.UnitType.MPM.name]: "MPM",
      [import_msfs_sdk.UnitType.FPM.name]: "FPM"
    },
    [import_msfs_sdk.UnitFamily.WeightFlux]: {
      [import_msfs_sdk.UnitType.KGH.name]: "KG/HR",
      [import_msfs_sdk.UnitType.PPH.name]: "LB/HR",
      [import_msfs_sdk.UnitType.LPH_FUEL.name]: "LT/HR",
      [import_msfs_sdk.UnitType.GPH_FUEL.name]: "GAL/HR",
      [import_msfs_sdk.UnitType.IGPH_FUEL.name]: "IG/HR"
    }
  };
  var UnitFormatter = _UnitFormatter;
  function value(arg) {
    return typeof arg == "function" ? arg() : arg;
  }
  __name(value, "value");
  var _AppContainer = class _AppContainer extends import_msfs_sdk.DisplayComponent {
    constructor() {
      super(...arguments), this.appMainRef = import_msfs_sdk.FSComponent.createRef(), this.appStackRef = import_msfs_sdk.FSComponent.createRef();
    }
    onAfterRender(node) {
      super.onAfterRender(node), this.props.appViewService.onAppContainerRendered(this.appStackRef.instance);
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("div", { ref: this.appMainRef, class: "app-container" }, /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(DefaultAppViewStackContainer, { ref: this.appStackRef }));
    }
  };
  __name(_AppContainer, "AppContainer");
  var AppContainer = _AppContainer, _DefaultAppViewStackContainer = class _DefaultAppViewStackContainer extends import_msfs_sdk.DisplayComponent {
    constructor() {
      super(...arguments), this.rootRef = import_msfs_sdk.FSComponent.createRef();
    }
    renderView(view) {
      import_msfs_sdk.FSComponent.render(view, this.rootRef.instance);
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("div", { ref: this.rootRef, class: mergeClassProp("app-view-stack", this.props.class) });
    }
  };
  __name(_DefaultAppViewStackContainer, "DefaultAppViewStackContainer");
  var DefaultAppViewStackContainer = _DefaultAppViewStackContainer;
  function Memoize(args) {
    let hashFunction, duration, tags;
    return hashFunction = args, (target, propertyKey, descriptor) => {
      if (descriptor.value != null)
        descriptor.value = getNewFunction(descriptor.value, hashFunction, duration, tags);
      else if (descriptor.get != null)
        descriptor.get = getNewFunction(descriptor.get, hashFunction, duration, tags);
      else
        throw "Only put a Memoize() decorator on a method or get accessor.";
    };
  }
  __name(Memoize, "Memoize");
  var clearCacheTagsMap = /* @__PURE__ */ new Map();
  function getNewFunction(originalMethod, hashFunction, duration = 0, tags) {
    let propMapName = Symbol("__memoized_map__");
    return function(...args) {
      let returnedValue;
      this.hasOwnProperty(propMapName) || Object.defineProperty(this, propMapName, {
        configurable: !1,
        enumerable: !1,
        writable: !1,
        value: /* @__PURE__ */ new Map()
      });
      let myMap = this[propMapName];
      if (Array.isArray(tags))
        for (let tag of tags)
          clearCacheTagsMap.has(tag) ? clearCacheTagsMap.get(tag).push(myMap) : clearCacheTagsMap.set(tag, [myMap]);
      if (hashFunction || args.length > 0 || duration > 0) {
        let hashKey;
        hashFunction === !0 ? hashKey = args.map((a) => a.toString()).join("!") : hashFunction ? hashKey = hashFunction.apply(this, args) : hashKey = args[0];
        let timestampKey = `${hashKey}__timestamp`, isExpired = !1;
        if (duration > 0)
          if (!myMap.has(timestampKey))
            isExpired = !0;
          else {
            let timestamp = myMap.get(timestampKey);
            isExpired = Date.now() - timestamp > duration;
          }
        myMap.has(hashKey) && !isExpired ? returnedValue = myMap.get(hashKey) : (returnedValue = originalMethod.apply(this, args), myMap.set(hashKey, returnedValue), duration > 0 && myMap.set(timestampKey, Date.now()));
      } else {
        let hashKey = this;
        myMap.has(hashKey) ? returnedValue = myMap.get(hashKey) : (returnedValue = originalMethod.apply(this, args), myMap.set(hashKey, returnedValue));
      }
      return returnedValue;
    };
  }
  __name(getNewFunction, "getNewFunction");
  var GamepadEvents = /* @__PURE__ */ ((GamepadEvents2) => (GamepadEvents2.JOYSTICK_LEFT_X_AXIS = "JOYSTICK_LEFT_X_AXIS", GamepadEvents2.JOYSTICK_LEFT_Y_AXIS = "JOYSTICK_LEFT_Y_AXIS", GamepadEvents2.JOYSTICK_RIGHT_X_AXIS = "JOYSTICK_RIGHT_X_AXIS", GamepadEvents2.JOYSTICK_RIGHT_Y_AXIS = "JOYSTICK_RIGH_Y_AXIS", GamepadEvents2.BUTTON_A = "BUTTON_A", GamepadEvents2.BUTTON_B = "BUTTON_B", GamepadEvents2.BUTTON_Y = "BUTTON_Y", GamepadEvents2.BUTTON_X = "BUTTON_X", GamepadEvents2.JOYDIR_LEFT = "JOYDIR_LEFT", GamepadEvents2.JOYDIR_RIGHT = "JOYDIR_RIGHT", GamepadEvents2.JOYDIR_UP = "JOYDIR_UP", GamepadEvents2.JOYDIR_DOWN = "JOYDIR_DOWN", GamepadEvents2))(GamepadEvents || {});
  var InputAction = /* @__PURE__ */ ((InputAction2) => (InputAction2[InputAction2.SECONDARY = 0] = "SECONDARY", InputAction2[InputAction2.TERTIARY = 1] = "TERTIARY", InputAction2[InputAction2.PREV = 2] = "PREV", InputAction2[InputAction2.NEXT = 3] = "NEXT", InputAction2[InputAction2.PREV_SUB = 4] = "PREV_SUB", InputAction2[InputAction2.NEXT_SUB = 5] = "NEXT_SUB", InputAction2[InputAction2.ZOOM_OUT = 6] = "ZOOM_OUT", InputAction2[InputAction2.ZOOM_IN = 7] = "ZOOM_IN", InputAction2[InputAction2.SCROLL_UP = 8] = "SCROLL_UP", InputAction2[InputAction2.SCROLL_RIGHT = 9] = "SCROLL_RIGHT", InputAction2[InputAction2.SCROLL_DOWN = 10] = "SCROLL_DOWN", InputAction2[InputAction2.SCROLL_LEFT = 11] = "SCROLL_LEFT", InputAction2))(InputAction || {}), InputActions = {
    0: "KEY_EFB_SECONDARY",
    1: "KEY_EFB_TERTIARY",
    2: "KEY_EFB_NAV_TABS_PREV",
    3: "KEY_EFB_NAV_TABS_NEXT",
    4: "KEY_EFB_ZOOM_OUT",
    5: "KEY_EFB_ZOOM_IN",
    6: "KEY_EFB_ZOOM_OUT",
    7: "KEY_EFB_ZOOM_IN",
    8: "KEY_EFB_SCROLL_UP",
    9: "KEY_EFB_SCROLL_RIGHT",
    10: "KEY_EFB_SCROLL_DOWN",
    11: "KEY_EFB_SCROLL_LEFT"
  }, InternalInputAction = /* @__PURE__ */ ((InternalInputAction2) => (InternalInputAction2[InternalInputAction2.VALID = 0] = "VALID", InternalInputAction2[InternalInputAction2.BACK = 1] = "BACK", InternalInputAction2[InternalInputAction2.SECONDARY = 2] = "SECONDARY", InternalInputAction2[InternalInputAction2.TERTIARY = 3] = "TERTIARY", InternalInputAction2[InternalInputAction2.PREV_TAB = 4] = "PREV_TAB", InternalInputAction2[InternalInputAction2.NEXT_TAB = 5] = "NEXT_TAB", InternalInputAction2[InternalInputAction2.ZOOM_OUT = 6] = "ZOOM_OUT", InternalInputAction2[InternalInputAction2.ZOOM_IN = 7] = "ZOOM_IN", InternalInputAction2[InternalInputAction2.UP = 8] = "UP", InternalInputAction2[InternalInputAction2.RIGHT = 9] = "RIGHT", InternalInputAction2[InternalInputAction2.DOWN = 10] = "DOWN", InternalInputAction2[InternalInputAction2.LEFT = 11] = "LEFT", InternalInputAction2[InternalInputAction2.PREV_APP = 12] = "PREV_APP", InternalInputAction2[InternalInputAction2.NEXT_APP = 13] = "NEXT_APP", InternalInputAction2[InternalInputAction2.OPEN_NOTIFICATION_MENU = 14] = "OPEN_NOTIFICATION_MENU", InternalInputAction2[InternalInputAction2.SCROLL_UP = 15] = "SCROLL_UP", InternalInputAction2[InternalInputAction2.SCROLL_RIGHT = 16] = "SCROLL_RIGHT", InternalInputAction2[InternalInputAction2.SCROLL_DOWN = 17] = "SCROLL_DOWN", InternalInputAction2[InternalInputAction2.SCROLL_LEFT = 18] = "SCROLL_LEFT", InternalInputAction2[InternalInputAction2.TEXTBOX_VALID = 19] = "TEXTBOX_VALID", InternalInputAction2[InternalInputAction2.TEXTBOX_UP = 20] = "TEXTBOX_UP", InternalInputAction2[InternalInputAction2.TEXTBOX_RIGHT = 21] = "TEXTBOX_RIGHT", InternalInputAction2[InternalInputAction2.TEXTBOX_DOWN = 22] = "TEXTBOX_DOWN", InternalInputAction2[InternalInputAction2.TEXTBOX_LEFT = 23] = "TEXTBOX_LEFT", InternalInputAction2))(InternalInputAction || {}), InternalInputActions = {
    0: "KEY_EFB_VALID",
    1: "KEY_EFB_BACK",
    2: "KEY_EFB_SECONDARY",
    3: "KEY_EFB_TERTIARY",
    4: "KEY_EFB_NAV_TABS_PREV",
    5: "KEY_EFB_NAV_TABS_NEXT",
    6: "KEY_EFB_ZOOM_OUT",
    7: "KEY_EFB_ZOOM_IN",
    8: "KEY_EFB_UP",
    9: "KEY_EFB_NAV_APP_NEXT",
    10: "KEY_EFB_DOWN",
    11: "KEY_EFB_NAV_APP_PREV",
    12: "KEY_EFB_NAV_APP_PREV",
    13: "KEY_EFB_NAV_APP_NEXT",
    14: "KEY_EFB_NOTIFICATIONS_MENU",
    15: "KEY_EFB_SCROLL_UP",
    16: "KEY_EFB_SCROLL_RIGHT",
    17: "KEY_EFB_SCROLL_DOWN",
    18: "KEY_EFB_SCROLL_LEFT",
    19: "KEY_EFB_VALID_TEXT",
    20: "KEY_EFB_TEXTBOX_UP",
    21: "KEY_EFB_TEXTBOX_RIGHT",
    22: "KEY_EFB_TEXTBOX_DOWN",
    23: "KEY_EFB_TEXTBOX_LEFT"
  }, _a2, _InputsListener = (_a2 = class extends ViewListener.ViewListener {
    /**
     * @deprecated
     * @param context The input context.
     * @param action The input action.
     * @param callback The callback that will be called when the input is triggered.
     * @returns The input watcher ID.
     */
    static addInputChangeCallback(context, action, callback) {
      let idWatcher = "InputWatcher_" + context + "_" + action + "_" + import_msfs_sdk.UUID.GenerateUuid();
      return _a2.inputsListener.trigger("ADD_INPUT_WATCHER", idWatcher, context, action), _a2.inputsListener.on("InputListener.InputChange", (id, down) => {
        id === idWatcher && callback(down);
      }), idWatcher;
    }
    /**
     * @deprecated
     * @param id The event ID.
     */
    static removeInputChangeCallback(id) {
      _a2.inputsListener.trigger("REMOVE_INPUT_WATCHER", id);
    }
  }, __name(_a2, "_InputsListener"), _a2);
  _InputsListener.isLoaded = import_msfs_sdk.Subject.create(!1);
  _InputsListener.inputsListener = RegisterViewListener(
    "JS_LISTENER_INPUTS",
    () => _InputsListener.isLoaded.set(!0)
  );
  var _InputStackListener = class _InputStackListener {
    constructor() {
      this._isReady = import_msfs_sdk.Subject.create(!1), this.isReady = this._isReady, this.inputActionMap = /* @__PURE__ */ new Map(), this.inputStackListener = RegisterViewListener(
        "JS_LISTENER_INPUT_STACK",
        () => this._isReady.set(!0)
      ), this.onInputTriggeredCallback = this._onInputTriggeredCallback.bind(this), this.inputStackListener.on("ON_INPUT_TRIGGERED", this.onInputTriggeredCallback);
    }
    _onInputTriggeredCallback(task, value2, _activeId, uuid) {
      var _a13;
      (_a13 = this.inputActionMap.get(uuid)) == null || _a13(task, value2);
    }
    /**
     * Add an action that will be executed when the given input is triggered.
     * @param input The input that, when triggered, will execute the action.
     * @param callback The action callback that will be called when the input is triggered.
     * @param inputType The trigger type of the input between 'pressed', 'released' and 'axis'. Default to 'released'.
     * @param context The context which the input will be applied to. Default to 'DEFAULT'.
     * @returns A callback that has to be called when the input action is not needed anymore.
     */
    addInputAction(input, callback, inputType = "released", context = "DEFAULT") {
      let uuid = import_msfs_sdk.UUID.GenerateUuid().toUpperCase(), formattedUuid = `{${uuid}}`;
      return this.inputActionMap.set(uuid, (task, value2) => {
        let isConsumed = callback(value2);
        this.inputStackListener.call(`RESOLVE_${task}`, isConsumed);
      }), this.inputStackListener.trigger("ADD_INPUT_ACTION", input, formattedUuid, "", inputType, context), () => {
        this.inputStackListener.trigger("REMOVE_INPUT_ACTION", input, formattedUuid), this.inputActionMap.delete(uuid);
      };
    }
  };
  __name(_InputStackListener, "InputStackListener");
  var InputStackListener = _InputStackListener, _InternalInputManager = class _InternalInputManager {
    constructor(inputActionRecord) {
      this.inputActionRecord = inputActionRecord, this.defaultInputType = "released", this.defaultScrollAxis = "all", this.defaultScrollSpeedFactor = 10, this.inputStackListener = new InputStackListener();
    }
    //#region Add input action
    /**
     * Add an action that will be executed when the given input is triggered.
     * @param inputAction The input that, when triggered, will execute the action.
     * @param callback The action callback that will be called when the input is triggered.
     * @param options The optional input action options.
     * @returns A callback that has to be called when the input action is not needed anymore.
     */
    addInputAction(inputAction, callback, options) {
      var _a13;
      return this.inputStackListener.addInputAction(
        this.inputActionRecord[inputAction],
        callback,
        (_a13 = options == null ? void 0 : options.inputType) != null ? _a13 : this.defaultInputType
      );
    }
    //#endregion
    //#region On hover
    /**
     * Add an action that will be executed when the given input is triggered on hover of the given HTML element.
     * @param element The HTML element that will allow the action to be executed when hovered on.
     * @param inputAction The input that, when triggered, will execute the action.
     * @param callback The action callback that will be called when the input is triggered.
     * @param options The optional input action options.
     * @returns A callback that has to be called when the input action is not needed anymore.
     */
    addInputActionOnHover(element, inputAction, callback, options) {
      let inputActionDestructor = null, mouseEnterCallback = /* @__PURE__ */ __name(() => {
        var _a13;
        inputActionDestructor && inputActionDestructor(), inputActionDestructor = this.inputStackListener.addInputAction(
          this.inputActionRecord[inputAction],
          callback,
          (_a13 = options == null ? void 0 : options.inputType) != null ? _a13 : this.defaultInputType
        );
      }, "mouseEnterCallback"), mouseLeaveCallback = /* @__PURE__ */ __name(() => {
        inputActionDestructor == null || inputActionDestructor();
      }, "mouseLeaveCallback");
      return element.addEventListener("mouseenter", mouseEnterCallback), element.addEventListener("mouseleave", mouseLeaveCallback), () => {
        element.removeEventListener("mouseenter", mouseEnterCallback), element.removeEventListener("mouseleave", mouseLeaveCallback), inputActionDestructor == null || inputActionDestructor();
      };
    }
    //#endregion
  };
  __name(_InternalInputManager, "InternalInputManager");
  var InternalInputManager = _InternalInputManager, _InputManager = class _InputManager extends InternalInputManager {
    constructor() {
      super(InputActions);
    }
    //#region Scroll
    /**
     * Add scroll input actions using the gamepad joystick for a given HTML element.
     * @param element The scrollable HTML element.
     * @param options The optional scroll input action options.
     * @returns A callback that has to be called when the scroll input action is not needed anymore.
     */
    addScrollInputAction(element, options) {
      var _a13;
      let scrollSpeed = options == null ? void 0 : options.scrollSpeed, predicate;
      switch (scrollSpeed === void 0 ? predicate = /* @__PURE__ */ __name((axis) => this.computeScrollSpeedFactor(axis, this.defaultScrollSpeedFactor), "predicate") : typeof scrollSpeed == "number" ? predicate = /* @__PURE__ */ __name((axis) => this.computeScrollSpeedFactor(axis, scrollSpeed), "predicate") : predicate = scrollSpeed, (_a13 = options == null ? void 0 : options.scrollAxis) != null ? _a13 : this.defaultScrollAxis) {
        case "vertical":
        case "y":
          return this.setupVerticalScroll(element, predicate);
        case "horizontal":
        case "x":
          return this.setupHorizontalScroll(element, predicate);
        default: {
          let verticalScrollDestructor = this.setupVerticalScroll(element, predicate), horizontalScrollDestructor = this.setupHorizontalScroll(element, predicate);
          return () => {
            verticalScrollDestructor(), horizontalScrollDestructor();
          };
        }
      }
    }
    setupVerticalScroll(element, predicate) {
      let scrollUpInputActionDestructor = this.addInputActionOnHover(
        element,
        InputAction.SCROLL_UP,
        (axisValue) => axisValue < 0 ? !1 : (element.scroll({
          top: element.scrollTop - predicate(axisValue)
        }), !0),
        { inputType: "axis" }
      ), scrollDownInputActionDestructor = this.addInputActionOnHover(
        element,
        InputAction.SCROLL_DOWN,
        (axisValue) => axisValue < 0 ? !1 : (element.scroll({
          top: element.scrollTop + predicate(axisValue)
        }), !0),
        { inputType: "axis" }
      );
      return () => {
        scrollUpInputActionDestructor(), scrollDownInputActionDestructor();
      };
    }
    setupHorizontalScroll(element, predicate) {
      let scrollLeftInputActionDestructor = this.addInputActionOnHover(
        element,
        InputAction.SCROLL_LEFT,
        (axisValue) => axisValue < 0 ? !1 : (element.scroll({
          left: element.scrollLeft - predicate(axisValue)
        }), !0),
        { inputType: "axis" }
      ), scrollRightInputActionDestructor = this.addInputActionOnHover(
        element,
        InputAction.SCROLL_RIGHT,
        (axisValue) => axisValue < 0 ? !1 : (element.scroll({
          left: element.scrollLeft + predicate(axisValue)
        }), !0),
        { inputType: "axis" }
      );
      return () => {
        scrollLeftInputActionDestructor(), scrollRightInputActionDestructor();
      };
    }
    computeScrollSpeedFactor(axisValue, factor) {
      return axisValue * axisValue * factor;
    }
    //#endregion
  };
  __name(_InputManager, "InputManager");
  var InputManager = _InputManager, _a3, _GamepadUiComponent = (_a3 = class extends import_msfs_sdk.DisplayComponent {
    constructor() {
      var _a13, _b;
      super(...arguments), this.classSubscriptions = [], this.gamepadUiComponentRef = import_msfs_sdk.FSComponent.createRef(), this.inputManager = new InputManager(), this.areGamepadInputsEnabled = import_msfs_sdk.Subject.create(!1), this._nextHandler = import_msfs_sdk.Subject.create(void 0), this.nextHandler = this._nextHandler, this.disabled = import_msfs_sdk.SubscribableUtils.toSubscribable((_a13 = this.props.disabled) != null ? _a13 : !1, !0), this.visible = import_msfs_sdk.SubscribableUtils.toSubscribable((_b = this.props.visible) != null ? _b : !0, !0), this.componentClickListener = this.handleComponentClick.bind(this);
    }
    setNextGamepadEventHandler(ref) {
      this._nextHandler.set(ref);
    }
    deletePreviousGamepadEventHandler() {
      throw new Error("Method not implemented.");
    }
    handleGamepadEvent(gamepadEvent) {
      console.log(`Received ${gamepadEvent} in handleMoveEvent`);
    }
    onAfterRender(node) {
      super.onAfterRender(node);
      let gamepadUiComponentInstance = this.gamepadUiComponentRef.getOrDefault();
      if (gamepadUiComponentInstance === null)
        return;
      let classes = mergeClassProp(this.props.class);
      Object.keys(classes).forEach((className) => {
        let subscribable = import_msfs_sdk.SubscribableUtils.toSubscribable(classes[className], !0);
        this.classSubscriptions.push(
          subscribable.sub((value2) => {
            gamepadUiComponentInstance.classList.toggle(className, value2);
          }, !0)
        );
      }), this.isVisibleSubscription = this.visible.sub((isVisible) => {
        gamepadUiComponentInstance.hidden = !isVisible;
      }, !0), import_msfs_sdk.SubscribableUtils.isSubscribable(this.props.disabled) ? this.isDisabledSubscription = this.props.disabled.sub((disabled) => {
        disabled ? this.disable() : this.enable();
      }, !0) : this.props.disabled ? this.disable() : this.enable(), window.addEventListener("click", this.componentClickListener), this.props.onboardingStepId !== void 0 && gamepadUiComponentInstance.setAttribute("id", this.props.onboardingStepId);
    }
    handleComponentClick(e) {
      this.gamepadUiComponentRef.instance.contains(e.target) || this.onClickOutOfComponent(e);
    }
    onButtonAPressed() {
      this.props.onButtonAPressed !== void 0 && this.props.onButtonAPressed();
    }
    onButtonBPressed() {
      this.props.onButtonBPressed !== void 0 && this.props.onButtonBPressed();
    }
    onClickOutOfComponent(_e) {
    }
    enableGamepadInputs() {
      if (this.areGamepadInputsEnabled.get()) {
        console.warn("Trying to enable gamepad inputs that are already enabled. Operation cancelled.");
        return;
      }
      this.areGamepadInputsEnabled.set(!0);
    }
    disableGamepadInputs() {
      this.areGamepadInputsEnabled.set(!1);
    }
    enable() {
      this.gamepadUiComponentRef.instance.removeAttribute("disabled");
    }
    disable() {
      this.gamepadUiComponentRef.instance.setAttribute("disabled", "");
    }
    show() {
      this.gamepadUiComponentRef.instance.style.visibility = "visible";
    }
    hide() {
      this.gamepadUiComponentRef.instance.style.visibility = "hidden";
    }
    toggleFocus(value2) {
      if (value2 !== void 0) {
        value2 === !0 ? this.gamepadUiComponentRef.instance.classList.add(_a3.FOCUS_CLASS) : this.gamepadUiComponentRef.instance.classList.remove(_a3.FOCUS_CLASS);
        return;
      }
      this.gamepadUiComponentRef.instance.classList.toggle(_a3.FOCUS_CLASS);
    }
    getComponentRect() {
      return this.gamepadUiComponentRef.instance.getBoundingClientRect();
    }
    destroy() {
      var _a13, _b;
      this.classSubscriptions.forEach((subscription) => subscription.destroy()), (_a13 = this.isVisibleSubscription) == null || _a13.destroy(), (_b = this.isDisabledSubscription) == null || _b.destroy(), window.removeEventListener("click", this.componentClickListener), super.destroy();
    }
  }, __name(_a3, "_GamepadUiComponent"), _a3);
  _GamepadUiComponent.FOCUS_CLASS = "focus";
  var GamepadUiComponent = _GamepadUiComponent, _GamepadUiParser = class _GamepadUiParser {
    constructor() {
      this.gamepadUiViewVNode = null;
    }
    /** On veut focus le premier élément */
    bindVNodeReference(gamepadUiViewVNode) {
      this.gamepadUiViewVNode = gamepadUiViewVNode, this.focusFirstElement();
    }
    focusFirstElement() {
      (this.currentElement = this.findFirstElement()) && this.currentElement.instance.toggleFocus(!0);
    }
    goUp() {
      this.goDir("UP");
    }
    goRight() {
      this.goDir("RIGHT");
    }
    goDown() {
      this.goDir("DOWN");
    }
    goLeft() {
      this.goDir("LEFT");
    }
    pushButtonA() {
      var _a13;
      (_a13 = this.currentElement) == null || _a13.instance.onButtonAPressed();
    }
    pushButtonB() {
      var _a13;
      (_a13 = this.currentElement) == null || _a13.instance.onButtonBPressed();
    }
    goDir(dir) {
      let HTMLElementList = this.parseDOM();
      if (!this.currentElement || HTMLElementList === null)
        return;
      let nextElement = this.findClosestNode(this.currentElement, HTMLElementList, dir);
      nextElement !== null && (this.currentElement.instance.toggleFocus(!1), this.currentElement = nextElement, this.currentElement.instance.toggleFocus(!0));
    }
    parseDOM() {
      if (this.gamepadUiViewVNode === null)
        throw new Error("Can't parse DOM, VNode is null");
      let VNodeList = [];
      return import_msfs_sdk.FSComponent.visitNodes(this.gamepadUiViewVNode, (node) => {
        if (node.instance instanceof GamepadUiComponent) {
          let ref = import_msfs_sdk.FSComponent.createRef();
          ref.instance = node.instance, VNodeList.push(ref);
        }
        return !1;
      }), VNodeList.length ? VNodeList : null;
    }
    findFirstElement() {
      let HTMLElementList = this.parseDOM();
      return HTMLElementList === null ? null : HTMLElementList[0];
    }
    /** On réduit la liste dont le top est en dessous du bottom du current node. */
    findClosestNode(currentGamepadUiComponent, gamepadUiComponentList, direction) {
      let candidateIndex = -1;
      switch (direction) {
        case "UP":
          candidateIndex = this.findBestCandidate(
            currentGamepadUiComponent,
            gamepadUiComponentList,
            "bottom",
            "top"
          );
          break;
        case "RIGHT":
          candidateIndex = this.findBestCandidate(
            currentGamepadUiComponent,
            gamepadUiComponentList,
            "left",
            "right"
          );
          break;
        case "DOWN":
          candidateIndex = this.findBestCandidate(
            currentGamepadUiComponent,
            gamepadUiComponentList,
            "top",
            "bottom"
          );
          break;
        case "LEFT":
          candidateIndex = this.findBestCandidate(
            currentGamepadUiComponent,
            gamepadUiComponentList,
            "right",
            "left"
          );
          break;
      }
      return candidateIndex !== -1 && candidateIndex < gamepadUiComponentList.length ? gamepadUiComponentList[candidateIndex] : null;
    }
    findBestCandidate(currentGamepadUiComponent, gamepadUiComponentList, side1, side2) {
      let htmlElementCandidates = [], closestDistance = 1 / 0, candidateIndex = -1, currentHTMLElementRect = currentGamepadUiComponent.instance.getComponentRect();
      return gamepadUiComponentList.forEach((htmlElement, index2) => {
        let htmlElementRect = htmlElement.instance.getComponentRect();
        if (this.isRectPosValid(htmlElementRect, currentHTMLElementRect, side1, side2, !1) && !htmlElementCandidates.some(
          (htmlElementCandidate) => this.isRectPosValid(
            htmlElementRect,
            htmlElementCandidate.instance.getComponentRect(),
            side1,
            side1,
            !0
          )
        )) {
          htmlElementCandidates.push(htmlElement);
          let corner = side1 === "bottom" || side1 === "top" ? "left" : "top", distance = this.distances1D(htmlElementRect, currentHTMLElementRect, corner);
          distance <= closestDistance && (closestDistance = distance, candidateIndex = index2);
        }
      }), candidateIndex;
    }
    isRectPosValid(rect1, rect2, side1, side2, strict) {
      return side1 === "bottom" || side1 === "right" ? strict ? rect1[side1] < rect2[side2] : rect1[side1] <= rect2[side2] : strict ? rect1[side1] > rect2[side2] : rect1[side1] >= rect2[side2];
    }
    distances1D(rect1, rect2, side) {
      return Math.abs(rect2[side] - rect1[side]);
    }
  };
  __name(_GamepadUiParser, "GamepadUiParser");
  var GamepadUiParser = _GamepadUiParser, _UiView = class _UiView extends import_msfs_sdk.DisplayComponent {
    constructor() {
      super(...arguments), this.services = [];
    }
    onOpen() {
      var _a13;
      for (let service of this.services)
        (_a13 = service.onOpen) == null || _a13.call(service);
    }
    onClose() {
      var _a13;
      for (let service of this.services)
        (_a13 = service.onClose) == null || _a13.call(service);
    }
    onResume() {
      var _a13;
      for (let service of this.services)
        (_a13 = service.onResume) == null || _a13.call(service);
    }
    onPause() {
      var _a13;
      for (let service of this.services)
        (_a13 = service.onPause) == null || _a13.call(service);
    }
    onUpdate(time) {
      var _a13;
      for (let service of this.services)
        (_a13 = service.onUpdate) == null || _a13.call(service, time);
    }
    destroy() {
      var _a13;
      for (let service of this.services)
        (_a13 = service.destroy) == null || _a13.call(service);
      super.destroy();
    }
  };
  __name(_UiView, "UiView");
  var UiView = _UiView, _GamepadUiView = class _GamepadUiView extends UiView {
    constructor() {
      super(...arguments), this.gamepadUiViewRef = import_msfs_sdk.FSComponent.createRef(), this.gamepadUiParser = new GamepadUiParser(), this._nextHandler = import_msfs_sdk.Subject.create(void 0), this.nextHandler = this._nextHandler, this.inputManager = new InputManager(), this.gamepadComponentChildren = [], this.areGamepadInputsEnabled = import_msfs_sdk.Subject.create(!1), this.viewCoreInputManager = new InternalInputManager(InternalInputActions);
    }
    /**
     * Enable the gamepad inputs for this UI view.
     * Gamepad inputs of any UI view shall be added in its own enableGamepadInputs function via inputManager.
     */
    enableGamepadInputs() {
      if (this.areGamepadInputsEnabled.get()) {
        console.warn("Trying to enable gamepad inputs that are already enabled. Operation cancelled.");
        return;
      }
      this.goBackActionDestructor = this.viewCoreInputManager.addInputAction(
        InternalInputAction.BACK,
        () => {
          if (this.props.appViewService === void 0)
            return !1;
          try {
            this.props.appViewService.goBack();
          } catch (e) {
            return !1;
          }
          return !0;
        }
      ), this.gamepadComponentChildren.forEach((child) => child.enableGamepadInputs()), this.areGamepadInputsEnabled.set(!0);
    }
    /**
     * Disable the gamepad inputs for this UI view.
     * Gamepad input destructors of any UI view shall be called in its own disableGamepadInputs function.
     */
    disableGamepadInputs() {
      var _a13;
      (_a13 = this.goBackActionDestructor) == null || _a13.call(this), this.gamepadComponentChildren.forEach((child) => child.disableGamepadInputs()), this.areGamepadInputsEnabled.set(!1);
    }
    onClose() {
      super.onClose(), this.disableGamepadInputs();
    }
    onResume() {
      super.onResume(), this.enableGamepadInputs();
    }
    onPause() {
      super.onPause(), this.disableGamepadInputs();
    }
    onAfterRender(node) {
      super.onAfterRender(node), this.gamepadUiParser.bindVNodeReference(node), import_msfs_sdk.FSComponent.visitNodes(node, (childNode) => (childNode.instance instanceof GamepadUiComponent && this.gamepadComponentChildren.push(childNode.instance), !1));
    }
    destroy() {
      super.destroy(), this.disableGamepadInputs();
    }
    setNextGamepadEventHandler(ref) {
      this._nextHandler.set(ref);
    }
    deletePreviousGamepadEventHandler() {
      this._nextHandler.set(void 0);
    }
    handleGamepadEvent(_gamepadEvent) {
      _gamepadEvent === GamepadEvents.BUTTON_B && this.gamepadUiParser.pushButtonB();
      let nextHandler = this._nextHandler.get();
      if (nextHandler !== void 0)
        return nextHandler.handleGamepadEvent(_gamepadEvent);
      switch (_gamepadEvent) {
        case GamepadEvents.JOYDIR_UP:
          this.gamepadUiParser.goUp();
          break;
        case GamepadEvents.JOYDIR_RIGHT:
          this.gamepadUiParser.goRight();
          break;
        case GamepadEvents.JOYDIR_DOWN:
          this.gamepadUiParser.goDown();
          break;
        case GamepadEvents.JOYDIR_LEFT:
          this.gamepadUiParser.goLeft();
          break;
        case GamepadEvents.BUTTON_A:
          this.gamepadUiParser.pushButtonA();
          break;
      }
    }
  };
  __name(_GamepadUiView, "GamepadUiView");
  var GamepadUiView = _GamepadUiView, ViewBootMode = /* @__PURE__ */ ((ViewBootMode2) => (ViewBootMode2[ViewBootMode2.COLD = 0] = "COLD", ViewBootMode2[ViewBootMode2.HOT = 1] = "HOT", ViewBootMode2))(ViewBootMode || {}), ViewSuspendMode = /* @__PURE__ */ ((ViewSuspendMode2) => (ViewSuspendMode2[ViewSuspendMode2.SLEEP = 0] = "SLEEP", ViewSuspendMode2[ViewSuspendMode2.TERMINATE = 1] = "TERMINATE", ViewSuspendMode2))(ViewSuspendMode || {}), defaultViewOptions = {
    BootMode: ViewBootMode.COLD,
    SuspendMode: ViewSuspendMode.SLEEP
  }, _AppViewService = class _AppViewService {
    constructor(bus) {
      this.registeredUiViewEntries = /* @__PURE__ */ new Map(), this.appViewStack = [], this.registeredUiViewPromises = [], this.hasInitialized = !1, this._currentUiView = import_msfs_sdk.Subject.create(null), this.currentUiView = this._currentUiView, this.bus = bus, this.goHomeSub = this.bus.on(
        "_efb_appviewservice_go_home",
        () => {
          let steps = this.appViewStack.length - 1;
          steps >= 1 && this.goBack(steps);
        },
        !0
      );
    }
    onOpen() {
      var _a13, _b;
      this.goHomeSub.resume(), (_b = (_a13 = this.getActiveUiViewEntry()) == null ? void 0 : _a13.ref) == null || _b.onOpen();
    }
    onClose() {
      var _a13, _b;
      this.goHomeSub.pause(), (_b = (_a13 = this.getActiveUiViewEntry()) == null ? void 0 : _a13.ref) == null || _b.onClose();
    }
    onResume() {
      var _a13, _b;
      this.goHomeSub.resume(), (_b = (_a13 = this.getActiveUiViewEntry()) == null ? void 0 : _a13.ref) == null || _b.onResume();
    }
    onPause() {
      var _a13, _b;
      this.goHomeSub.pause(), (_b = (_a13 = this.getActiveUiViewEntry()) == null ? void 0 : _a13.ref) == null || _b.onPause();
    }
    /**
     * Registers and renders a view (page or popup) to be opened by the service.
     * @param key The UiView string key.
     * @param type The view type
     * @param vNodeFactory A function that returns a {@link UiView} VNode for the key
     * @param options The {@link UiView} {@link ViewOptions}
     * @returns UiViewEntry
     */
    registerView(key, type, vNodeFactory, options) {
      if (this.registeredUiViewEntries.has(key))
        throw new Error(`View "${key}" is already used`);
      if (typeof vNodeFactory != "function")
        throw new Error("vNodeFactory has to be a function returning a VNode");
      let viewOptions = Object.assign({}, defaultViewOptions, options), appViewEntry = {
        key,
        render: vNodeFactory,
        vNode: vNodeFactory,
        ref: null,
        containerRef: import_msfs_sdk.FSComponent.createRef(),
        isVisible: import_msfs_sdk.Subject.create(!1),
        layer: import_msfs_sdk.Subject.create(-1),
        type: import_msfs_sdk.Subject.create(type),
        isInit: !1,
        viewOptions
      };
      return viewOptions.BootMode === ViewBootMode.HOT && this.initViewEntry(appViewEntry), this.registeredUiViewEntries.set(key, appViewEntry), appViewEntry;
    }
    registerPage(key, vNodeFactory, options) {
      return this.registerView(key, "page", vNodeFactory, options);
    }
    registerPopup(key, vNodeFactory, options) {
      return this.registerView(key, "popup", vNodeFactory, options);
    }
    async killView(viewEntry) {
      var _a13;
      if (viewEntry.isInit !== !1) {
        if (this.appViewStack.find((view) => view.key === viewEntry.key))
          throw new Error("You must close your view before killing it");
        return viewEntry.isInit = !1, (_a13 = viewEntry.ref) == null || _a13.destroy(), viewEntry.containerRef.instance.destroy(), viewEntry.ref = null, viewEntry.containerRef = import_msfs_sdk.FSComponent.createRef(), viewEntry.vNode = viewEntry.render.bind(viewEntry), new Promise((resolve) => {
          viewEntry.viewOptions.BootMode === ViewBootMode.HOT && this.initViewEntry(viewEntry), resolve();
        });
      }
    }
    /**
     * @param entry a {@link UiViewEntry}
     * @param shouldOpen opens the view on initialization, defaults to false
     */
    initViewEntry(entry, shouldOpen = !1) {
      var _a13;
      entry.isInit || (entry.isInit = !0, entry.vNode = value(entry.vNode), entry.ref = entry.vNode.instance, (_a13 = this.appViewRef) == null || _a13.renderView(
        /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
          AppViewWrapper,
          {
            viewName: entry.key,
            isVisible: entry.isVisible,
            type: entry.type,
            layer: entry.layer,
            ref: entry.containerRef
          },
          entry.vNode
        )
      ), shouldOpen && entry.ref.onOpen());
    }
    /**
     * Destroys every view in registered view entries and resets the view stack.
     */
    unload() {
      var _a13;
      this.registeredUiViewPromises = [];
      for (let viewEntry of this.registeredUiViewEntries.values())
        (_a13 = viewEntry.ref) == null || _a13.destroy();
      this.registeredUiViewEntries.clear(), this.appViewStack.splice(0, this.appViewStack.length), this.hasInitialized = !1;
    }
    /**
     *
     * @param homePageUiViewKey the string key of the {@link UiView}
     * @returns a Promise resolving when all pages are initialized
     */
    async initialize(homePageUiViewKey) {
      return this.hasInitialized ? Promise.resolve() : Promise.all(this.registeredUiViewPromises).then(() => {
        this.initializeAppViewStack(homePageUiViewKey), this.hasInitialized = !0;
      });
    }
    /**
     * @returns the current active view entry.
     */
    getActiveUiViewEntry() {
      return import_msfs_sdk.ArrayUtils.peekLast(this.appViewStack);
    }
    /** @deprecated */
    on(_event, _viewKey, _callback) {
      return this;
    }
    /**
     * Handles logic associated with changing the open page.
     * @param page Page to close
     */
    handleCloseView(page) {
      var _a13;
      !page || page.isVisible.get() === !1 || ((_a13 = page.ref) == null || _a13.onPause(), page.isVisible.set(!1), this._currentUiView.set(null), page.viewOptions.SuspendMode === ViewSuspendMode.TERMINATE && setTimeout(() => this.killView(page)));
    }
    /**
     * Handles logic associated with changing the open page.
     * @param page Page to open
     */
    handleOpenView(page) {
      var _a13;
      !page || page.isVisible.get() === !0 || ((_a13 = page.ref) == null || _a13.onResume(), page.isVisible.set(!0), this._currentUiView.set(page));
    }
    /**
     * Populate the view stack with its respective home page.
     * @param mainPageUiViewKey the key of the home page
     */
    initializeAppViewStack(mainPageUiViewKey) {
      this.open(mainPageUiViewKey);
    }
    /**
     * @param key the {@link UiView} string key
     * @returns the {@link UiViewEntry} corresponding to the key
     * @throws if the {@link UiViewEntry} doesn't exists
     */
    getUiViewEntry(key) {
      let appViewEntry = this.registeredUiViewEntries.get(key);
      if (!appViewEntry)
        throw new Error(`${key} wasn't registered as a view`);
      return appViewEntry;
    }
    /**
     * Called by AppContainer to pass in the refs to the view.
     * Should only be called once.
     * @param appViewRef The app view ref.
     */
    onAppContainerRendered(appViewRef) {
      this.appViewRef = appViewRef;
    }
    isInViewStack(view) {
      let key = typeof view == "string" ? view : view.key;
      return this.appViewStack.findIndex((stackViewEntry) => key === stackViewEntry.key) !== -1;
    }
    isActive(view) {
      let key = typeof view == "string" ? view : view.key, activeViewEntry = this.getActiveUiViewEntry();
      return activeViewEntry === void 0 ? !1 : key === activeViewEntry.key;
    }
    open(key) {
      return this.advanceViewStack(key);
    }
    goBack(steps) {
      if (steps != null || (steps = 1), steps <= 0)
        throw new RangeError("Steps must be superior to 0.");
      if (steps >= this.appViewStack.length)
        throw new RangeError(`Steps can't be superior to ${this.appViewStack.length} when called.`);
      let activeViewEntry = this.getActiveUiViewEntry();
      if (this.appViewStack.length > steps && activeViewEntry) {
        let viewsToOpen = [], viewsToClose = [];
        for (; steps--; ) {
          let view = this.appViewStack.pop();
          view && viewsToClose.push(view);
        }
        let i = this.appViewStack.length;
        do
          viewsToOpen.push(this.appViewStack[--i]);
        while (i > 0 && this.appViewStack[i].type.get() !== "page");
        for (let page of viewsToClose)
          this.handleCloseView(page);
        for (let page of viewsToOpen.reverse())
          this.handleOpenView(page);
      }
      return this.getActiveUiViewEntry();
    }
    /**
     * Handles view stack logic
     * @param key the {@link UiView} string key
     * @returns the current {@link UiViewEntry}
     */
    advanceViewStack(key) {
      let viewEntry = this.getUiViewEntry(key);
      if (this.appViewStack.includes(viewEntry)) {
        if (this.getActiveUiViewEntry() !== viewEntry)
          throw new Error("Page or popup is already in the viewstack and can't be opened twice");
        return viewEntry;
      }
      switch (viewEntry.type.get()) {
        case "page":
          for (let page of [...this.appViewStack].reverse())
            this.handleCloseView(page);
          break;
      }
      return this.appViewStack.push(viewEntry), this.openView(viewEntry), this.handleOpenView(viewEntry), viewEntry;
    }
    /**
     * Handle logic associated with opening a view
     * @param view the view to open.
     */
    openView(view) {
      view.isInit || this.initViewEntry(view, !0);
      let index2 = this.appViewStack.indexOf(view);
      if (index2 < 0)
        throw new Error(`AppViewService: view not found in view stack: ${view.key}`);
      view.layer.set(index2);
    }
    /**
     * Updates all the pages/popups that are initialized and visible
     * @param time timestamp
     */
    update(time) {
      this.registeredUiViewEntries.forEach((UiView2) => {
        var _a13;
        UiView2.isInit && UiView2.isVisible.get() && ((_a13 = UiView2.ref) == null || _a13.onUpdate(time));
      });
    }
    /**
     * Routes the event to the current {@link UiView}
     * @param gamepadEvent the {@link GamepadEvents}
     */
    routeGamepadInteractionEvent(gamepadEvent) {
      let _currentUiView = this.getActiveUiViewEntry();
      (_currentUiView == null ? void 0 : _currentUiView.ref) instanceof GamepadUiView && _currentUiView.ref.handleGamepadEvent(gamepadEvent);
    }
  };
  __name(_AppViewService, "AppViewService");
  var AppViewService = _AppViewService, _AppViewWrapper = class _AppViewWrapper extends import_msfs_sdk.DisplayComponent {
    constructor() {
      super(...arguments), this.rootRef = import_msfs_sdk.FSComponent.createRef();
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        "div",
        {
          ref: this.rootRef,
          class: {
            "ui-view": !0,
            [this.props.viewName]: !0,
            hidden: this.props.isVisible.map(import_msfs_sdk.SubscribableMapFunctions.not()),
            page: this.props.type.map(where("page")),
            popup: this.props.type.map(where("popup"))
          },
          style: {
            "z-index": this.props.layer.map(toString())
          }
        },
        this.props.children
      );
    }
    destroy() {
      var _a13;
      let root = this.rootRef.getOrDefault();
      root !== null && ((_a13 = root.parentNode) == null || _a13.removeChild(root)), super.destroy();
    }
  };
  __name(_AppViewWrapper, "AppViewWrapper");
  var AppViewWrapper = _AppViewWrapper, __defProp22 = Object.defineProperty, __getOwnPropDesc2 = Object.getOwnPropertyDescriptor, __decorateClass = /* @__PURE__ */ __name((decorators, target, key, kind) => {
    for (var result = __getOwnPropDesc2(target, key), i = decorators.length - 1, decorator; i >= 0; i--)
      (decorator = decorators[i]) && (result = decorator(target, key, result) || result);
    return result && __defProp22(target, key, result), result;
  }, "__decorateClass"), _AppView = class _AppView extends import_msfs_sdk.DisplayComponent {
    constructor(props) {
      var _a13;
      super(props), this.rootRef = import_msfs_sdk.FSComponent.createRef(), this.pageKeyActions = /* @__PURE__ */ new Map(), this._appViewService = props.appViewService || (props.bus ? new AppViewService(props.bus) : void 0), this._bus = (_a13 = this._appViewService) == null ? void 0 : _a13.bus, this._unitsSettingManager = props.unitsSettingManager, this._efbSettingsManager = props.efbSettingsManager, this._notificationManager = props.notificationManager, this._onboardingManager = props.onboardingManager;
    }
    get appViewService() {
      let _appViewService = this._appViewService;
      if (!_appViewService)
        throw new Error(
          "Cannot resolve 'appViewService' because none of 'appViewService' and 'bus' props were given."
        );
      return _appViewService;
    }
    get bus() {
      let _bus = this._bus;
      if (!_bus)
        throw new Error("Cannot resolve 'bus' because none of 'appViewService' and 'bus' props were given.");
      return _bus;
    }
    get unitsSettingManager() {
      let _unitsSettingManager = this._unitsSettingManager;
      if (_unitsSettingManager === void 0)
        throw new Error("Cannot resolve 'unitsSettingManager'");
      return _unitsSettingManager;
    }
    get efbSettingsManager() {
      let _efbSettingsManager = this._efbSettingsManager;
      if (_efbSettingsManager === void 0)
        throw new Error("Cannot resolve 'efbSettingsManager'");
      return _efbSettingsManager;
    }
    /**
     * EFB notification manager
     * @returns a unique efbNotificationManager instance
     */
    get notificationManager() {
      let notificationManager = this._notificationManager;
      if (!notificationManager)
        throw new Error("Notification manager is not defined");
      return notificationManager;
    }
    get onboardingManager() {
      let _onboardingManager = this._onboardingManager;
      if (!_onboardingManager)
        throw new Error("Cannot resolve 'onboardingManager'");
      return _onboardingManager;
    }
    /**
     * Called once when the view is opened for the first time.
     */
    onOpen() {
      var _a13;
      (_a13 = this._appViewService) == null || _a13.onOpen();
    }
    /**
     * Called once when the view is destroyed.
     */
    onClose() {
      var _a13;
      (_a13 = this._appViewService) == null || _a13.onClose();
    }
    /**
     * Called each time the view is resumed.
     */
    onResume() {
      var _a13;
      (_a13 = this._appViewService) == null || _a13.onResume();
    }
    /**
     * Called each time the view is closed.
     */
    onPause() {
      var _a13;
      (_a13 = this._appViewService) == null || _a13.onPause();
    }
    /**
     * On Update loop - It update the `AppViewService` if it is used.
     * @param time in milliseconds
     */
    onUpdate(time) {
      var _a13;
      (_a13 = this._appViewService) == null || _a13.update(time);
    }
    /**
     * Callback to register all views the app might use.
     */
    registerViews() {
    }
    /**
     * @internal
     * TODO : Need to be documented after Gamepad integration
     */
    routeGamepadInteractionEvent(gamepadEvent) {
      var _a13;
      (_a13 = this._appViewService) == null || _a13.routeGamepadInteractionEvent(gamepadEvent);
    }
    /**
     * @internal
     * @param key custom page key defined in `pageKeyActions`
     * @param args array of arguments given to the defined callback
     */
    handlePageKeyAction(key, args) {
      if (key === null)
        return;
      let action = this.pageKeyActions.get(key);
      if (action === void 0) {
        console.error(`Key "${key}" doesn't exists.`);
        return;
      }
      toPromise(action(args)).catch((reason) => {
        console.error(`handlePageKeyAction Error for key "${key}"`, reason);
      });
    }
    /**
     * If using EFB's AppViewService, this method returns an AppContainer binded to AppViewService.
     * Otherwise it can be customized with plain JSX/TSX or custom view service, etc...
     *
     * @example
     * Surrounding AppContainer with a custom class:
     * ```ts
     * public render(): TVNode<HTMLDivElement> {
     * 	return <div class="my-custom-class">{super.render()}</div>;
     * }
     * ```
     * @example
     * Here's an plain JSX/TSX example:
     * ```ts
     * public render(): TVNode<HTMLSpanElement> {
     * 	return <span>Hello World!</span>;
     * }
     * ```
     */
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(AppContainer, { appViewService: this.appViewService });
    }
    /** @inheritdoc */
    onAfterRender(node) {
      var _a13;
      super.onAfterRender(node), this.registerViews(), this.defaultView && ((_a13 = this._appViewService) == null || _a13.initialize(this.defaultView));
    }
    /** @internal */
    destroy() {
      var _a13;
      (_a13 = this._appViewService) == null || _a13.unload(), super.destroy();
    }
  };
  __name(_AppView, "AppView");
  var AppView = _AppView;
  __decorateClass([
    Memoize()
  ], AppView.prototype, "appViewService");
  __decorateClass([
    Memoize()
  ], AppView.prototype, "bus");
  __decorateClass([
    Memoize()
  ], AppView.prototype, "unitsSettingManager");
  __decorateClass([
    Memoize()
  ], AppView.prototype, "efbSettingsManager");
  __decorateClass([
    Memoize()
  ], AppView.prototype, "onboardingManager");
  var _Button = class _Button extends GamepadUiComponent {
    constructor() {
      var _a13, _b, _c, _d;
      super(...arguments), this.isButtonDisabled = import_msfs_sdk.SubscribableUtils.toSubscribable((_a13 = this.props.disabled) != null ? _a13 : !1, !0), this.isButtonHoverable = import_msfs_sdk.MappedSubject.create(
        ([isHoverable, isDisabled]) => isHoverable && !isDisabled,
        import_msfs_sdk.SubscribableUtils.toSubscribable((_b = this.props.hoverable) != null ? _b : !0, !0),
        this.isButtonDisabled
      ), this.isButtonSelected = import_msfs_sdk.MappedSubject.create(
        ([isSelected, state]) => isSelected || state,
        import_msfs_sdk.SubscribableUtils.toSubscribable((_c = this.props.selected) != null ? _c : !1, !0),
        import_msfs_sdk.SubscribableUtils.toSubscribable((_d = this.props.state) != null ? _d : !1, !0)
      );
    }
    /**
     * @deprecated Old way to render the button. Instead of extending the `Button` class, render your content as a children of `<Button>...</Button>`.
     */
    buttonRender() {
      return null;
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        "button",
        {
          ref: this.gamepadUiComponentRef,
          class: mergeClassProp(
            "button",
            "abstract-button",
            // deprecated
            {
              hoverable: this.isButtonHoverable,
              selected: this.isButtonSelected
            },
            this.props.class
          ),
          style: this.props.style
        },
        /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("div", { class: "disabled-layer" }),
        this.props.children,
        this.buttonRender()
      );
    }
    onAfterRender(node) {
      super.onAfterRender(node), this.props.callback && (this.gamepadUiComponentRef.instance.onclick = (event) => {
        var _a13;
        this.isButtonDisabled.get() !== !0 && ((_a13 = this.props.callback) == null || _a13.call(this, event));
      });
    }
    destroy() {
      this.isButtonHoverable.destroy(), super.destroy();
    }
  };
  __name(_Button, "Button");
  var Button = _Button;
  var _a4, _GamepadListNavigationManager = (_a4 = class {
    constructor(data, toolbox) {
      var _a13, _b;
      this.data = data, this.toolbox = toolbox, this.allowedUpcomingNavigationMs = 0, this.currentItemIndex = import_msfs_sdk.Subject.create(-1), this.isListFocusedSubscriptions = [], this.currentItemIndexSubscription = this.currentItemIndex.sub((index2) => {
        var _a22, _b2;
        let item = index2 < 0 || index2 >= this.data.length ? null : this.data.get(index2);
        (_b2 = (_a22 = this.toolbox).onItemHovered) == null || _b2.call(_a22, item, index2);
      }), this.internalInputManager = new InternalInputManager(InternalInputActions), this.navigationBetweenItemsDelayMs = (_a13 = toolbox.navigationBetweenItemsDelayMs) != null ? _a13 : _a4.defaultNavigationBetweenItemsDelayMs, toolbox.wrap ? this.computeUpcomingItemIndex = (previousItemIndex, step) => (this.data.length + previousItemIndex + step) % this.data.length : this.computeUpcomingItemIndex = (previousItemIndex, step) => {
        let upcomingItemIndex = previousItemIndex + step;
        return upcomingItemIndex >= 0 && upcomingItemIndex < this.data.length ? upcomingItemIndex : previousItemIndex;
      }, import_msfs_sdk.SubscribableUtils.isMutableSubscribable(toolbox.isListFocused) ? this.isListFocused = toolbox.isListFocused : import_msfs_sdk.SubscribableUtils.isSubscribable(toolbox.isListFocused) ? (this.isListFocused = import_msfs_sdk.Subject.create(toolbox.isListFocused.get()), this.isListFocusedSubscriptions.push(
        toolbox.isListFocused.sub((value2) => this.isListFocused.set(value2))
      )) : this.isListFocused = import_msfs_sdk.Subject.create((_b = toolbox.isListFocused) != null ? _b : !1), this.isListFocusedSubscriptions.push(
        import_msfs_sdk.MappedSubject.create(
          ([is2D, isFocused]) => {
            is2D && isFocused ? this.enableGamepadNavigation() : this.disableGamepadNavigation();
          },
          window.PanelInfo.is2D,
          this.isListFocused
        )
      );
    }
    navigateThroughList(step) {
      let currentNavigationTryMs = Date.now();
      if (currentNavigationTryMs < this.allowedUpcomingNavigationMs)
        return !1;
      this.allowedUpcomingNavigationMs = currentNavigationTryMs + this.navigationBetweenItemsDelayMs;
      let currentItemIndex = this.currentItemIndex.get();
      if (currentItemIndex === -1)
        return !1;
      let upcomingItemIndex = this.computeUpcomingItemIndex(currentItemIndex, step);
      return this.currentItemIndex.set(upcomingItemIndex), !0;
    }
    enableGamepadNavigation() {
      Coherent.trigger("SET_EFB_GAMEPAD_NAVIGATION", !0), this.currentItemIndex.set(0), this.unfocusListActionDestructor = this.internalInputManager.addInputAction(
        InternalInputAction.BACK,
        () => (this.isListFocused.set(!1), !0)
      ), this.selectItemActionDestructor = this.internalInputManager.addInputAction(
        InternalInputAction.VALID,
        () => {
          var _a13, _b;
          let currentItemIndex = this.currentItemIndex.get();
          try {
            (_b = (_a13 = this.toolbox).onItemSelected) == null || _b.call(_a13, this.data.get(currentItemIndex), currentItemIndex);
          } catch (e) {
            return !1;
          }
          return !0;
        }
      ), this.allowedUpcomingNavigationMs = Date.now(), this.prevItemActionDestructor = this.internalInputManager.addInputAction(
        InternalInputAction.UP,
        () => this.navigateThroughList(
          -1
          /* UP */
        ),
        { inputType: "axis" }
      ), this.nextItemActionDestructor = this.internalInputManager.addInputAction(
        InternalInputAction.DOWN,
        () => this.navigateThroughList(
          1
          /* DOWN */
        ),
        { inputType: "axis" }
      );
    }
    disableGamepadNavigation() {
      var _a13, _b, _c, _d;
      (_a13 = this.unfocusListActionDestructor) == null || _a13.call(this), this.unfocusListActionDestructor = void 0, (_b = this.selectItemActionDestructor) == null || _b.call(this), this.selectItemActionDestructor = void 0, (_c = this.prevItemActionDestructor) == null || _c.call(this), this.prevItemActionDestructor = void 0, (_d = this.nextItemActionDestructor) == null || _d.call(this), this.nextItemActionDestructor = void 0, this.currentItemIndex.set(-1), Coherent.trigger("SET_EFB_GAMEPAD_NAVIGATION", !1);
    }
    pause() {
      this.disableGamepadNavigation(), this.currentItemIndexSubscription.pause(), this.isListFocusedSubscriptions.forEach((subscription) => {
        subscription.pause();
      });
    }
    resume() {
      this.currentItemIndexSubscription.resume(this.isListFocused.get()), this.isListFocusedSubscriptions.forEach((subscription) => {
        subscription.resume(!0);
      });
    }
    destroy() {
      this.currentItemIndexSubscription.destroy(), this.isListFocusedSubscriptions.forEach((subscription) => {
        subscription.destroy();
      }), this.disableGamepadNavigation();
    }
  }, __name(_a4, "_GamepadListNavigationManager"), _a4);
  _GamepadListNavigationManager.defaultNavigationBetweenItemsDelayMs = 100;
  var _IconElement = class _IconElement extends import_msfs_sdk.DisplayComponent {
    constructor() {
      super(...arguments), this.url = import_msfs_sdk.SubscribableUtils.toSubscribable(this.props.url, !0), this.el = import_msfs_sdk.FSComponent.createRef(), this.onSVGIconLoaded = (found, svgAsString) => {
        if (this.el.instance.innerText = "", !found) {
          console.error(`Image ${this.url.get()} was not found`);
          return;
        }
        let template = document.createElement("template");
        template.innerHTML = svgAsString;
        let svgAsHtml = template.content.querySelector("svg");
        svgAsHtml && this.el.instance.appendChild(svgAsHtml);
      };
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("div", { ref: this.el, class: mergeClassProp("icon-element", this.props.class) });
    }
    onAfterRender(node) {
      super.onAfterRender(node), this.urlSub = this.url.sub((url) => {
        url.endsWith(".svg") ? getIconCacheMgr().loadURL(url, this.onSVGIconLoaded) : this.el.instance.innerHTML = `<img src="${url}" onerror="console.error('Image ${url} was not found')" />`;
      }, !0);
    }
    destroy() {
      var _a13;
      (_a13 = this.urlSub) == null || _a13.destroy(), super.destroy();
    }
  };
  __name(_IconElement, "IconElement");
  var IconElement = _IconElement, _IconButton = class _IconButton extends import_msfs_sdk.DisplayComponent {
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        Button,
        {
          class: mergeClassProp("icon-button", this.props.class),
          style: this.props.style,
          callback: this.props.callback,
          hoverable: this.props.hoverable,
          selected: this.props.selected,
          state: this.props.state,
          disabled: this.props.disabled,
          onboardingStepId: this.props.onboardingStepId
        },
        /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(IconElement, { url: this.props.iconPath })
      );
    }
  };
  __name(_IconButton, "IconButton");
  var IconButton = _IconButton;
  var _a5, _BearingDisplay = (_a5 = class extends import_msfs_sdk.AbstractNumberUnitDisplay {
    constructor() {
      var _a13;
      super(...arguments), this.unitFormatter = (_a13 = this.props.unitFormatter) != null ? _a13 : _a5.DEFAULT_UNIT_FORMATTER, this.unitTextBigDisplay = import_msfs_sdk.Subject.create(""), this.unitTextSmallDisplay = import_msfs_sdk.Subject.create(""), this.numberText = import_msfs_sdk.Subject.create(""), this.unitTextBig = import_msfs_sdk.Subject.create(""), this.unitTextSmall = import_msfs_sdk.Subject.create("");
    }
    /** @inheritdoc */
    onValueChanged(value2) {
      let displayUnit = this.displayUnit.get();
      (!displayUnit || !value2.unit.canConvert(displayUnit)) && (displayUnit = value2.unit);
      let numberValue = value2.asUnit(displayUnit);
      this.updateNumberText(numberValue), this.updateUnitText(numberValue, displayUnit), this.props.hideDegreeSymbolWhenNan === !0 && this.updateUnitTextVisibility(numberValue);
    }
    /** @inheritdoc */
    onDisplayUnitChanged(displayUnit) {
      let value2 = this.value.get();
      (!displayUnit || !value2.unit.canConvert(displayUnit)) && (displayUnit = value2.unit);
      let numberValue = value2.asUnit(displayUnit);
      this.updateNumberText(numberValue), this.updateUnitText(numberValue, displayUnit), this.updateUnitTextVisibility(numberValue);
    }
    /**
     * Updates this component's displayed number text.
     * @param numberValue The numeric value to display.
     */
    updateNumberText(numberValue) {
      let numberText = this.props.formatter(numberValue);
      this.props.use360 !== !1 && parseFloat(numberText) === 0 && (numberText = this.props.formatter(360)), this.numberText.set(numberText);
    }
    /**
     * Updates this component's displayed unit text.
     * @param numberValue The numeric value to display.
     * @param displayUnit The unit type in which to display the value.
     */
    updateUnitText(numberValue, displayUnit) {
      _a5.unitTextCache[0] = "", _a5.unitTextCache[1] = "", this.unitFormatter(_a5.unitTextCache, displayUnit, numberValue), this.unitTextBig.set(_a5.unitTextCache[0]), this.unitTextSmall.set(_a5.unitTextCache[1]);
    }
    /**
     * Updates whether this component's unit text spans are visible.
     * @param numberValue The numeric value displayed by this component.
     */
    updateUnitTextVisibility(numberValue) {
      if (this.props.hideDegreeSymbolWhenNan === !0 && isNaN(numberValue)) {
        this.unitTextBigDisplay.set("none"), this.unitTextSmallDisplay.set("none");
        return;
      }
      this.unitTextBigDisplay.set(this.unitTextBig.get() === "" ? "none" : ""), this.unitTextSmallDisplay.set(this.unitTextSmall.get() === "" ? "none" : "");
    }
    /** @inheritdoc */
    render() {
      var _a13;
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("div", { class: (_a13 = this.props.class) != null ? _a13 : "", style: "white-space: nowrap;" }, /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("span", { class: "bearing-num" }, this.numberText), /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("span", { class: "bearing-unit", style: { display: this.unitTextBigDisplay } }, this.unitTextBig), /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("span", { class: "bearing-unit-small", style: { display: this.unitTextSmallDisplay } }, this.unitTextSmall));
    }
  }, __name(_a5, "_BearingDisplay"), _a5);
  _BearingDisplay.DEFAULT_UNIT_FORMATTER = (out, unit) => {
    out[0] = "\xB0", out[1] = unit.isMagnetic() ? "" : "T";
  };
  _BearingDisplay.unitTextCache = ["", ""];
  var _Input = class _Input extends GamepadUiComponent {
    constructor() {
      var _a13, _b;
      super(...arguments), this.uuid = import_msfs_sdk.UUID.GenerateUuid(), this.inputRef = this.gamepadUiComponentRef, this.model = this.props.model || import_msfs_sdk.Subject.create(import_msfs_sdk.SubscribableUtils.toSubscribable(this.props.value || "", !0).get()), this.internalInputManager = new InternalInputManager(InternalInputActions), this.dispatchFocusOutEvent = this._dispatchFocusOutEvent.bind(this), this.setValueFromOS = this._setValueFromOS.bind(this), this.onKeyDown = this._onKeyDown.bind(this), this.onKeyUp = this._onKeyUp.bind(this), this.onKeyPress = this._onKeyPress.bind(this), this.onInput = this._onInput.bind(this), this.align = this.props.align || "left", this.debounce = new import_msfs_sdk.DebounceTimer(), this.reloadLocalisation = this._reloadLocalisation.bind(this), this._isFocused = import_msfs_sdk.Subject.create(!1), this.isFocused = this._isFocused, this.focusSubscription = this._isFocused.sub((focus) => {
        focus ? this.onFocusIn() : this.onFocusOut();
      }), this.placeholderKey = import_msfs_sdk.SubscribableUtils.toSubscribable((_a13 = this.props.placeholder) != null ? _a13 : "", !0), this.placeholderShown = import_msfs_sdk.Subject.create(!0), this.placeholderTranslation = import_msfs_sdk.Subject.create(this.placeholderKey.get()), this.hidePlaceholderOnFocus = (_b = this.props.hidePlaceholderOnFocus) != null ? _b : !1, this.subs = [];
    }
    _reloadLocalisation() {
      this.placeholderTranslation.notify();
    }
    _onKeyDown(event) {
      var _a13, _b;
      (_b = (_a13 = this.props).onKeyDown) == null || _b.call(_a13, event);
    }
    _onKeyUp(event) {
      var _a13, _b;
      (_b = (_a13 = this.props).onKeyUp) == null || _b.call(_a13, event);
    }
    _onKeyPress(event) {
      var _a13, _b;
      let keyCode = event.keyCode || event.which;
      if ((_b = (_a13 = this.props).onKeyPress) == null || _b.call(_a13, event), !event.defaultPrevented && this.props.charFilter && !this.props.charFilter(String.fromCharCode(keyCode))) {
        event.preventDefault();
        return;
      }
    }
    _onInput() {
      var _a13;
      this.debounce.schedule(() => {
        let value2 = this.inputRef.instance.value;
        value2 !== this.model.get() && this.model.set(value2);
      }, (_a13 = this.props.debounceDuration) != null ? _a13 : 0);
    }
    onInputUpdated(value2) {
      var _a13, _b;
      this.inputRef.instance.value = value2, (_b = (_a13 = this.props).onInput) == null || _b.call(_a13, this.inputRef.instance), !this.hidePlaceholderOnFocus && value2.length === 0 && this.placeholderShown.set(!0);
    }
    onFocusIn() {
      var _a13, _b;
      Coherent.trigger("FOCUS_INPUT_FIELD", {
        // TODO Allow the following parameters to be customized via props
        title: "Title",
        description: "",
        default_text: "",
        is_numeric: this.props.type === "number",
        is_efb: !0
      }), Coherent.on("mousePressOutsideView", this.dispatchFocusOutEvent), Coherent.on("SetInputTextFromOS", this.setValueFromOS), this.focusOutActionDestructor = this.internalInputManager.addInputAction(
        InternalInputAction.BACK,
        () => (this.dispatchFocusOutEvent(), !0)
      ), this.validateInputActionDestructor = this.internalInputManager.addInputAction(
        InternalInputAction.TEXTBOX_VALID,
        () => {
          var _a22, _b2;
          return (_b2 = (_a22 = this.props).onValueValidated) == null || _b2.call(_a22, this.inputRef.instance.value), this.dispatchFocusOutEvent(), !0;
        }
      ), this.hidePlaceholderOnFocus && this.inputRef.instance.value.length === 0 && this.placeholderShown.set(!1), (_b = (_a13 = this.props).onFocusIn) == null || _b.call(_a13);
    }
    onFocusOut() {
      var _a13, _b, _c, _d;
      (_a13 = this.focusOutActionDestructor) == null || _a13.call(this), (_b = this.validateInputActionDestructor) == null || _b.call(this), Coherent.trigger("UNFOCUS_INPUT_FIELD", this.uuid), Coherent.off("mousePressOutsideView", this.dispatchFocusOutEvent), Coherent.off("SetInputTextFromOS", this.setValueFromOS), this.hidePlaceholderOnFocus && this.inputRef.instance.value.length === 0 && this.placeholderShown.set(!0), (_d = (_c = this.props).onFocusOut) == null || _d.call(_c);
    }
    value() {
      return this.model.get();
    }
    clearInput() {
      this.model.set("");
    }
    focus() {
      let inputInstance = this.inputRef.getOrDefault();
      inputInstance !== null && inputInstance.focus();
    }
    blur() {
      let inputInstance = this.inputRef.getOrDefault();
      inputInstance !== null && inputInstance.blur();
    }
    _dispatchFocusOutEvent() {
      let inputInstance = this.inputRef.getOrDefault();
      inputInstance !== null && (inputInstance.blur(), inputInstance.dispatchEvent(new InputEvent("focusout")));
    }
    _setValueFromOS(text) {
      var _a13, _b;
      let inputInstance = this.inputRef.getOrDefault();
      inputInstance !== null && (inputInstance.value = text, inputInstance.dispatchEvent(new InputEvent("change")), inputInstance.dispatchEvent(new InputEvent("input")), inputInstance.dispatchEvent(new InputEvent("submit")), (_b = (_a13 = this.props).onValueValidated) == null || _b.call(_a13, text), this.dispatchFocusOutEvent());
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        "input",
        {
          id: this.uuid,
          ref: this.inputRef,
          type: this.props.type,
          class: {
            [`align-${this.align}`]: this.align !== "left"
          },
          placeholder: import_msfs_sdk.MappedSubject.create(
            ([placeholderShown, placeholderKey]) => placeholderShown ? Utils.Translate(placeholderKey) : "",
            this.placeholderShown,
            this.placeholderKey
          ),
          disabled: this.props.disabled,
          value: import_msfs_sdk.SubscribableUtils.toSubscribable(this.props.model || this.props.value || "", !0).get()
        }
      );
    }
    onAfterRender(node) {
      super.onAfterRender(node), this.subs.push(
        this.model.sub((value2) => {
          this.onInputUpdated(value2);
        }, !0),
        this.placeholderKey.sub((key) => {
          this.placeholderTranslation.set(key);
        }, !0)
      ), this.inputRef.instance.addEventListener("focus", () => this._isFocused.set(!0)), this.inputRef.instance.addEventListener("focusout", () => this._isFocused.set(!1)), this.inputRef.instance.addEventListener("input", this.onInput), this.inputRef.instance.addEventListener("keydown", this.onKeyDown), this.inputRef.instance.addEventListener("keyup", this.onKeyUp), this.inputRef.instance.addEventListener("keypress", this.onKeyPress), Coherent.on("RELOAD_LOCALISATION", this.reloadLocalisation), this.props.focusOnInit && this.focus();
    }
    destroy() {
      var _a13;
      this.subs.forEach((s) => s.destroy()), this.focusSubscription.destroy(), (_a13 = this.focusOutActionDestructor) == null || _a13.call(this), this._isFocused.get() && (Coherent.trigger("UNFOCUS_INPUT_FIELD", this.uuid), Coherent.off("mousePressOutsideView", this.dispatchFocusOutEvent), Coherent.off("SetInputTextFromOS", this.setValueFromOS)), this.inputRef.instance.removeEventListener("keydown", this.onKeyDown), this.inputRef.instance.removeEventListener("keyup", this.onKeyUp), this.inputRef.instance.removeEventListener("keypress", this.onKeyPress), this.inputRef.instance.removeEventListener("input", this.onInput), Coherent.off("RELOAD_LOCALISATION", this.reloadLocalisation), super.destroy();
    }
  };
  __name(_Input, "Input");
  var Input = _Input, addIconPath = "coui://html_ui/efb_ui/efb_os/Assets/icons/NoMargin/Close.svg", _TextBox = class _TextBox extends GamepadUiComponent {
    constructor() {
      var _a13, _b;
      super(...arguments), this.subscriptions = [], this.inputRef = import_msfs_sdk.FSComponent.createRef(), this.model = this.props.model || import_msfs_sdk.Subject.create(import_msfs_sdk.SubscribableUtils.toSubscribable(this.props.value || "", !0).get()), this.hideDeleteTextButton = import_msfs_sdk.Subject.create(!0), this.onDelete = this._onDelete.bind(this), this.onmousedown = (e) => {
        e.preventDefault(), this.inputRef.instance.isFocused.get() || this.inputRef.instance.focus();
      }, this.prefix = import_msfs_sdk.SubscribableUtils.toSubscribable(
        this.props.prefix || "",
        !0
      ), this.suffix = import_msfs_sdk.SubscribableUtils.toSubscribable(
        this.props.suffix || "",
        !0
      ), this.showPrefix = import_msfs_sdk.SubscribableUtils.toSubscribable((_a13 = this.props.showPrefix) != null ? _a13 : !0, !0), this.showSuffix = import_msfs_sdk.SubscribableUtils.toSubscribable((_b = this.props.showSuffix) != null ? _b : !0, !0), this.prefixRef = import_msfs_sdk.FSComponent.createRef(), this.suffixRef = import_msfs_sdk.FSComponent.createRef(), this.showPrefixOrSuffixMapFunction = ([value2, show]) => !show || value2.toString().length === 0;
    }
    _onDelete(event) {
      var _a13, _b;
      event.preventDefault(), this.hideDeleteTextButton.set(!0), this.inputRef.instance.clearInput(), (_b = (_a13 = this.props).onDelete) == null || _b.call(_a13), this.props.focusOnClear && this.inputRef.instance.focus();
    }
    onInput(input) {
      var _a13, _b;
      (_b = (_a13 = this.props).onInput) == null || _b.call(_a13, input), this.props.showDeleteIcon && this.hideDeleteTextButton.set(input.value.trim().length === 0);
    }
    onFocusIn() {
      var _a13, _b;
      (_b = (_a13 = this.props).onFocusIn) == null || _b.call(_a13), this.gamepadUiComponentRef.instance.classList.add("textbox--focused");
    }
    onFocusOut() {
      var _a13, _b;
      (_b = (_a13 = this.props).onFocusOut) == null || _b.call(_a13), this.gamepadUiComponentRef.instance.classList.remove("textbox--focused");
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("div", { ref: this.gamepadUiComponentRef, class: "textbox" }, /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("div", { class: "disabled-layer" }), /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        "div",
        {
          ref: this.prefixRef,
          class: {
            prefix: !0,
            "prefix--hidden": import_msfs_sdk.MappedSubject.create(this.prefix, this.showPrefix).map(
              this.showPrefixOrSuffixMapFunction
            )
          }
        }
      ), /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        Input,
        {
          ref: this.inputRef,
          type: "text",
          align: this.props.align,
          model: this.model,
          placeholder: this.props.placeholder,
          disabled: this.props.disabled,
          hidePlaceholderOnFocus: this.props.hidePlaceholderOnFocus,
          focusOnInit: this.props.focusOnInit,
          onFocusIn: this.onFocusIn.bind(this),
          onFocusOut: this.onFocusOut.bind(this),
          onInput: this.onInput.bind(this),
          onValueValidated: this.props.onValueValidated,
          debounceDuration: this.props.debounceDuration,
          onKeyDown: this.props.onKeyDown,
          onKeyUp: this.props.onKeyUp,
          onKeyPress: this.props.onKeyPress,
          charFilter: this.props.charFilter
        }
      ), /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        "div",
        {
          ref: this.suffixRef,
          class: {
            suffix: !0,
            "suffix--hidden": import_msfs_sdk.MappedSubject.create(this.suffix, this.showSuffix).map(
              this.showPrefixOrSuffixMapFunction
            )
          }
        }
      ), this.props.showDeleteIcon && /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        IconButton,
        {
          class: mergeClassProp("delete-text-button", { hide: this.hideDeleteTextButton }),
          iconPath: addIconPath,
          callback: this.onDelete
        }
      ));
    }
    onAfterRender(node) {
      super.onAfterRender(node);
      let prefixSuffixCb = /* @__PURE__ */ __name((reference) => {
        let previousNode = null;
        return (value2) => {
          if (previousNode) {
            import_msfs_sdk.FSComponent.shallowDestroy(previousNode);
            let instance = previousNode.instance;
            instance && instance instanceof import_msfs_sdk.DisplayComponent && instance.destroy(), previousNode = null;
          }
          typeof value2 == "string" ? reference.instance.innerText = value2 : typeof value2 == "object" && isVNode(value2) ? (previousNode = value2, reference.instance.innerHTML = "", import_msfs_sdk.FSComponent.render(value2, reference.instance)) : reference.instance.innerText = value2;
        };
      }, "prefixSuffixCb");
      this.subscriptions.push(
        this.prefix.sub(prefixSuffixCb(this.prefixRef), !0),
        this.suffix.sub(prefixSuffixCb(this.suffixRef), !0)
      ), this.gamepadUiComponentRef.instance.addEventListener("mousedown", this.onmousedown);
    }
    destroy() {
      this.gamepadUiComponentRef.instance.removeEventListener("mousedown", this.onmousedown), this.subscriptions.forEach((s) => s.destroy()), super.destroy();
    }
  };
  __name(_TextBox, "TextBox");
  var TextBox = _TextBox, _a6, _UnitBox = (_a6 = class extends GamepadUiComponent {
    constructor() {
      var _a13, _b;
      super(...arguments), this.valueNumber = this.props.value, this.unit = import_msfs_sdk.SubscribableUtils.toSubscribable((_a13 = this.props.unit) != null ? _a13 : null, !0), this.showUnitSuffix = import_msfs_sdk.SubscribableUtils.toSubscribable((_b = this.props.showSuffix) != null ? _b : !0, !0), this.textValue = import_msfs_sdk.Subject.create("0"), this.formattedTextValue = import_msfs_sdk.Subject.create("0"), this.subs = [], this.canUpdateDisplay = !0, this.suffixSmall = import_msfs_sdk.Subject.create(""), this.suffixBig = import_msfs_sdk.Subject.create("");
    }
    static createDefaultUnitTextMap() {
      let originalMap = UnitFormatter.getUnitTextMap(), map = {};
      for (let family in originalMap) {
        let nameMap = map[family] = {}, originalNameMap = originalMap[family];
        for (let name in originalNameMap) {
          let text = nameMap[name] = ["", ""], originalText = originalNameMap[name];
          originalText[0].startsWith("\xB0") ? (text[0] = "\xB0", text[1] = originalText.substring(1)) : text[1] = originalText;
        }
      }
      return map;
    }
    setValue(value2, displayUnit) {
      var _a13;
      (!displayUnit || !value2.unit.canConvert(displayUnit)) && (displayUnit = value2.unit);
      let numberValue = value2.asUnit(displayUnit);
      if (this.props.min && numberValue < this.props.min.asUnit(displayUnit) && (numberValue = this.props.min.asUnit(displayUnit)), this.props.max && numberValue > this.props.max.asUnit(displayUnit) && (numberValue = this.props.max.asUnit(displayUnit)), numberValue >= 9999999) {
        this.textValue.set("9999999");
        return;
      }
      let numberText = import_msfs_sdk.NumberFormatter.create(__spreadValues({
        nanString: "0"
      }, (_a13 = this.props.numberFormatterOptions) != null ? _a13 : {}))(numberValue);
      if (numberText.includes(".")) {
        let dotPos = numberText.indexOf(".");
        this.textValue.set(numberText.substring(0, dotPos + 3));
      } else
        this.textValue.set(this.textValue.get().includes(".") ? `${numberText}.` : numberText);
      let unitTexts = _a6.DEFAULT_UNIT_FORMATTER(displayUnit);
      if (unitTexts === null) {
        this.suffixSmall.set(""), this.suffixBig.set("");
        return;
      }
      this.suffixSmall.set(unitTexts[0]), this.suffixBig.set(unitTexts[1]);
    }
    updateDisplay() {
      var _a13, _b;
      (_b = (_a13 = this.props).onFocusOut) == null || _b.call(_a13), this.canUpdateDisplay && this.formattedTextValue.set(this.textValue.get());
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
        "div",
        {
          ref: this.gamepadUiComponentRef,
          class: { unitbox: !0, "unitbox--disabled": this.props.disabled || !1 }
        },
        /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(
          TextBox,
          {
            align: "right",
            showDeleteIcon: this.props.showDeleteIcon || !1,
            customDeleteIcon: this.props.customDeleteIcon,
            focusOnClear: this.props.focusOnClear,
            onDelete: this.props.onDelete,
            model: this.formattedTextValue,
            placeholder: this.props.placeholder,
            hidePlaceholderOnFocus: this.props.hidePlaceholderOnFocus,
            disabled: this.props.disabled,
            focusOnInit: this.props.focusOnInit,
            onFocusIn: this.props.onFocusIn,
            onFocusOut: this.updateDisplay.bind(this),
            onInput: this.props.onInput,
            onKeyPress: this.props.onKeyPress,
            charFilter: /* @__PURE__ */ __name((char) => char >= "0" && char <= "9" || [",", ".", "-"].includes(char), "charFilter"),
            suffix: /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent(import_msfs_sdk.FSComponent.Fragment, null, /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("span", null, this.suffixSmall), /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("span", null, this.suffixBig)),
            showSuffix: this.showUnitSuffix
          }
        )
      );
    }
    onAfterRender(node) {
      super.onAfterRender(node), this.subs.push(
        this.formattedTextValue.sub((value2) => {
          value2 = value2.replace(",", ".").replace(/\.+$/, "");
          let displayUnit = this.unit.get();
          (!displayUnit || !this.valueNumber.get().unit.canConvert(displayUnit)) && (displayUnit = this.valueNumber.get().unit);
          let unitValue = displayUnit.convertTo(Number(value2), this.valueNumber.get().unit);
          this.canUpdateDisplay = !1, this.valueNumber.set(unitValue), this.canUpdateDisplay = !0;
        }),
        this.valueNumber.sub((value2) => {
          this.setValue(value2, this.unit.get()), this.updateDisplay();
        }, !0),
        this.unit.sub((unit) => {
          this.setValue(this.valueNumber.get(), unit), this.updateDisplay();
        }, !0)
      );
    }
    destroy() {
      this.subs.forEach((s) => s.destroy()), super.destroy();
    }
  }, __name(_a6, "_UnitBox"), _a6);
  _UnitBox.DEFAULT_UNIT_TEXT_MAP = _UnitBox.createDefaultUnitTextMap();
  _UnitBox.DEFAULT_UNIT_FORMATTER = (unit) => {
    var _a13;
    let text = (_a13 = _UnitBox.DEFAULT_UNIT_TEXT_MAP[unit.family]) == null ? void 0 : _a13[unit.name];
    return text || null;
  };
  var MapShim = function() {
    if (typeof Map != "undefined")
      return Map;
    function getIndex(arr, key) {
      var result = -1;
      return arr.some(function(entry, index2) {
        return entry[0] === key ? (result = index2, !0) : !1;
      }), result;
    }
    return __name(getIndex, "getIndex"), /** @class */
    function() {
      function class_1() {
        this.__entries__ = [];
      }
      return __name(class_1, "class_1"), Object.defineProperty(class_1.prototype, "size", {
        /**
         * @returns {boolean}
         */
        get: /* @__PURE__ */ __name(function() {
          return this.__entries__.length;
        }, "get"),
        enumerable: !0,
        configurable: !0
      }), class_1.prototype.get = function(key) {
        var index2 = getIndex(this.__entries__, key), entry = this.__entries__[index2];
        return entry && entry[1];
      }, class_1.prototype.set = function(key, value2) {
        var index2 = getIndex(this.__entries__, key);
        ~index2 ? this.__entries__[index2][1] = value2 : this.__entries__.push([key, value2]);
      }, class_1.prototype.delete = function(key) {
        var entries = this.__entries__, index2 = getIndex(entries, key);
        ~index2 && entries.splice(index2, 1);
      }, class_1.prototype.has = function(key) {
        return !!~getIndex(this.__entries__, key);
      }, class_1.prototype.clear = function() {
        this.__entries__.splice(0);
      }, class_1.prototype.forEach = function(callback, ctx) {
        ctx === void 0 && (ctx = null);
        for (var _i = 0, _a13 = this.__entries__; _i < _a13.length; _i++) {
          var entry = _a13[_i];
          callback.call(ctx, entry[1], entry[0]);
        }
      }, class_1;
    }();
  }(), isBrowser = typeof window != "undefined" && typeof document != "undefined" && window.document === document, global$1 = function() {
    return typeof global != "undefined" && global.Math === Math ? global : typeof self != "undefined" && self.Math === Math ? self : typeof window != "undefined" && window.Math === Math ? window : Function("return this")();
  }(), requestAnimationFrame$1 = function() {
    return typeof requestAnimationFrame == "function" ? requestAnimationFrame.bind(global$1) : function(callback) {
      return setTimeout(function() {
        return callback(Date.now());
      }, 1e3 / 60);
    };
  }(), trailingTimeout = 2;
  function throttle(callback, delay) {
    var leadingCall = !1, trailingCall = !1, lastCallTime = 0;
    function resolvePending() {
      leadingCall && (leadingCall = !1, callback()), trailingCall && proxy();
    }
    __name(resolvePending, "resolvePending");
    function timeoutCallback() {
      requestAnimationFrame$1(resolvePending);
    }
    __name(timeoutCallback, "timeoutCallback");
    function proxy() {
      var timeStamp = Date.now();
      if (leadingCall) {
        if (timeStamp - lastCallTime < trailingTimeout)
          return;
        trailingCall = !0;
      } else
        leadingCall = !0, trailingCall = !1, setTimeout(timeoutCallback, delay);
      lastCallTime = timeStamp;
    }
    return __name(proxy, "proxy"), proxy;
  }
  __name(throttle, "throttle");
  var REFRESH_DELAY = 20, transitionKeys = ["top", "right", "bottom", "left", "width", "height", "size", "weight"], mutationObserverSupported = typeof MutationObserver != "undefined", ResizeObserverController = (
    /** @class */
    function() {
      function ResizeObserverController2() {
        this.connected_ = !1, this.mutationEventsAdded_ = !1, this.mutationsObserver_ = null, this.observers_ = [], this.onTransitionEnd_ = this.onTransitionEnd_.bind(this), this.refresh = throttle(this.refresh.bind(this), REFRESH_DELAY);
      }
      return __name(ResizeObserverController2, "ResizeObserverController2"), ResizeObserverController2.prototype.addObserver = function(observer) {
        ~this.observers_.indexOf(observer) || this.observers_.push(observer), this.connected_ || this.connect_();
      }, ResizeObserverController2.prototype.removeObserver = function(observer) {
        var observers2 = this.observers_, index2 = observers2.indexOf(observer);
        ~index2 && observers2.splice(index2, 1), !observers2.length && this.connected_ && this.disconnect_();
      }, ResizeObserverController2.prototype.refresh = function() {
        var changesDetected = this.updateObservers_();
        changesDetected && this.refresh();
      }, ResizeObserverController2.prototype.updateObservers_ = function() {
        var activeObservers = this.observers_.filter(function(observer) {
          return observer.gatherActive(), observer.hasActive();
        });
        return activeObservers.forEach(function(observer) {
          return observer.broadcastActive();
        }), activeObservers.length > 0;
      }, ResizeObserverController2.prototype.connect_ = function() {
        !isBrowser || this.connected_ || (document.addEventListener("transitionend", this.onTransitionEnd_), window.addEventListener("resize", this.refresh), mutationObserverSupported ? (this.mutationsObserver_ = new MutationObserver(this.refresh), this.mutationsObserver_.observe(document, {
          attributes: !0,
          childList: !0,
          characterData: !0,
          subtree: !0
        })) : (document.addEventListener("DOMSubtreeModified", this.refresh), this.mutationEventsAdded_ = !0), this.connected_ = !0);
      }, ResizeObserverController2.prototype.disconnect_ = function() {
        !isBrowser || !this.connected_ || (document.removeEventListener("transitionend", this.onTransitionEnd_), window.removeEventListener("resize", this.refresh), this.mutationsObserver_ && this.mutationsObserver_.disconnect(), this.mutationEventsAdded_ && document.removeEventListener("DOMSubtreeModified", this.refresh), this.mutationsObserver_ = null, this.mutationEventsAdded_ = !1, this.connected_ = !1);
      }, ResizeObserverController2.prototype.onTransitionEnd_ = function(_a13) {
        var _b = _a13.propertyName, propertyName = _b === void 0 ? "" : _b, isReflowProperty = transitionKeys.some(function(key) {
          return !!~propertyName.indexOf(key);
        });
        isReflowProperty && this.refresh();
      }, ResizeObserverController2.getInstance = function() {
        return this.instance_ || (this.instance_ = new ResizeObserverController2()), this.instance_;
      }, ResizeObserverController2.instance_ = null, ResizeObserverController2;
    }()
  ), defineConfigurable = /* @__PURE__ */ __name(function(target, props) {
    for (var _i = 0, _a13 = Object.keys(props); _i < _a13.length; _i++) {
      var key = _a13[_i];
      Object.defineProperty(target, key, {
        value: props[key],
        enumerable: !1,
        writable: !1,
        configurable: !0
      });
    }
    return target;
  }, "defineConfigurable"), getWindowOf = /* @__PURE__ */ __name(function(target) {
    var ownerGlobal = target && target.ownerDocument && target.ownerDocument.defaultView;
    return ownerGlobal || global$1;
  }, "getWindowOf"), emptyRect = createRectInit(0, 0, 0, 0);
  function toFloat(value2) {
    return parseFloat(value2) || 0;
  }
  __name(toFloat, "toFloat");
  function getBordersSize(styles) {
    for (var positions = [], _i = 1; _i < arguments.length; _i++)
      positions[_i - 1] = arguments[_i];
    return positions.reduce(function(size, position) {
      var value2 = styles["border-" + position + "-width"];
      return size + toFloat(value2);
    }, 0);
  }
  __name(getBordersSize, "getBordersSize");
  function getPaddings(styles) {
    for (var positions = ["top", "right", "bottom", "left"], paddings = {}, _i = 0, positions_1 = positions; _i < positions_1.length; _i++) {
      var position = positions_1[_i], value2 = styles["padding-" + position];
      paddings[position] = toFloat(value2);
    }
    return paddings;
  }
  __name(getPaddings, "getPaddings");
  function getSVGContentRect(target) {
    var bbox = target.getBBox();
    return createRectInit(0, 0, bbox.width, bbox.height);
  }
  __name(getSVGContentRect, "getSVGContentRect");
  function getHTMLElementContentRect(target) {
    var clientWidth = target.clientWidth, clientHeight = target.clientHeight;
    if (!clientWidth && !clientHeight)
      return emptyRect;
    var styles = getWindowOf(target).getComputedStyle(target), paddings = getPaddings(styles), horizPad = paddings.left + paddings.right, vertPad = paddings.top + paddings.bottom, width = toFloat(styles.width), height = toFloat(styles.height);
    if (styles.boxSizing === "border-box" && (Math.round(width + horizPad) !== clientWidth && (width -= getBordersSize(styles, "left", "right") + horizPad), Math.round(height + vertPad) !== clientHeight && (height -= getBordersSize(styles, "top", "bottom") + vertPad)), !isDocumentElement(target)) {
      var vertScrollbar = Math.round(width + horizPad) - clientWidth, horizScrollbar = Math.round(height + vertPad) - clientHeight;
      Math.abs(vertScrollbar) !== 1 && (width -= vertScrollbar), Math.abs(horizScrollbar) !== 1 && (height -= horizScrollbar);
    }
    return createRectInit(paddings.left, paddings.top, width, height);
  }
  __name(getHTMLElementContentRect, "getHTMLElementContentRect");
  var isSVGGraphicsElement = /* @__PURE__ */ function() {
    return typeof SVGGraphicsElement != "undefined" ? function(target) {
      return target instanceof getWindowOf(target).SVGGraphicsElement;
    } : function(target) {
      return target instanceof getWindowOf(target).SVGElement && typeof target.getBBox == "function";
    };
  }();
  function isDocumentElement(target) {
    return target === getWindowOf(target).document.documentElement;
  }
  __name(isDocumentElement, "isDocumentElement");
  function getContentRect(target) {
    return isBrowser ? isSVGGraphicsElement(target) ? getSVGContentRect(target) : getHTMLElementContentRect(target) : emptyRect;
  }
  __name(getContentRect, "getContentRect");
  function createReadOnlyRect(_a13) {
    var x = _a13.x, y = _a13.y, width = _a13.width, height = _a13.height, Constr = typeof DOMRectReadOnly != "undefined" ? DOMRectReadOnly : Object, rect = Object.create(Constr.prototype);
    return defineConfigurable(rect, {
      x,
      y,
      width,
      height,
      top: y,
      right: x + width,
      bottom: height + y,
      left: x
    }), rect;
  }
  __name(createReadOnlyRect, "createReadOnlyRect");
  function createRectInit(x, y, width, height) {
    return { x, y, width, height };
  }
  __name(createRectInit, "createRectInit");
  var ResizeObservation = (
    /** @class */
    function() {
      function ResizeObservation2(target) {
        this.broadcastWidth = 0, this.broadcastHeight = 0, this.contentRect_ = createRectInit(0, 0, 0, 0), this.target = target;
      }
      return __name(ResizeObservation2, "ResizeObservation2"), ResizeObservation2.prototype.isActive = function() {
        var rect = getContentRect(this.target);
        return this.contentRect_ = rect, rect.width !== this.broadcastWidth || rect.height !== this.broadcastHeight;
      }, ResizeObservation2.prototype.broadcastRect = function() {
        var rect = this.contentRect_;
        return this.broadcastWidth = rect.width, this.broadcastHeight = rect.height, rect;
      }, ResizeObservation2;
    }()
  ), ResizeObserverEntry = (
    /** @class */
    /* @__PURE__ */ function() {
      function ResizeObserverEntry2(target, rectInit) {
        var contentRect = createReadOnlyRect(rectInit);
        defineConfigurable(this, { target, contentRect });
      }
      return __name(ResizeObserverEntry2, "ResizeObserverEntry2"), ResizeObserverEntry2;
    }()
  ), ResizeObserverSPI = (
    /** @class */
    function() {
      function ResizeObserverSPI2(callback, controller, callbackCtx) {
        if (this.activeObservations_ = [], this.observations_ = new MapShim(), typeof callback != "function")
          throw new TypeError("The callback provided as parameter 1 is not a function.");
        this.callback_ = callback, this.controller_ = controller, this.callbackCtx_ = callbackCtx;
      }
      return __name(ResizeObserverSPI2, "ResizeObserverSPI2"), ResizeObserverSPI2.prototype.observe = function(target) {
        if (!arguments.length)
          throw new TypeError("1 argument required, but only 0 present.");
        if (!(typeof Element == "undefined" || !(Element instanceof Object))) {
          if (!(target instanceof getWindowOf(target).Element))
            throw new TypeError('parameter 1 is not of type "Element".');
          var observations = this.observations_;
          observations.has(target) || (observations.set(target, new ResizeObservation(target)), this.controller_.addObserver(this), this.controller_.refresh());
        }
      }, ResizeObserverSPI2.prototype.unobserve = function(target) {
        if (!arguments.length)
          throw new TypeError("1 argument required, but only 0 present.");
        if (!(typeof Element == "undefined" || !(Element instanceof Object))) {
          if (!(target instanceof getWindowOf(target).Element))
            throw new TypeError('parameter 1 is not of type "Element".');
          var observations = this.observations_;
          observations.has(target) && (observations.delete(target), observations.size || this.controller_.removeObserver(this));
        }
      }, ResizeObserverSPI2.prototype.disconnect = function() {
        this.clearActive(), this.observations_.clear(), this.controller_.removeObserver(this);
      }, ResizeObserverSPI2.prototype.gatherActive = function() {
        var _this = this;
        this.clearActive(), this.observations_.forEach(function(observation) {
          observation.isActive() && _this.activeObservations_.push(observation);
        });
      }, ResizeObserverSPI2.prototype.broadcastActive = function() {
        if (this.hasActive()) {
          var ctx = this.callbackCtx_, entries = this.activeObservations_.map(function(observation) {
            return new ResizeObserverEntry(observation.target, observation.broadcastRect());
          });
          this.callback_.call(ctx, entries, ctx), this.clearActive();
        }
      }, ResizeObserverSPI2.prototype.clearActive = function() {
        this.activeObservations_.splice(0);
      }, ResizeObserverSPI2.prototype.hasActive = function() {
        return this.activeObservations_.length > 0;
      }, ResizeObserverSPI2;
    }()
  ), observers = typeof WeakMap != "undefined" ? /* @__PURE__ */ new WeakMap() : new MapShim(), ResizeObserver = (
    /** @class */
    /* @__PURE__ */ function() {
      function ResizeObserver2(callback) {
        if (!(this instanceof ResizeObserver2))
          throw new TypeError("Cannot call a class as a function.");
        if (!arguments.length)
          throw new TypeError("1 argument required, but only 0 present.");
        var controller = ResizeObserverController.getInstance(), observer = new ResizeObserverSPI(callback, controller, this);
        observers.set(this, observer);
      }
      return __name(ResizeObserver2, "ResizeObserver2"), ResizeObserver2;
    }()
  );
  [
    "observe",
    "unobserve",
    "disconnect"
  ].forEach(function(method) {
    ResizeObserver.prototype[method] = function() {
      var _a13;
      return (_a13 = observers.get(this))[method].apply(_a13, arguments);
    };
  });
  var index = function() {
    return typeof global$1.ResizeObserver != "undefined" ? global$1.ResizeObserver : ResizeObserver;
  }();
  var _a7, _NumberUnitDisplay = (_a7 = class extends import_msfs_sdk.AbstractNumberUnitDisplay {
    constructor() {
      var _a13, _b;
      super(...arguments), this.formatter = (_a13 = this.props.formatter) != null ? _a13 : import_msfs_sdk.NumberFormatter.create({
        // TODO Properly format the time
        precision: 0.01,
        maxDigits: 5,
        forceDecimalZeroes: !1,
        nanString: "0"
      }), this.unitFormatter = (_b = this.props.unitFormatter) != null ? _b : _a7.DEFAULT_UNIT_FORMATTER, this.unitTextBigDisplay = import_msfs_sdk.Subject.create(""), this.unitTextSmallDisplay = import_msfs_sdk.Subject.create(""), this.numberText = import_msfs_sdk.Subject.create(""), this.unitTextBig = import_msfs_sdk.Subject.create(""), this.unitTextSmall = import_msfs_sdk.Subject.create("");
    }
    /** @inheritdoc */
    onValueChanged(value2) {
      this.updateDisplay(value2, this.displayUnit.get());
    }
    /** @inheritdoc */
    onDisplayUnitChanged(displayUnit) {
      this.updateDisplay(this.value.get(), displayUnit);
    }
    /**
     * Updates this component's displayed number and unit text.
     * @param value The value to display.
     * @param displayUnit The unit type in which to display the value, or `null` if the value should be displayed in its
     * native unit type.
     */
    updateDisplay(value2, displayUnit) {
      (!displayUnit || !value2.unit.canConvert(displayUnit)) && (displayUnit = value2.unit);
      let numberValue = value2.asUnit(displayUnit), numberText = this.formatter(numberValue);
      this.numberText.set(numberText), _a7.unitTextCache[0] = "", _a7.unitTextCache[1] = "", this.unitFormatter(_a7.unitTextCache, displayUnit, numberValue), this.unitTextBig.set(_a7.unitTextCache[0]), this.unitTextSmall.set(_a7.unitTextCache[1]), this.updateUnitTextVisibility(
        numberValue,
        _a7.unitTextCache[0],
        _a7.unitTextCache[1]
      );
    }
    /**
     * Updates whether this component's unit text spans are visible.
     * @param numberValue The numeric value displayed by this component.
     * @param unitTextBig The text to display in the big text span.
     * @param unitTextSmall The text to display in the small text span.
     */
    updateUnitTextVisibility(numberValue, unitTextBig, unitTextSmall) {
      if (this.props.hideUnitWhenNaN === !0 && isNaN(numberValue)) {
        this.unitTextBigDisplay.set("none"), this.unitTextSmallDisplay.set("none");
        return;
      }
      this.unitTextBigDisplay.set(unitTextBig === "" ? "none" : ""), this.unitTextSmallDisplay.set(unitTextSmall === "" ? "none" : "");
    }
    /**
     * Creates the default mapping from unit to displayed text.
     * @returns The default mapping from unit to displayed text.
     */
    static createDefaultUnitTextMap() {
      let originalMap = UnitFormatter.getUnitTextMap(), map = {};
      for (let family in originalMap) {
        let nameMap = map[family] = {}, originalNameMap = originalMap[family];
        for (let name in originalNameMap) {
          let text = nameMap[name] = ["", ""], originalText = originalNameMap[name];
          originalText[0] === "\xB0" ? (text[0] = "\xB0", text[1] = originalText.substring(1)) : text[1] = originalText;
        }
      }
      return map;
    }
    render() {
      var _a13;
      return /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("div", { class: (_a13 = this.props.class) != null ? _a13 : "", style: "white-space: nowrap;" }, /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("span", { class: "numberunit-num" }, this.numberText), /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("span", { class: "numberunit-unit-big", style: { display: this.unitTextBigDisplay } }, this.unitTextBig), /* @__PURE__ */ import_msfs_sdk.FSComponent.buildComponent("span", { class: "numberunit-unit-small", style: { display: this.unitTextSmallDisplay } }, this.unitTextSmall));
    }
  }, __name(_a7, "_NumberUnitDisplay"), _a7);
  _NumberUnitDisplay.DEFAULT_UNIT_TEXT_MAP = _NumberUnitDisplay.createDefaultUnitTextMap();
  _NumberUnitDisplay.DEFAULT_UNIT_FORMATTER = (out, unit) => {
    var _a13;
    let text = (_a13 = _NumberUnitDisplay.DEFAULT_UNIT_TEXT_MAP[unit.family]) == null ? void 0 : _a13[unit.name];
    text && (out[0] = text[0], out[1] = text[1]);
  };
  _NumberUnitDisplay.unitTextCache = ["", ""];
  var _a8, _FacilitySearchUtils = (_a8 = class {
    constructor(bus) {
      this.facilityLoader = null, this.position = new import_msfs_sdk.GeoPoint(0, 0), bus.getSubscriber().on("gps-position").handle((pos) => {
        this.position.set(pos.lat, pos.long);
      }), this.facilityLoader = new import_msfs_sdk.FacilityLoader(import_msfs_sdk.FacilityRepository.getRepository(bus));
    }
    static getSearchUtils(bus) {
      var _a13;
      return (_a13 = _a8.INSTANCE) != null ? _a13 : _a8.INSTANCE = new _a8(bus);
    }
    orderByIdentsAndDistance(a, b) {
      let aIdent = a.icaoStruct.ident.trim(), bIdent = b.icaoStruct.ident.trim();
      if (aIdent === bIdent) {
        let aDist = this.position.distance(a.lat, a.lon), bDist = this.position.distance(b.lat, b.lon);
        return aDist - bDist;
      } else
        return aIdent.localeCompare(bIdent);
    }
    /**
     * Loads facilities based on an ident to search for, a search type and whether to exclude terminal facilities
     * @param ident The ident to search for
     * @param facilitySearchType The search type. Defaults to {@link FacilitySearchType.All}
     * @param excludeTerminalFacilities Whether to exclude terminal facilities. Defaults to `true`.
     * @returns a readonly array of facilities
     */
    async loadFacilities(ident, facilitySearchType = import_msfs_sdk.FacilitySearchType.All, excludeTerminalFacilities = !0) {
      if (this.facilityLoader === null)
        return Promise.resolve([]);
      let icaos = await this.facilityLoader.searchByIdentWithIcaoStructs(facilitySearchType, ident, 15), facilities = (await this.facilityLoader.getFacilities(icaos)).filter(
        (fac) => fac !== null && (!excludeTerminalFacilities || fac.icaoStruct.airport.length === 0)
      );
      return facilities.sort((a, b) => this.orderByIdentsAndDistance(a, b)), facilities;
    }
  }, __name(_a8, "_FacilitySearchUtils"), _a8);
  _FacilitySearchUtils.INSTANCE = null;
  var _a9, _SearchFacilityHistoryManager = (_a9 = class {
    constructor() {
      this.MAX_ITEMS_STORED = 5, this.storedICAOs = import_msfs_sdk.ArraySubject.create(), this.loadICAOsFromStorage();
    }
    /**
     * Retrieves all the stored recent searches
     */
    loadICAOsFromStorage() {
      let arrayICAOs = [], stringICAOs = import_msfs_sdk.DataStore.get(_a9.DATASTORE_KEY);
      if (stringICAOs === void 0 || typeof stringICAOs != "string") {
        this.storedICAOs.set(arrayICAOs);
        return;
      }
      try {
        arrayICAOs = JSON.parse(stringICAOs);
      } catch (e) {
        console.error("JSON failed, impossible to parse : ", stringICAOs);
      }
      this.storedICAOs.set(arrayICAOs);
    }
    saveICAOsToStorage() {
      let stringICAOs = JSON.stringify(this.storedICAOs.getArray());
      import_msfs_sdk.DataStore.set(_a9.DATASTORE_KEY, stringICAOs);
    }
    mostRecentSearch(icao) {
      let foundIndex = this.storedICAOs.getArray().findIndex((storedIcao) => storedIcao === icao);
      for (foundIndex !== -1 && this.storedICAOs.removeAt(foundIndex), this.storedICAOs.insert(icao, 0); this.storedICAOs.length > this.MAX_ITEMS_STORED; )
        this.storedICAOs.removeAt(this.MAX_ITEMS_STORED);
      this.saveICAOsToStorage();
    }
    /**
     * Retrieve the search facility history as an array
     * @param input the input of the search
     * @param max_items the maximum number of items returned
     * @returns the recent searches as an array of icaos
     */
    getStoredICAOs(input, max_items = this.MAX_ITEMS_STORED) {
      return this.loadICAOsFromStorage(), this.storedICAOs.getArray().filter((icao) => import_msfs_sdk.ICAO.getIdent(icao).startsWith(input.toUpperCase())).slice(0, max_items);
    }
  }, __name(_a9, "_SearchFacilityHistoryManager"), _a9);
  _SearchFacilityHistoryManager.DATASTORE_KEY = "efb.search-bar-history";
  var _a10, _OnboardingManager = (_a10 = class {
    constructor() {
      this.isStarted = !1, this.stepIndex = 0, this.steps = [];
    }
    static getManager() {
      var _a13;
      return (_a13 = _a10.INSTANCE) != null ? _a13 : _a10.INSTANCE = new _a10();
    }
    bindContainer(containerRef) {
      _a10.getManager().containerRef = containerRef;
    }
    start(onboarding) {
      let onboardingManager = _a10.getManager();
      if (onboardingManager.steps = onboarding.steps.map((step) => __spreadProps(__spreadValues({}, step), { actions: [...step.actions] })), !onboardingManager.containerRef) {
        console.warn("Onboarding container not bound");
        return;
      }
      if (!onboardingManager.steps.length) {
        console.warn("No onboarding steps provided");
        return;
      }
      if (onboardingManager.isStarted) {
        console.warn("Onboarding already started");
        return;
      }
      onboardingManager.stepIndex = 0, onboardingManager.isStarted = !0, onboardingManager.onFinish = onboarding.onFinish, onboardingManager.steps[onboardingManager.stepIndex].actions.unshift(
        {
          key: "@fs-base-efb,TT:EFB.COMMON.QUICK_TOUR_AROUND",
          callback: /* @__PURE__ */ __name(() => {
            onboardingManager.next();
          }, "callback")
        },
        {
          key: "@fs-base-efb,TT:EFB.COMMON.SKIP",
          callback: /* @__PURE__ */ __name(() => {
            onboardingManager.stop();
          }, "callback")
        }
      ), onboardingManager.containerRef.instance.show(), onboardingManager.containerRef.instance.setStep(onboardingManager.steps[onboardingManager.stepIndex]), onboardingManager.stepIndex++;
    }
    next() {
      var _a13;
      let onboardingManager = _a10.getManager();
      if (!onboardingManager.isStarted) {
        console.warn("Onboarding not started. You should call start method first");
        return;
      }
      if (onboardingManager.stepIndex >= onboardingManager.steps.length) {
        onboardingManager.stop();
        return;
      }
      onboardingManager.steps[onboardingManager.stepIndex].actions.unshift({
        key: "@fs-base-efb,TT:EFB.COMMON.NEXT",
        callback: /* @__PURE__ */ __name(() => {
          onboardingManager.next();
        }, "callback")
      }), (_a13 = onboardingManager.containerRef) == null || _a13.instance.setStep(onboardingManager.steps[onboardingManager.stepIndex]), onboardingManager.stepIndex++;
    }
    stop() {
      var _a13, _b;
      let onboardingManager = _a10.getManager();
      onboardingManager.isStarted = !1, onboardingManager.steps = [], (_a13 = onboardingManager.containerRef) == null || _a13.instance.hide(), (_b = onboardingManager.onFinish) == null || _b.call(onboardingManager);
    }
  }, __name(_a10, "_OnboardingManager"), _a10);
  _OnboardingManager.INSTANCE = void 0;
  var _a11, _EfbCommonSettingsManager = (_a11 = class extends import_msfs_sdk.DefaultUserSettingManager {
    constructor() {
      super(...arguments), this.debounceTimer = new import_msfs_sdk.DebounceTimer(), this.ignoredForceSaveSettingKeys = [];
    }
    /** @inheritdoc */
    onSettingValueChanged(entry, value2) {
      super.onSettingValueChanged(entry, value2), this.ignoredForceSaveSettingKeys.includes(entry.setting.definition.name) || this.debounceTimer.schedule(() => {
        Coherent.trigger("EFB_PERSISTENT_SETTINGS_SAVE");
      }, _a11.debounceTimeout);
    }
  }, __name(_a11, "_EfbCommonSettingsManager"), _a11);
  _EfbCommonSettingsManager.debounceTimeout = 5e3;
  var EfbCommonSettingsManager = _EfbCommonSettingsManager, UnitsNavAngleSettingMode = /* @__PURE__ */ ((UnitsNavAngleSettingMode2) => (UnitsNavAngleSettingMode2.Magnetic = "magnetic", UnitsNavAngleSettingMode2.True = "true", UnitsNavAngleSettingMode2))(UnitsNavAngleSettingMode || {}), UnitsSpeedSettingMode = /* @__PURE__ */ ((UnitsSpeedSettingMode2) => (UnitsSpeedSettingMode2.Nautical = "KTS", UnitsSpeedSettingMode2.Metric = "KPH", UnitsSpeedSettingMode2))(UnitsSpeedSettingMode || {}), UnitsDistanceSettingMode = /* @__PURE__ */ ((UnitsDistanceSettingMode2) => (UnitsDistanceSettingMode2.Nautical = "NM", UnitsDistanceSettingMode2.Metric = "KM", UnitsDistanceSettingMode2))(UnitsDistanceSettingMode || {}), UnitsSmallDistanceSettingMode = /* @__PURE__ */ ((UnitsSmallDistanceSettingMode2) => (UnitsSmallDistanceSettingMode2.Feet = "FT", UnitsSmallDistanceSettingMode2.Meters = "M", UnitsSmallDistanceSettingMode2))(UnitsSmallDistanceSettingMode || {}), UnitsAltitudeSettingMode = /* @__PURE__ */ ((UnitsAltitudeSettingMode2) => (UnitsAltitudeSettingMode2.Feet = "FT", UnitsAltitudeSettingMode2.Meters = "M", UnitsAltitudeSettingMode2))(UnitsAltitudeSettingMode || {}), UnitsWeightSettingMode = /* @__PURE__ */ ((UnitsWeightSettingMode2) => (UnitsWeightSettingMode2.Pounds = "LBS", UnitsWeightSettingMode2.Kilograms = "KG", UnitsWeightSettingMode2))(UnitsWeightSettingMode || {}), UnitsVolumeSettingMode = /* @__PURE__ */ ((UnitsVolumeSettingMode2) => (UnitsVolumeSettingMode2.Gallons = "GAL US", UnitsVolumeSettingMode2.Liters = "L", UnitsVolumeSettingMode2))(UnitsVolumeSettingMode || {}), UnitsTemperatureSettingMode = /* @__PURE__ */ ((UnitsTemperatureSettingMode2) => (UnitsTemperatureSettingMode2.Fahrenheit = "\xB0F", UnitsTemperatureSettingMode2.Celsius = "\xB0C", UnitsTemperatureSettingMode2))(UnitsTemperatureSettingMode || {}), UnitsTimeSettingMode = /* @__PURE__ */ ((UnitsTimeSettingMode2) => (UnitsTimeSettingMode2.Local12 = "local-12", UnitsTimeSettingMode2.Local24 = "local-24", UnitsTimeSettingMode2))(UnitsTimeSettingMode || {}), _a12, _UnitsSettingsManager = (_a12 = class extends EfbCommonSettingsManager {
    constructor(bus, settingsDefs) {
      super(bus, settingsDefs, !0), this.navAngleUnitsSub = import_msfs_sdk.Subject.create(_a12.MAGNETIC_BEARING), this.navAngleUnits = this.navAngleUnitsSub, this.timeUnitsSub = import_msfs_sdk.Subject.create(
        "local-12"
        /* Local12 */
      ), this._timeUnits = this.timeUnitsSub, this.areSubscribablesInit = !1, this.areSubscribablesInit = !0;
      for (let entry of this.settings.values())
        this.updateUnitsSubjects(entry.setting.definition.name, entry.setting.value);
    }
    onSettingValueChanged(entry, value2) {
      this.areSubscribablesInit && this.updateUnitsSubjects(entry.setting.definition.name, value2), super.onSettingValueChanged(entry, value2);
    }
    /**
     * Checks if the values loaded from the datastorage correspond to the settings types.
     */
    checkLoadedValues() {
      checkUserSetting(this.getSetting("unitsNavAngle"), UnitsNavAngleSettingMode), checkUserSetting(this.getSetting("unitsSpeed"), UnitsSpeedSettingMode), checkUserSetting(this.getSetting("unitsDistance"), UnitsDistanceSettingMode), checkUserSetting(this.getSetting("unitsAltitude"), UnitsAltitudeSettingMode), checkUserSetting(this.getSetting("unitsSmallDistance"), UnitsSmallDistanceSettingMode), checkUserSetting(this.getSetting("unitsWeight"), UnitsWeightSettingMode), checkUserSetting(this.getSetting("unitsVolume"), UnitsVolumeSettingMode), checkUserSetting(this.getSetting("unitsTemperature"), UnitsTemperatureSettingMode), checkUserSetting(this.getSetting("unitsTime"), UnitsTimeSettingMode);
    }
    updateUnitsSubjects(settingName, value2) {
      switch (settingName) {
        case "unitsNavAngle":
          this.navAngleUnitsSub.set(
            value2 === "true" ? _a12.TRUE_BEARING : _a12.MAGNETIC_BEARING
          );
          break;
        case "unitsTime":
          this.timeUnitsSub.set(value2);
          break;
        case "unitsDistance":
          this.getSetting("unitsSmallDistance").set(
            value2 === "NM" ? "FT" : "M"
            /* Meters */
          );
      }
    }
    /**
     * Gets a unit type subscribable from a unit setting name
     * @param settingName the name of the unit setting
     * @returns a Subscribable containing the unit type. If the value in the dataStorage is unvalid, it returns the default unitType
     */
    getSettingUnitType(settingName) {
      let setting = this.getSetting(settingName);
      return setting.map(
        (settingValue) => {
          var _a13;
          return (_a13 = UnitTypesMap[settingValue]) != null ? _a13 : UnitTypesMap[setting.definition.defaultValue];
        }
      );
    }
  }, __name(_a12, "_UnitsSettingsManager"), _a12);
  _UnitsSettingsManager.TRUE_BEARING = import_msfs_sdk.BasicNavAngleUnit.create(!1);
  _UnitsSettingsManager.MAGNETIC_BEARING = import_msfs_sdk.BasicNavAngleUnit.create(!0);
  var UnitTypesMap = {
    /** Mapped speed unit types */
    KTS: import_msfs_sdk.UnitType.KNOT,
    KPH: import_msfs_sdk.UnitType.KPH,
    /** Mapped distance unit type */
    NM: import_msfs_sdk.UnitType.NMILE,
    KM: import_msfs_sdk.UnitType.KILOMETER,
    /** Mapped altitude unit type */
    FT: import_msfs_sdk.UnitType.FOOT,
    M: import_msfs_sdk.UnitType.METER,
    /** Mapped weight unit type */
    LBS: import_msfs_sdk.UnitType.POUND,
    KG: import_msfs_sdk.UnitType.KILOGRAM,
    /** Mapped volume unit type */
    "GAL US": import_msfs_sdk.UnitType.GALLON,
    L: import_msfs_sdk.UnitType.LITER,
    /** Mapped temperature unit type */
    "\xB0C": import_msfs_sdk.UnitType.CELSIUS,
    "\xB0F": import_msfs_sdk.UnitType.FAHRENHEIT
  };

  // src/AtmoWeather.tsx
  var import_msfs_sdk2 = __toESM(require_msfs_sdk());
  var EVENT_METAR = "AtmosphereMod.Metar", EVENT_STATUS = "AtmosphereMod.Status", EVENT_REQUEST = "AtmosphereMod.Request", POLL_MS = 6e4;
  function parseRequest(args) {
    var _a13;
    try {
      return (_a13 = JSON.parse(args)) != null ? _a13 : {};
    } catch (e) {
      return {};
    }
  }
  __name(parseRequest, "parseRequest");
  function loadScript(src) {
    return new Promise((resolve, reject) => {
      let script = document.createElement("script");
      script.src = src, script.onload = () => resolve(), script.onerror = () => reject(new Error(`cannot load ${src}`)), document.head.appendChild(script);
    });
  }
  __name(loadScript, "loadScript");
  var _WeatherBridge = class _WeatherBridge {
    constructor() {
      this.status = import_msfs_sdk2.Subject.create("starting");
      /** The METAR of the airport nearest the aircraft ("" before the first). */
      this.airport = import_msfs_sdk2.Subject.create("");
      this.started = !1;
      /** Each event's listeners: CommBus gets one handler per event, so a listener can go (the UI reloads). */
      this.listeners = /* @__PURE__ */ new Map();
    }
    start(bus) {
      this.started || (this.started = !0, this.loader = new import_msfs_sdk2.FacilityLoader(import_msfs_sdk2.FacilityRepository.getRepository(bus)), this.connect().catch((e) => this.status.set(`CommBus unavailable: ${e}`)));
    }
    async connect() {
      let register = window.RegisterCommBusListener;
      if (typeof register != "function" && (await loadScript("/JS/Services/CommBus.js"), register = window.RegisterCommBusListener), typeof register != "function")
        throw new Error("RegisterCommBusListener is not defined");
      this.commBus = register(() => this.send(EVENT_STATUS, { state: "registered" })), this.commBus.on(EVENT_REQUEST, (args) => void this.poll(parseRequest(args))), this.listeners.forEach((_, event) => this.handle(event)), setInterval(() => void this.poll({}), POLL_MS), setTimeout(() => void this.poll({}), 3e3), this.status.set("running");
    }
    async poll(request) {
      var _a13, _b, _c, _d;
      let atAircraft = request.lat === void 0 && request.lon === void 0 && !request.ident, lat = (_a13 = request.lat) != null ? _a13 : SimVar.GetSimVarValue("PLANE LATITUDE", "degree latitude"), lon = (_b = request.lon) != null ? _b : SimVar.GetSimVarValue("PLANE LONGITUDE", "degree longitude"), message = { time: (/* @__PURE__ */ new Date()).toISOString(), lat, lon, ident: (_c = request.ident) != null ? _c : null };
      try {
        let metar = request.ident ? await this.loader.getMetar(request.ident) : await this.loader.searchMetar(lat, lon);
        message.metar = metar != null ? metar : null, this.status.set(`running, last poll ${message.time}`), atAircraft && this.airport.set((_d = metar == null ? void 0 : metar.metarString) != null ? _d : "No METAR near the aircraft");
      } catch (e) {
        message.error = String(e), this.status.set(`running, last poll failed: ${e}`);
      }
      this.send(EVENT_METAR, message);
    }
    /** The one CommBus handler of an event: its listeners in turn. */
    handle(event) {
      var _a13;
      (_a13 = this.commBus) == null || _a13.on(event, (args) => {
        var _a14;
        return ((_a14 = this.listeners.get(event)) != null ? _a14 : []).slice().forEach((cb) => cb(args));
      });
    }
    /** Listens to a CommBus event from SimConnect clients (now, or once connected). Returns the unsubscribe. */
    listen(event, callback) {
      let list = this.listeners.get(event);
      return list === void 0 && (list = [], this.listeners.set(event, list), this.handle(event)), list.push(callback), () => {
        let i = list.indexOf(callback);
        i >= 0 && list.splice(i, 1);
      };
    }
    send(event, data) {
      var _a13;
      (_a13 = this.commBus) == null || _a13.callSimConnect(event, JSON.stringify(data)).catch(() => {
      });
    }
  };
  __name(_WeatherBridge, "WeatherBridge");
  var WeatherBridge = _WeatherBridge, bridge = new WeatherBridge(), UI_URL = "coui://html_ui/efb_ui/efb_apps/AtmoWeather/AtmoUI.js", _AtmoWeatherView = class _AtmoWeatherView extends AppView {
    constructor() {
      super(...arguments);
      this.root = import_msfs_sdk2.FSComponent.createRef();
      this.relayouts = [];
      /** What the UI gets of the shell. */
      this.simBridge = {
        version: "0.8.0",
        send: /* @__PURE__ */ __name((event, data) => bridge.send(event, data), "send"),
        listen: /* @__PURE__ */ __name((event, callback) => bridge.listen(event, callback), "listen"),
        onAirport: /* @__PURE__ */ __name((callback) => {
          let sub = bridge.airport.sub(callback, !0);
          return () => sub.destroy();
        }, "onAirport"),
        onStatus: /* @__PURE__ */ __name((callback) => {
          let sub = bridge.status.sub(callback, !0);
          return () => sub.destroy();
        }, "onStatus"),
        onRelayout: /* @__PURE__ */ __name((callback) => (this.relayouts.push(callback), () => {
          let i = this.relayouts.indexOf(callback);
          i >= 0 && this.relayouts.splice(i, 1);
        }), "onRelayout")
      };
    }
    /** The UI into its root: loaded once, and again (re-evaluated) by the developers' reload. */
    async startUi() {
      window.AtmoUI || await loadScript(UI_URL), this.mountUi();
    }
    mountUi() {
      let ui = window.AtmoUI, root = this.root.getOrDefault();
      !ui || !root || (this.unmountUi && this.unmountUi(), this.unmountUi = ui.mountInSim(root, this.simBridge));
    }
    /** The tablet changed, or the app was shown again: the root to the app's area, then the UI told. */
    relayout() {
      let panel = window.PanelInfo, root = this.root.getOrDefault();
      root && panel && (root.style.width = `${panel.size.width.get()}px`, root.style.height = `${panel.size.height.get()}px`), this.relayouts.slice().forEach((cb) => cb());
    }
    onAfterRender(node) {
      super.onAfterRender(node);
      let panel = window.PanelInfo;
      panel && (panel.size.width.sub(() => this.relayout()), panel.size.height.sub(() => this.relayout()), panel.orientation.sub(() => this.relayout())), this.relayout(), this.startUi().catch((e) => console.error(`AtmosphereMod: the UI didn't load: ${e}`));
    }
    onOpen() {
      super.onOpen(), this.relayout();
    }
    onResume() {
      super.onResume(), this.relayout();
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk2.FSComponent.buildComponent("div", { ref: this.root, class: "atmo-ui-root", style: "position: relative; width: 100%; height: 100%" });
    }
  };
  __name(_AtmoWeatherView, "AtmoWeatherView");
  var AtmoWeatherView = _AtmoWeatherView, _AtmoWeather = class _AtmoWeather extends App {
    constructor() {
      super(...arguments);
      // HOT: created and mounted when the EFB starts, so the bridge runs without
      // the app being opened; SLEEP keeps it alive when another app is shown.
      this.BootMode = AppBootMode.HOT;
      this.SuspendMode = AppSuspendMode.SLEEP;
    }
    get name() {
      return "AtmosphereMod";
    }
    get icon() {
      return "coui://html_ui/efb_ui/efb_apps/AtmoWeather/Assets/app-icon.svg";
    }
    async install(props) {
      bridge.start(props.bus);
    }
    render() {
      return /* @__PURE__ */ import_msfs_sdk2.FSComponent.buildComponent(AtmoWeatherView, { bus: this.bus });
    }
  };
  __name(_AtmoWeather, "AtmoWeather");
  var AtmoWeather = _AtmoWeather;
  Efb.use(AtmoWeather);
})();
