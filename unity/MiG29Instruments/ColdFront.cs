using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NuclearOption.SavedMission;
using UnityEngine;

namespace MiG29Instruments
{
    // Nuclear Option 0.35 ("Cold Front", Unity 6) gave its aircraft parts a .nobp built for 0.34 does not have: new engine and airflow
    // sounds, a terrain warning light, a new loadout format and a new flare resistance for heat seekers. What a saved prefab lacks loads
    // as empty, and the game reads most of it without checking: the engines would throw on every frame, every hangar loadout would be
    // empty, and a heat seeker (flare resistance 0) would lose its lock to the first flare.
    //
    // Once Blueprinter is Ready this fills the gaps on our own prefabs, before any jet spawns, from the game's own KR-67 Ifrit (the
    // jet ours is built from), so nothing of the game's ships with the mod. Only empty values are filled: a .nobp built with 0.35's own
    // components keeps its values, and then this does nothing.
    static class ColdFront
    {
        const string Donor = "Multirole1";   // the KR-67
        const string Prefix = "mig29_";

        // MiG29Weapons.SetLoadouts' presets, in its order, as mount keys per hardpoint set (gun, centreline, inner, middle, outer, spare, wingtip)
        static readonly string[][] Loadouts =
        {
            new[] { "gsh301_internal", null, "R27R_single", "R73_single", "R73_outer", null, null },          // Air Superiority (also the default)
            new[] { "gsh301_internal", "PTB1500", "R27R_single", "R73_single", "R73_outer", null, null },     // Long-Range CAP
            new[] { "gsh301_internal", null, "R27T_single", "R73_single", "R60M_outer", null, null },         // Dogfight
            new[] { "gsh301_internal", null, "=bomb_500_single", "=Rocket2_4Pod", "R73_outer", null, null },  // Strike ("=": a stock mount)
            new[] { "gsh301_internal", "PTB1500", "PTB1150", "R73_single", null, null, null },                // Ferry
        };

        // Extra hangar presets with Taiga Arsenal's stores, added only when Taiga is installed ("=": a key as the game knows it)
        static readonly (string name, string[] keys)[] TaigaLoadouts =
        {
            ("SEAD (Taiga)", new[] { "gsh301_internal", "PTB1500", "=taiga_KH31P_single", "=taiga_KH25MP_single", "=taiga_R74M_outer", null, null }),
            ("Anti-Ship (Taiga)", new[] { "gsh301_internal", "PTB1500", "=taiga_KH35U_single", "=taiga_R27ER_single", "=taiga_R74M_outer", null, null }),
            ("Precision Strike (Taiga)", new[] { "gsh301_internal", "=taiga_KAB500L_single", "=taiga_KAB500L_single", "=taiga_R27ER_single", "=taiga_R74M_outer", null, null }),
            ("Long-Range CAP (Taiga)", new[] { "gsh301_internal", "PTB1500", "=taiga_R27ER_single", "=taiga_R77_single", "=taiga_R74M_outer", null, null }),
            ("Rocket Attack (Taiga)", new[] { "gsh301_internal", "PTB1500", "=taiga_B8M1_pod", "=taiga_B8M1OFP_pod", "=taiga_R74M_outer", null, null }),
        };

        // MiG29Weapons' flare resistance; 0.35 adds a bonus that builds up with the time of flight, in the stock missile's proportion
        static readonly (string missile, float rejection)[] HeatSeekers = { ("R73", 2.2f), ("R27T", 1.6f), ("R60M", 1.4f) };

        static int filled, failed;

        public static void Apply(string jetKey)
        {
            filled = failed = 0;
            if (Encyclopedia.Lookup == null || !Encyclopedia.Lookup.TryGetValue(jetKey, out var d) || !(d is AircraftDefinition def)) return;
            if (!Encyclopedia.Lookup.TryGetValue(Donor, out var k) || !(k is AircraftDefinition stock) || stock.unitPrefab == null || def.unitPrefab == null)
            {
                MiG29InstrumentsPlugin.Log.LogError("0.35 parts: the game's KR-67 was not found, so the MiG's engines and loadouts will not work");
                return;
            }
            var jet = def.unitPrefab; var kr = stock.unitPrefab;
            Step("loadouts", () => FillLoadouts(def.aircraftParameters, stock.aircraftParameters));
            Step("Taiga presets", () => AddTaigaLoadouts(def.aircraftParameters));
            Step("Russian text", () => Russian.ApplyDescription(def));
            Step("joints", () => RigidJoints(jet));
            Step("airflow sounds", () => AirflowSounds(jet.GetComponent<Aircraft>(), kr.GetComponent<Aircraft>()));
            Step("engine sounds", () => Pair<Turbojet>(jet, kr, EngineSounds));
            Step("afterburner sounds", () => Pair<JetNozzle>(jet, kr, AfterburnerSounds));
            Step("terrain warning light", () => Pair<CockpitWarningLights>(jet, kr, WarningLight));
            Step("canopy glass", () => CanopyGlass(jet, kr));
            Step("hit sounds and materials", () => Skin(jet, kr));
            Step("gun effects", GunEffects);
            Step("drop tank effects", TankEffects);
            Step("heat seekers", HeatSeekerFields);
            Step("definition", () =>
            {
                if (def.leadershipPriority == 0) def.leadershipPriority = stock.leadershipPriority;
                if (def.positionOrder == PositionOrder.None) def.positionOrder = stock.positionOrder;
                // the definition is built from the KR-67's, Workshop tag "KR-67 Ifrit" included, and the game offers a Workshop livery
                // to every aircraft whose tag matches the livery's aircraft: the KR-67's liveries showed on the MiG. Its own name instead.
                if (def.WorkshopTag != def.unitName)
                {
                    MiG29InstrumentsPlugin.Log.LogInfo($"Workshop tag '{def.WorkshopTag}' replaced with '{def.unitName}', so KR-67 liveries stay on the KR-67");
                    def.WorkshopTag = def.unitName;
                }
            });
            MiG29InstrumentsPlugin.Log.Log(failed > 0 ? BepInEx.Logging.LogLevel.Error : BepInEx.Logging.LogLevel.Info,
                $"0.35 parts: {filled} gaps filled from the game's own KR-67" + (failed > 0 ? $", {failed} steps failed (above)" : ""));
        }

        static void Step(string what, Action run)
        {
            try { run(); }
            catch (Exception e) { failed++; MiG29InstrumentsPlugin.Log.LogError($"0.35 parts, {what}: {e}"); }
        }

        // ---- fields ----

        static System.Reflection.FieldInfo Field(object o, string name) =>
            AccessTools.Field(o.GetType(), name) ?? throw new MissingFieldException(o.GetType().Name, name);

        static T Get<T>(object o, string name) => (T)Field(o, name).GetValue(o);

        static bool Empty(object v) => v == null || (v is UnityEngine.Object u && u == null);

        static void Set(object o, string name, object value)
        {
            if (Empty(value)) return;
            Field(o, name).SetValue(o, value); filled++;
        }

        // an asset (clip, effect): taken from the stock jet if ours is empty
        static void Fill(object to, object from, params string[] names)
        {
            foreach (var n in names) if (Empty(Field(to, n).GetValue(to))) Set(to, n, Field(from, n).GetValue(from));
        }

        // numbers: they carry no "empty", so they go with the part they belong to
        static void Copy(object to, object from, params string[] names)
        {
            foreach (var n in names) Field(to, n).SetValue(to, Field(from, n).GetValue(from));
        }

        // the stock jet has the same number of these as ours, left before right in both
        static void Pair<T>(GameObject jet, GameObject kr, Action<T, T> each) where T : Component
        {
            var a = Sided<T>(jet); var b = Sided<T>(kr);
            if (b.Length == 0) throw new Exception($"the KR-67 has no {typeof(T).Name}");
            for (int i = 0; i < a.Length; i++) each(a[i], b[Mathf.Min(i, b.Length - 1)]);
        }
        static T[] Sided<T>(GameObject go) where T : Component =>
            go.GetComponentsInChildren<T>(true).OrderBy(c => go.transform.InverseTransformPoint(c.transform.position).x).ToArray();

        // ---- joints ----

        // Our joints ask for 30 solver iterations, which kept the jet stiff. 0.35 took "20 or more" as the sign for its new wing flex, a
        // spring hinge instead of a fixed joint: every part of the MiG hung and flapped. Below 20 the joints are fixed again; the parts
        // still get their 30 once the joints are made (StiffJoints).
        internal const int Iterations = 30, HingeFrom = 20;

        static void RigidJoints(GameObject jet)
        {
            foreach (var p in jet.GetComponentsInChildren<AeroPart>(true))
                foreach (var j in Get<PartJoint[]>(p, "joints") ?? new PartJoint[0])
                    if (j.solverIterations >= HingeFrom) { j.solverIterations = HingeFrom - 1; filled++; }
        }

        // ---- sounds ----

        static void CopySource(AudioSource to, AudioSource from)
        {
            to.clip = from.clip; to.outputAudioMixerGroup = from.outputAudioMixerGroup;
            to.playOnAwake = from.playOnAwake; to.loop = from.loop; to.volume = from.volume; to.pitch = from.pitch; to.priority = from.priority;
            to.spatialBlend = from.spatialBlend; to.dopplerLevel = from.dopplerLevel; to.spread = from.spread; to.panStereo = from.panStereo;
            to.reverbZoneMix = from.reverbZoneMix; to.bypassEffects = from.bypassEffects;
            to.bypassListenerEffects = from.bypassListenerEffects; to.bypassReverbZones = from.bypassReverbZones;
            to.minDistance = from.minDistance; to.maxDistance = from.maxDistance;
            foreach (AudioSourceCurveType t in Enum.GetValues(typeof(AudioSourceCurveType)))
            {
                var curve = from.GetCustomCurve(t);
                if (curve != null && curve.length > 1) to.SetCustomCurve(t, curve);   // one key is the plain value set above
            }
            to.rolloffMode = from.rolloffMode;   // after the curves: setting one can switch it to Custom
            to.enabled = from.enabled;
        }

        // the source a field needs: one of the jet's old ones (silent since 0.35 no longer drives them), else a new one on the same object
        static void Source(object to, object from, string name, GameObject on, AudioSource reuse = null)
        {
            if (!Empty(Field(to, name).GetValue(to))) return;
            var stock = Get<AudioSource>(from, name);
            if (stock == null) return;
            var s = reuse != null ? reuse : on.AddComponent<AudioSource>();
            CopySource(s, stock);
            Set(to, name, s);
        }

        // (a new object cannot be parented to a loaded prefab, a component can be added to it: so the sources sit on the jet's own root,
        // which is where the KR-67 has them, 0,0,0)
        static void AirflowSounds(Aircraft to, Aircraft from)
        {
            if (!Empty(Field(to, "turbineAirAudio").GetValue(to)) || !Empty(Field(to, "distantAudio").GetValue(to))) return;
            foreach (var n in new[] { "distantAudio", "turbineAirAudio", "intakeAirAudio", "intakeAirDistantAudio", "exhaustAirMaxAudio", "exhaustAirMinAudio", "exhaustAirDistantAudio" })
                Source(to, from, n, to.gameObject);
            Fill(to, from, "turbineAirInteriorSound", "turbineAirExteriorSound");
            Copy(to, from, "turbineAirBasePitch", "turbineAirPitchRange", "flightSoundVolume");
            Set(to, "nozzles", Sided<JetNozzle>(to.gameObject));
            Copy(to, from, "useDirectionalAudio");   // last: it is what switches them on
        }

        static void EngineSounds(Turbojet to, Turbojet from)
        {
            if (!Empty(Field(to, "turbineSpoolAudio").GetValue(to))) return;
            Source(to, from, "turbineSpoolAudio", to.gameObject, to.GetComponent<AudioSource>());
            Source(to, from, "turbineIntakeAudio", to.gameObject);
            Fill(to, from, "interiorSpoolSound", "exteriorSpoolSound");
            Copy(to, from, "turbineAudioBasePitch", "turbineAudioPitchRange", "turbineAudioVolume");
        }

        static void AfterburnerSounds(JetNozzle to, JetNozzle from)
        {
            var a = Get<Array>(to, "afterburners"); var b = Get<Array>(from, "afterburners");
            if (a == null || b == null || b.Length == 0) return;
            for (int i = 0; i < a.Length; i++)
            {
                object ours = a.GetValue(i), stock = b.GetValue(Mathf.Min(i, b.Length - 1));
                if (!Empty(Field(ours, "distantSource").GetValue(ours))) continue;
                var near = Get<AudioSource>(ours, "source"); var stockNear = Get<AudioSource>(stock, "source");
                if (near != null && near.clip == null && stockNear != null) { CopySource(near, stockNear); filled++; }   // its clip left the game in 0.35
                else Source(ours, stock, "source", to.gameObject);
                // the nozzle's old thrust sound (0.35 has no such sound) becomes the distant one
                Source(ours, stock, "distantSource", to.gameObject, to.GetComponents<AudioSource>().FirstOrDefault(s => s != Get<AudioSource>(ours, "source")));
                Fill(ours, stock, "interiorSound", "exteriorSound");
                Copy(ours, stock, "afterburnerVolume");
                a.SetValue(ours, i);
            }
        }

        // ---- cockpit and airframe ----

        // Our panel has no such lamp yet, but the game reads the renderer on every frame, and the spoken "terrain" warning hangs on the same
        // code: an empty renderer draws nothing and lets both the warning and the missile lights run.
        static void WarningLight(CockpitWarningLights to, CockpitWarningLights from)
        {
            if (Empty(Field(to, "terrainWarningRenderer").GetValue(to)))
            {
                // any bare marker of the jet will do (a transform with nothing on or under it), nearest the panel first
                var host = to.transform.root.GetComponentsInChildren<Transform>(true)
                    .Where(x => x.childCount == 0 && x.GetComponents<Component>().Length == 1)
                    .OrderBy(x => (x.position - to.transform.position).sqrMagnitude).FirstOrDefault()?.gameObject;
                if (host == null) throw new Exception("no object free for the light");
                var r = host.AddComponent<MeshRenderer>();
                r.enabled = false;
                Set(to, "terrainWarningRenderer", r);
            }
            Fill(to, from, "terrainWarningClip");
        }

        // Multirole1_canopy_int is gone: the KR-67's inner glass has a new material
        static void CanopyGlass(GameObject jet, GameObject kr)
        {
            var glass = kr.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "canopy_F_int")?.sharedMaterial;
            if (glass == null) throw new Exception("the KR-67's inner canopy glass was not found");
            foreach (var r in jet.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.IndexOf("canopy", StringComparison.OrdinalIgnoreCase) < 0 || !r.name.EndsWith("_int")) continue;
                var m = r.sharedMaterials;
                if (m.Length == 0 || m[0] != null) continue;
                m[0] = glass; r.sharedMaterials = m; filled++;
            }
        }

        // Unity 6 renamed PhysicMaterial, so Blueprinter cannot put the game's "Metal" back on our hitboxes, and the bullet hit sound is gone.
        // Metal matters: the game does no crash damage between two parts of the same material.
        static void Skin(GameObject jet, GameObject kr)
        {
            var stockRoot = kr.GetComponent<AeroPart>();
            var metal = kr.GetComponent<MeshCollider>()?.sharedMaterial;
            var cockpit = kr.GetComponentsInChildren<AeroPart>(true).FirstOrDefault(p => p.name == "cockpit");
            foreach (var p in jet.GetComponentsInChildren<AeroPart>(true))
            {
                Fill(p, p.name == "cockpit_section" && cockpit != null ? cockpit : stockRoot, "hitSound");
                if (metal == null) continue;
                foreach (var c in p.GetComponents<MeshCollider>()) if (c.sharedMaterial == null) { c.sharedMaterial = metal; filled++; }
            }
            if (metal == null) throw new Exception("the KR-67's hitbox material was not found");
            foreach (var w in OurMounts())
                foreach (var c in w.prefab.GetComponentsInChildren<Collider>(true))
                    if (!c.isTrigger && c.sharedMaterial == null) { c.sharedMaterial = metal; filled++; }
        }

        // ---- weapons ----

        static IEnumerable<WeaponMount> OurMounts() =>
            Encyclopedia.WeaponLookup.Where(kv => kv.Key.StartsWith(Prefix) && kv.Value != null && kv.Value.prefab != null).Select(kv => kv.Value);

        static WeaponMount Mount(string key)
        {
            if (key == null) return null;
            key = key[0] == '=' ? key.Substring(1) : Prefix + key;
            if (Encyclopedia.WeaponLookup.TryGetValue(key, out var m) && m != null) return m;
            MiG29InstrumentsPlugin.Log.LogWarning($"0.35 parts: store {key} is not in the game, its pylon stays empty");
            return null;
        }

        static void FillLoadouts(AircraftParameters to, AircraftParameters stock)
        {
            Loadout Make(string[] keys) { var l = new Loadout(keys.Select(k => Loadout.Mount.FromWeaponMountSafe(Mount(k))).ToList()); l.DebugCopyRuntimeToInspector(); return l; }
            bool Bare(Loadout l) => l == null || l.mounts.All(m => m.WeaponMount == null);
            if (Bare(to.DefaultPlayerLoadout)) { to.DefaultPlayerLoadout = Make(Loadouts[0]); filled++; }
            if (to.StandardLoadouts == null || to.StandardLoadouts.Length < Loadouts.Length)
                throw new Exception($"{to.StandardLoadouts?.Length ?? 0} presets in the .nobp, {Loadouts.Length} here: the plugin and the .nobp are from different versions");
            for (int i = 0; i < Loadouts.Length; i++)
                if (Bare(to.StandardLoadouts[i].loadout)) { to.StandardLoadouts[i].loadout = Make(Loadouts[i]); filled++; }
            if (Mathf.Approximately(to.cruiseThrottle, 0.99f)) { to.cruiseThrottle = stock.cruiseThrottle; filled++; }   // AI cruise: 0.35 lowered the KR-67's, whose 0.34 value ours still has
            Fill(to, stock, "physicalHUDExtras");   // the 3D HUD's extra readouts, beside the flat HUD's, which are the KR-67's too
        }

        static void AddTaigaLoadouts(AircraftParameters to)
        {
            if (!Encyclopedia.WeaponLookup.ContainsKey("taiga_R74M_outer")) return;   // Taiga Arsenal not installed
            var list = to.StandardLoadouts.ToList();
            foreach (var (name, keys) in TaigaLoadouts)
            {
                if (list.Any(l => l.Name == name)) continue;
                if (keys.Any(k => k != null && k[0] == '=' && !Encyclopedia.WeaponLookup.ContainsKey(k.Substring(1)))) continue;   // an older Taiga
                var l = new Loadout(keys.Select(k => Loadout.Mount.FromWeaponMountSafe(Mount(k))).ToList()); l.DebugCopyRuntimeToInspector();
                list.Add(new StandardLoadout { Name = name, loadout = l, FuelRatio = list[0].FuelRatio });
                filled++;
            }
            to.StandardLoadouts = list.ToArray();
        }

        static void GunEffects()
        {
            var ours = Mount("gsh301_internal")?.prefab.GetComponentInChildren<Gun>(true);
            var stock = Mount("=autocannon_27mm_internal")?.prefab.GetComponentInChildren<Gun>(true);
            if (ours == null || stock == null) throw new Exception("gun not found");
            Fill(ours, stock, "impactEffectGround", "impactEffectConcrete");
        }

        // A dropped tank's small puff and splash (their old effects left the game). The warhead spawns them without checking.
        static void TankEffects()
        {
            GameObject dirt = null, water = null;
            foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>())
                if (g.transform.parent == null) { if (g.name == "cannonHit_50mm_dirt") dirt = g; else if (g.name == "cannonHit_50mm_water") water = g; }
            var gun = Mount("=autocannon_27mm_internal")?.prefab.GetComponentInChildren<Gun>(true);
            if (dirt == null && gun != null) dirt = Get<GameObject>(gun, "impactEffectGround");
            if (water == null && gun != null) water = Get<GameObject>(gun, "impactEffectWater");
            foreach (var tank in new[] { "PTB1150", "PTB1500" })
            {
                var warhead = Get<object>(Missile(tank), "warhead");
                foreach (var (name, effect) in new[] { ("airEffect", dirt), ("armorEffect", dirt), ("terrainEffect", dirt), ("waterSurfaceEffect", water), ("underwaterEffect", water) })
                    if (Empty(Field(warhead, name).GetValue(warhead))) Set(warhead, name, effect);
            }
        }

        static Missile Missile(string key)
        {
            if (Encyclopedia.Lookup.TryGetValue(Prefix + key, out var d) && d != null && d.unitPrefab != null && d.unitPrefab.TryGetComponent<Missile>(out var m)) return m;
            throw new Exception($"{Prefix + key} is not in the game");
        }

        static void HeatSeekerFields()
        {
            if (!Encyclopedia.Lookup.TryGetValue("AAM1", out var s) || s.unitPrefab == null) throw new Exception("the stock heat seeker was not found");
            var stock = s.unitPrefab.GetComponentInChildren<IRSeeker>(true); var stockFuse = Get<object>(s.unitPrefab.GetComponent<Missile>(), "proxyFuse");
            float bonus = Get<float>(stock, "flareRejectionExtra") / Get<float>(stock, "flareRejectionBase");
            foreach (var (key, rejection) in HeatSeekers)
            {
                var m = Missile(key);
                foreach (var seeker in m.GetComponentsInChildren<IRSeeker>(true))
                {
                    if (Get<float>(seeker, "flareRejectionBase") > 0f) continue;
                    Set(seeker, "flareRejectionBase", rejection);
                    Set(seeker, "flareRejectionExtra", rejection * bonus);
                    Copy(seeker, stock, "extraRejectionStartTime", "extraRejectionEndTime");
                }
                // 0.35: a heat seeker's fuse gets less exact the faster the two close, so it no longer stops other missiles every time
                var fuse = Get<object>(m, "proxyFuse");
                if (fuse != null && stockFuse != null && Get<float>(fuse, "maxError") == 0f) { Copy(fuse, stockFuse, "minErrorSpeed", "maxErrorSpeed", "minError", "maxError"); filled++; }
            }
        }
    }
    // The HUD's engine readouts (EngineTelemetry: RPM, throttle, the FAILED and DAMAGED states) find each engine by its part name,
    // the KR-67's engine_L / engine_R. The MiG's engine parts are nacelle_L / nacelle_R, so they never connected: the game logged
    // "Couldn't find engine interface for part engine_L" on every spawn and an engine failure showed nothing there.
    [HarmonyPatch(typeof(EngineTelemetry), "Start")]
    static class EngineTelemetryNames
    {
        static readonly System.Reflection.FieldInfo NameField = AccessTools.Field(typeof(EngineTelemetry), "engineName");
        static void Prefix(EngineTelemetry __instance)
        {
            var hud = SceneSingleton<CombatHUD>.i;
            if (NameField == null || hud == null || hud.aircraft == null || !Holes.IsMiG(hud.aircraft)) return;
            if (NameField.GetValue(__instance) is string n && n.StartsWith("engine_")) NameField.SetValue(__instance, "nacelle_" + n.Substring("engine_".Length));
        }
    }
    [HarmonyPatch(typeof(AeroPart), nameof(AeroPart.CreateJoints))]
    static class StiffJoints
    {
        static void Postfix(AeroPart __instance)
        {
            if (__instance.rb != null && __instance.parentUnit is Aircraft ac && Holes.IsMiG(ac)) __instance.rb.solverIterations = ColdFront.Iterations;
        }
    }
    // The 3D HUD's start-up screen hides itself when the cockpit's boot sequence ends. The MiG's cockpit has no boot sequence, so its
    // placeholder ("VeryLongAndVeryCoolAppName") stayed on the HUD for the whole flight.
    [HarmonyPatch(typeof(NuclearOption.PhysicalHUD.PhysicalLoadingScreen), nameof(NuclearOption.PhysicalHUD.PhysicalLoadingScreen.Initialize))]
    static class NoBootScreen
    {
        static void Postfix(NuclearOption.PhysicalHUD.PhysicalLoadingScreen __instance, Aircraft __0)
        {
            if (Holes.IsMiG(__0) && __0.GetComponentInChildren<TacScreenAudioSource>(true) == null) __instance.gameObject.SetActive(false);
        }
    }
}
