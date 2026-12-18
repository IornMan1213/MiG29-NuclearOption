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
        // the left intake's lip, every fourth point of the duct liner's front ring (MiG frame; intake_duct.json): raked, low edge forward
        static readonly float[] Lip =
        {
            -0.433f,-0.571f,4.560f, -0.409f,-0.444f,4.780f, -0.386f,-0.241f,5.120f, -0.571f,-0.220f,5.140f, -0.717f,-0.200f,5.180f,
            -0.881f,-0.175f,5.220f, -0.937f,-0.351f,4.920f, -0.954f,-0.473f,4.720f, -0.970f,-0.571f,4.560f, -0.992f,-0.685f,4.360f,
            -0.978f,-0.833f,4.120f, -0.831f,-0.848f,4.120f, -0.717f,-0.861f,4.120f, -0.590f,-0.878f,4.120f, -0.475f,-0.813f,4.160f,
            -0.453f,-0.681f,4.380f,
        };
        static readonly Vector3 NozzleExit = new Vector3(0.9f, -0.295f, -3.72f);   // nozzles.json axis end (left: x negated)
        const float NozzleR = 0.44f;
        static readonly Vector3 SillTop = new Vector3(-0.52f, 0.44f, 6.30f);         // the left cockpit sill, where the ladder hooks (ray cast on the body mesh)
        const float LadderOut = 0.75f;                                                 // its foot this far further out than the hook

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
            if (cockpit == null && ac.cockpit != null) cockpit = ((Component)ac.cockpit).GetComponentInChildren<Cockpit>(true);
            var engines = cockpit != null ? cockpit.GetEngineStates() : null;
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
                // intake cover: a plug just inside the raked lip, and its streamer from the lowest point
                var lip = new List<Vector3>();
                for (int i = 0; i + 2 < Lip.Length; i += 3) lip.Add(M(new Vector3(Lip[i], Lip[i + 1], Lip[i + 2])));
                var b = new MeshBuilder();
                var c = Vector3.zero; foreach (var p in lip) c += p; c /= lip.Count;
                for (int i = 0; i < lip.Count; i++)
                {
                    Vector3 a = Vector3.Lerp(c, lip[i], 0.97f) + Vector3.back * 0.04f, d = Vector3.Lerp(c, lip[(i + 1) % lip.Count], 0.97f) + Vector3.back * 0.04f;
                    b.Tri2(c + Vector3.back * 0.06f, a, d, Red);
                }
                var low = lip[0]; foreach (var p in lip) if (p.y < low.y) low = p;
                Streamer(b, Vector3.Lerp(c, low, 0.9f) + Vector3.forward * 0.02f);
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
            var top = SillTop;
            var footGuess = ac.transform.TransformPoint(top + new Vector3(-LadderOut, 0f, 0f) + ModelOffset);
            if (!Physics.Raycast(footGuess, Vector3.down, out var hit, 6f, PhysicsLayers.StaticsMask)) return;
            var foot = ac.transform.InverseTransformPoint(hit.point) - ModelOffset;
            var b = new MeshBuilder();
            var up = (top - foot).normalized;
            var across = Vector3.forward * 0.2f;   // rails 40 cm apart along the fuselage
            foreach (var sgn in new[] { -1f, 1f })
                Bar(b, foot + across * sgn, top + across * sgn + Vector3.up * 0.08f, 0.02f, Metal);
            float len = (top - foot).magnitude;
            for (float d = 0.25f; d < len - 0.1f; d += 0.28f)
            {
                var p = foot + up * d;
                Bar(b, p - across, p + across, 0.015f, Metal);
            }
            // hooks over the sill
            Bar(b, top + Vector3.up * 0.08f - across, top + Vector3.up * 0.08f + Vector3.right * 0.12f - across, 0.015f, Metal);
            Bar(b, top + Vector3.up * 0.08f + across, top + Vector3.up * 0.08f + Vector3.right * 0.12f + across, 0.015f, Metal);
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
