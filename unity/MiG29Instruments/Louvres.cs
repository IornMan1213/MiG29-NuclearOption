using System;
using System.Collections.Generic;
using MiG29Tools;
using UnityEngine;

namespace MiG29Instruments
{
    // The 9.12's overwing louvres. With the intake FOD doors shut on the ground the RD-33s breathe through louvres on top of the wing root
    // extensions; the skin texture has their five-bay panel painted on each LERX. Five slats per side are laid over those bays at spawn and
    // tilt open, with a dark slot under each, whenever the doors are closed (the same rule as IntakeDriver), closing flush at take-off.
    // Made here at run time, hung on the lerx_L / lerx_R damage parts so they go with them. Visual only; every MiG, player or AI.
    public class LouvreDriver : MonoBehaviour
    {
        static readonly Vector3 ModelOffset = new Vector3(0f, -0.44f, -2.655f);   // MiG frame -> aircraft frame (MiG29Builder.ModelOffset)
        const float Inner = 0.52f, Outer = 1.08f, Front = 5.20f, Bay = 0.252f, OpenDeg = 32f, Lift = 0.004f, Thick = 0.008f;
        const int Bays = 5;
        // the LERX top's height (MiG frame y) at the inner and outer edges, at each bay boundary from the front (tools: ray cast on the
        // body mesh, mig29_mesh.json)
        static readonly float[] HInner = { 0.412f, 0.421f, 0.423f, 0.425f, 0.427f, 0.429f };
        static readonly float[] HOuter = { 0.216f, 0.249f, 0.268f, 0.286f, 0.304f, 0.322f };

        class Slat { public Transform hinge; public Renderer slot; }
        Aircraft ac;
        readonly List<Slat> slats = new List<Slat>();
        Cockpit cockpit;
        float amount, nextTry;
        int tries;
        bool built;
        static Mesh slatMesh, slotMesh;

        void Start() => ac = GetComponent<Aircraft>();

        void Build()
        {
            var door = MiGParts.Named(ac, "MiG29_fod_door");
            var mat = door.Count > 0 ? door[0].GetComponent<Renderer>()?.sharedMaterial : null;
            if (mat == null) return;
            foreach (var side in new[] { -1f, 1f })
            {
                var parts = MiGParts.Named(ac, side < 0 ? "lerx_L" : "lerx_R");
                var part = parts.Count > 0 ? parts[0] : ac.transform;
                for (int i = 0; i < Bays; i++)
                {
                    float zf = Front - Bay * i, zb = zf - Bay;
                    // the bay's corners in the MiG frame; the hinge on its front edge
                    Vector3 fi = new Vector3(side * Inner, HInner[i] + Lift, zf), fo = new Vector3(side * Outer, HOuter[i] + Lift, zf);
                    Vector3 bi = new Vector3(side * Inner, HInner[i + 1] + Lift, zb), bo = new Vector3(side * Outer, HOuter[i + 1] + Lift, zb);
                    Vector3 W(Vector3 m) => ac.transform.TransformPoint(m + ModelOffset);
                    var across = (W(fo) - W(fi)).normalized;                    // along the hinge
                    var back = (W((bi + bo) / 2f) - W((fi + fo) / 2f));
                    var up = Vector3.Cross(back, across).normalized;
                    if (Vector3.Dot(up, ac.transform.up) < 0f) up = -up;
                    var hinge = new GameObject($"MiG29_louvre_{(side < 0 ? "L" : "R")}{i}").transform;
                    hinge.SetParent(part, true);
                    hinge.position = (W(fi) + W(fo)) / 2f;
                    hinge.rotation = Quaternion.LookRotation(-back.normalized, up);   // local +z forward, y out of the skin, x across
                    float width = (W(fo) - W(fi)).magnitude, length = back.magnitude;
                    var slat = new GameObject("slat"); slat.transform.SetParent(hinge, false);
                    slat.transform.localScale = new Vector3(width, Thick, length * 0.96f);
                    slat.AddComponent<MeshFilter>().sharedMesh = SlatMesh();
                    var sr = slat.AddComponent<MeshRenderer>(); sr.sharedMaterial = mat; sr.enabled = false;   // closed, the skin's own panel shows
                    sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var slot = new GameObject("slot"); slot.transform.SetParent(hinge, false);
                    slot.transform.localPosition = new Vector3(0f, -Lift * 0.5f, 0f);
                    slot.transform.localScale = new Vector3(width * 0.98f, 1f, length * 0.96f);
                    slot.AddComponent<MeshFilter>().sharedMesh = SlotMesh();
                    var dr = slot.AddComponent<MeshRenderer>(); dr.sharedMaterial = mat; dr.enabled = false;
                    dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    slats.Add(new Slat { hinge = hinge, slot = dr });
                }
            }
            built = true;
        }

        void LateUpdate()
        {
            if (ac == null) return;
            try
            {
                if (!built)
                {
                    if (!MiG29InstrumentsPlugin.Louvres.Value || Time.time < nextTry || tries > 15) return;
                    nextTry = Time.time + 1f; tries++;
                    Build();
                    return;
                }
                if (cockpit == null && ac.cockpit != null) cockpit = ((Component)ac.cockpit).GetComponentInChildren<Cockpit>(true);
                var engines = cockpit != null ? cockpit.GetEngineStates() : null;
                float rl = engines != null && engines.Count > 0 ? MiGParts.RpmPercent(engines[0].GetRPMRatio()) : 0f;
                float rr = engines != null && engines.Count > 1 ? MiGParts.RpmPercent(engines[1].GetRPMRatio()) : rl;
                bool open = MiG29InstrumentMath.FodClosed(MiGParts.OnGround(ac), MiGParts.IasKmh(ac), rl, rr);
                float target = open ? 1f : 0f;
                if (Mathf.Approximately(amount, target)) return;
                amount = Mathf.MoveTowards(amount, target, Time.deltaTime / 0.8f);
                var turn = Quaternion.Euler(OpenDeg * Mathf.SmoothStep(0f, 1f, amount), 0f, 0f);   // +x turns the trailing edge (local -z) up
                foreach (var s in slats)
                {
                    if (s.hinge == null) continue;
                    s.hinge.GetChild(0).localRotation = turn;
                    if (s.slot != null) s.slot.enabled = amount > 0.02f;
                    var sr = s.hinge.GetChild(0).GetComponent<MeshRenderer>();
                    if (sr != null) sr.enabled = amount > 0.02f;
                }
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }

        // a unit box hinged at its front edge (local z from 0 back to -1), its top at y 0; the duct material's lip grey
        static Mesh SlatMesh()
        {
            if (slatMesh != null) return slatMesh;
            var m = new Mesh { name = "MiG29_louvre_slat" };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Face(Vector3 c, Vector3 a, Vector3 b, Vector3 nn)
            {
                int i0 = v.Count;
                v.AddRange(new[] { c - a - b, c + a - b, c + a + b, c - a + b }); n.AddRange(new[] { nn, nn, nn, nn });
                uv.AddRange(new[] { new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.05f), new Vector2(0.5f, 0.05f) });
                bool flip = Vector3.Dot(Vector3.Cross(a, b), nn) < 0f;
                t.AddRange(flip ? new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 } : new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
            }
            Vector3 cen = new Vector3(0f, -0.5f, -0.5f);
            Vector3 hx = Vector3.right * 0.5f, hy = Vector3.up * 0.5f, hz = Vector3.forward * 0.5f;
            Face(cen + hy, hx, hz, Vector3.up); Face(cen - hy, hx, hz, Vector3.down);
            Face(cen + hx, hz, hy, Vector3.right); Face(cen - hx, hz, hy, Vector3.left);
            Face(cen + hz, hx, hy, Vector3.forward); Face(cen - hz, hx, hy, Vector3.back);
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return slatMesh = m;
        }

        // a flat dark quad, local x -0.5..0.5, z 0..-1, facing up: the open slot under a slat (the duct material's deep grey)
        static Mesh SlotMesh()
        {
            if (slotMesh != null) return slotMesh;
            var m = new Mesh { name = "MiG29_louvre_slot" };
            m.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 0f, -1f), new Vector3(-0.5f, 0f, -1f) });
            m.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            var dark = new Vector2(0.5f, 0.9f);
            m.SetUVs(0, new List<Vector2> { dark, dark, dark, dark });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);   // facing up
            m.RecalculateBounds();
            return slotMesh = m;
        }
    }
}
