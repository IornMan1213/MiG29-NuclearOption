using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MiG29Tools
{
    // Presentation polish for the MiG-29: opening canopy, MiG damage display + map icon (rasterised from the MiG's own
    // per-part geometry), liveries, loading screens.
    public static class MiG29Polish
    {
        const string ModDir = "Assets/Blueprinter/Mods/mig29";
        const string UiDir = ModDir + "/ui";
        const string StatusBase = "Assets/Blueprinter/_donotship/GameObject/StatusDisplay_Multirole1_PLACEHOLDER.prefab";

        static Type T(string n) => AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "Assembly-CSharp").Select(a => a.GetType(n)).First(t => t != null);

        static Transform Find(Transform root, string name)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (t == null) throw new Exception("[MiG29] transform not found: " + name);
            return t;
        }

        static void EnsureUiDir()
        {
            if (!AssetDatabase.IsValidFolder(UiDir)) AssetDatabase.CreateFolder(ModDir, "ui");
        }

        // ---------------- canopy ----------------

        // MiG frame (before ModelOffset): windscreen arch and rear canopy hinge, measured from the model (blender/canopy_frame.py)
        const float WindscreenZ = 7.15f;
        static readonly Vector3 CanopyHinge = new Vector3(0f, 0.80f, 5.66f);
        const float CanopyOpenDeg = -42f; // negative: front of the canopy lifts (Unity +X rotation tilts forward down)

        public static void SetupCanopy(GameObject go, Vector3 modelOffset, Renderer migGlass, Func<Mesh, string, Mesh> saveMesh, List<Renderer> exterior)
        {
            var root = go.transform;
            var canopy = go.GetComponentInChildren(T("Canopy"), true);
            var so = new SerializedObject(canopy);
            var hinges = so.FindProperty("canopyHinges");
            var krHinge = hinges.GetArrayElementAtIndex(0).FindPropertyRelative("transform").objectReferenceValue as Transform;
            var frameR = Find(root, "canopyFrame_R"); // the Canopy's ejectionTransform

            // split the glass: windscreen stays fixed, canopy opens
            var mf = migGlass.GetComponent<MeshFilter>();
            var src = mf.sharedMesh;
            var v = src.vertices; var n = src.normals; var uv = src.uv; var tri = src.triangles;
            var front = new List<int>(); var back = new List<int>();
            float splitWorldZ = WindscreenZ + modelOffset.z;
            for (int i = 0; i < tri.Length; i += 3)
            {
                var c = migGlass.transform.TransformPoint((v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3f);
                (c.z > splitWorldZ ? front : back).AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
            }
            Mesh Sub(List<int> t, string name)
            {
                var m = new Mesh { name = name, vertices = v, normals = n, uv = uv, triangles = t.ToArray() };
                m.RecalculateBounds();
                return saveMesh(m, $"{ModDir}/meshes/{name}.asset");
            }
            // the glass seen from inside: the same triangles turned round. The outer glass culls its back faces, so on its own it
            // vanished wherever the open canopy shows its underside (the aircraft selection screen); the KR-67 does the same with
            // canopy_R / canopy_R_int. Outside views only, like the KR-67's: the cockpit view draws the default layer with the main
            // camera's near clip at 1 m on spawn and 0.2 m after any other view, so from the cockpit this tinted layer was cut away at
            // first and covered the canopy's sides after a trip to the outside view (user screenshots).
            // The inside layer's own UVs: the canopy seen from the side, laid inside the light pane of the KR-67 interior glass's mask
            // (multirole1_canopy_int_b: two light panes on a near-black border, u 0.12-0.45 / v 0.25-0.75 is all pane). With the MiG's own
            // UVs a quarter of the glass (44% of the windscreen) sampled the dark border. The grime and scratches still vary across it;
            // the outer glass keeps the MiG's UVs.
            var lo = v[0]; var hi = v[0];
            foreach (var p in v) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            var innerUv = Array.ConvertAll(v, p => new Vector2(Mathf.Lerp(0.12f, 0.45f, Mathf.InverseLerp(lo.z, hi.z, p.z)), Mathf.Lerp(0.25f, 0.75f, Mathf.InverseLerp(lo.y, hi.y, p.y))));
            Mesh Inner(List<int> t, string name)
            {
                var r = new int[t.Count];
                for (int i = 0; i < t.Count; i += 3) { r[i] = t[i]; r[i + 1] = t[i + 2]; r[i + 2] = t[i + 1]; }
                var m = new Mesh { name = name, vertices = v, normals = Array.ConvertAll(n, x => -x), uv = innerUv, triangles = r };
                m.RecalculateBounds();
                return saveMesh(m, $"{ModDir}/meshes/{name}.asset");
            }
            var krInner = Find(root, "canopy_R_int");
            var krInnerR = krInner != null ? krInner.GetComponent<Renderer>() : null;
            var innerMat = krInnerR != null && krInnerR.sharedMaterial != null ? krInnerR.sharedMaterial : migGlass.sharedMaterial;   // the KR-67's interior glass
            Renderer AddInner(Transform outer, List<int> t, string name)
            {
                var o = new GameObject(name);
                o.transform.SetParent(outer, false);
                o.AddComponent<MeshFilter>().sharedMesh = Inner(t, name);
                var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = innerMat;
                return r;
            }
            mf.sharedMesh = Sub(front, "MiG29_windscreen");
            var glass = new GameObject("MiG29_canopy_glass");
            glass.AddComponent<MeshFilter>().sharedMesh = Sub(back, "MiG29_canopy_moving");
            var glassR = glass.AddComponent<MeshRenderer>(); glassR.sharedMaterials = migGlass.sharedMaterials;

            // pivot on the rear sill: canopyHinge (now static) > MiG pivot > canopyFrame_R (ejects) > MiG glass
            var pivot = new GameObject("MiG29_canopyHinge").transform;
            pivot.SetParent(krHinge, false);
            pivot.SetPositionAndRotation(CanopyHinge + modelOffset, Quaternion.identity);
            frameR.SetParent(pivot, true);
            glass.transform.SetParent(frameR, false);
            glass.transform.SetPositionAndRotation(migGlass.transform.position, migGlass.transform.rotation);

            var innerR = new[] { AddInner(migGlass.transform, front, "MiG29_canopy_windscreen_int"), AddInner(glass.transform, back, "MiG29_canopy_moving_int") };

            hinges.GetArrayElementAtIndex(0).FindPropertyRelative("transform").objectReferenceValue = pivot;
            hinges.GetArrayElementAtIndex(0).FindPropertyRelative("hingeAngle").floatValue = CanopyOpenDeg;
            var glassList = so.FindProperty("glassRenderers");
            foreach (var r in new[] { migGlass, glassR, innerR[0], innerR[1] })
            {
                glassList.arraySize++;
                glassList.GetArrayElementAtIndex(glassList.arraySize - 1).objectReferenceValue = r;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            exterior.Add(glassR);
            exterior.AddRange(innerR);   // hidden in the cockpit view (MiG29Cockpit keeps them in the list)
            Debug.Log($"[MiG29] canopy: {back.Count / 3} moving / {front.Count / 3} windscreen tris, hinge {pivot.position}; inside glass {innerMat.name}");
        }

        // ---------------- gear doors ----------------

        // MiG frame door hinges (measured from the model's closed-door mesh, blender/doors.py): (name, hinge, open Z angle, gear wheel)
        static readonly (string name, Vector3 hinge, float openZ, string wheel)[] Doors =
        {
            // the nose doors open 60 deg, not 90: each is curved, its free edge 16 cm below the hinge, so at 90 it swung out to x 0.45,
            // into the intake's inner wall (x 0.36); at 60 it hangs at x 0.33 (user report, 2026-12-21)
            ("nose_L", new Vector3(-0.29f, -0.16f, 4.9f), -60f, "wheel_F"),
            ("nose_R", new Vector3(0.29f, -0.16f, 4.9f), 60f, "wheel_F"),
            ("main_L", new Vector3(-1.65f, 0.06f, 1.33f), -80f, "wheel_L"),
            ("main_R", new Vector3(1.65f, 0.06f, 1.33f), 80f, "wheel_R"),
        };

        static string DoorOf(Vector3 c)
        {
            float ax = Mathf.Abs(c.x);
            if (ax < 0.4f && c.z > 3.4f) return c.x < 0 ? "nose_L" : "nose_R";
            if (ax > 1.0f && ax < 1.8f && c.z > -0.3f && c.z < 2.95f) return c.x < 0 ? "main_L" : "main_R";
            return null; // tiny fittings: dropped
        }

        // The MiG's own doors open with the gear (LandingGear.gearDoors: localEulerAngles lerp closed -> open).
        // The forward main-bay doors cut from the trunk skin (MiG29MainGear, tools/main_bay_door.py): hinged on their lower edge, they
        // swing down and out to hang below the trunk, clear of the leg.
        static IEnumerable<(string name, Vector3 hinge, float openZ, string wheel)> AllDoors()
        {
            foreach (var d in Doors) yield return d;
            var h = MiG29MainGear.DoorHingeL; float a = MiG29MainGear.DoorOpenDeg;
            yield return ("fwd_L", h, a, "wheel_L");
            yield return ("fwd_R", new Vector3(-h.x, h.y, h.z), -a, "wheel_R");
        }

        // The nose-bay seal. With the gear up the closed nose doors leave the bay open at its front end and in slits along the intake
        // walls (the wells and ducts are cut and rebuilt from the model; the top skin is one-sided, so the sky showed through, seen
        // in flight from below, 2026-12-21). The seal is the model's own outer belly skin over the bay, 1 cm inside it: the doors and
        // the real skin cover it wherever they are, and it fills the gaps. Shown only while the gear is locked up (BaySealDriver).
        const float SealInset = 0.01f;
        public static void SetupBaySeal(GameObject go, Vector3 modelOffset, float[] verts, float[] norms, float[] uvs, int[] tris, Material mat,
            Func<Mesh, string, Mesh> saveMesh, Action<Transform, Renderer> addDamage)
        {
            var root = go.transform;
            var lgType = T("LandingGear");
            var wheelT = Find(root, "wheel_F");
            var lg = root.GetComponentsInChildren(lgType, true).First(c =>
            {
                var h = new SerializedObject(c).FindProperty("gearHinge").objectReferenceValue as Transform;
                return h != null && wheelT.IsChildOf(h);
            });
            var partC = new SerializedObject(lg).FindProperty("attachedPart").objectReferenceValue as Component;
            var parent = partC != null ? partC.transform : lg.transform.parent;

            Vector3 V(int i) => new Vector3(verts[i * 3], verts[i * 3 + 1], verts[i * 3 + 2]);
            // candidates: belly-facing triangles over the bay (between the intake walls, from the nose bay's front to its back)
            var cand = new List<int>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = V(tris[t]), b = V(tris[t + 1]), c = V(tris[t + 2]);
                var n = Vector3.Cross(b - a, c - a);
                var m = (a + b + c) / 3f;
                if (Mathf.Abs(m.x) < 0.55f && m.z > 3.3f && m.z < 6.8f && n.y < -0.3f * n.magnitude) cand.Add(t);
            }
            // keep the outermost: nothing else belly-facing below its centre
            bool Below(Vector3 o, int skip)
            {
                foreach (int t in cand)
                {
                    if (t == skip) continue;
                    Vector3 a = V(tris[t]), b = V(tris[t + 1]), c = V(tris[t + 2]);
                    // vertical ray down from o: barycentric test in x/z, then the hit's height
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-9f) continue;
                    float w0 = ((b.z - c.z) * (o.x - c.x) + (c.x - b.x) * (o.z - c.z)) / d;
                    float w1 = ((c.z - a.z) * (o.x - c.x) + (a.x - c.x) * (o.z - c.z)) / d;
                    float w2 = 1f - w0 - w1;
                    if (w0 < 0f || w1 < 0f || w2 < 0f) continue;
                    if (w0 * a.y + w1 * b.y + w2 * c.y < o.y - 0.005f) return true;
                }
                return false;
            }
            var keep = cand.Where(t => !Below((V(tris[t]) + V(tris[t + 1]) + V(tris[t + 2])) / 3f, t)).ToList();
            var map = new Dictionary<int, int>();
            var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nt = new List<int>();
            foreach (int t in keep)
                for (int k = 0; k < 3; k++)
                {
                    int i = tris[t + k];
                    if (!map.TryGetValue(i, out int j))
                    {
                        j = nv.Count; map[i] = j;
                        nv.Add(parent.InverseTransformPoint(V(i) + modelOffset + Vector3.up * SealInset));
                        nn.Add(parent.InverseTransformDirection(new Vector3(norms[i * 3], norms[i * 3 + 1], norms[i * 3 + 2])).normalized);
                        nu.Add(new Vector2(uvs[i * 2], uvs[i * 2 + 1]));
                    }
                    nt.Add(j);
                }
            var mesh = new Mesh { name = "MiG29_bay_seal" };
            mesh.SetVertices(nv); mesh.SetNormals(nn); mesh.SetUVs(0, nu); mesh.SetTriangles(nt, 0);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            mesh = saveMesh(mesh, $"{ModDir}/meshes/MiG29_bay_seal.asset");
            var seal = new GameObject("MiG29_bay_seal");
            seal.transform.SetParent(parent, false);
            seal.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = seal.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.enabled = false;   // the plugin shows it once the gear locks up
            addDamage(parent, r);
            Debug.Log($"[MiG29] nose bay seal: {keep.Count} of {cand.Count} belly triangles, under {parent.name}");
        }

        public static void SetupGearDoors(GameObject go, Vector3 modelOffset, float[] verts, float[] norms, float[] uvs, int[] tris, Material mat,
            Func<Mesh, string, Mesh> saveMesh, Action<Transform, Renderer> addDamage, Func<Vector3, string> doorOf = null)
        {
            doorOf = doorOf ?? DoorOf;
            var root = go.transform;
            var lgType = T("LandingGear");
            int n = verts.Length / 3;
            var V = new Vector3[n]; var N = new Vector3[n]; var U = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                V[i] = new Vector3(verts[i * 3], verts[i * 3 + 1], verts[i * 3 + 2]);
                N[i] = new Vector3(norms[i * 3], norms[i * 3 + 1], norms[i * 3 + 2]);
                U[i] = new Vector2(uvs[i * 2], uvs[i * 2 + 1]);
            }
            var groups = new Dictionary<string, List<int>>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                var d = doorOf((V[tris[i]] + V[tris[i + 1]] + V[tris[i + 2]]) / 3f);
                if (d == null) continue;
                if (!groups.TryGetValue(d, out var l)) groups[d] = l = new List<int>();
                l.AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
            }
            foreach (var (name, hinge, openZ, wheel) in AllDoors())
            {
                if (!groups.TryGetValue(name, out var t)) continue;
                // mesh relative to the hinge
                var hv = V.Select(p => p - hinge).ToArray();
                var m = new Mesh { name = "MiG29_door_" + name, vertices = hv, normals = N, uv = U, triangles = t.ToArray() };
                m.RecalculateBounds(); m.RecalculateTangents();
                m = saveMesh(m, $"{ModDir}/meshes/MiG29_door_{name}.asset");

                var wheelT = Find(root, wheel);
                var lg = root.GetComponentsInChildren(lgType, true).First(c =>
                {
                    var h = new SerializedObject(c).FindProperty("gearHinge").objectReferenceValue as Transform;
                    return h != null && wheelT.IsChildOf(h);
                });
                var lso = new SerializedObject(lg);
                var part = lso.FindProperty("attachedPart").objectReferenceValue as Component;
                var parent = part != null ? part.transform : lg.transform.parent;

                var pivot = new GameObject("MiG29_door_" + name + "_hinge").transform;
                pivot.SetParent(parent, false);
                pivot.SetPositionAndRotation(hinge + modelOffset, Quaternion.identity);
                // LandingGear.GearDoor lerps localEulerAngles component-wise and snaps doors to localEulerAngles zero once retracted, so
                // closed must be zero and open a signed angle: as eulerAngles (0..360) the left doors opened to 270/280 deg and swung the
                // long way round, up through the fuselage (user report, v0.9.0)
                if (Quaternion.Angle(parent.rotation, Quaternion.identity) > 0.01f)
                    throw new Exception($"[MiG29] door {name}: parent {parent.name} is rotated, door angles assume an aligned parent");
                pivot.localRotation = Quaternion.identity;
                var closed = Vector3.zero;
                var open = new Vector3(0f, 0f, openZ);

                var door = new GameObject("MiG29_door_" + name);
                door.transform.SetParent(pivot, false);
                door.AddComponent<MeshFilter>().sharedMesh = m;
                var r = door.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                addDamage(parent, r);

                var doors = lso.FindProperty("gearDoors");
                doors.arraySize++;
                var e = doors.GetArrayElementAtIndex(doors.arraySize - 1);
                e.FindPropertyRelative("transform").objectReferenceValue = pivot;
                e.FindPropertyRelative("closedAngle").vector3Value = closed;
                e.FindPropertyRelative("openAngle").vector3Value = open;
                lso.ApplyModifiedPropertiesWithoutUndo();
            }
            Debug.Log($"[MiG29] gear doors: {string.Join(", ", groups.Select(g => $"{g.Key} {g.Value.Count / 3} tris"))}");
        }

        // ---------------- damage display + map icon ----------------

        class Raster
        {
            public readonly int N; public readonly float[] depth; public readonly int[] id;
            readonly Vector2 center; readonly float half;
            public Raster(int n, Vector2 c, float h) { N = n; center = c; half = h; depth = Enumerable.Repeat(float.MinValue, n * n).ToArray(); id = Enumerable.Repeat(-1, n * n).ToArray(); }
            Vector2 P(Vector3 w) => new Vector2(((w.x - center.x) / half * 0.5f + 0.5f) * N, ((w.z - center.y) / half * 0.5f + 0.5f) * N);
            public void Tri(Vector3 a, Vector3 b, Vector3 c, int part)
            {
                Vector2 pa = P(a), pb = P(b), pc = P(c);
                int x0 = Mathf.Max(0, (int)Mathf.Floor(Mathf.Min(pa.x, pb.x, pc.x))), x1 = Mathf.Min(N - 1, (int)Mathf.Ceil(Mathf.Max(pa.x, pb.x, pc.x)));
                int y0 = Mathf.Max(0, (int)Mathf.Floor(Mathf.Min(pa.y, pb.y, pc.y))), y1 = Mathf.Min(N - 1, (int)Mathf.Ceil(Mathf.Max(pa.y, pb.y, pc.y)));
                float area = (pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x);
                if (Mathf.Abs(area) < 1e-6f) return;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = new Vector2(x + 0.5f, y + 0.5f);
                        float w0 = ((pb.x - p.x) * (pc.y - p.y) - (pb.y - p.y) * (pc.x - p.x)) / area;
                        float w1 = ((pc.x - p.x) * (pa.y - p.y) - (pc.y - p.y) * (pa.x - p.x)) / area;
                        float w2 = 1 - w0 - w1;
                        if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                        int k = y * N + x;
                        float h = w0 * a.y + w1 * b.y + w2 * c.y; // per-pixel height: part borders follow the real surface intersections
                        if (h > depth[k]) { depth[k] = h; id[k] = part; }
                    }
            }
        }

        static Sprite SaveSprite(Color32[] px, int n, string name)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.SetPixels32(px); tex.Apply();
            var path = $"{UiDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.maxTextureSize = n;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void SmoothParts(int[] id, int n, int partCount, int radius)
        {
            var best = new int[n * n]; var bestScore = new int[n * n];
            for (int k = 0; k < best.Length; k++) { best[k] = id[k]; bestScore[k] = -1; }
            var sat = new int[(n + 1) * (n + 1)];
            for (int pi = 0; pi < partCount; pi++)
            {
                bool any = false;
                for (int y = 0; y < n; y++)
                {
                    int row = 0;
                    for (int x = 0; x < n; x++)
                    {
                        if (id[y * n + x] == pi) { row++; any = true; }
                        sat[(y + 1) * (n + 1) + x + 1] = sat[y * (n + 1) + x + 1] + row;
                    }
                }
                if (!any) continue;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        int k = y * n + x;
                        if (id[k] < 0) continue;
                        int x0 = Mathf.Max(0, x - radius), x1 = Mathf.Min(n, x + radius + 1), y0 = Mathf.Max(0, y - radius), y1 = Mathf.Min(n, y + radius + 1);
                        int c = sat[y1 * (n + 1) + x1] - sat[y0 * (n + 1) + x1] - sat[y1 * (n + 1) + x0] + sat[y0 * (n + 1) + x0];
                        if (c > bestScore[k]) { bestScore[k] = c; best[k] = pi; }
                    }
            }
            Array.Copy(best, id, id.Length);
        }

        public class Displays { public Sprite mapIcon; public GameObject statusDisplay; }

        public static Displays BuildDisplays(GameObject go)
        {
            EnsureUiDir();
            var upType = T("UnitPart");
            var parts = go.GetComponentsInChildren(upType, true).ToList();
            var tris = new List<(Vector3 a, Vector3 b, Vector3 c, int part)>();
            // (not the afterburner flames: they trail 8.8 m behind the nozzles and drew spikes off the tail, user report v0.8.6)
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("MiG29_") && !r.name.StartsWith("MiG29_abflame")))
            {
                if (!r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var part = r.GetComponentInParent(upType);
                int pi = parts.IndexOf(part);
                var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                    tris.Add((r.transform.TransformPoint(v[t[i]]), r.transform.TransformPoint(v[t[i + 1]]), r.transform.TransformPoint(v[t[i + 2]]), pi));
            }
            float xmin = tris.Min(q => Mathf.Min(q.a.x, q.b.x, q.c.x)), xmax = tris.Max(q => Mathf.Max(q.a.x, q.b.x, q.c.x));
            float zmin = tris.Min(q => Mathf.Min(q.a.z, q.b.z, q.c.z)), zmax = tris.Max(q => Mathf.Max(q.a.z, q.b.z, q.c.z));
            var center = new Vector2((xmin + xmax) / 2, (zmin + zmax) / 2);
            float half = Mathf.Max(xmax - xmin, zmax - zmin) / 2 * 1.06f;

            // status: one id map at 1024 (outline) and per-part masks at 256
            const int big = 1024, small = 256;
            var ids = new Raster(big, center, half);
            foreach (var q in tris) ids.Tri(q.a, q.b, q.c, q.part);
            // smooth part borders: the airframe split follows the model's triangulation, which zigzags along the wing roots.
            // Each inside pixel takes the part that covers most of a (2R+1)^2 box around it (integral images, one per part);
            // the silhouette itself is unchanged.
            SmoothParts(ids.id, big, parts.Count, radius: 9);
            SmoothParts(ids.id, big, parts.Count, radius: 5);
            var outline = new Color32[big * big];
            for (int y = 0; y < big; y++)
                for (int x = 0; x < big; x++)
                {
                    int k = y * big + x, me = ids.id[k];
                    bool edge = false;
                    for (int dy = -2; dy <= 2 && !edge; dy++)
                        for (int dx = -2; dx <= 2 && !edge; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            int other = (xx < 0 || yy < 0 || xx >= big || yy >= big) ? -1 : ids.id[yy * big + xx];
                            if (other != me && (me >= 0 || other >= 0)) edge = true;
                        }
                    outline[k] = edge ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            var outlineSprite = SaveSprite(outline, big, "MiG29_status_outline");

            // per-part images: downsampled from the filtered id map (same borders as the outline), coverage as alpha
            var partSprites = new Dictionary<string, Sprite>();
            const int f = big / small;
            for (int pi = 0; pi < parts.Count; pi++)
            {
                var px = new Color32[small * small]; int count = 0;
                for (int y = 0; y < small; y++)
                    for (int x = 0; x < small; x++)
                    {
                        int hits = 0;
                        for (int dy = 0; dy < f; dy++)
                            for (int dx = 0; dx < f; dx++)
                                if (ids.id[(y * f + dy) * big + x * f + dx] == pi) hits++;
                        if (hits == 0) continue;
                        px[y * small + x] = new Color32(220, 220, 220, (byte)(255 * hits / (f * f)));
                        count++;
                    }
                if (count > 0) partSprites[parts[pi].name] = SaveSprite(px, small, "MiG29_status_" + parts[pi].name);
            }

            // map icon: whole silhouette, nose up, white
            const int icon = 128;
            var sil = new Raster(icon, center, half);
            foreach (var q in tris) sil.Tri(q.a, q.b, q.c, 0);
            var ipx = sil.id.Select(i => i >= 0 ? new Color32(245, 245, 245, 255) : new Color32(0, 0, 0, 0)).ToArray();
            var mapIcon = SaveSprite(ipx, icon, "MiG29_mapIcon");

            // status display prefab: KR-67 layout, MiG art, every part image full-frame over the outline
            var disp = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StatusBase));
            PrefabUtility.UnpackPrefabInstance(disp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            disp.name = "StatusDisplay_MiG29";
            var rootRect = (RectTransform)disp.transform;
            disp.GetComponent<Image>().sprite = outlineSprite;
            // one image per MiG part, named after it (the game pairs each image with the part of that name). The KR-67 layout's
            // images carry the Ifrit's part names, so after the MiG got its own parts most of them matched nothing and stayed
            // blank (user report, 2026-11-12): they are replaced by images made from the first of them.
            var templates = disp.GetComponentsInChildren<Image>(true)
                .Where(img => img.gameObject != disp && img.transform.parent == disp.transform && !img.name.StartsWith("ENGINE FIRE")).ToList();
            var display = disp.GetComponent(T("StatusDisplay"));
            var dso = new SerializedObject(display);
            var list = dso.FindProperty("statusDisplays");
            float red = list.arraySize > 0 ? list.GetArrayElementAtIndex(0).FindPropertyRelative("redStatusThreshold").floatValue : 0.5f;
            var template = templates[0].gameObject;
            var made = new List<Image>();
            foreach (var kv in partSprites.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                var obj = UnityEngine.Object.Instantiate(template, disp.transform); obj.name = kv.Key;
                var img = obj.GetComponent<Image>();
                var rt = (RectTransform)img.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero; rt.sizeDelta = rootRect.sizeDelta; rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity;
                img.sprite = kv.Value; img.enabled = true;
                made.Add(img);
            }
            foreach (var t in templates) UnityEngine.Object.DestroyImmediate(t.gameObject);
            for (int i = 0; i < made.Count; i++) made[i].transform.SetSiblingIndex(i);   // under the engine fire lamps
            list.arraySize = made.Count;
            for (int i = 0; i < made.Count; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("partImage").objectReferenceValue = made[i];
                e.FindPropertyRelative("redStatusThreshold").floatValue = red;
            }
            dso.ApplyModifiedPropertiesWithoutUndo();
            var madeNames = made.Select(m => m.name).ToList();
            // engine fire lamps over the MiG engines
            foreach (var side in new[] { "L", "R" })
            {
                var lamp = disp.transform.Find("ENGINE FIRE " + side) as RectTransform;
                var eng = Find(go.transform, "nacelle_" + side);
                if (lamp == null) continue;
                var p = new Vector2(eng.position.x - center.x, eng.position.z - center.y) / half * 0.5f;
                lamp.anchoredPosition = new Vector2(p.x * rootRect.sizeDelta.x, p.y * rootRect.sizeDelta.y);
            }
            var path = $"{UiDir}/StatusDisplay_MiG29.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(disp, path);
            UnityEngine.Object.DestroyImmediate(disp);
            Debug.Log($"[MiG29] damage display: {madeNames.Count} part images ({string.Join(", ", madeNames)}), red below {red}; map icon built");
            return new Displays { mapIcon = mapIcon, statusDisplay = prefab };
        }

        // ---------------- liveries ----------------

        static Texture2D ImportColor(string file)
        {
            EnsureUiDir();
            var dst = $"{ModDir}/textures/{file}";
            File.Copy(Path.Combine("MiG29Source", file), dst, true);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
            imp.maxTextureSize = 2048; imp.sRGBTexture = true; imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        static string Livery(string name, Texture2D tex, Color32 weaponColor)
        {
            var path = $"{ModDir}/{name}.asset";
            var livery = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (livery == null) { livery = ScriptableObject.CreateInstance(T("LiveryData")); AssetDatabase.CreateAsset(livery, path); }
            var lso = new SerializedObject(livery);
            lso.FindProperty("Texture").objectReferenceValue = tex;
            lso.FindProperty("Glossiness").floatValue = 0f;
            var colors = lso.FindProperty("Colors");
            colors.arraySize = 1;
            colors.GetArrayElementAtIndex(0).FindPropertyRelative("Color").colorValue = weaponColor;
            colors.GetArrayElementAtIndex(0).FindPropertyRelative("Count").intValue = 1;
            lso.ApplyModifiedPropertiesWithoutUndo();
            return AssetDatabase.AssetPathToGUID(path);
        }

        // Two schemes for each team only. The nine the mod used to carry for both sides (grey, desert, digital, display and the five
        // profile schemes, tools/livery_*.py) are Steam Workshop liveries now, made with Shockfront's livery kit (liveries/README.md).
        public static void SetLiveries(SerializedObject pso)
        {
            // only for a faction with no team schemes of its own (none in the stock game)
            var grey = Livery("MiG29_livery", AssetDatabase.LoadAssetAtPath<Texture2D>(ModDir + "/textures/mig29_basecolor.png"), new Color32(170, 178, 178, 255));
            // hand-painted in Blender (blender/livery_edit.py), copied into MiG29Source by build_mig29.ps1 when it exists
            string custom = File.Exists(Path.Combine("MiG29Source", "mig29_basecolor_custom.png"))
                ? Livery("MiG29_livery_custom", ImportColor("mig29_basecolor_custom.png"), new Color32(170, 178, 178, 255)) : null;
            // what older builds left in the mod folder for the liveries that moved to the Workshop: everything there ships in the .nobp
            var gone = new List<string> { "desert", "digital", "display", "german", "digital741", "ovt", "white44", "lii" };
            var goneAssets = new List<string> { "desert", "digital", "display", "german", "tricolour", "ovt", "white44", "lii" };
            if (custom == null) { gone.Add("custom"); goneAssets.Add("custom"); }
            foreach (var g in gone) AssetDatabase.DeleteAsset($"{ModDir}/textures/mig29_basecolor_{g}.png");
            foreach (var g in goneAssets) AssetDatabase.DeleteAsset($"{ModDir}/MiG29_livery_{g}.asset");

            var liveries = pso.FindProperty("liveries");
            var factions = new List<(UnityEngine.Object faction, bool pala)>();
            for (int i = 0; i < liveries.arraySize; i++)
            {
                var e = liveries.GetArrayElementAtIndex(i);
                var f = e.FindPropertyRelative("faction").objectReferenceValue;
                if (factions.Any(x => x.faction == f)) continue;
                factions.Add((f, e.FindPropertyRelative("name").stringValue.ToUpperInvariant().Contains("PALA")));
            }
            // team schemes (tools/livery_profiles.py): listed only under their own faction's entries, and the game offers a livery with
            // a faction only at that faction's airbases (LoadoutSelector.GetLiveryOptions), so BDF never sees PALA's and the reverse
            var bdfOnly = new List<(string, string)>
            {
                ("BDF Coastal 07", Livery("MiG29_livery_bdf_coastal", ImportColor("mig29_basecolor_bdf_coastal.png"), new Color32(150, 166, 182, 255))),
                ("BDF Woodland 22", Livery("MiG29_livery_bdf_woodland", ImportColor("mig29_basecolor_bdf_woodland.png"), new Color32(92, 108, 66, 255))),
                // worn versions (tools/livery_weather.py): frontline dirt, exhaust soot and gun gas
                ("BDF Coastal 07 Worn", Livery("MiG29_livery_bdf_coastal_worn", ImportColor("mig29_basecolor_bdf_coastal_worn.png"), new Color32(150, 166, 182, 255))),
                ("BDF Woodland 22 Worn", Livery("MiG29_livery_bdf_woodland_worn", ImportColor("mig29_basecolor_bdf_woodland_worn.png"), new Color32(92, 108, 66, 255))),
            };
            var palaOnly = new List<(string, string)>
            {
                ("PALA Desert 315", Livery("MiG29_livery_pala_desert", ImportColor("mig29_basecolor_pala_desert.png"), new Color32(204, 180, 136, 255))),
                ("PALA Night 513", Livery("MiG29_livery_pala_night", ImportColor("mig29_basecolor_pala_night.png"), new Color32(58, 58, 62, 255))),
                ("PALA Desert 315 Worn", Livery("MiG29_livery_pala_desert_worn", ImportColor("mig29_basecolor_pala_desert_worn.png"), new Color32(204, 180, 136, 255))),
                ("PALA Night 513 Worn", Livery("MiG29_livery_pala_night_worn", ImportColor("mig29_basecolor_pala_night_worn.png"), new Color32(58, 58, 62, 255))),
            };
            string FactionName(UnityEngine.Object f) => f == null ? "" : new SerializedObject(f).FindProperty("factionName")?.stringValue ?? "";
            List<(string, string)> TeamSchemes(UnityEngine.Object f) =>
                FactionName(f) == "Boscali" ? bdfOnly : FactionName(f) == "Primeva" ? palaOnly : new List<(string, string)>();
            List<(string, string)> Order(UnityEngine.Object f)
            {
                var order = TeamSchemes(f).ToList();
                if (order.Count == 0)
                {
                    order.Add(("Fulcrum Grey", grey));
                    order.Add(("Fulcrum Grey Worn", Livery("MiG29_livery_worn", ImportColor("mig29_basecolor_worn.png"), new Color32(170, 178, 178, 255))));
                }
                if (custom != null) order.Add(("Fulcrum Custom", custom));
                return order;
            }
            liveries.arraySize = factions.Sum(f => Order(f.faction).Count);
            int k = 0;
            foreach (var (faction, _) in factions)
            {
                var order = Order(faction);
                Debug.Log($"[MiG29] liveries for '{FactionName(faction)}': {string.Join(", ", order.Select(o => o.Item1))}");
                foreach (var (name, guid) in order)
                {
                    var e = liveries.GetArrayElementAtIndex(k++);
                    e.FindPropertyRelative("name").stringValue = name;
                    e.FindPropertyRelative("faction").objectReferenceValue = faction;
                    e.FindPropertyRelative("assetReference.m_AssetGUID").stringValue = guid;
                    e.FindPropertyRelative("assetReference.m_SubObjectName").stringValue = string.Empty;
                }
            }
        }

        // ---------------- loading screens ----------------

        // Aryx's Weaponry Pack (github.com/Aryx3D/AryxWeaponryPack), optional: Blueprinter's add-weapon op names his weapon mounts by
        // key for our pylons, so when his pack is installed its weapons are offered on them; without it Blueprinter logs one
        // "weapon not found" line per key and skips it (ops run once at load, after every mod's bundles: no dependency, no cost in
        // flight). Only his keys are named here; nothing of his is copied. A fighter's set of his external weapons (bay mounts
        // left out: no bays; nor his drop tanks: the MiGs have their own PTB-1500 / PTB-1150): stations by name (centre, inner, middle,
        // outer, outboard on the K airframe's fourth pair).
        static readonly (string key, string[] stations, bool bigWingOnly)[] AryxWeapons =
        {
            ("Aryx_LRIRM1_Single", new[] { "inner", "middle", "outer" }, false),
            ("Aryx_LRIRM1_Double", new[] { "inner" }, false),
            ("Aryx_SRIRM1_Single", new[] { "inner", "middle", "outer", "outboard" }, false),
            ("Aryx_SRIRM1_Double", new[] { "inner" }, false),
            ("Aryx_Wep_ARM2_single", new[] { "inner", "middle" }, false),
            ("Aryx_Wep_ARM2_double", new[] { "inner" }, false),
            ("Aryx_FastAGM1_x1", new[] { "inner", "middle" }, false),
            ("Aryx_FastAGM1_x2", new[] { "inner" }, false),
            ("Aryx_FastAGM1_x3", new[] { "inner" }, false),
            ("Aryx_ClusterBomb1_Single", new[] { "inner", "middle" }, false),
            ("Aryx_ClusterBomb1_Double", new[] { "inner" }, false),
            ("aryx_glidebomb400_single", new[] { "inner", "middle" }, false),
            ("aryx_glidebomb400_double", new[] { "inner" }, false),
            ("Aryx_SmallCruiseMissile1_Single", new[] { "inner", "middle" }, false),
            ("Aryx_SmallCruiseMissile1_Double", new[] { "inner" }, false),
            ("Aryx_HeavyRocket1_x1", new[] { "inner", "middle" }, false),
            ("Aryx_HeavyRocket1_x2", new[] { "inner" }, false),
            ("Aryx_FastAShM1_Single", new[] { "inner", "middle" }, true),
            ("Aryx_SmallJammingPod", new[] { "centre" }, false),
            ("Aryx_ExternalTargetingPod", new[] { "centre" }, false),
            ("Aryx_Gunpod_Swivel30mm", new[] { "centre" }, false),
        };

        // the ops for these jets (key, and whether it has the K airframe's outboard pair, which moves the wingtips and hook on by one)
        public static void BuildAryxWeapons(string root, IList<(string key, bool bigWing)> jets)
        {
            var dir = root + "/AryxSupport";
            if (AssetDatabase.IsValidFolder(dir)) AssetDatabase.DeleteAsset(dir);   // afresh: an entry dropped here is gone from the build
            AssetDatabase.CreateFolder(root, "AryxSupport");
            int Index(string station, bool bigWing) => station == "centre" ? 1 : station == "inner" ? 2 : station == "middle" ? 3
                : station == "outer" ? 4 : station == "outboard" && bigWing ? 5 : -1;
            int made = 0;
            foreach (var (key, stations, bigWingOnly) in AryxWeapons)
            {
                var op = ScriptableObject.CreateInstance<Blueprinter.OpAddWeaponToHardpoint>();
                op.weaponJsonKey = key;
                foreach (var (jet, bigWing) in jets)
                {
                    if (bigWingOnly && !bigWing) continue;
                    var sets = stations.Select(s => Index(s, bigWing)).Where(i => i >= 0).Distinct().ToList();
                    if (sets.Count > 0) op.aircraft.Add(new Blueprinter.OpAddWeaponToHardpoint.AircraftTarget { aircraftJsonKey = jet, hardpointIndices = sets });
                }
                if (op.aircraft.Count == 0) continue;
                AssetDatabase.CreateAsset(op, $"{dir}/OpAddWeaponToHardpoint_{key}.asset");
                made++;
            }
            Debug.Log($"[MiG29] Aryx's Weaponry Pack: {made} of his weapons offered on {jets.Count} jet(s) when it is installed");
        }

        // Blueprinter 2.1.1's loading-screen hints (OpAddHints, at most 10 per mod by default): the features players most often miss.
        static readonly string[] Hints =
        {
            "Press Ctrl+C at low speed to pull Pugachev's Cobra. Change the key and how long it holds in Configuration Manager > Flight.",
            "Press Ctrl+J to jettison the drop tanks, or let them drop on their own when empty (Configuration Manager > Drop tanks).",
            "The R-27R is guided by your radar all the way: keep the target locked until it hits. The lock cue reminds you.",
            "Press Ctrl+M to fold the cockpit mirrors away.",
            "Give flares and chaff their own keys, keyboard or HOTAS, in Configuration Manager > Countermeasures.",
            "Install the NO Mirrors mod and the rear-view mirrors really reflect.",
            "Rearrange the cockpit with the Cockpit Editor and load your own cockpit setup.",
            "Prefer the gauges? Hide the flight HUD in Configuration Manager > HUD and keep the weapon and damage readouts.",
            "The SPO-15 panel shows which way radar threats are, how close, and when one has locked you.",
            "Turn the cockpit's night lighting up or down in Configuration Manager > Cockpit.",
        };

        public static void BuildHints()
        {
            var path = ModDir + "/OpAddHints.asset";
            var op = AssetDatabase.LoadAssetAtPath<Blueprinter.Editor.Ops.OpAddHints>(path);
            if (op == null) { op = ScriptableObject.CreateInstance<Blueprinter.Editor.Ops.OpAddHints>(); AssetDatabase.CreateAsset(op, path); }
            op.hints = Hints.Select(h => new Blueprinter.Editor.Ops.OpAddHints.HintEntry { type = "MiG-29 tip", text = h }).ToArray();
            EditorUtility.SetDirty(op);
        }

        public static void BuildLoadingScreens()
        {
            EnsureUiDir();
            var sprites = new List<Sprite>();
            foreach (var file in new[] { "loading_mig29_bank.png", "loading_mig29_climb.png", "loading_mig29_digital.png", "loading_mig29_display.png" })
            {
                var dst = $"{UiDir}/{file}";
                File.Copy(Path.Combine("MiG29Source", file), dst, true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
                var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
                imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false; imp.maxTextureSize = 2048; imp.npotScale = TextureImporterNPOTScale.None;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
                sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(dst));
            }
            var path = ModDir + "/OpAddLoadingScreens.asset";
            var op = AssetDatabase.LoadAssetAtPath<Blueprinter.Editor.Ops.OpAddLoadingScreens>(path);
            if (op == null) { op = ScriptableObject.CreateInstance<Blueprinter.Editor.Ops.OpAddLoadingScreens>(); AssetDatabase.CreateAsset(op, path); }
            op.images = sprites.ToArray();
            EditorUtility.SetDirty(op);
        }
    }
}
