using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using MiG29Tools;
using UnityEngine;

namespace MiG29Instruments
{
    // Makes every instrument in the MiG-29 Fulcrum mod's cockpit work. The .nobp carries the moving parts (MiG29_ins_<id> mounts with
    // a "needle" child, MiG29_lamp_<id> lamps); this plugin finds them on the aircraft you fly and drives them from its live state.
    // The instruments are visual only. The plugin also gives the MiG's drop tanks their fuel (StoresDriver, Stores.cs): on MiGs
    // simulated on this machine it feeds tank fuel to the internal tanks; releases go through the game's own networked weapon stations.
    [BepInDependency("com.nikkorap.blueprinter", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin("iornman.mig29.instruments", "MiG-29 Instruments", ModVersion)]
    public class MiG29InstrumentsPlugin : BaseUnityPlugin
    {
        // same as MiG29Builder.Version (build_mig29.ps1 checks): mod managers match the release version against this DLL's version
        public const string ModVersion = "0.9.7";
        internal static ManualLogSource Log;
        internal static BepInEx.Configuration.ConfigEntry<float> PanelLighting;
        internal static BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> JettisonKey;
        internal static BepInEx.Configuration.ConfigEntry<bool> AutoDropEmpty;
        internal static BepInEx.Configuration.ConfigEntry<bool> HideGlassHud;
        internal static BepInEx.Configuration.ConfigEntry<bool> KeepCombatReadouts;
        internal static BepInEx.Configuration.ConfigEntry<bool> FoldMirrors;
        internal static BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> MirrorFoldKey;
        internal static BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> CobraKey;
        internal static BepInEx.Configuration.ConfigEntry<float> CobraSeconds;
        internal static BepInEx.Configuration.ConfigEntry<bool> CobraSound;
        internal static BepInEx.Configuration.ConfigEntry<bool> R27RCue;
        internal static BepInEx.Configuration.ConfigEntry<bool> FuelTimeReadout, TankFuelReadout, OwnStartUp, StartUpRussian, BeamCue, Gunsight, Ccip, Irst, SmokeTrail, ShockDiamonds, EngineSpread, Louvres, ParkedKit, RussianText;
        internal static BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> HelmetSightKey;
        internal static BepInEx.Configuration.ConfigEntry<float> SpoVolume;
        internal static BepInEx.Configuration.ConfigEntry<BepInEx.Configuration.KeyboardShortcut> FlaresKey, ChaffKey;
        internal static BepInEx.Configuration.ConfigEntry<string> ChaffProgramme;

        static void TryPatch(HarmonyLib.Harmony harmony, Type patch, string what)
        {
            try { harmony.PatchAll(patch); }
            catch (Exception e) { Log.LogWarning($"{what}: not patched, the game may have changed ({e.GetBaseException().Message})"); }
        }

        void Awake()
        {
            Log = Logger;
            var harmony = new HarmonyLib.Harmony("iornman1213.mig29.instruments");
            // Each patch on its own: one the game has renamed a method under logs a warning and costs that feature, not the rest of
            // Awake (config, install check, instruments).
            TryPatch(harmony, typeof(R27RNoTarget), "R-27R without a target");
            TryPatch(harmony, typeof(CmKeysBlock), "flare and chaff keys");   // the optional flare / chaff keys hold the countermeasure trigger (CmKeys.cs)
            TryPatch(harmony, typeof(BulletHolePatch), "bullet holes"); TryPatch(harmony, typeof(BlastHolePatch), "blast holes");   // holes where the shots land (Holes.cs)
            TryPatch(harmony, typeof(ChaffProgrammePatch), "chaff programmes");   // chaff that behaves like chaff (Chaff.cs)
            TryPatch(harmony, typeof(ChaffSarhPatch), "chaff against semi-active seekers"); TryPatch(harmony, typeof(ChaffArhPatch), "chaff against active seekers");
            TryPatch(harmony, typeof(ChaffDatalinkPatch), "chaff against datalinks"); TryPatch(harmony, typeof(ChaffTerminalPatch), "chaff seduction");
            TryPatch(harmony, typeof(LiveryWorkshopTag), "livery uploads");   // the MiG's Workshop tag, for liveries made with Shockfront's kit (Liveries.cs)
            TryPatch(harmony, typeof(CmPodSpawn), "countermeasure pods"); TryPatch(harmony, typeof(CmPodAttach), "countermeasure pod points");   // the wingtip countermeasure pods: all their dispensers attached, their ejection points given the wing's part (Stores.cs)
            TryPatch(harmony, typeof(FxTankFire), "tank fire position"); TryPatch(harmony, typeof(FxTankLeak), "fuel leak position");   // fire, leaks and smoke on the MiG's skin (FxAnchors.cs)
            TryPatch(harmony, typeof(FxEngineFail), "engine smoke position"); TryPatch(harmony, typeof(FxFragments), "break-up effect position");
            TryPatch(harmony, typeof(TankRelease), "drop tank release");   // a dropped tank leaves with its full mass on the pylon (Stores.cs)
            TryPatch(harmony, typeof(BlastAim), "missile blast aim points");   // blast lines aimed deeper into the MiG's parts (BlastAim.cs)
            TryPatch(harmony, typeof(NoBootScreen), "HUD start-up screen");
            TryPatch(harmony, typeof(StiffJoints), "stiff joints");   // 0.35 took our joint setting for its wing flex (ColdFront.cs)
            TryPatch(harmony, typeof(EngineTelemetryNames), "HUD engine readouts");   // the MiG's engine parts are nacelle_L/R, not engine_L/R (ColdFront.cs)
            TryPatch(harmony, typeof(Russian.RussianTips), "Russian tips");
            TryPatch(harmony, typeof(HudAppsAdd), "HUD readouts"); TryPatch(harmony, typeof(StartUpText), "start-up text");   // HudApps.cs
            PanelLighting = Config.Bind("Cockpit", "Night panel lighting", 1f,
                new BepInEx.Configuration.ConfigDescription("Brightness of the cockpit flood lights at night (0 = off)", new BepInEx.Configuration.AcceptableValueRange<float>(0f, 4f)));
            JettisonKey = Config.Bind("Drop tanks", "Jettison key", new BepInEx.Configuration.KeyboardShortcut(KeyCode.J, KeyCode.LeftControl),
                "Drops all drop tanks at once (they can also be selected and fired like any store). " + Hotkeys.JoystickHelp);
            AutoDropEmpty = Config.Bind("Drop tanks", "Drop empty tanks automatically", false,
                "Release your drop tanks by themselves once they run dry (AI-flown MiGs always do)");
            HideGlassHud = Config.Bind("HUD", "Hide flight HUD", false,
                "While flying the MiG-29, hide the on-screen flight HUD (speed, altitude, climb, AoA, g, fuel and other readouts, pitch ladder, " +
                "compass, velocity vector) and fly by the analog gauges. The map, target markers, mouse-aim cursor and other mods' overlays stay.");
            KeepCombatReadouts = Config.Bind("HUD", "Keep weapon and damage readouts", true,
                "With the flight HUD hidden, still show the selected weapon and ammo, countermeasures and the damage display");
            FoldMirrors = Config.Bind("Cockpit", "Fold mirrors", false,
                "Fold the three rear-view mirrors flat along the inside of the canopy, out of the way of the forward view. " +
                "With the NO Mirrors plugin installed they reflect; without it they are plain grey");
            MirrorFoldKey = Config.Bind("Cockpit", "Mirror fold key", new BepInEx.Configuration.KeyboardShortcut(KeyCode.M, KeyCode.LeftControl),
                "Folds or unfolds the mirrors in flight (flips \"Fold mirrors\"). " + Hotkeys.JoystickHelp);
            FlaresKey = Config.Bind("Countermeasures", "Flares key", BepInEx.Configuration.KeyboardShortcut.Empty,
                "Optional: pops flares while held, whichever countermeasure is selected. Unbound by default: the game's own Countermeasures " +
                "and Next Countermeasure buttons work as always, with or without it. " + Hotkeys.JoystickHelp);
            ChaffKey = Config.Bind("Countermeasures", "Chaff key", BepInEx.Configuration.KeyboardShortcut.Empty,
                "Optional: pops chaff while held, whichever countermeasure is selected. Unbound by default: the game's own Countermeasures " +
                "and Next Countermeasure buttons work as always, with or without it. " + Hotkeys.JoystickHelp);
            ChaffProgramme = Config.Bind("Countermeasures", "Chaff programme", "Standard",
                new BepInEx.Configuration.ConfigDescription("What one press of chaff fires: Single (one pair), Short (4 pairs, 1 s), Standard (8 pairs, " +
                    "about 2 s: enough to break a semi-active missile's lock while beaming it) or Long (12 pairs, 3.4 s: for active missiles). " +
                    "Chaff works when you fly side-on to the missile (beaming) and best low down with the missile above you",
                    new BepInEx.Configuration.AcceptableValueList<string>("Single", "Short", "Standard", "Long")));
            CobraKey = Config.Bind("Flight", "Cobra key", new BepInEx.Configuration.KeyboardShortcut(KeyCode.C, KeyCode.LeftControl),
                "Turns Stability Assist (the pitch, g and AoA limiters) off for a few seconds for a Cobra or other post-stall move, then back on. " +
                "Press again to end it early. " + Hotkeys.JoystickHelp);
            CobraSeconds = Config.Bind("Flight", "Cobra time", 4f,
                new BepInEx.Configuration.ConfigDescription("Longest time the limiters stay off after the Cobra key (they come back sooner once the nose is down again or the jet is too slow)", new BepInEx.Configuration.AcceptableValueRange<float>(1f, 10f)));
            CobraSound = Config.Bind("Flight", "Cobra sound", true, "A short tone when the limiters go off and when they come back on");
            R27RCue = Config.Bind("Weapons", "R-27R lock cue", true,
                "While an R-27R you fired (or another semi-active missile, such as Taiga Arsenal's R-27ER) is guiding, a line under the crosshair says to hold the lock, with the time to impact; it says so when the lock is lost");
            FuelTimeReadout = Config.Bind("HUD", "Fuel time readout", true,
                "Under the fuel gauge on the HUD: how long your fuel (internal and drop tanks) lasts at the present burn, in minutes and seconds");
            TankFuelReadout = Config.Bind("HUD", "Drop tank fuel readout", true,
                "While drop tanks hang, the HUD shows the fuel left in them, and TANKS EMPTY once they are dry and worth dropping");
            OwnStartUp = Config.Bind("Cockpit", "MiG start-up text", true,
                "On a cold start on the ground, the radar screen runs the MiG-29's own system checks (RD-33s, N019 radar, IRST, SPO-15) instead of the game's");
            StartUpRussian = Config.Bind("Cockpit", "Start-up text in Russian", false,
                "Show the MiG's start-up checks in Russian");
            SpoVolume = Config.Bind("Cockpit", "SPO-15 sound volume", 0.5f,
                new BepInEx.Configuration.ConfigDescription("Volume of the SPO-15 radar warning tones (a chirp for a new radar, a beep while locked, a warble for a missile) and the beam cue's tone; 0 = silent",
                    new BepInEx.Configuration.AcceptableValueRange<float>(0f, 1f)));
            BeamCue = Config.Bind("Countermeasures", "Beam cue", true,
                "While a radar missile is tracking you and you fly within 15 degrees of side-on to it, the HUD says BEAM: chaff works now");
            Gunsight = Config.Bind("Weapons", "Gunsight", true,
                "With the gun selected and a target in your list within 2.5 km, a ring shows where to put the target so a burst fired now meets it");
            Ccip = Config.Bind("Weapons", "Bombing and rocket cue", true,
                "With an unguided bomb or rocket selected (FAB, OFAB, ODAB, BetAB, ZAB, RBK, PBK, KMGU, S-5, S-8, S-13, S-24, S-25), " +
                "a mark on the ground where it lands if released now. Close, not exact");
            Irst = Config.Bind("Weapons", "OEPS-29 IRST", true,
                "The infrared search and track ball sees aircraft ahead by their heat (about 15 km head-on, 25 km from behind, 60 degrees either side of the nose) " +
                "and reports them to your side without a radar signal: switch your radar off and fight with heat-seekers unseen. " +
                "In multiplayer the host's setting counts");
            HelmetSightKey = Config.Bind("Weapons", "Helmet sight key", new BepInEx.Configuration.KeyboardShortcut(KeyCode.H, KeyCode.LeftControl),
                "Switches the Shchel-3UM helmet sight on or off. While on, with a heat-seeking missile selected, the enemy aircraft you look at " +
                "(within 45 degrees of the nose) becomes your target. " + Hotkeys.JoystickHelp);
            SmokeTrail = Config.Bind("Looks", "RD-33 smoke trail", true,
                "The 9.12's early RD-33s smoke at military power: a thin dark trail that clears in afterburner and at idle and thins with height");
            ShockDiamonds = Config.Bind("Looks", "Shock diamonds", true, "Bright rings in the afterburner plume at full afterburner, low down (fading out by 6 km)");
            EngineSpread = Config.Bind("Flight", "Asymmetric thrust", true,
                "Each RD-33 pushes from its own nozzle, about a metre either side of the centreline, so with one engine shot out the jet yaws towards the dead side " +
                "and needs rudder, as the real one does. Takes effect on the next spawn");
            Louvres = Config.Bind("Looks", "Overwing louvres", true,
                "The louvres on top of the wing root extensions open whenever the intake doors close on the ground, and shut at take-off. Takes effect on the next spawn");
            ParkedKit = Config.Bind("Looks", "Ladder and covers when parked", true,
                "Parked with the engines off: the boarding ladder, red intake covers, nozzle covers and their remove-before-flight streamers. Gone as soon as an engine turns");
            RussianText = Config.Bind("Cockpit", "Russian text", false,
                "The MiG's encyclopedia description and loading-screen tips in Russian (from the next game start). The game's fonts may not show Cyrillic letters");
            InstallCheck.Run();
            BlueprinterState.Hook("MiG-29 Fulcrum mod", new[] { ("mig29_Fulcrum", "MiG-29") }, true);
            CockpitSetups.Init(Config);   // cockpit setups (.cpit) in the Cockpits folder
            // some games destroy BepInEx's manager object on scene loads: scan from an object of our own
            var go = new GameObject("MiG29InstrumentsScanner");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<Scanner>();
            go.AddComponent<GlassHudHider>();
            go.AddComponent<MirrorFolder>();
            go.AddComponent<CobraSwitch>();
            go.AddComponent<ChaffDriver>();   // chaff programmes and clouds (Chaff.cs)
            go.AddComponent<CmKeys>();   // the optional flare / chaff keys
            go.AddComponent<R27RCue>();
            go.AddComponent<HudFlat>();
            go.AddComponent<Threats>();
            go.AddComponent<AimCues>();
            go.AddComponent<HelmetSight>();   // Shchel-3UM (Sensors.cs)   // gunsight and bombing cue (AimCues.cs)   // SPO-15 tones and the beam cue (Threats.cs)   // the MiG's HUD readouts on the flat HUD (HudApps.cs)
            Log.LogInfo("MiG-29 instruments ready");
        }
    }

    // Finds the aircraft the player flies (CombatHUD) and, if it is the MiG-29, attaches the instrument driver.
    public class Scanner : MonoBehaviour
    {
        float nextScan, nextStoresScan;
        int lastChecked;
        const string MiG29Key = "mig29_Fulcrum";   // MiG29Builder.JsonKey

        bool dev;

        void Start() => dev = System.IO.File.Exists(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "mig29_dump.flag"));

        void Update()
        {
            CockpitSetups.Update();
            if (dev)   // developer hotkeys (only with BepInEx/mig29_dump.flag): F10 outside orbit camera, F11 back to the cockpit
            {
                var cams = SceneSingleton<CameraStateManager>.i;
                if (cams != null && Input.GetKeyDown(KeyCode.F10)) cams.SwitchState(cams.orbitState);
                if (cams != null && Input.GetKeyDown(KeyCode.F11)) cams.SwitchState(cams.cockpitState);
                if (Input.GetKeyDown(KeyCode.F9))   // teleport the player's aircraft 1,500 m up at 220 m/s to test the instruments in flight
                {
                    var hud = SceneSingleton<CombatHUD>.i;
                    if (hud != null && hud.aircraft != null)
                    {
                        var ac = hud.aircraft; var fwd = ((Component)ac.cockpit).transform.forward;
                        fwd.y = 0f; fwd.Normalize();
                        // every rigidbody of the aircraft (parts, wheels, pilot...), moved together so no joint stretches
                        foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                        {
                            var up = rb.GetComponentInParent<UnitPart>();
                            var unit = up != null ? up.parentUnit : rb.GetComponentInParent<Unit>();
                            if (unit != ac) continue;
                            rb.transform.position += Vector3.up * 1500f; rb.position = rb.transform.position;
                            rb.linearVelocity = fwd * 220f; rb.angularVelocity = Vector3.zero;
                        }
                        // the pilot and aircraft compute g from the velocity change: tell them we were already flying, or the jump kills the pilot
                        var vp = typeof(Pilot).GetField("velocityPrev", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                        foreach (var pl in ac.pilots) if (pl != null) vp?.SetValue(pl, fwd * 220f);
                        typeof(Aircraft).GetField("velocityPrev", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.SetValue(ac, fwd * 220f);
                        MiG29InstrumentsPlugin.Log.LogInfo("dev: teleported 1500 m up at 220 m/s");
                    }
                }
            }
            if (Time.unscaledTime >= nextStoresScan)   // every MiG (player and AI) gets the drop-tank, nozzle and gear-path drivers
            {
                nextStoresScan = Time.unscaledTime + 2f;
                try
                {
                    bool any = false;
                    foreach (var a in UnityEngine.Object.FindObjectsByType<Aircraft>(FindObjectsSortMode.None))
                        if (((Unit)a).definition != null && ((Unit)a).definition.jsonKey == MiG29Key)
                        {
                            any = true;
                            if (a.GetComponent<StoresDriver>() == null) a.gameObject.AddComponent<StoresDriver>();
                            if (a.GetComponent<NozzleDriver>() == null) a.gameObject.AddComponent<NozzleDriver>();
                            if (a.GetComponent<GearPathDriver>() == null) a.gameObject.AddComponent<GearPathDriver>();
                            if (a.GetComponent<IntakeDriver>() == null) a.gameObject.AddComponent<IntakeDriver>();
                            if (a.GetComponent<ChuteDriver>() == null) a.gameObject.AddComponent<ChuteDriver>();
                            if (a.GetComponent<TorqueLinkDriver>() == null) a.gameObject.AddComponent<TorqueLinkDriver>();
                            if (a.GetComponent<IrstSensor>() == null) a.gameObject.AddComponent<IrstSensor>();   // OEPS-29 (Sensors.cs)
                            if (a.GetComponent<ExhaustDriver>() == null) a.gameObject.AddComponent<ExhaustDriver>();   // smoke and shock diamonds (Exhaust.cs)
                            if (a.GetComponent<LouvreDriver>() == null) a.gameObject.AddComponent<LouvreDriver>();   // overwing louvres (Louvres.cs)
                            if (a.GetComponent<ParkedDriver>() == null) a.gameObject.AddComponent<ParkedDriver>();   // ladder and covers (Parked.cs)
                            if (a.GetComponent<BaySealDriver>() == null) a.gameObject.AddComponent<BaySealDriver>();   // nose-bay seal with the gear up (BaySeal.cs)
                        }
                    Holes.MiGsPresent = any;
                }
                catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); nextStoresScan = Time.unscaledTime + 10f; }
            }
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.5f;
            try
            {
                var hud = SceneSingleton<CombatHUD>.i;
                if (hud == null || hud.aircraft == null) return;
                var ac = hud.aircraft;
                int id = ac.GetInstanceID();
                if (id == lastChecked) return;
                lastChecked = id;
                // only for our own jet: other mods' jets named here read as if this plugin were involved (a player's log with an error flood from another mod)
                if (ac.definition != null && ac.definition.jsonKey == MiG29Key) MiG29InstrumentsPlugin.Log.LogInfo($"player aircraft: {ac.name}");
                if (System.IO.File.Exists(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "mig29_dump.flag")))
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var t in InstrumentDriver.Root(ac).GetComponentsInChildren<Transform>(true))
                    {
                        var mf = t.GetComponent<MeshFilter>(); var r = t.GetComponent<Renderer>();
                        sb.AppendLine($"{t.name} parent={t.parent?.name} active={t.gameObject.activeInHierarchy} mesh={(mf && mf.sharedMesh ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount + " sub" + mf.sharedMesh.subMeshCount : "-")} r={(r ? r.enabled + " " + (r.sharedMaterial ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "nomat") + " b=" + r.bounds.size : "-")}");
                    }
                    foreach (var cam in Resources.FindObjectsOfTypeAll<Camera>())
                        sb.AppendLine($"CAMERA {cam.name} enabled={cam.enabled} near={cam.nearClipPlane} mask={cam.cullingMask:X8} cockpitLayer={(cam.cullingMask & (1 << 3)) != 0} depth={cam.depth} clear={cam.clearFlags}");
                    System.IO.File.WriteAllText(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "mig29_dump.txt"), sb.ToString());
                }
                if (ac.GetComponent<InstrumentDriver>() != null) return;
                // only the MiG-29 itself: other mods (the MiG-29SMT fork) may carry similarly named instruments
                if (((Unit)ac).definition == null || ((Unit)ac).definition.jsonKey != MiG29Key) return;
                foreach (var t in InstrumentDriver.Root(ac).GetComponentsInChildren<Transform>(true))
                    if (t.name == "MiG29_ins_asi_kmh")
                    {
                        ac.gameObject.AddComponent<InstrumentDriver>();
                        return;
                    }
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); nextScan = Time.unscaledTime + 5f; }
        }
    }

    public class InstrumentDriver : MonoBehaviour
    {
        class Needle { public string id; public Transform t; public Func<FlightState, float> f; public float cur; public bool wraps; public float k; }

        Aircraft ac;
        readonly List<Needle> needles = new List<Needle>();
        Transform ball;
        readonly List<(string id, Transform t)> posed = new List<(string, Transform)>();
        readonly Dictionary<string, Renderer> lamps = new Dictionary<string, Renderer>();
        readonly HashSet<string> litNow = new HashSet<string>();
        readonly FlightState st = new FlightState();
        // the player's MiG's latest state, for the SPO-15 tones (Threats.cs)
        internal static FlightState Current; internal static Aircraft CurrentFor;
        List<IEngine> engines = new List<IEngine>();
        readonly bool[] damaged = new bool[2];
        readonly List<(Unit emitter, float time, float power, bool target)> radar = new List<(Unit, float, float, bool)>();
        Canopy[] canopies;
        Light panelLight, consoleLight;
        Light[] lights = new Light[0];
        readonly HashSet<string> wanted = new HashSet<string>();
        Material litMat;

        float lastNight = -1f;
        static readonly FieldInfo CanopiesField = typeof(Aircraft).GetField("canopies", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo OpenAmountField = typeof(Canopy).GetField("openAmount", BindingFlags.Instance | BindingFlags.NonPublic);
        float oxygen = 150f, hydraulic, egtL = 15f, egtR = 15f;
        bool first = true;

        void Start()
        {
            try { Bind(); }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }

        // the cockpit part carries the instruments; in flight it is its own physics root, not a child of the aircraft
        public static Transform Root(Aircraft a) => a.cockpit != null ? ((Component)a.cockpit).transform : a.transform;

        void Bind()
        {
            ac = GetComponent<Aircraft>();
            var root = Root(ac);
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("MiG29_ins_"))
                {
                    var id = t.name.Substring("MiG29_ins_".Length);
                    var n = t.Find("needle");
                    if (n == null) continue;
                    if (id == "adi_ball") { ball = n; continue; }
                    if (MiG29InstrumentMath.Pose(id, st, out _, out _)) { posed.Add((id, n)); continue; }
                    if (!MiG29InstrumentMath.Needles.TryGetValue(id, out var f)) continue;
                    needles.Add(new Needle { id = id, t = n, f = f, wraps = id.StartsWith("alt_") || id == "hsi_card" || id.StartsWith("clock"), k = MiG29InstrumentMath.Damping(id) });
                }
                else if (t.name.StartsWith("MiG29_lamp_") && t.TryGetComponent<Renderer>(out var r))
                    lamps[t.name.Substring("MiG29_lamp_".Length)] = r;
            }
            SetupLampMaterial();
            var cockpit = root.GetComponentInChildren<Cockpit>(true);
            if (cockpit != null) engines = cockpit.GetEngineStates();
            for (int i = 0; i < engines.Count && i < 2; i++)
            {
                int k = i;
                engines[i].OnEngineDamage += () => damaged[k] = true;
            }
            ac.onRadarWarning += OnRadarWarning;
            canopies = CanopiesField?.GetValue(ac) as Canopy[];
            // night lighting: a soft flood under the glareshield and one over the consoles, faded in after dusk
            var adi = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "MiG29_ins_adi_ball");   // under its group object
            if (adi != null)
            {
                // under the glareshield lip, aimed down the panel; low intensity: the game's exposure adapts to the dark
                // a flood from under the glareshield, ~37 cm off the panel: 12 cm off it the light made a white hot spot on the ADI at night,
                // which the night-vision view blew up into a glare over the middle of the panel (test shots, 2026-12-21)
                panelLight = MakeLight("MiG29_panel_light", adi.position - adi.forward * 0.30f + adi.up * 0.22f, adi, 1.0f, new Color(1f, 0.55f, 0.42f));
                consoleLight = MakeLight("MiG29_console_light", adi.position - adi.forward * 0.55f - adi.up * 0.05f, adi, 0.8f, new Color(1f, 0.5f, 0.4f));
                lights = new[] { panelLight, consoleLight };
            }
            // cockpit setups (.cpit): records the default cockpit and applies the selected setup (anything wrong: the default)
            try { CockpitSetups.Attach(root); } catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError($"cockpit setups: {e}"); }
            MiG29InstrumentsPlugin.Log.LogInfo($"MiG-29 instruments on {ac.name}: {needles.Count} needles, ball {(ball != null)}, {lamps.Count} lamps, {engines.Count} engines");
            boundAt = Time.time;
        }

        Light MakeLight(string name, Vector3 pos, Transform parent, float range, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root(ac), true);   // the cockpit part, not the instrument group the anchor sits in
            go.transform.position = pos;
            go.layer = parent.gameObject.layer;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.color = col; l.intensity = 0f; l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            l.enabled = false;
            return l;
        }

        // 0 by day, 1 at night: from the height of the game's sun (dusk runs from 4 deg above the horizon to 6 deg below, as civil
        // twilight), so it follows each map's own sunrise and sunset. Without a sun, by the clock (06:30 / 18:30).
        static float Night(LevelInfo lvl, float tod)
        {
            if (lvl != null && lvl.sun != null)
            {
                float elevation = Mathf.Asin(Mathf.Clamp(-lvl.sun.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                return Mathf.InverseLerp(4f, -6f, elevation);
            }
            float d = Mathf.Min(Mathf.Abs(tod - 6.5f), Mathf.Abs(tod - 18.5f));
            bool dark = tod < 6.5f || tod > 18.5f;
            return dark ? Mathf.Clamp01(0.5f + d) : Mathf.Clamp01(0.5f - d);
        }

        void OnDestroy()
        {
            if (ac != null) ac.onRadarWarning -= OnRadarWarning;
            // the lamps' lit material is this driver's own copy: freed with it, unless a lamp still shows it
            bool inUse = false;
            foreach (var r in lamps.Values) if (r != null && r.sharedMaterial == litMat) inUse = true;
            if (litMat != null && !inUse) Destroy(litMat);
        }

        void OnRadarWarning(Aircraft.OnRadarWarning w)
        {
            if (w.emitter == null) return;
            radar.Add((w.emitter, Time.time, w.power, w.isTarget));
        }

        // Lit lamps glow: an emissive copy of the game's tactical-screen material (URP Lit with emission) showing the cockpit atlas.
        void SetupLampMaterial()
        {
            Renderer any = null;
            foreach (var r in lamps.Values) { any = r; break; }
            if (any == null) return;
            var atlas = any.sharedMaterial != null ? any.sharedMaterial.GetTexture("_Basecolor") : null;
            Material baseMat = null;
            foreach (var r in Root(ac).GetComponentsInChildren<Renderer>(true))
                if (r.name == "tacScreen") { baseMat = r.sharedMaterial; break; }
            Material lit;
            if (baseMat != null)
            {
                lit = new Material(baseMat) { name = "MiG29_lamp_lit" };
                lit.SetTexture("_BaseMap", atlas); lit.SetTexture("_EmissionMap", atlas);
                lit.SetColor("_BaseColor", Color.white); lit.SetColor("_EmissionColor", Color.white * 1.6f);
                lit.EnableKeyword("_EMISSION");
                lit.mainTextureScale = Vector2.one; lit.mainTextureOffset = Vector2.zero;
            }
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) return;
                lit = new Material(sh) { name = "MiG29_lamp_lit" };
                lit.SetTexture("_BaseMap", atlas);
            }
            foreach (var r in lamps.Values) { r.sharedMaterial = lit; r.enabled = false; }
            litMat = lit;
        }

        static float Wrap(float a) => a > 180f ? a - 360f : a;

        // The game's spool ratio idles at ~0.33; an RD-33 idles near 70 % and runs 100 % at military power.
        static float RpmPercent(float ratio) => ratio <= 0.33f ? ratio / 0.33f * 70f : 70f + (ratio - 0.33f) / 0.67f * 30f;

        void Sample(float dt)
        {
            float speed = ac.speed;
            float density = ac.GetAirDensity();
            st.iasKmh = speed * Mathf.Sqrt(Mathf.Max(density, 0f) / 1.225f) * 3.6f;
            st.altM = ac.GlobalPosition().y;
            st.mach = speed / Mathf.Max(LevelInfo.GetSpeedOfSound(st.altM), 1f);
            var rb = ac.CockpitRB();
            var vel = rb != null ? rb.linearVelocity : Vector3.zero;
            st.vsMs = vel.y;
            var cock = ac.cockpit != null ? ((Component)ac.cockpit).transform : transform;
            var vl = cock.InverseTransformDirection(vel);
            st.aoaDeg = speed > 15f ? Mathf.Atan2(-vl.y, vl.z) * Mathf.Rad2Deg : 0f;
            // accelerometer load factor: the pilot's acceleration along his up axis (the game leaves gravity out) plus 1 g of gravity
            var pilot = ac.pilots != null && ac.pilots.Length > 0 ? ac.pilots[0] : null;
            st.g = pilot != null ? Mathf.Clamp(pilot.gForce + Vector3.Dot(Vector3.up, ((Component)pilot).transform.up), -6f, 14f) : 1f;
            var e = cock.eulerAngles;
            st.pitchDeg = -Wrap(e.x); st.rollDeg = -Wrap(e.z); st.headingDeg = e.y;
            st.radAltM = ac.radarAlt;
            var inputs = ac.GetInputs();
            st.throttle = inputs != null ? inputs.throttle : 0f; st.brake = inputs != null ? inputs.brake : 0f; st.yaw = inputs != null ? inputs.yaw : 0f;

            // engines: RPM from the game; exhaust temperature follows RPM with thermal lag (fire pegs it)
            float rl = engines.Count > 0 ? RpmPercent(engines[0].GetRPMRatio()) : 0f;
            float rr = engines.Count > 1 ? RpmPercent(engines[1].GetRPMRatio()) : rl;
            st.rpmL = rl; st.rpmR = rr;
            bool fireL = engines.Count > 0 && engines[0] is Turbojet j0 && j0.engineFire;
            bool fireR = engines.Count > 1 ? engines[1] is Turbojet j1 && j1.engineFire : fireL;
            // exhaust temperature: ~380 C at idle (70 %), ~850 C at military power, +60 C in afterburner, pegged by a fire
            float Egt(float rpm, bool fire) => fire ? 1050f : rpm < 70f ? 15f + rpm / 70f * 365f : 380f + 470f * Mathf.Pow(Mathf.Clamp01((rpm - 70f) / 30f), 1.5f) + (st.throttle > 0.9f ? 60f : 0f);
            float lag = 1f - Mathf.Exp(-0.8f * dt);
            egtL += (Egt(rl, fireL) - egtL) * lag; egtR += (Egt(rr, fireR) - egtR) * lag;
            st.egtL = egtL; st.egtR = egtR;
            st.fireL = fireL; st.fireR = fireR; st.damagedL = damaged[0]; st.damagedR = engines.Count > 1 ? damaged[1] : damaged[0];

            st.fuelKg = ac.GetFuelQuantity(); st.fuelFrac = ac.GetFuelLevel();
            var stores = ac.GetComponent<StoresDriver>(); st.ptbEmpty = stores != null && stores.TanksEmpty;
            // hydraulics: engine-driven pumps (210 kgf/cm2), bleeding down slowly with both engines off or both damaged
            float hydTarget = (Mathf.Max(rl, rr) > 30f && !(st.damagedL && st.damagedR)) ? 210f : 0f;
            hydraulic += (hydTarget - hydraulic) * (1f - Mathf.Exp(-(hydTarget > hydraulic ? 1.5f : 0.15f) * dt));
            st.hydraulic = hydraulic;
            st.onGround = ac.radarAlt < 1.0f; st.airborne = !st.onGround;   // (IsLanded() means "stopped on the ground")
            if (st.airborne) oxygen = Mathf.Max(0f, oxygen - dt * 0.6f / 60f);
            st.oxygen = oxygen;
            st.cabinKm = Mathf.Clamp(st.altM < 2000f ? st.altM / 1000f : 2f + (st.altM - 2000f) * 0.00045f, 0f, 20f);
            st.volts = Mathf.Max(rl, rr) > 45f ? 28.5f : 24f;

            var lvl = NetworkSceneSingleton<LevelInfo>.i;
            float tod = lvl != null ? lvl.timeOfDay : (float)DateTime.Now.TimeOfDay.TotalHours;
            st.hours = Mathf.Floor(tod); st.minutes = Mathf.Floor((tod - st.hours) * 60f); st.seconds = ((tod - st.hours) * 60f - st.minutes) * 60f;

            var gs = ac.gearState;
            st.gearDown = gs == LandingGear.GearState.LockedExtended;
            st.gearMoving = gs == LandingGear.GearState.Extending || gs == LandingGear.GearState.Retracting;
            bool open = false;
            if (canopies != null && OpenAmountField != null)
                foreach (var c in canopies) if (c != null && (float)OpenAmountField.GetValue(c) > 0.05f) open = true;
            st.canopyOpen = open;
            st.blink = Mathf.Sin(Time.time * 12f) > 0f;

            // threats: radar emitters painting us in the last 4 s (warnings arrive once per radar sweep), plus incoming missiles (flashing sector)
            st.rwr.Clear(); st.rwrPower = 0f; st.lockedOn = false;
            radar.RemoveAll(r => r.emitter == null || Time.time - r.time > 4f);
            var fwd = Vector3.ProjectOnPlane(cock.forward, Vector3.up);
            foreach (var r in radar)
            {
                var to = Vector3.ProjectOnPlane(r.emitter.transform.position - cock.position, Vector3.up);
                int type = r.emitter is Aircraft ? 0 : r.emitter is Ship ? 5 : r.power > 0.5f ? 1 : 2;
                st.rwr.Add((Vector3.SignedAngle(fwd, to, Vector3.up), type));
                // signal-strength ladder: closer radars light more bars (1 bar at 50 km, all 10 inside ~5 km)
                float dist = Vector3.Distance(r.emitter.transform.position, cock.position);
                st.rwrPower = Mathf.Max(st.rwrPower, Mathf.Clamp(1f - dist / 55000f, 0.1f, 1f));
                rawPower = Mathf.Max(rawPower, r.power);
                // the game only flags locks by ground/ship radars; an enemy fighter painting us counts when we are in its target list
                st.lockedOn |= r.target || (r.emitter is Aircraft ea && ea.weaponManager != null && ea.weaponManager.CheckIsTarget(ac));
            }
            var mw = ac.GetMissileWarningSystem();
            st.missileIncoming = mw != null && mw.knownMissiles.Count > 0;
            if (st.missileIncoming)
                foreach (var m in mw.knownMissiles)
                    if (m != null)
                    {
                        var to = Vector3.ProjectOnPlane(((Component)m).transform.position - cock.position, Vector3.up);
                        st.rwr.Add((Vector3.SignedAngle(fwd, to, Vector3.up), -1));
                        st.rwrPower = 1f;
                    }
        }

        int errors;
        float nextLog, rawPower, boundAt = -1f;
        static bool installShown;
        static readonly bool Dev = System.IO.File.Exists(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "mig29_dump.flag"));

        void LateUpdate()
        {
            if (ac == null) return;
            try { Drive(); }
            catch (Exception e) { if (errors++ < 3) MiG29InstrumentsPlugin.Log.LogError(e); }
        }

        void Drive()
        {
            if (!installShown && InstallCheck.Problem != null && boundAt >= 0f && Time.time > boundAt + 3f)
            {
                installShown = true;
                SceneSingleton<AircraftActionsReport>.i?.ReportText(InstallCheck.Problem, 12f);
            }
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            Sample(dt);
            Current = st; CurrentFor = ac;
            foreach (var n in needles)
            {
                float target = n.f(st);
                if (first) n.cur = target;
                else
                {
                    float a = 1f - Mathf.Exp(-n.k * dt);
                    n.cur = n.wraps ? n.cur + Mathf.DeltaAngle(n.cur, target) * a : n.cur + (target - n.cur) * a;
                }
                n.t.localRotation = Quaternion.Euler(0f, 0f, -n.cur);
            }
            float pk = 1f - Mathf.Exp(-10f * dt);
            foreach (var (id, t) in posed)
                if (MiG29InstrumentMath.Pose(id, st, out var lp, out var lr))
                {
                    t.localPosition = Vector3.Lerp(t.localPosition, lp, pk);
                    t.localRotation = Quaternion.Slerp(t.localRotation, lr, id == "gear_lever" ? 1f - Mathf.Exp(-4f * dt) : pk);
                }
            if (ball != null) ball.localRotation = first ? MiG29InstrumentMath.Ball(st) : Quaternion.Slerp(ball.localRotation, MiG29InstrumentMath.Ball(st), 1f - Mathf.Exp(-12f * dt));
            first = false;

            float night = Night(NetworkSceneSingleton<LevelInfo>.i, st.hours + st.minutes / 60f);
            foreach (var l in lights)
                if (l != null)
                {
                    float k = night * MiG29InstrumentsPlugin.PanelLighting.Value;
                    l.enabled = k > 0.01f; l.intensity = k * (l == panelLight ? 0.018f : 0.014f);
                }
            if (litMat != null && Mathf.Abs(night - lastNight) > 0.02f)
            {
                litMat.SetColor("_EmissionColor", Color.white * Mathf.Lerp(1.6f, 0.45f, night));
                lastNight = night;
            }

            var on = MiG29InstrumentMath.Lamps(st, wanted);
            if (Dev && Time.time > nextLog)
            {
                nextLog = Time.time + 2f;
                MiG29InstrumentsPlugin.Log.LogInfo($"IAS {st.iasKmh:F0} M{st.mach:F2} ALT {st.altM:F0} RA {st.radAltM:F0} VS {st.vsMs:F1} AoA {st.aoaDeg:F1} G {st.g:F1} P {st.pitchDeg:F1} R {st.rollDeg:F1} HDG {st.headingDeg:F0} " +
                    $"RPM {st.rpmL:F0}/{st.rpmR:F0} EGT {st.egtL:F0}/{st.egtR:F0} FUEL {st.fuelKg:F0} ({st.fuelFrac:P0}) HYD {st.hydraulic:F0} THR {st.throttle:F2} BRK {st.brake:F2} GEAR {(st.gearDown ? "down" : st.gearMoving ? "moving" : "up")} " +
                    $"GND {st.onGround} CANOPY {st.canopyOpen} TOD {st.hours:00}:{st.minutes:00} RWRRAW {rawPower:G4} LIT [{string.Join(" ", on)}]");
                rawPower = 0f;
            }
            foreach (var kv in lamps)
            {
                bool want = on.Contains(kv.Key);
                if (want != litNow.Contains(kv.Key))
                {
                    kv.Value.enabled = want;
                    if (want) litNow.Add(kv.Key); else litNow.Remove(kv.Key);
                }
            }
        }
    }
}
