using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace MiG29Tools
{
    // MiG-29 (9.12) weapons: R-73 (AA-11 Archer), R-27R / R-27T (AA-10 Alamo-A / -B), R-60M (AA-8 Aphid), GSh-30-1 cannon.
    // Models: tools/missile_gen.py (procedural, from scratch) -> MiG29Source/missiles.json.
    // Missiles are cloned from stock prefabs for their effects/networking and re-tuned:
    //   R-73  <- AAM1 (MMR-S3, IR + thrust vectoring)
    //   R-27R <- AAM2 (AAM-29, two-stage motor) with its ARH seeker replaced by the SARH seeker of SAM_Radar1
    //            (SARHSeeker guides on missile.owner.radar, so the launching MiG must keep the target illuminated).
    //   R-27T <- AAM2 with the IR seeker of AAM1
    //   R-60M <- AAM1 without thrust vectoring
    //   GSh-30-1 <- gun_27mm_internal (150 rounds, ~1650 rpm, 870 m/s), muzzle moved to the left LERX root.
    public static class MiG29Weapons
    {
        const string ModDir = "Assets/Blueprinter/Mods/mig29";
        const string Dir = ModDir + "/weapons";
        const string GO = "Assets/Blueprinter/_donotship/GameObject/";
        const string MB = "Assets/Blueprinter/_donotship/MonoBehaviour/";

        [Serializable] class PartDump { public string name; public float[] vertices, normals, uvs; public int[] triangles; }
        [Serializable] class Dump { public PartDump[] parts; }

        public class Result { public ScriptableObject r73Mount, r27Mount, r27tMount, r60Mount, gunMount, ptb1500Mount, ptb1150Mount, r73OuterMount, r60OuterMount,
                                     podFlares, podChaff, podBoth; }

        public delegate T Saver<T>(T obj, string path) where T : UnityEngine.Object;

        static Type T(string n) => AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "Assembly-CSharp").Select(a => a.GetType(n)).First(t => t != null);

        static Transform Child(Transform root, string name)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (t == null) throw new Exception($"[MiG29] {root.name}: child not found: {name}");
            return t;
        }

        static Func<UnityEngine.Object, string, UnityEngine.Object> save;

        public static Result Build(Func<UnityEngine.Object, string, UnityEngine.Object> saveAsset, Material skinTemplate)
        {
            save = saveAsset;
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder(ModDir, "weapons");
            var dump = JsonUtility.FromJson<Dump>(File.ReadAllText("MiG29Source/missiles.json"));
            var meshes = dump.parts.ToDictionary(p => p.name, p => (Mesh)save(ToMesh(p), $"{Dir}/MiG29_{p.name}.asset"));
            var mat = (Material)save(MissileMaterial(skinTemplate), $"{Dir}/MiG29_missiles.mat");

            // ---------- R-73 ----------
            var r73 = MakeMissile("AAM1", "mig29_R73", meshes["R73"], mat, length: 2.90f, radius: 0.085f, seekerFrom: null, seekerType: null);
            Tune(r73, so =>
            {
                so.FindProperty("mass").floatValue = 105f;
                so.FindProperty("finArea").floatValue = 0.16f;
                so.FindProperty("gLimit").floatValue = 45f;       // ~40-60 g quoted for the R-73
                so.FindProperty("maxTurnRate").floatValue = 90f;  // gas-vane thrust vectoring: very nimble off the rail
                so.FindProperty("torque").floatValue = 4f;
                Motor(so, 0, thrust: 26000f, burn: 3.5f, fuel: 38f, tvc: 15f);
            });
            TuneSeeker(r73, "IRSeeker", so => FlareRejection(so, 2.2f));
            var r73Prefab = SavePrefab(r73, $"{Dir}/mig29_R73.prefab");

            var r73Def = CloneDef("AAM1", "mig29_R73_def", d =>
            {
                d.FindProperty("jsonKey").stringValue = "mig29_R73";
                d.FindProperty("unitName").stringValue = "R-73";
                d.FindProperty("description").stringValue = "R-73 (AA-11 Archer). Short-range, all-aspect infrared missile with gas-vane thrust vectoring and a wide off-boresight seeker, the MiG-29's dogfight weapon.";
                d.FindProperty("mass").floatValue = 105f;
                d.FindProperty("unitPrefab").objectReferenceValue = r73Prefab;
            });
            SetDefinition(r73Prefab, r73Def);
            var r73Info = CloneInfo("AAM1", "mig29_R73_info", r73Prefab, "R-73", "R-73",
                "Short-range infrared missile. Thrust vectoring and a 45 degree off-boresight seeker; best inside 15 km.",
                minRange: 300f, maxRange: 20000f, minAlignment: 45f, cost: 0.30f, massPerRound: 105f);

            // ---------- R-27R ----------
            var r27 = MakeMissile("AAM2", "mig29_R27R", meshes["R27R"], mat, length: 4.08f, radius: 0.115f, seekerFrom: "SAM_Radar1", seekerType: "SARHSeeker");
            Tune(r27, so =>
            {
                so.FindProperty("mass").floatValue = 253f;
                so.FindProperty("finArea").floatValue = 0.7f;
                so.FindProperty("gLimit").floatValue = 25f;
                so.FindProperty("maxTurnRate").floatValue = 25f;
                so.FindProperty("torque").floatValue = 1.5f;
                Motor(so, 0, thrust: 52000f, burn: 2.5f, fuel: 55f, tvc: 0f);   // boost
                Motor(so, 1, thrust: 16000f, burn: 6.0f, fuel: 40f, tvc: 0f);   // sustain
            });
            TuneSeeker(r27, "SARHSeeker", so =>
            {
                so.FindProperty("seekerAngle").floatValue = 50f;
                so.FindProperty("armDelay").floatValue = 1f;
                so.FindProperty("guidanceDelay").floatValue = 0.5f;
                so.FindProperty("lockPersistence").floatValue = 2f;
            });
            var r27Prefab = SavePrefab(r27, $"{Dir}/mig29_R27R.prefab");

            var r27Def = CloneDef("AAM2", "mig29_R27R_def", d =>
            {
                d.FindProperty("jsonKey").stringValue = "mig29_R27R";
                d.FindProperty("unitName").stringValue = "R-27R";
                d.FindProperty("description").stringValue = "R-27R (AA-10 Alamo-A). Medium-range semi-active radar homing missile. The launching aircraft must keep its radar on the target until impact.";
                d.FindProperty("mass").floatValue = 253f;
                d.FindProperty("unitPrefab").objectReferenceValue = r27Prefab;
            });
            SetDefinition(r27Prefab, r27Def);
            var r27Info = CloneInfo("AAM2", "mig29_R27R_info", r27Prefab, "R-27R", "R-27R",
                "Medium-range semi-active radar missile. Keep the target locked with your radar until impact.",
                minRange: 1000f, maxRange: 50000f, minAlignment: 30f, cost: 0.70f, massPerRound: 253f);

            // ---------- launchers / mounts ----------
            var r73MountPrefab = MakeMount("AAM1_single", "mig29_R73_APU73", "pylon", "aam1", meshes["APU73"], meshes["R73"], mat,
                missileY: -0.10f - 0.085f, r73Info, 2.90f, 0.085f, $"{Dir}/mig29_R73_APU73.prefab", InnerSlope, 1.05f);
            var r27MountPrefab = MakeMount("AAM2_single", "mig29_R27R_AKU470", "pylon", "aam2", meshes["AKU470"], meshes["R27R"], mat,
                missileY: -0.14f - 0.115f, r27Info, 4.08f, 0.115f, $"{Dir}/mig29_R27R_AKU470.prefab", InnerSlope, 0.95f);

            var r73Mount = CloneMount("AAM1_single", "mig29_R73_mount", r73MountPrefab, r73Info, "mig29_R73_single", "R-73", mass: 145f, emptyMass: 40f, drag: 0.04f);
            var r27Mount = CloneMount("AAM2_single", "mig29_R27R_mount", r27MountPrefab, r27Info, "mig29_R27R_single", "R-27R", mass: 333f, emptyMass: 80f, drag: 0.07f);

            // ---------- R-27T: R-27 airframe, infrared seeker ----------
            var r27t = MakeMissile("AAM2", "mig29_R27T", meshes["R27T"], mat, length: 3.80f, radius: 0.115f, seekerFrom: "AAM1", seekerType: "IRSeeker");
            Tune(r27t, so =>
            {
                so.FindProperty("mass").floatValue = 245f;
                so.FindProperty("finArea").floatValue = 0.7f;
                so.FindProperty("gLimit").floatValue = 25f;
                so.FindProperty("maxTurnRate").floatValue = 25f;
                so.FindProperty("torque").floatValue = 1.5f;
                Motor(so, 0, thrust: 52000f, burn: 2.5f, fuel: 55f, tvc: 0f);
                Motor(so, 1, thrust: 16000f, burn: 6.0f, fuel: 40f, tvc: 0f);
            });
            TuneSeeker(r27t, "IRSeeker", so => FlareRejection(so, 1.6f));
            var r27tPrefab = SavePrefab(r27t, $"{Dir}/mig29_R27T.prefab");
            var r27tDef = CloneDef("AAM2", "mig29_R27T_def", d =>
            {
                d.FindProperty("jsonKey").stringValue = "mig29_R27T";
                d.FindProperty("unitName").stringValue = "R-27T";
                d.FindProperty("description").stringValue = "R-27T (AA-10 Alamo-B). The R-27 airframe with an infrared seeker: fire-and-forget at medium range, but the seeker must lock before launch.";
                d.FindProperty("mass").floatValue = 245f;
                d.FindProperty("unitPrefab").objectReferenceValue = r27tPrefab;
            });
            SetDefinition(r27tPrefab, r27tDef);
            var r27tInfo = CloneInfo("AAM1", "mig29_R27T_info", r27tPrefab, "R-27T", "R-27T",
                "Medium-range infrared missile. Fire-and-forget; lock the target's heat signature before launch.",
                minRange: 800f, maxRange: 30000f, minAlignment: 25f, cost: 0.60f, massPerRound: 245f);
            var r27tMountPrefab = MakeMount("AAM2_single", "mig29_R27T_AKU470", "pylon", "aam2", meshes["AKU470"], meshes["R27T"], mat,
                missileY: -0.14f - 0.115f, r27tInfo, 3.80f, 0.115f, $"{Dir}/mig29_R27T_AKU470.prefab", InnerSlope, 0.95f);
            var r27tMount = CloneMount("AAM2_single", "mig29_R27T_mount", r27tMountPrefab, r27tInfo, "mig29_R27T_single", "R-27T", mass: 325f, emptyMass: 80f, drag: 0.07f);

            // ---------- R-60M: small dogfight missile ----------
            var r60 = MakeMissile("AAM1", "mig29_R60M", meshes["R60M"], mat, length: 2.09f, radius: 0.06f, seekerFrom: null, seekerType: null);
            Tune(r60, so =>
            {
                so.FindProperty("mass").floatValue = 44f;
                so.FindProperty("finArea").floatValue = 0.06f;
                so.FindProperty("gLimit").floatValue = 40f;
                so.FindProperty("maxTurnRate").floatValue = 55f;
                so.FindProperty("torque").floatValue = 2.5f;
                Motor(so, 0, thrust: 9500f, burn: 3.0f, fuel: 12f, tvc: 0f);
            });
            TuneSeeker(r60, "IRSeeker", so => FlareRejection(so, 1.4f));
            var r60Prefab = SavePrefab(r60, $"{Dir}/mig29_R60M.prefab");
            var r60Def = CloneDef("AAM1", "mig29_R60M_def", d =>
            {
                d.FindProperty("jsonKey").stringValue = "mig29_R60M";
                d.FindProperty("unitName").stringValue = "R-60M";
                d.FindProperty("description").stringValue = "R-60M (AA-8 Aphid). Light, very agile short-range infrared missile. Less range and flare resistance than the R-73, but small and cheap.";
                d.FindProperty("mass").floatValue = 44f;
                d.FindProperty("unitPrefab").objectReferenceValue = r60Prefab;
            });
            SetDefinition(r60Prefab, r60Def);
            var r60Info = CloneInfo("AAM1", "mig29_R60M_info", r60Prefab, "R-60M", "R-60M",
                "Light short-range infrared missile. Very agile; best inside 6 km.",
                minRange: 200f, maxRange: 8000f, minAlignment: 30f, cost: 0.12f, massPerRound: 44f);
            var r60MountPrefab = MakeMount("AAM1_single", "mig29_R60M_APU60", "pylon", "aam1", meshes["APU60"], meshes["R60M"], mat,
                missileY: -0.08f - 0.06f, r60Info, 2.09f, 0.06f, $"{Dir}/mig29_R60M_APU60.prefab", InnerSlope, 0.80f);
            var r60Mount = CloneMount("AAM1_single", "mig29_R60M_mount", r60MountPrefab, r60Info, "mig29_R60M_single", "R-60M", mass: 66f, emptyMass: 22f, drag: 0.025f);

            // outer pylons: steeper fairing, own launchers (same missiles, same names in the loadout menu)
            var r73OuterPrefab = MakeMount("AAM1_single", "mig29_R73_APU73_outer", "pylon", "aam1", meshes["APU73_O"], meshes["R73"], mat,
                missileY: -0.10f - 0.085f, r73Info, 2.90f, 0.085f, $"{Dir}/mig29_R73_APU73_outer.prefab", OuterSlope, 1.05f);
            var r73OuterMount = CloneMount("AAM1_single", "mig29_R73_outer_mount", r73OuterPrefab, r73Info, "mig29_R73_outer", "R-73", mass: 145f, emptyMass: 40f, drag: 0.04f);
            var r60OuterPrefab = MakeMount("AAM1_single", "mig29_R60M_APU60_outer", "pylon", "aam1", meshes["APU60_O"], meshes["R60M"], mat,
                missileY: -0.08f - 0.06f, r60Info, 2.09f, 0.06f, $"{Dir}/mig29_R60M_APU60_outer.prefab", OuterSlope, 0.80f);
            var r60OuterMount = CloneMount("AAM1_single", "mig29_R60M_outer_mount", r60OuterPrefab, r60Info, "mig29_R60M_outer", "R-60M", mass: 66f, emptyMass: 22f, drag: 0.025f);

            var gunMount = BuildGun();

            // ---------- drop tanks (released like a dumb bomb; the instruments plugin feeds their fuel to the internal tanks) ----------
            var ptb1500Mount = BuildDropTank("PTB1500", "PTB-1500", meshes["PTB1500"], meshes["PTB_PYLON_C"], mat, length: 4.9f, halfHeight: 0.34f, radius: 0.34f,
                pylonDepth: 0.08f, fullMass: 1300f, pylonMass: 35f, drag: 0.10f, rcs: 0.06f, tailClearance: 0.3f,
                desc: "PTB-1500 centreline drop tank: 1,500 litres (about 1,180 kg) of fuel, used before the internal fuel. Select it and fire to drop it, or press the jettison key (Ctrl+J by default).");
            var ptb1150Mount = BuildDropTank("PTB1150", "PTB-1150", meshes["PTB1150"], meshes["PTB_PYLON_W"], mat, length: 4.6f, halfHeight: 0.32f, radius: 0.32f,
                pylonDepth: 0.10f, fullMass: 1000f, pylonMass: 30f, drag: 0.08f, rcs: 0.05f,
                desc: "PTB-1150 wing drop tanks: 1,150 litres (about 905 kg) of fuel each, used before the internal fuel. Select them and fire to drop them, or press the jettison key (Ctrl+J by default).");
            // ---------- wingtip countermeasure pods ----------
            var podMesh = (Mesh)save(CmPodMesh(), $"{Dir}/mig29_cmpod.asset");
            var podFlares = BuildCmPod("flares", "Wingtip Flare Pod", podMesh, mat, flares: CmPodRounds, chaff: 0);
            var podChaff = BuildCmPod("chaff", "Wingtip Chaff Pod", podMesh, mat, flares: 0, chaff: CmPodRounds);
            var podBoth = BuildCmPod("mixed", "Wingtip Flare + Chaff Pod", podMesh, mat, flares: CmPodRounds / 2, chaff: CmPodRounds / 2);
            Debug.Log("[MiG29] weapons built: R-73, R-27R, R-27T, R-60M, GSh-30-1, PTB-1500, PTB-1150, wingtip countermeasure pods");
            return new Result { r73Mount = r73Mount, r27Mount = r27Mount, r27tMount = r27tMount, r60Mount = r60Mount, gunMount = gunMount,
                r73OuterMount = r73OuterMount, r60OuterMount = r60OuterMount,
                ptb1500Mount = ptb1500Mount, ptb1150Mount = ptb1150Mount, podFlares = podFlares, podChaff = podChaff, podBoth = podBoth };
        }

        // ---------------- wingtip countermeasure pods ----------------

        // A slim pod on each wing tip with 60 cartridges (two BVP-30-26M loads): flares, chaff, or 30 of each. Like the game's ECM pod
        // it is a store whose prefab carries a countermeasure: Hardpoint.SpawnMount attaches it to the aircraft, and the aircraft pools
        // countermeasures by name, so a pod's flares and chaff join the jet's own IR Flares and Radar Chaff (the counts go up, and down
        // again if the pod is lost). The flare's starting velocity is read from its ejection point's part, which a prefab cannot point
        // at: the instruments plugin gives it the wing's part when the pod is attached.
        public const int CmPodRounds = 60;   // the user's 30-60 a pod: 60 of one kind, or 30 + 30
        const float PodRadius = 0.075f, PodLength = 1.6f;
        // MiG frame: the wing tip face is at |x| 5.566, y -0.05, its chord from z -1.75 to -0.55 (mig29_mesh.json): the pod sits against
        // it, a little ahead of mid-chord
        public static readonly Vector3 WingtipStation = new Vector3(5.566f + PodRadius + 0.004f, -0.05f, -0.95f);

        // atlas cell centres (tools/missile_gen.py: 4 x 4, row-major from the top)
        static Vector2 Cell(int i) => new Vector2((i % 4 + 0.5f) / 4f, 1f - (i / 4 + 0.5f) / 4f);

        // a body of revolution along z, nose forward: light grey, dark grey end caps
        static Mesh CmPodMesh()
        {
            var prof = new[] { (0.80f, 0f), (0.74f, 0.035f), (0.64f, 0.065f), (0.55f, PodRadius), (-0.62f, PodRadius), (-0.72f, 0.06f), (-0.80f, 0.03f), (-0.80f, 0f) };
            int seg = 16;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k < prof.Length - 1; k++)
            {
                var (z0, r0) = prof[k]; var (z1, r1) = prof[k + 1];
                var cell = Cell(k == 0 || k >= prof.Length - 3 ? 2 : 1);   // dgrey caps, lgrey body
                float slope = Mathf.Atan2(r0 - r1, z0 - z1);
                for (int i = 0; i < seg; i++)
                {
                    float a0 = 2 * Mathf.PI * i / seg, a1 = 2 * Mathf.PI * (i + 1) / seg;
                    Vector3 P(float z, float r, float a) => new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), z);
                    Vector3 N(float a) => new Vector3(Mathf.Cos(a) * Mathf.Cos(slope), Mathf.Sin(a) * Mathf.Cos(slope), Mathf.Sin(slope)).normalized;
                    int b = v.Count;
                    v.Add(P(z0, r0, a0)); v.Add(P(z0, r0, a1)); v.Add(P(z1, r1, a1)); v.Add(P(z1, r1, a0));
                    n.Add(N(a0)); n.Add(N(a1)); n.Add(N(a1)); n.Add(N(a0));
                    for (int q = 0; q < 4; q++) uv.Add(cell);
                    t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });   // outward faces, Unity winding
                }
            }
            var m = new Mesh { name = "mig29_cmpod", vertices = v.ToArray(), normals = n.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() };
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }

        static ScriptableObject BuildCmPod(string id, string name, Mesh mesh, Material mat, int flares, int chaff)
        {
            var kr = AssetDatabase.LoadAssetAtPath<GameObject>(GO + "Multirole1_PLACEHOLDER.prefab");
            var krFlares = kr.GetComponentInChildren(T("FlareEjector"), true);
            var krJammer = kr.GetComponentInChildren(T("RadarJammer"), true);
            var go = new GameObject("mig29_cmpod_" + id);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            Transform Point(string n, float z)   // cartridges leave the pod's underside, a little aft
            {
                var p = new GameObject(n).transform;
                p.SetParent(go.transform, false);
                p.localPosition = new Vector3(0f, -PodRadius, z);
                p.localRotation = Quaternion.LookRotation(new Vector3(0f, -1f, -0.2f).normalized, Vector3.forward);
                return p;
            }
            if (flares > 0)
            {
                var fe = go.AddComponent(T("FlareEjector"));
                EditorUtility.CopySerialized(krFlares, fe);   // the KR-67's flares: prefab, sound, icon, name ("IR Flares")
                var so = new SerializedObject(fe);
                so.FindProperty("ammo").intValue = flares;
                so.FindProperty("aircraft").objectReferenceValue = null;
                so.FindProperty("flareDoors").arraySize = 0;
                var pts = so.FindProperty("ejectionPoints");
                pts.arraySize = 1;
                pts.GetArrayElementAtIndex(0).FindPropertyRelative("transform").objectReferenceValue = Point("flareEjector", -0.45f);
                pts.GetArrayElementAtIndex(0).FindPropertyRelative("part").objectReferenceValue = null;   // the wing's, when attached
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (chaff > 0)
            {
                var ce = go.AddComponent(T("ChaffEjector"));
                var so = new SerializedObject(ce);
                MiG29Countermeasures.ConfigureChaff(so, krJammer, krFlares, chaff, grouping: 1);
                so.FindProperty("aircraft").objectReferenceValue = null;
                var pts = so.FindProperty("ejectionPoints");
                pts.arraySize = 1;
                pts.GetArrayElementAtIndex(0).FindPropertyRelative("transform").objectReferenceValue = Point("chaffEjector", -0.25f);
                pts.GetArrayElementAtIndex(0).FindPropertyRelative("part").objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var prefab = SavePrefab(go, $"{Dir}/mig29_cmpod_{id}.prefab");
            var mount = Clone("ECMPod1", $"mig29_cmpod_{id}_mount");
            var mso = new SerializedObject(mount);
            mso.FindProperty("prefab").objectReferenceValue = prefab;
            mso.FindProperty("info").objectReferenceValue = null;
            mso.FindProperty("jsonKey").stringValue = "mig29_cmpod_" + id;
            mso.FindProperty("mountName").stringValue = name;
            mso.FindProperty("ammo").intValue = flares + chaff;
            mso.FindProperty("mass").floatValue = 45f + 0.5f * (flares + chaff);   // pod and dispenser, 26 mm cartridges
            mso.FindProperty("emptyMass").floatValue = 45f;
            mso.FindProperty("drag").floatValue = 0.004f;
            mso.ApplyModifiedPropertiesWithoutUndo();
            return mount;
        }

        // A "Wingtips" station after the outer pylons: one hardpoint on each wing tip, offering the countermeasure pods.
        // Returns the set's index (loadouts get a slot there).
        public static int SetupWingtips(GameObject go, Vector3 modelOffset, Result w, int outerSet)
        {
            var root = go.transform;
            var so = new SerializedObject(go.GetComponentInChildren(T("WeaponManager"), true));
            var sets = so.FindProperty("hardpointSets");
            int tips = outerSet + 1;
            sets.InsertArrayElementAtIndex(outerSet);   // a copy of the outer set, then made the wingtips'
            var ts = sets.GetArrayElementAtIndex(tips);
            ts.FindPropertyRelative("name").stringValue = "Wingtips";
            var opts = ts.FindPropertyRelative("weaponOptions");
            opts.arraySize = 4;
            opts.GetArrayElementAtIndex(0).objectReferenceValue = null;
            opts.GetArrayElementAtIndex(1).objectReferenceValue = w.podFlares;
            opts.GetArrayElementAtIndex(2).objectReferenceValue = w.podChaff;
            opts.GetArrayElementAtIndex(3).objectReferenceValue = w.podBoth;
            var hps = ts.FindPropertyRelative("hardpoints");
            var upType = T("UnitPart");
            for (int i = 0; i < hps.arraySize && i < 2; i++)
            {
                var hp = hps.GetArrayElementAtIndex(i);
                var oldT = hp.FindPropertyRelative("transform").objectReferenceValue as Transform;
                bool left = oldT != null && oldT.position.x < 0;
                // on the wing tip's own damage part (it breaks off with the tip), else the outer wing's
                var wing = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == (left ? "wingtip_L" : "wingtip_R") && x.GetComponent(upType) != null)
                           ?? Child(root, left ? "wing_outer_L" : "wing_outer_R");
                var t = new GameObject(left ? "hardpoint_wingtip_L" : "hardpoint_wingtip_R").transform;
                t.SetParent(wing, false);
                t.SetPositionAndRotation(new Vector3((left ? -1 : 1) * WingtipStation.x, WingtipStation.y, WingtipStation.z) + modelOffset, Quaternion.identity);
                hp.FindPropertyRelative("transform").objectReferenceValue = t;
                hp.FindPropertyRelative("part").objectReferenceValue = wing.GetComponent(upType);
                hp.FindPropertyRelative("pylonOptions").arraySize = 0;
                hp.FindPropertyRelative("Pylon").objectReferenceValue = null;
                hp.FindPropertyRelative("Plug").objectReferenceValue = null;
                hp.FindPropertyRelative("bayDoors").arraySize = 0;
                // HardpointIndex is only read when a weapon registers (WeaponManager.RegisterWeapon); the pods carry no weapon
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[MiG29] wingtip countermeasure pods: set {tips}, {CmPodRounds} cartridges a pod ({CmPodRounds / 2} + {CmPodRounds / 2} in the mixed one)");
            return tips;
        }

        // ---------------- drop tanks ----------------

        // The tank is a "bomb" with no steering authority (torque 0) and almost no warhead: on impact it bursts with a small puff of
        // dust or spray. Its weapon info has zero effectiveness against everything, so the AI never picks it as a weapon.
        static ScriptableObject BuildDropTank(string id, string name, Mesh tank, Mesh pylon, Material mat, float length, float halfHeight, float radius,
            float pylonDepth, float fullMass, float pylonMass, float drag, float rcs, string desc, float tailClearance = 0f)
        {
            var go = MakeMissile("bomb_250_1", "mig29_" + id, tank, mat, length, radius, seekerFrom: null, seekerType: null);
            // the first that the project's game has: 0.35 renamed these effects
            UnityEngine.Object Fx(params string[] names) => names.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(GO + n + "_PLACEHOLDER.prefab")).FirstOrDefault(g => g != null)
                ?? throw new Exception($"[MiG29] effect {string.Join(" / ", names)} not found");
            Tune(go, so =>
            {
                so.FindProperty("mass").floatValue = fullMass;
                so.FindProperty("torque").floatValue = 0f;          // no steering: it falls where it is dropped
                so.FindProperty("maxTurnRate").floatValue = 0f;
                so.FindProperty("blastYield").floatValue = 1f;      // a bursting tank, not a bomb
                so.FindProperty("pierceDamage").floatValue = 20f;
                so.FindProperty("impactFuse").boolValue = true;
                var wh = so.FindProperty("warhead");
                wh.FindPropertyRelative("airEffect").objectReferenceValue = Fx("cannonHit_50mm_dirt", "cannonHit_50mm_dusty");
                wh.FindPropertyRelative("armorEffect").objectReferenceValue = Fx("cannonHit_50mm_dirt", "cannonHit_50mm_dusty");
                wh.FindPropertyRelative("terrainEffect").objectReferenceValue = Fx("cannonHit_50mm_dirt", "cannonHit_50mm_dusty");
                wh.FindPropertyRelative("waterSurfaceEffect").objectReferenceValue = Fx("cannonHit_50mm_water", "ShellSplash_10kg");
                wh.FindPropertyRelative("underwaterEffect").objectReferenceValue = Fx("cannonHit_50mm_water", "ShellSplash_10kg");
                wh.FindPropertyRelative("fizzleEffect").objectReferenceValue = null;
            });
            TuneSeeker(go, "OpticalSeekerBomb", so =>
            {
                so.FindProperty("searchRadius").floatValue = 0f;
                so.FindProperty("tangibleDelay").floatValue = 1.0f;   // clear of the jet before it can hit anything
                so.FindProperty("armDelay").floatValue = 1.5f;
                so.FindProperty("altitudeFuseHeight").floatValue = 0f;
            });
            var prefab = SavePrefab(go, $"{Dir}/mig29_{id}.prefab");

            var def = CloneDef("Bomb_250_1", $"mig29_{id}_def", d =>
            {
                d.FindProperty("jsonKey").stringValue = "mig29_" + id;
                d.FindProperty("unitName").stringValue = name;
                d.FindProperty("description").stringValue = desc;
                d.FindProperty("mass").floatValue = fullMass;
                d.FindProperty("value").floatValue = 0.01f;
                d.FindProperty("unitPrefab").objectReferenceValue = prefab;
            });
            SetDefinition(prefab, def);

            var info = Clone("info_bomb_250_1", $"mig29_{id}_info");
            var iso = new SerializedObject(info);
            iso.FindProperty("weaponPrefab").objectReferenceValue = prefab;
            iso.FindProperty("weaponName").stringValue = name + " Drop Tank";
            iso.FindProperty("shortName").stringValue = name;
            iso.FindProperty("description").stringValue = desc;
            foreach (var e in new[] { "antiSurface", "antiAir", "antiMissile", "antiRadar" })
                iso.FindProperty("effectiveness." + e).floatValue = 0f;
            iso.FindProperty("pierceDamage").floatValue = 20f;
            iso.FindProperty("blastDamage").floatValue = 0f;
            iso.FindProperty("costPerRound").floatValue = 0.01f;
            iso.FindProperty("massPerRound").floatValue = fullMass;
            iso.FindProperty("fireInterval").floatValue = 0.3f;
            iso.ApplyModifiedPropertiesWithoutUndo();

            var mountPrefab = MakeMount("bomb_250_single", $"mig29_{id}_rack", "pylon", "bomb", pylon, tank, mat,
                missileY: -pylonDepth - halfHeight, info, length, radius, $"{Dir}/mig29_{id}_rack.prefab");
            // a short, quick release instead of the bomb rack's slow 0.5 m slide
            var path = AssetDatabase.GetAssetPath(mountPrefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            var mm = new SerializedObject(root.GetComponentInChildren(T("MountedMissile"), true));
            mm.FindProperty("railLength").floatValue = 0.12f;
            mm.FindProperty("railSpeed").floatValue = 2f;
            mm.ApplyModifiedPropertiesWithoutUndo();
            // While it hangs on the jet, the tank's collider belongs to the jet's main body, and the parts it is not fastened to
            // collide with it. The PTB-1500's 4.9 m capsule reached 8 cm into the tail cone's hitbox: on spawn the overlap pushed the
            // tail cone off its joint (431 kN against a 500 kN limit) before the jet moved (in-game contact log, 2026-11-23). The
            // mounted collider stops short of its tail by tailClearance; the dropped tank keeps its full length.
            if (tailClearance > 0f)
                foreach (var cap in root.GetComponentsInChildren<CapsuleCollider>(true))
                    if (cap.gameObject.GetComponent(T("MountedMissile")) != null && cap.direction == 2)
                    {
                        cap.height -= tailClearance;
                        cap.center += Vector3.forward * (tailClearance / 2f);
                        Debug.Log($"[MiG29] {id} mounted collider: {cap.height:F2} m, its tail {tailClearance:F2} m short of the tank's");
                    }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            mountPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            var m = CloneMount("bomb_250_single", $"mig29_{id}_mount", mountPrefab, info, $"mig29_{id}", name + " drop tank",
                mass: fullMass + pylonMass, emptyMass: pylonMass, drag: drag);
            var mso = new SerializedObject(m);
            mso.FindProperty("emptyDrag").floatValue = 0.01f;
            mso.FindProperty("RCS").floatValue = rcs;
            mso.FindProperty("emptyRCS").floatValue = 0.004f;
            mso.FindProperty("GearSafety").boolValue = true;     // no release with the gear down or on the ground
            mso.FindProperty("GroundSafety").boolValue = true;
            mso.ApplyModifiedPropertiesWithoutUndo();
            return m;
        }

        // ---------------- GSh-30-1 ----------------

        // MiG frame: the gun port on the left LERX root beside the cockpit (the model's port opening). The muzzle used to land at
        // z 2.76, 4.5 m behind it in the wing root, because the mount assumed the muzzle 3 m ahead of the hardpoint (user report, v0.8.5).
        public static readonly Vector3 GunMuzzle = new Vector3(-0.597f, 0.051f, 7.24f);
        // muzzle flash (where rounds leave) relative to the hardpoint in the gun_27mm_internal prefab
        static readonly Vector3 MuzzleInPrefab = new Vector3(0f, 0.038f, 0.764f);

        static ScriptableObject BuildGun()
        {
            var info = Clone("Gun27mm_Autocannon", "mig29_GSh301_info");
            var iso = new SerializedObject(info);
            iso.FindProperty("weaponName").stringValue = "GSh-30-1 Cannon";
            iso.FindProperty("shortName").stringValue = "GUN 30MM";
            iso.FindProperty("description").stringValue = "GSh-30-1: single-barrel 30 mm recoil-operated cannon in the left wing root, 150 rounds. Fires about 1,650 rounds per minute; a one-second burst is a sixth of the magazine, so fire short bursts.";
            iso.FindProperty("muzzleVelocity").floatValue = 870f;
            iso.FindProperty("pierceDamage").floatValue = 600f;
            iso.FindProperty("blastDamage").floatValue = 0.06f;
            iso.FindProperty("massPerRound").floatValue = 0.83f;
            iso.FindProperty("targetRequirements.maxRange").floatValue = 1800f;
            iso.FindProperty("visibilityWhenFired").floatValue = 2500f;
            iso.ApplyModifiedPropertiesWithoutUndo();

            var go = Instance("gun_27mm_internal", "mig29_GSh301");
            var gso = new SerializedObject(go.GetComponentInChildren(T("Gun"), true));
            gso.FindProperty("info").objectReferenceValue = info;
            gso.FindProperty("fireRate").floatValue = 1650f;
            gso.FindProperty("magazineCapacity").intValue = 150;
            gso.FindProperty("ammo").intValue = 150;
            gso.FindProperty("recoilImpulse").floatValue = 420f;
            gso.FindProperty("tracerRatio").intValue = 3;
            gso.FindProperty("bulletSpread").floatValue = 3f;
            gso.ApplyModifiedPropertiesWithoutUndo();
            var prefab = SavePrefab(go, $"{Dir}/mig29_GSh301.prefab");

            var m = Clone("gun_27mm_internal", "mig29_GSh301_mount");
            var mso = new SerializedObject(m);
            mso.FindProperty("prefab").objectReferenceValue = prefab;
            mso.FindProperty("info").objectReferenceValue = info;
            mso.FindProperty("jsonKey").stringValue = "mig29_gsh301_internal";
            mso.FindProperty("mountName").stringValue = "30mm GSh-30-1 (150 rds)";
            mso.FindProperty("ammo").intValue = 150;
            mso.ApplyModifiedPropertiesWithoutUndo();
            return m;
        }

        // Internal cannon: the GSh-30-1 mount replaces the 27 mm; the hardpoint moves so the muzzle (MuzzleInPrefab) is at GunMuzzle.
        public static UnityEngine.Object SetupGun(GameObject go, Vector3 modelOffset, Result w)
        {
            var so = new SerializedObject(go.GetComponentInChildren(T("WeaponManager"), true));
            var sets = so.FindProperty("hardpointSets");
            UnityEngine.Object old = null;
            for (int i = 0; i < sets.arraySize; i++)
            {
                var set = sets.GetArrayElementAtIndex(i);
                if (set.FindPropertyRelative("name").stringValue != "Internal Cannon") continue;
                set.FindPropertyRelative("name").stringValue = "GSh-30-1";
                var opts = set.FindPropertyRelative("weaponOptions");
                for (int k = 0; k < opts.arraySize; k++)
                    if (opts.GetArrayElementAtIndex(k).objectReferenceValue != null)
                    {
                        old = opts.GetArrayElementAtIndex(k).objectReferenceValue;
                        opts.GetArrayElementAtIndex(k).objectReferenceValue = w.gunMount;
                    }
                var hp = set.FindPropertyRelative("hardpoints").GetArrayElementAtIndex(0);
                var t = (Transform)hp.FindPropertyRelative("transform").objectReferenceValue;
                t.position = GunMuzzle + modelOffset - t.rotation * MuzzleInPrefab;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            if (old == null) throw new Exception("[MiG29] internal cannon set not found");
            Debug.Log($"[MiG29] GSh-30-1 installed in place of {old.name}");
            return old;
        }

        // Game 0.35 rebuilt the loadouts: one default (DefaultPlayerLoadout) for the old list's entry 1, and slots that hold a mount and
        // its cargo (_mounts[].WeaponMount) for the plain mounts (weapons[]). The builder writes whichever the project's game has.
        static SerializedProperty Weapons(SerializedProperty loadout) => loadout.FindPropertyRelative("_mounts") ?? loadout.FindPropertyRelative("weapons");
        static SerializedProperty Slot(SerializedProperty weapons, int i)
        {
            var e = weapons.GetArrayElementAtIndex(i);
            return e.propertyType == SerializedPropertyType.ObjectReference ? e : e.FindPropertyRelative("WeaponMount");
        }
        // every loadout's list of slots: the default(s), then the standard ones
        public static List<SerializedProperty> Loadouts(SerializedObject pso)
        {
            var all = new List<SerializedProperty>();
            var old = pso.FindProperty("loadouts");
            if (old == null) all.Add(Weapons(pso.FindProperty("DefaultPlayerLoadout")));
            else for (int i = 0; i < old.arraySize; i++) all.Add(Weapons(old.GetArrayElementAtIndex(i)));
            var std = pso.FindProperty("StandardLoadouts");
            for (int i = 0; i < std.arraySize; i++) all.Add(Weapons(std.GetArrayElementAtIndex(i).FindPropertyRelative("loadout")));
            return all;
        }

        public static int ReplaceInLoadouts(SerializedObject pso, UnityEngine.Object from, UnityEngine.Object to)
        {
            int n = 0;
            void Rep(SerializedProperty weapons)
            {
                for (int i = 0; i < weapons.arraySize; i++)
                    if (Slot(weapons, i).objectReferenceValue == from) { Slot(weapons, i).objectReferenceValue = to; n++; }
            }
            foreach (var l in Loadouts(pso)) Rep(l);
            return n;
        }

        // ---------------- helpers ----------------

        static Mesh ToMesh(PartDump p)
        {
            int n = p.vertices.Length / 3;
            var v = new Vector3[n]; var nr = new Vector3[n]; var uv = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                v[i] = new Vector3(p.vertices[i * 3], p.vertices[i * 3 + 1], p.vertices[i * 3 + 2]);
                nr[i] = new Vector3(p.normals[i * 3], p.normals[i * 3 + 1], p.normals[i * 3 + 2]);
                uv[i] = new Vector2(p.uvs[i * 2], p.uvs[i * 2 + 1]);
            }
            var m = new Mesh { name = "MiG29_" + p.name };
            m.vertices = v; m.normals = nr; m.uv = uv; m.triangles = p.triangles;
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }

        static Texture2D ImportTex(string file, bool srgb, bool normal)
        {
            var dst = $"{Dir}/{file}";
            File.Copy(Path.Combine("MiG29Source", file), dst, true);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.filterMode = FilterMode.Point;          // flat colour cells in the atlas
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        static Material MissileMaterial(Material skinTemplate)
        {
            var atlas = ImportTex("missile_atlas.png", true, false);
            var m = new Material(skinTemplate) { name = "MiG29_missiles" };
            m.SetTexture("_Basecolor", atlas); m.SetTexture("_Livery", atlas); m.SetTexture("_BasecolorDmg", atlas);
            var nrm = ImportTex("flat_normal.png", false, true);
            m.SetTexture("_Normal", nrm); m.SetTexture("_NormalDmg", nrm);
            m.SetTexture("_Metallic", ImportTex("missile_metallic.png", false, false));
            m.SetTexture("_AO", null);
            return m;
        }

        static GameObject Instance(string basePrefab, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GO + basePrefab + "_PLACEHOLDER.prefab"));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            return go;
        }

        static GameObject MakeMissile(string basePrefab, string name, Mesh mesh, Material mat, float length, float radius, string seekerFrom, string seekerType)
        {
            var go = Instance(basePrefab, name);
            // the stock missile mesh lives on the root: swap it, drop other stock meshes (fins etc.)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null) continue;
                if (mf.transform == go.transform) { mf.sharedMesh = mesh; r.sharedMaterials = new[] { mat }; }
                else mf.sharedMesh = null;
            }
            // exhaust effects and missile camera to the new tail
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                var n = t.name.ToLower();
                if (t == go.transform) continue;
                if (n.Contains("fire") || n.Contains("smoke") || n.Contains("effects")) t.localPosition = new Vector3(0, 0, -length / 2 - 0.05f);
                if (n == "missilecam") t.localPosition = new Vector3(0, 0, -length);
            }
            foreach (var c in go.GetComponentsInChildren<CapsuleCollider>(true)) { c.radius = radius; c.height = length; c.center = Vector3.zero; c.direction = 2; }

            if (seekerFrom != null)
            {
                foreach (var s in go.GetComponents(T("MissileSeeker"))) UnityEngine.Object.DestroyImmediate(s, true);
                var donor = AssetDatabase.LoadAssetAtPath<GameObject>(GO + seekerFrom + "_PLACEHOLDER.prefab");
                ComponentUtility.CopyComponent(donor.GetComponent(T(seekerType)));
                ComponentUtility.PasteComponentAsNew(go);
                // the copy may point at objects inside the donor prefab (e.g. the SAM's radar); those are runtime-assigned anyway
                var donorPath = AssetDatabase.GetAssetPath(donor);
                var sso = new SerializedObject(go.GetComponent(T(seekerType)));
                var it = sso.GetIterator();
                while (it.Next(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue != null && AssetDatabase.GetAssetPath(it.objectReferenceValue) == donorPath)
                        it.objectReferenceValue = null;
                // ...except the seeker's own missile: MissileSeeker.missile must point at this missile, or Initialize/Seek throw
                // a NullReferenceException at launch and on every physics tick (v0.5.0 bug, R-27R and R-27T)
                sso.FindProperty("missile").objectReferenceValue = go.GetComponent(T("Missile"));
                sso.ApplyModifiedPropertiesWithoutUndo();
                // the airframe donor (AAM2) is active-radar and spawns ARMED; take the seeker donor's mode (passive SARH / IR) and its
                // warhead arming state. SARHSeeker arms the warhead itself after armDelay and detonates an armed missile that has no
                // target on its first tick: with the AAM2's armed spawn the R-27R blew up at the pylon (user report, v0.9.0).
                var mso = new SerializedObject(go.GetComponent(T("Missile")));
                var dso = new SerializedObject(donor.GetComponent(T("Missile")));
                mso.FindProperty("seekerMode").enumValueIndex = dso.FindProperty("seekerMode").enumValueIndex;
                mso.FindProperty("warhead.Armed").boolValue = dso.FindProperty("warhead.Armed").boolValue;
                mso.ApplyModifiedPropertiesWithoutUndo();
            }
            return go;
        }

        static void Tune(GameObject go, Action<SerializedObject> edit)
        {
            var so = new SerializedObject(go.GetComponent(T("Missile")));
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // game 0.35 splits it: what the seeker starts with, and a bonus that builds up in flight (the stock missile's: as much again, 5 to 10 s)
        static void FlareRejection(SerializedObject so, float value)
        {
            var old = so.FindProperty("flareRejection");
            if (old != null) { old.floatValue = value; return; }
            so.FindProperty("flareRejectionBase").floatValue = value;
            so.FindProperty("flareRejectionExtra").floatValue = value;
            so.FindProperty("extraRejectionStartTime").floatValue = 5f;
            so.FindProperty("extraRejectionEndTime").floatValue = 10f;
        }

        static void TuneSeeker(GameObject go, string type, Action<SerializedObject> edit)
        {
            var so = new SerializedObject(go.GetComponent(T(type)));
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Motor(SerializedObject so, int i, float thrust, float burn, float fuel, float tvc)
        {
            var m = so.FindProperty("motors").GetArrayElementAtIndex(i);
            m.FindPropertyRelative("thrust").floatValue = thrust;
            m.FindPropertyRelative("burnTime").floatValue = burn;
            m.FindPropertyRelative("fuelMass").floatValue = fuel;
            var tv = m.FindPropertyRelative("thrustVectoring");
            if (tv != null) tv.floatValue = tvc;
        }

        static GameObject SavePrefab(GameObject go, string path)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return p;
        }

        static void SetDefinition(GameObject prefab, ScriptableObject def)
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            var so = new SerializedObject(root.GetComponent(T("Missile")));
            so.FindProperty("definition").objectReferenceValue = def;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static ScriptableObject Clone(string src, string dstName)
        {
            var copy = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<ScriptableObject>(MB + src + "_PLACEHOLDER.asset"));
            copy.name = dstName;
            return (ScriptableObject)save(copy, $"{Dir}/{dstName}.asset");
        }

        static ScriptableObject CloneDef(string src, string name, Action<SerializedObject> edit)
        {
            var d = Clone(src, name);
            var so = new SerializedObject(d); edit(so); so.ApplyModifiedPropertiesWithoutUndo();
            return d;
        }

        static ScriptableObject CloneInfo(string src, string name, GameObject prefab, string weaponName, string shortName, string desc,
            float minRange, float maxRange, float minAlignment, float cost, float massPerRound)
        {
            var info = Clone(src + "_info", name);
            var so = new SerializedObject(info);
            so.FindProperty("weaponPrefab").objectReferenceValue = prefab;
            so.FindProperty("weaponName").stringValue = weaponName;
            so.FindProperty("shortName").stringValue = shortName;
            so.FindProperty("description").stringValue = desc;
            so.FindProperty("targetRequirements.minRange").floatValue = minRange;
            so.FindProperty("targetRequirements.maxRange").floatValue = maxRange;
            so.FindProperty("targetRequirements.minAlignment").floatValue = minAlignment;
            so.FindProperty("costPerRound").floatValue = cost;
            so.FindProperty("massPerRound").floatValue = massPerRound;
            so.ApplyModifiedPropertiesWithoutUndo();
            return info;
        }

        static GameObject MakeMount(string basePrefab, string name, string pylonChild, string missileChild, Mesh launcher, Mesh missile, Material mat,
            float missileY, ScriptableObject info, float length, float radius, string path, float levelDeg = 0f, float railNoseZ = 0f)
        {
            var go = Instance(basePrefab, name);
            var rootMf = go.GetComponent<MeshFilter>();
            if (rootMf != null) rootMf.sharedMesh = null; // the stock mount's root mesh (a large pylon): never drawn, it has no renderer (issue #13)

            var pylon = Child(go.transform, pylonChild);
            pylon.localPosition = Vector3.zero; pylon.localRotation = Quaternion.identity; pylon.localScale = Vector3.one; // stock children carry scales for the stock meshes; ours are true size
            pylon.GetComponent<MeshFilter>().sharedMesh = launcher;
            pylon.GetComponent<MeshRenderer>().sharedMaterials = new[] { mat };
            // rail collider: the launcher's box minus its bottom 3 cm, so it never touches the missile (a launched missile spawning
            // in contact with the rail on the wing is a candidate for the reported "aircraft explodes when firing")
            foreach (var bc in pylon.GetComponents<BoxCollider>())
            {
                var b = launcher.bounds; var size = b.size; size.y = Mathf.Max(size.y - 0.03f, 0.02f);
                bc.center = b.center + Vector3.up * (b.size.y - size.y) / 2; bc.size = size;
            }

            var msl = Child(go.transform, missileChild);
            // 1.5 cm below the rail. The station is pitched levelDeg nose-down to follow its fairing; the missile is pitched back up so it
            // stays parallel to the fuselage, under the rail that tools/missile_gen.py tilts about the launcher's nose (railNoseZ).
            float drop = -railNoseZ * Mathf.Tan(levelDeg * Mathf.Deg2Rad);
            msl.localPosition = new Vector3(0, missileY - 0.015f + drop, 0); msl.localRotation = Quaternion.Euler(-levelDeg, 0f, 0f); msl.localScale = Vector3.one;
            msl.GetComponent<MeshFilter>().sharedMesh = missile;
            msl.GetComponent<MeshRenderer>().sharedMaterials = new[] { mat };
            foreach (var c in msl.GetComponents<CapsuleCollider>()) { c.radius = radius; c.height = length; c.center = Vector3.zero; c.direction = 2; }
            var lod = msl.GetComponent<LODGroup>();
            if (lod != null) lod.RecalculateBounds();

            var so = new SerializedObject(msl.GetComponent(T("MountedMissile")));
            so.FindProperty("info").objectReferenceValue = info;
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, path);
        }

        static ScriptableObject CloneMount(string src, string name, GameObject prefab, ScriptableObject info,
            string jsonKey, string mountName, float mass, float emptyMass, float drag)
        {
            var m = Clone(src, name);
            var so = new SerializedObject(m);
            so.FindProperty("prefab").objectReferenceValue = prefab;
            so.FindProperty("info").objectReferenceValue = info;
            so.FindProperty("jsonKey").stringValue = jsonKey;
            so.FindProperty("mountName").stringValue = mountName;
            so.FindProperty("mass").floatValue = mass;
            so.FindProperty("emptyMass").floatValue = emptyMass;
            so.FindProperty("drag").floatValue = drag;
            so.ApplyModifiedPropertiesWithoutUndo();
            return m;
        }

        // ---------------- MiG pylons: inner / middle / outer per wing ----------------

        // MiG-frame pylon shoe positions, measured from the model (blender/pylon_pos.py)
        // Inner and middle: their fairings slope 2.5 deg nose-down too, and their undersides sat 4.3 / 3.8 cm above the level rails at
        // the hardpoint, 10 cm at the back (in-game orthographic side views, user screenshots v0.8.9): raised to the fairing and pitched.
        public static readonly Vector3 InnerPylon = new Vector3(2.36f, -0.228f, 1.31f);
        public static readonly Vector3 MiddlePylon = new Vector3(3.10f, -0.253f, 0.66f);
        public static readonly Vector3 OuterPylon = new Vector3(3.73f, -0.368f, 0.28f);
        // The model's outer pylon fairing slopes: its underside runs 2.5 deg nose-down (y -0.33 at z -0.4 to -0.40 at z +1.0). A level
        // rail touched it only at the front and hung up to 10 cm below it further back (user screenshots, v0.8.8): the outer station sits
        // on that line, pitched to match.
        public const float OuterPylonPitch = 2.5f;
        // The fairings slope nose-down (inner and middle 2.5 deg; outer 5: the KR-67 hardpoint it reuses was already pitched 2.5) and the
        // stations follow them so every store sits flush; the MiG launchers then level their missiles (MakeMount, missile_gen.levelled),
        // so all of them point along the fuselage like the real jet (user reference photo, v0.8.9).
        const float InnerSlope = 2.5f, OuterSlope = 5f;

        // Base-game stores added on top of the MiG weapons and the KR-67's own pylon options (which the inner and middle sets keep).
        // Inner and middle: lighter missiles, small bombs, rocket pods, the 20 mm gun pod, jammers, the tactical nuke. Outer (thin pylons): light
        // stores only. Centreline (belly between the nacelles): bombs, nukes, gun pods, jammers; no long missiles, which would reach the
        // nose gear and the intakes.
        static readonly string[] InnerExtra =
        {
            "AAM3_single", "AAM3_double", "IRMS1_double", "AGM1_double", "AGM1_triple", "AGM_heavy_single", "ARM2_single", "AShM2_single",
            "bomb_125_double", "bomb_125_quad", "bomb_250_single", "bomb_250_glide_single", "bomb_glide1_double", "RocketPod1_single",
            "RocketPod1_triple", "gun_20mm_pod", "ECMPod1", "JammingPod1", "nuclearBomb1_external",
        };
        static readonly string[] MiddleExtra =
        {
            "AAM3_single", "AAM3_double", "IRMS1_double", "AGM1_single", "AGM1_double", "AGM_heavy_single", "ARM2_single",
            "bomb_125_single", "bomb_125_double", "bomb_250_single", "bomb_250_glide_single", "bomb_glide1_single", "bomb_glide1_double",
            "RocketPod1_single", "gun_20mm_pod", "ECMPod1", "nuclearBomb1_external",
        };
        static readonly string[] OuterExtra =
        {
            "AAM3_single", "AAM1_single", "IRMS1_single", "AGM1_single", "RocketPod1_single", "ECMPod1", "SpecialSmokePod", "SpecialFlarePod",
        };
        static readonly string[] CentrelineExtra =
        {
            "bomb_500_single", "bomb_500_glide_single", "bomb_250_single", "bomb_250_triple", "bomb_125_quad", "bomb_cluster1_single",
            "bomb_penetrator1", "AGM_heavy_single", "nuclearBomb1_external", "nuclearBomb1_strategic_external",
            "gun_20mm_pod", "JammingPod1", "ECMPod1", "SpecialSmokePod",
        };

        // appends base-game mounts to a hardpoint set's options, skipping any it already has
        static void AddStock(SerializedProperty set, string[] names)
        {
            var opts = set.FindPropertyRelative("weaponOptions");
            var have = new HashSet<UnityEngine.Object>();
            for (int i = 0; i < opts.arraySize; i++) have.Add(opts.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var n in names)
            {
                var m = AssetDatabase.LoadAssetAtPath<ScriptableObject>(MB + n + "_PLACEHOLDER.asset");
                if (m == null) { Debug.LogWarning("[MiG29] weapon mount not found: " + n); continue; }
                if (!have.Add(m)) continue;
                opts.arraySize++;
                opts.GetArrayElementAtIndex(opts.arraySize - 1).objectReferenceValue = m;
            }
        }

        // Returns the index of the new outer pylon set (loadouts need a slot there).
        public static int SetupPylons(GameObject go, Vector3 modelOffset, Result w)
        {
            Transform root = go.transform;
            Vector3 P(Vector3 v, float side) => new Vector3(side * v.x, v.y, v.z) + modelOffset;
            void Station(string n, Vector3 v, float side)
            {
                var t = Child(root, n);
                t.SetPositionAndRotation(P(v, side), Quaternion.Euler(OuterPylonPitch, 0f, 0f) * t.rotation);
            }
            Station("hardpoint_pylon_L1", InnerPylon, -1); Station("hardpoint_pylon_R1", InnerPylon, 1);
            Station("hardpoint_pylon_L2", MiddlePylon, -1); Station("hardpoint_pylon_R2", MiddlePylon, 1);

            var so = new SerializedObject(go.GetComponentInChildren(T("WeaponManager"), true));
            var sets = so.FindProperty("hardpointSets");
            int inner = -1, middle = -1;
            for (int i = 0; i < sets.arraySize; i++)
            {
                var n = sets.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
                if (n == "Inner Wing Pylons") inner = i;
                if (n == "Outer Wing Pylons") middle = i;
            }
            if (inner < 0 || middle < 0) throw new Exception("[MiG29] wing pylon hardpoint sets not found");

            void AddOptions(int i, params UnityEngine.Object[] mounts)
            {
                var opts = sets.GetArrayElementAtIndex(i).FindPropertyRelative("weaponOptions");
                int at = opts.arraySize > 0 ? 1 : 0; // after the "empty" entry
                foreach (var m in mounts.Reverse())
                {
                    opts.InsertArrayElementAtIndex(at);
                    opts.GetArrayElementAtIndex(at).objectReferenceValue = m;
                }
            }
            sets.GetArrayElementAtIndex(inner).FindPropertyRelative("name").stringValue = "Inner Pylons";
            AddOptions(inner, w.r27Mount, w.r27tMount, w.r73Mount, w.r60Mount, w.ptb1150Mount);
            AddStock(sets.GetArrayElementAtIndex(inner), InnerExtra);
            sets.GetArrayElementAtIndex(middle).FindPropertyRelative("name").stringValue = "Middle Pylons";
            AddOptions(middle, w.r73Mount, w.r60Mount);
            AddStock(sets.GetArrayElementAtIndex(middle), MiddleExtra);
            // The middle pylons are 0.74 m outboard of the inner ones: side-by-side racks (GPO-500 x2 is 0.8 m wide) on both touched
            // (user screenshot, v0.8.7). The middle pylons take single stores, as on the real jet; the inner keep the racks.
            var mo = sets.GetArrayElementAtIndex(middle).FindPropertyRelative("weaponOptions");
            for (int i = mo.arraySize - 1; i >= 0; i--)
            {
                var o = mo.GetArrayElementAtIndex(i).objectReferenceValue;
                if (o != null && new[] { "_double", "_triple", "_quad" }.Any(s => o.name.Contains(s))) mo.DeleteArrayElementAtIndex(i);
            }

            // new outer pair (R-73 / R-60M), inserted right after the middle pylons
            int outer = middle + 1;
            sets.InsertArrayElementAtIndex(middle);
            var os = sets.GetArrayElementAtIndex(outer);
            os.FindPropertyRelative("name").stringValue = "Outer Pylons";
            var oo = os.FindPropertyRelative("weaponOptions");
            oo.arraySize = 3;
            oo.GetArrayElementAtIndex(0).objectReferenceValue = null;
            oo.GetArrayElementAtIndex(1).objectReferenceValue = w.r73OuterMount;
            oo.GetArrayElementAtIndex(2).objectReferenceValue = w.r60OuterMount;
            AddStock(os, OuterExtra);
            var hps = os.FindPropertyRelative("hardpoints");
            var upType = T("UnitPart");
            for (int i = 0; i < hps.arraySize && i < 2; i++)
            {
                var hp = hps.GetArrayElementAtIndex(i);
                var oldT = hp.FindPropertyRelative("transform").objectReferenceValue as Transform;
                bool left = oldT != null && oldT.position.x < 0;
                var wing = Child(root, left ? "wing_outer_L" : "wing_outer_R");
                var t = new GameObject(left ? "hardpoint_pylon_L3" : "hardpoint_pylon_R3").transform;
                t.SetParent(wing, false);
                t.SetPositionAndRotation(P(OuterPylon, left ? -1 : 1), Quaternion.Euler(OuterPylonPitch, 0f, 0f) * (oldT != null ? oldT.rotation : Quaternion.identity));
                hp.FindPropertyRelative("transform").objectReferenceValue = t;
                hp.FindPropertyRelative("part").objectReferenceValue = wing.GetComponent(upType);
                hp.FindPropertyRelative("pylonOptions").arraySize = 0;
                hp.FindPropertyRelative("Pylon").objectReferenceValue = null;
                hp.FindPropertyRelative("Plug").objectReferenceValue = null;
                hp.FindPropertyRelative("bayDoors").arraySize = 0;
                hp.FindPropertyRelative("HardpointIndex").intValue = left ? 8 : 0; // reuse the removed side bays' indices (PylonIndicator arrays stop at 8)
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[MiG29] pylons: inner {inner}, middle {middle}, outer {outer}; {sets.arraySize} hardpoint sets");
            return outer;
        }

        // The wing pylon fairings (tools/pylon_split.py: parts pylon_L1 ... pylon_R3, in the MiG frame), each on its own renderer on
        // its station's part and as that hardpoint's only pylon option: the game's Hardpoint.ShowPylon then shows it while the
        // station carries a store and hides it when it is empty, as on its own jets (GitHub issue #13). The KR-67's pylon and plug
        // renderers had no mesh: they are dropped from the options (no plug: the wing skin under a fairing is whole).
        public static void SetupPylonFairings(GameObject go, Vector3 modelOffset, Dictionary<string, Mesh> fairings, Material skin, Action<Transform, Renderer> addDamage)
        {
            var so = new SerializedObject(go.GetComponentInChildren(T("WeaponManager"), true));
            var sets = so.FindProperty("hardpointSets");
            int done = 0;
            for (int s = 0; s < sets.arraySize; s++)
            {
                var hps = sets.GetArrayElementAtIndex(s).FindPropertyRelative("hardpoints");
                for (int i = 0; i < hps.arraySize; i++)
                {
                    var hp = hps.GetArrayElementAtIndex(i);
                    var t = hp.FindPropertyRelative("transform").objectReferenceValue as Transform;
                    if (t == null || !t.name.StartsWith("hardpoint_pylon_")) continue;
                    string id = t.name.Substring("hardpoint_".Length);   // pylon_L1 ...
                    if (!fairings.TryGetValue(id, out var mesh)) continue;
                    var part = hp.FindPropertyRelative("part").objectReferenceValue as Component;
                    var o = new GameObject("MiG29_" + id);
                    o.transform.SetParent(part != null ? part.transform : t, false);
                    o.transform.SetPositionAndRotation(modelOffset, Quaternion.identity);   // the mesh is in the MiG frame
                    o.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = skin;
                    addDamage(o.transform, r);
                    var opts = hp.FindPropertyRelative("pylonOptions");
                    opts.arraySize = 1;
                    var opt = opts.GetArrayElementAtIndex(0);
                    opt.FindPropertyRelative("cargo").boolValue = false;
                    opt.FindPropertyRelative("mount").objectReferenceValue = null;
                    opt.FindPropertyRelative("renderer").objectReferenceValue = r;
                    hp.FindPropertyRelative("Plug").objectReferenceValue = null;
                    done++;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[MiG29] pylon fairings: {done} of {fairings.Count} on their stations (hidden while empty)");
            if (done != fairings.Count) Debug.LogError("[MiG29] pylon fairings: not every fairing found its station");
        }

        // ---------------- centreline station (PTB-1500) ----------------

        // MiG-frame belly between the engine nacelles: flat at y -0.44 from z 0.5 to 2.0 (blender/analysis/stores_pos.py)
        public static readonly Vector3 CentrelineStation = new Vector3(0f, -0.44f, 1.0f);

        // The KR-67's forward weapon bay becomes the MiG's centreline station: one hardpoint on the belly, no bay doors.
        // Returns the set's index (loadouts keep that slot).
        public static int SetupCentreline(GameObject go, Vector3 modelOffset, Result w)
        {
            var so = new SerializedObject(go.GetComponentInChildren(T("WeaponManager"), true));
            var sets = so.FindProperty("hardpointSets");
            int idx = -1;
            for (int i = 0; i < sets.arraySize; i++)
                if (sets.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == "Forward Weapon Bay") idx = i;
            if (idx < 0) throw new Exception("[MiG29] forward weapon bay set not found");
            var set = sets.GetArrayElementAtIndex(idx);
            set.FindPropertyRelative("name").stringValue = "Centreline";
            var opts = set.FindPropertyRelative("weaponOptions");
            opts.arraySize = 2;
            opts.GetArrayElementAtIndex(0).objectReferenceValue = null;
            opts.GetArrayElementAtIndex(1).objectReferenceValue = w.ptb1500Mount;
            AddStock(set, CentrelineExtra);
            var hps = set.FindPropertyRelative("hardpoints");
            hps.arraySize = 1;
            var hp = hps.GetArrayElementAtIndex(0);
            var t = (Transform)hp.FindPropertyRelative("transform").objectReferenceValue;
            var part = (Component)hp.FindPropertyRelative("part").objectReferenceValue;
            t.name = "hardpoint_centreline";
            t.SetParent(part.transform, true);
            t.SetPositionAndRotation(CentrelineStation + modelOffset, Quaternion.identity);
            t.localScale = Vector3.one;
            hp.FindPropertyRelative("bayDoors").arraySize = 0;
            hp.FindPropertyRelative("pylonOptions").arraySize = 0;
            hp.FindPropertyRelative("Pylon").objectReferenceValue = null;
            hp.FindPropertyRelative("Plug").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[MiG29] centreline station: set {idx} on part {part.name}");
            return idx;
        }

        // the forward bay's KR-67 weapons are not centreline options: empty that slot in every stock loadout
        public static void ClearLoadoutSlot(SerializedObject pso, int index)
        {
            void Clr(SerializedProperty weapons) { if (index < weapons.arraySize) Slot(weapons, index).objectReferenceValue = null; }
            foreach (var l in Loadouts(pso)) Clr(l);
        }

        // Default loadout (loadouts[1]: the loadout screen's starting point and the fallback) and the standard loadouts AI-flown
        // MiGs spawn with. Hardpoint sets: 0 gun, 1 centreline, 2 inner, 3 middle, 4 outer, 5 wingtips, 6 tail hook.
        public static void SetLoadouts(SerializedObject pso, Result w)
        {
            UnityEngine.Object Stock(string n) => AssetDatabase.LoadAssetAtPath<ScriptableObject>(MB + n + "_PLACEHOLDER.asset");
            var airSup = new UnityEngine.Object[] { w.gunMount, null, w.r27Mount, w.r73Mount, w.r73OuterMount, null, null };
            var presets = new (string name, float fuel, UnityEngine.Object[] weapons)[]
            {
                ("Air Superiority (R-27R / R-73)", 0.8f, airSup),
                ("Long-Range CAP (PTB-1500 / R-27R / R-73)", 1.0f, new UnityEngine.Object[] { w.gunMount, w.ptb1500Mount, w.r27Mount, w.r73Mount, w.r73OuterMount, null, null }),
                ("Dogfight (R-27T / R-73 / R-60M)", 0.6f, new UnityEngine.Object[] { w.gunMount, null, w.r27tMount, w.r73Mount, w.r60OuterMount, null, null }),
                ("Strike (FAB-500 / rockets / R-73)", 0.7f, new UnityEngine.Object[] { w.gunMount, null, Stock("bomb_500_single"), Stock("Rocket2_4Pod"), w.r73OuterMount, null, null }),
                ("Ferry (3 drop tanks / R-73)", 1.0f, new UnityEngine.Object[] { w.gunMount, w.ptb1500Mount, w.ptb1150Mount, w.r73Mount, null, null, null }),
            };
            void Fill(SerializedProperty weapons, UnityEngine.Object[] src)
            {
                weapons.arraySize = src.Length;
                for (int i = 0; i < src.Length; i++) Slot(weapons, i).objectReferenceValue = src[i];
            }
            Fill(pso.FindProperty("DefaultPlayerLoadout._mounts") ?? pso.FindProperty("loadouts").GetArrayElementAtIndex(1).FindPropertyRelative("weapons"), airSup);
            var std = pso.FindProperty("StandardLoadouts");
            std.arraySize = presets.Length;
            for (int i = 0; i < presets.Length; i++)
            {
                var e = std.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("disabled").boolValue = false;
                e.FindPropertyRelative("Name").stringValue = presets[i].name;
                e.FindPropertyRelative("FuelRatio").floatValue = presets[i].fuel;
                Fill(Weapons(e.FindPropertyRelative("loadout")), presets[i].weapons);
            }
            Debug.Log($"[MiG29] default loadout + {presets.Length} standard loadouts set");
        }

        // keep loadout.weapons aligned with hardpointSets after inserting the outer pylon set
        public static void InsertLoadoutSlot(SerializedObject pso, int index)
        {
            void Ins(SerializedProperty weapons)
            {
                if (index > weapons.arraySize) return;
                weapons.InsertArrayElementAtIndex(index);
                Slot(weapons, index).objectReferenceValue = null;
            }
            foreach (var l in Loadouts(pso)) Ins(l);
        }
    }
}
