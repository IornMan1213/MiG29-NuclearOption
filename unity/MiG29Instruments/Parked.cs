using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiG29Instruments
{
    // Parked with the engines off: the boarding ladder on the left of the cockpit, red covers in both intakes, canvas covers on the nozzles,
    // each with its red "remove before flight" streamer. All gone as soon as an engine turns or the jet moves. Made here at run time
    // (the first time the jet is found parked), each piece hung on its damage part; visual only, every MiG, player or AI.
    // Colours come from the flat-colour missile atlas (tools/missile_gen.py cells), the brake chute's material.
    public class ParkedDriver : MonoBehaviour
    {
        static readonly Vector3 ModelOffset = new Vector3(0f, -0.44f, -2.655f);   // MiG frame -> aircraft frame
        static readonly Vector2 Red = new Vector2(0.375f, 0.625f), Canvas = new Vector2(0.125f, 0.625f), Metal = new Vector2(0.875f, 0.625f);
        // the left intake's lip, all 64 points of the duct liner's front ring (MiG frame; intake_duct.json): raked, top edge forward
        static readonly float[] Lip =
        {
            -0.433f, -0.571f, 4.560f, -0.428f, -0.543f, 4.600f, -0.422f, -0.513f, 4.660f, -0.416f, -0.480f, 4.720f, -0.409f, -0.444f, 4.780f,
            -0.400f, -0.402f, 4.840f, -0.391f, -0.354f, 4.920f, -0.379f, -0.294f, 5.020f, -0.386f, -0.241f, 5.120f, -0.441f, -0.235f, 5.120f,
            -0.488f, -0.229f, 5.140f, -0.531f, -0.224f, 5.140f, -0.571f, -0.220f, 5.140f, -0.608f, -0.214f, 5.160f, -0.645f, -0.210f, 5.160f,
            -0.680f, -0.204f, 5.180f, -0.717f, -0.200f, 5.180f, -0.754f, -0.195f, 5.180f, -0.793f, -0.189f, 5.200f, -0.834f, -0.183f, 5.200f,
            -0.881f, -0.175f, 5.220f, -0.914f, -0.202f, 5.180f, -0.923f, -0.263f, 5.080f, -0.930f, -0.311f, 5.000f, -0.937f, -0.351f, 4.920f,
            -0.942f, -0.386f, 4.860f, -0.946f, -0.418f, 4.820f, -0.951f, -0.446f, 4.760f, -0.954f, -0.473f, 4.720f, -0.958f, -0.498f, 4.680f,
            -0.962f, -0.523f, 4.640f, -0.966f, -0.547f, 4.600f, -0.970f, -0.571f, 4.560f, -0.974f, -0.597f, 4.520f, -0.981f, -0.624f, 4.460f,
            -0.985f, -0.653f, 4.420f, -0.992f, -0.685f, 4.360f, -0.999f, -0.722f, 4.300f, -1.008f, -0.766f, 4.220f, -1.017f, -0.818f, 4.140f,
            -0.978f, -0.833f, 4.120f, -0.935f, -0.837f, 4.120f, -0.897f, -0.841f, 4.120f, -0.862f, -0.844f, 4.120f, -0.831f, -0.848f, 4.120f,
            -0.801f, -0.851f, 4.120f, -0.773f, -0.854f, 4.120f, -0.745f, -0.857f, 4.120f, -0.717f, -0.861f, 4.120f, -0.688f, -0.865f, 4.120f,
            -0.657f, -0.869f, 4.120f, -0.625f, -0.873f, 4.120f, -0.590f, -0.878f, 4.120f, -0.550f, -0.884f, 4.120f, -0.504f, -0.890f, 4.120f,
            -0.481f, -0.858f, 4.180f, -0.475f, -0.813f, 4.160f, -0.468f, -0.775f, 4.220f, -0.463f, -0.741f, 4.280f, -0.457f, -0.710f, 4.320f,
            -0.453f, -0.681f, 4.380f, -0.448f, -0.653f, 4.420f, -0.443f, -0.626f, 4.460f, -0.438f, -0.599f, 4.520f,
        };
        static readonly Vector3 NozzleExit = new Vector3(0.9f, -0.295f, -3.72f);   // nozzles.json axis end (left: x negated)
        const float NozzleR = 0.44f;
        // The boarding ladder, beside the cockpit opening (z 6.5 to 6.9, the pilot's knees; the windscreen arch is at 7.15). At 6.9 to
        // 7.3 its front rail stood past the arch and the hooks ran through the windscreen glass (user report, 2026-12-21). From the
        // body's own sections (mig29_mesh.json) there: the chine is at x -0.67 (y 0.4) and the bulge below at -0.88 (y 0), so the rails
        // rest outside both; the hooks reach up over the sill and drop down its outside, clear of the canopy glass (x -0.415) whether
        // the canopy is open or shut.
        static readonly Vector3 SillTop = new Vector3(-0.45f, 0.97f, 6.70f);         // where the hooks go over the cockpit sill
        static readonly Vector3 RailTop = new Vector3(-0.80f, 0.62f, 6.70f);         // the rails' top, resting outside the chine
        const float FootOut = 0.55f;                                                   // the foot this much further out than the rail top

        Aircraft ac;
        readonly List<GameObject> pieces = new List<GameObject>();
        Cockpit cockpit;
        bool built, shown;
        float next;
        Material mat;

        void Start() => ac = GetComponent<Aircraft>();
        void OnDestroy() { foreach (var p in pieces) if (p != null) Destroy(p); }

        void LateUpdate()
        {
            if (ac == null || Time.time < next) return;
            next = Time.time + 0.25f;
            try
            {
                bool parked = MiG29InstrumentsPlugin.ParkedKit.Value && Parked();
                if (parked && !built) { Build(); built = true; }
                if (parked == shown) return;
                shown = parked;
                foreach (var p in pieces) if (p != null) p.SetActive(parked);
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }

        bool Parked()
        {
            if (ac.disabled || !MiGParts.OnGround(ac) || ac.speed > 0.5f) return false;
            var engines = MiGParts.Engines(ac, ref cockpit);
            if (engines != null) foreach (var e in engines) if (e.GetRPMRatio() > 0.03f) return false;
            return true;
        }

        void Build()
        {
            var chute = MiGParts.Named(ac, "MiG29_chute_mat");
            mat = chute.Count > 0 ? chute[0].GetComponent<Renderer>()?.sharedMaterial : null;
            if (mat == null) return;
            foreach (var side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "L" : "R";
                Vector3 M(Vector3 v) => new Vector3(side < 0 ? v.x : -v.x, v.y, v.z);
                // intake cover: a plug that fills the mouth just inside the lip, all the way round, its face 3 cm behind the lip and
                // a 12 cm sleeve into the duct; the old one followed every fourth lip point and missed the corners (user screenshot)
                var lip = new List<Vector3>();
                for (int i = 0; i + 2 < Lip.Length; i += 3) lip.Add(M(new Vector3(Lip[i], Lip[i + 1], Lip[i + 2])));
                var b = new MeshBuilder();
                var c = Vector3.zero; foreach (var p in lip) c += p; c /= lip.Count;
                var face = new List<Vector3>();
                foreach (var p in lip)
                {
                    var inPlane = new Vector3(c.x - p.x, c.y - p.y, 0f);
                    face.Add(p + inPlane.normalized * Mathf.Min(0.012f, inPlane.magnitude * 0.5f) + Vector3.back * 0.03f);
                }
                var fc = Vector3.zero; foreach (var p in face) fc += p; fc /= face.Count;
                // one normal for the whole face (Newell's): the face follows the lip, a little out of plane, and per-triangle
                // normals shaded the fan in radial streaks
                var fn = Vector3.zero;
                for (int i = 0; i < face.Count; i++)
                {
                    Vector3 p0 = face[i], p1 = face[(i + 1) % face.Count];
                    fn += new Vector3((p0.y - p1.y) * (p0.z + p1.z), (p0.z - p1.z) * (p0.x + p1.x), (p0.x - p1.x) * (p0.y + p1.y));
                }
                fn.Normalize();
                for (int i = 0; i < face.Count; i++)
                {
                    Vector3 a0 = face[i], a1 = face[(i + 1) % face.Count];
                    b.Tri2(fc, a0, a1, Red, fn);
                    b.Quad2(a0, a1, a1 + Vector3.back * 0.12f, a0 + Vector3.back * 0.12f, Red);
                }
                var low = face[0]; foreach (var p in face) if (p.y < low.y) low = p;
                Streamer(b, Vector3.Lerp(fc, low, 0.92f) + Vector3.forward * 0.01f);
                Piece(b, "intake_" + s, "MiG29_cover_intake_" + s);

                // nozzle cover: a canvas disc over the exit with a short skirt into the nozzle, and its streamer
                var nb = new MeshBuilder();
                var ex = M(new Vector3(-NozzleExit.x, NozzleExit.y, NozzleExit.z));
                const int Seg = 20;
                for (int i = 0; i < Seg; i++)
                {
                    float a0 = i * Mathf.PI * 2f / Seg, a1 = (i + 1) * Mathf.PI * 2f / Seg;
                    Vector3 r0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * NozzleR, r1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * NozzleR;
                    Vector3 back = Vector3.back * 0.03f, fwd = Vector3.forward * 0.18f;
                    nb.Tri2(ex + back, ex + r0 + back, ex + r1 + back, Canvas);
                    nb.Quad2(ex + r0 + back, ex + r1 + back, ex + r1 * 0.97f + fwd, ex + r0 * 0.97f + fwd, Canvas);
                }
                Streamer(nb, ex + Vector3.down * NozzleR * 0.9f + Vector3.back * 0.05f);
                Piece(nb, "nozzle_" + s, "MiG29_cover_nozzle_" + s);
            }
            Ladder();
        }

        // a red streamer 5 cm wide hanging 35 cm from a point
        static void Streamer(MeshBuilder b, Vector3 top)
        {
            Vector3 w = Vector3.right * 0.025f, h = Vector3.down * 0.35f + Vector3.back * 0.03f;
            b.Quad2(top - w, top + w, top + w + h, top - w + h, Red);
        }

        // the boarding ladder: hooked on the left sill, its foot on the ground (found by a ray), two rails and rungs every 28 cm
        void Ladder()
        {
            var rail = RailTop;
            var footGuess = ac.transform.TransformPoint(rail + new Vector3(-FootOut, -2.4f, 0f) + ModelOffset + Vector3.up * 2.4f);
            if (!Physics.Raycast(footGuess, Vector3.down, out var hit, 6f, PhysicsLayers.StaticsMask)) return;
            var foot = ac.transform.InverseTransformPoint(hit.point) - ModelOffset;
            foot.x = rail.x - FootOut; foot.z = rail.z;
            var b = new MeshBuilder();
            var up = (rail - foot).normalized;
            var across = Vector3.forward * 0.2f;   // rails 40 cm apart along the fuselage
            foreach (var sgn in new[] { -1f, 1f })
            {
                Bar(b, foot + across * sgn, rail + across * sgn, 0.02f, Metal);
                // hook arm: from the rail top up to the sill, then 7 cm straight down its outside
                var sill = new Vector3(SillTop.x, SillTop.y, rail.z) + across * sgn;
                Bar(b, rail + across * sgn, sill, 0.015f, Metal);
                Bar(b, sill, sill + new Vector3(0f, -0.07f, 0f), 0.015f, Metal);
            }
            float len = (rail - foot).magnitude;
            for (float d = 0.25f; d < len - 0.05f; d += 0.28f)
            {
                var p = foot + up * d;
                Bar(b, p - across, p + across, 0.015f, Metal);
            }
            Bar(b, rail - across, rail + across, 0.015f, Metal);
            Piece(b, "cockpit_section", "MiG29_ladder");
        }

        // a square bar of half-width r between two points
        static void Bar(MeshBuilder b, Vector3 a, Vector3 c, float r, Vector2 uv)
        {
            var dir = (c - a).normalized;
            var u = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right).normalized * r;
            var v = Vector3.Cross(dir, u).normalized * r;
            Vector3[] ring = { u + v, u - v, -u - v, -u + v };
            for (int i = 0; i < 4; i++) b.Quad2(a + ring[i], a + ring[(i + 1) % 4], c + ring[(i + 1) % 4], c + ring[i], uv);
        }

        // a piece in the aircraft frame (MiG frame + ModelOffset), hung on its damage part (or the aircraft) where it is now
        void Piece(MeshBuilder b, string part, string name)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(ac.transform.position, ac.transform.rotation);
            var parts = MiGParts.Named(ac, part);
            go.transform.SetParent(parts.Count > 0 ? parts[0] : ac.transform, true);
            go.AddComponent<MeshFilter>().sharedMesh = b.Mesh(name, ModelOffset);
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            pieces.Add(go);
        }

        // triangles with one flat colour each, both faces (covers and streamers are seen from either side)
        class MeshBuilder
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();

            public void Tri2(Vector3 a, Vector3 b, Vector3 c, Vector2 col)
            {
                var nn = Vector3.Cross(b - a, c - a).normalized;
                Add(a, b, c, nn, col); Add(a, c, b, -nn, col);
            }
            // with a shared normal (turned to this triangle's side), for a curved face that should shade as one piece
            public void Tri2(Vector3 a, Vector3 b, Vector3 c, Vector2 col, Vector3 shared)
            {
                var nn = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(nn, shared) < 0f) shared = -shared;
                Add(a, b, c, shared, col); Add(a, c, b, -shared, col);
            }
            public void Quad2(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 col) { Tri2(a, b, c, col); Tri2(a, c, d, col); }

            void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 nn, Vector2 col)
            {
                int i0 = v.Count;
                v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn); uv.Add(col); uv.Add(col); uv.Add(col);
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);   // front face: cross(b - a, c - a) along nn
            }

            public Mesh Mesh(string name, Vector3 offset)
            {
                var m = new Mesh { name = name };
                var moved = new List<Vector3>(v.Count); foreach (var p in v) moved.Add(p + offset);
                m.SetVertices(moved); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
                return m;
            }
        }
    }
}
