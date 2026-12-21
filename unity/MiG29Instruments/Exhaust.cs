using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace MiG29Instruments
{
    // Two exhaust effects for every MiG, player or AI. Visual only.
    //  - RD-33 smoke: early RD-33s smoke at military power, the 9.12's giveaway. A thin trail made from the game's own engine-failure smoke
    //    (each nozzle's failureEffect, with its damage, light and sound stripped) runs at military power and clears in afterburner and at
    //    idle, thinning with height.
    //  - Shock diamonds: in full afterburner low down, bright rings in the plume, copies of the flame scaled into discs and spaced behind
    //    the nozzle, glowing with the flame and fading out by 6 km.
    public class ExhaustDriver : MonoBehaviour
    {
        static readonly FieldInfo FailureField = typeof(JetNozzle).GetField("failureEffect", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo ThrustField = typeof(JetNozzle).GetField("thrustTransform", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly int BrightnessId = Shader.PropertyToID("_Brightness"), TemperatureId = Shader.PropertyToID("_Temperature");
        static readonly float[] DiamondAt = { 0.22f, 0.40f, 0.56f, 0.70f };

        class Smoke { public ParticleSystem ps; public float rate; public float side; }   // side: -1 left nozzle, +1 right
        class Plume { public Renderer flame; public List<Renderer> diamonds = new List<Renderer>(); }

        Aircraft ac;
        readonly List<Smoke> smoke = new List<Smoke>();
        readonly List<Plume> plumes = new List<Plume>();
        bool built;
        float next, nextTry;
        int tries;
        Cockpit cockpit;

        void Start() => ac = GetComponent<Aircraft>();

        // One engine out: each RD-33 pushes at its own nozzle, but the KR-67's thrust points sit only ~0.36 m either side of the centreline.
        // Moved sideways onto the MiG's nozzles (MiG29_nozzle_L/R, about 1 m out), a dead engine yaws the jet towards it as on the real one.
        // Height and length stay; with both running nothing changes, the pushes are symmetric.
        void SpreadThrust()
        {
            var frames = MiG29InstrumentsPlugin.EngineSpread.Value ? MiGParts.Named(ac, "MiG29_nozzle_") : null;
            if (frames == null || frames.Count < 2) return;
            var root = ac.transform;
            foreach (var n in Nozzles())
            {
                var thrust = ThrustField?.GetValue(n) as Transform;
                if (thrust == null) continue;
                var local = root.InverseTransformPoint(thrust.position);
                Transform best = null; float bestD = float.MaxValue;
                foreach (var f in frames)
                {
                    var fl = root.InverseTransformPoint(f.position);
                    if (Mathf.Sign(fl.x) != Mathf.Sign(local.x)) continue;
                    float d = Mathf.Abs(fl.z - local.z);
                    if (d < bestD) { bestD = d; best = f; }
                }
                if (best == null) continue;
                float x = root.InverseTransformPoint(best.position).x;
                if (Mathf.Abs(x) <= Mathf.Abs(local.x) + 0.05f) continue;   // 0.35's own thrust points already sit on the nozzles
                thrust.position = root.TransformPoint(new Vector3(x, local.y, local.z));
                MiG29InstrumentsPlugin.Log.LogInfo($"{ac.name}: thrust point {n.name} moved from x {local.x:F2} to {x:F2} m");
            }
        }

        // the nozzles sit on the engine parts, which in 0.35 are not always children of the aircraft's root
        List<JetNozzle> Nozzles()
        {
            var found = new List<JetNozzle>();
            foreach (var root in MiGParts.Roots(ac))
                foreach (var n in root.GetComponentsInChildren<JetNozzle>(true))
                    if (!found.Contains(n)) found.Add(n);
            if (found.Count == 0)
                foreach (var n in UnityEngine.Object.FindObjectsByType<JetNozzle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var part = n.GetComponentInParent<UnitPart>(true);
                    if (part != null && part.parentUnit == ac && !found.Contains(n)) found.Add(n);
                }
            return found;
        }

        void Build()
        {
            SpreadThrust();
            foreach (var n in Nozzles())
            {
                var thrust = ThrustField?.GetValue(n) as Transform;
                if (thrust != null && MiG29InstrumentsPlugin.SmokeTrail.Value && FailureField?.GetValue(n) is GameObject fail) MakeSmoke(fail, thrust, Mathf.Sign(ac.transform.InverseTransformPoint(thrust.position).x));
            }
            foreach (var f in MiGParts.Named(ac, "MiG29_abflame_"))
            {
                var r = f.GetComponent<MeshRenderer>(); var mf = f.GetComponent<MeshFilter>();
                if (r == null || mf == null || mf.sharedMesh == null) continue;
                var p = new Plume { flame = r };
                var b = mf.sharedMesh.bounds;
                float len = b.size.z; float dir = Mathf.Sign(b.center.z == 0f ? -1f : b.center.z);
                foreach (var at in DiamondAt)
                {
                    var go = new GameObject("MiG29_shockdiamond");
                    go.transform.SetParent(f.parent, false);
                    go.transform.localPosition = f.localPosition + new Vector3(b.center.x, b.center.y, (b.center.z - dir * len / 2f) + dir * len * at);
                    go.transform.localRotation = f.localRotation;
                    float w = Mathf.Lerp(0.38f, 0.22f, at);
                    go.transform.localScale = new Vector3(w, w, 0.06f);
                    go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var dr = go.AddComponent<MeshRenderer>();
                    dr.sharedMaterial = new Material(r.sharedMaterial);
                    dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; dr.receiveShadows = false;
                    dr.enabled = false;
                    p.diamonds.Add(dr);
                }
                plumes.Add(p);
            }
            int nz = Nozzles().Count;
            MiG29InstrumentsPlugin.Log.LogInfo($"{ac.name}: exhaust built, {nz} nozzles, {smoke.Count} smoke systems, {plumes.Count} plumes, nozzle frames {MiGParts.Named(ac, "MiG29_nozzle_").Count}");
        }

        void MakeSmoke(GameObject prefab, Transform at, float side)
        {
            // instantiate under an inactive holder, so nothing on it wakes up before its damage, light and sound are gone
            var holder = new GameObject("MiG29_rd33_smoke"); holder.SetActive(false);
            holder.transform.SetParent(at, false);
            var fx = Instantiate(prefab, holder.transform);
            fx.transform.localPosition = Vector3.zero; fx.transform.localRotation = Quaternion.identity;
            // the effect's light first, switched off for good: the render pipeline's light data requires it, so it cannot be destroyed
            // (it stayed lit, a red-orange glow behind every MiG at all times: user screenshots, 2026-12-19)
            foreach (var l in fx.GetComponentsInChildren<Light>(true))
            {
                l.intensity = 0f; l.enabled = false;
                if (l.GetComponent<ParticleSystem>() == null) l.gameObject.SetActive(false);
            }
            foreach (var c in fx.GetComponentsInChildren<Component>(true))
                if (!(c is Light) && (c is AudioSource || (c is MonoBehaviour && !(c is ParticleSystem)))) DestroyImmediate(c);
            // the prefab (turbineFIre) is flames, sparks, smoke and a light: only the smoke stays
            foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
                if (ps.gameObject != fx && ps.name.IndexOf("smoke", StringComparison.OrdinalIgnoreCase) < 0) ps.gameObject.SetActive(false);
            foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(false))
            {
                if (ps.name.IndexOf("smoke", StringComparison.OrdinalIgnoreCase) < 0) { var e0 = ps.emission; e0.enabled = false; continue; }
                var main = ps.main;
                main.startColor = new Color(0.3f, 0.29f, 0.28f, 0.22f);
                main.startSizeMultiplier *= 0.3f;
                main.loop = true;
                var em = ps.emission;
                smoke.Add(new Smoke { ps = ps, rate = Mathf.Max(em.rateOverTimeMultiplier * 0.5f, 4f), side = side });
                em.rateOverTimeMultiplier = 0f;
            }
            holder.SetActive(true);
        }

        void LateUpdate()
        {
            if (ac == null) return;
            try
            {
                if (!built)
                {
                    if (Time.time < nextTry || tries > 10) return;
                    nextTry = Time.time + 1f; tries++;
                    if (MiGParts.Named(ac, "MiG29_abflame_").Count > 0) { Build(); built = true; }
                    else if (tries > 10) MiG29InstrumentsPlugin.Log.LogWarning($"{ac.name}: no afterburner flames found, no smoke or shock diamonds");
                    return;
                }
                Diamonds();
                if (Time.time < next) return;
                next = Time.time + 0.2f;
                SmokeRate();
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }

        void SmokeRate()
        {
            if (smoke.Count == 0) return;
            // each trail follows the engine on its own side: a dead RD-33 does not smoke (both trails ran on the faster engine)
            var engines = MiGParts.Engines(ac, ref cockpit);
            float rpm = 0f, rpmL = 0f, rpmR = 0f; bool sided = false;
            if (engines != null)
                foreach (var e in engines)
                {
                    float r = e.GetRPMRatio(); rpm = Mathf.Max(rpm, r);
                    if (e is Component c && c != null)
                    {
                        sided = true;
                        if (ac.transform.InverseTransformPoint(c.transform.position).x < 0f) rpmL = Mathf.Max(rpmL, r); else rpmR = Mathf.Max(rpmR, r);
                    }
                }
            var inputs = ac.GetInputs();
            float throttle = inputs != null ? inputs.throttle : 0f;
            float amount = ac.disabled || rpm < 0.3f || throttle > 0.9f ? 0f : Mathf.InverseLerp(0.45f, 0.85f, throttle);
            amount *= Mathf.Lerp(1f, 0.25f, Mathf.InverseLerp(2000f, 9000f, ac.transform.position.y - Datum.LocalSeaY));
            amount *= MiG29InstrumentsPlugin.SmokeTrail.Value ? 1f : 0f;
            foreach (var s in smoke)
            {
                if (s.ps == null) continue;
                float own = sided ? ((s.side < 0f ? rpmL : rpmR) < 0.3f ? 0f : amount) : amount;
                var em = s.ps.emission; em.rateOverTimeMultiplier = s.rate * own;
                if (own > 0f && !s.ps.isPlaying) s.ps.Play();
            }
        }

        bool Afterburner()
        {
            if (Time.time >= nextAb)
            {
                nextAb = Time.time + 0.2f;
                var engines = MiGParts.Engines(ac, ref cockpit);
                float rpm = 0f;
                if (engines != null) foreach (var e in engines) rpm = Mathf.Max(rpm, e.GetRPMRatio());
                var inputs = ac.GetInputs();
                abOn = !ac.disabled && rpm > 0.6f && inputs != null && inputs.throttle > 0.9f;
            }
            return abOn;
        }
        bool abOn;
        float nextAb;

        void Diamonds()
        {
            float height = ac.transform.position.y - Datum.LocalSeaY;
            float k = MiG29InstrumentsPlugin.ShockDiamonds.Value ? 1f - Mathf.InverseLerp(2000f, 6000f, height) : 0f;
            foreach (var p in plumes)
            {
                if (p.flame == null) continue;
                // only in afterburner with the engines turning: the flame renderer stays enabled with a little brightness at idle and
                // with the engines off, and the discs glowed pink behind the parked jet (user screenshots, 2026-12-19)
                bool on = k > 0f && p.flame.enabled && p.flame.isVisible && Afterburner();
                float bright = 0f, temp = 0f;
                Material m = null;
                if (on)
                {
                    m = p.flame.material;
                    if (m.HasProperty(BrightnessId)) bright = m.GetFloat(BrightnessId);
                    if (m.HasProperty(TemperatureId)) temp = m.GetFloat(TemperatureId);
                    on = bright > 0.01f;
                }
                for (int i = 0; i < p.diamonds.Count; i++)
                {
                    var d = p.diamonds[i];
                    if (d == null) continue;
                    d.enabled = on;
                    if (!on) continue;
                    var dm = d.sharedMaterial;
                    dm.CopyPropertiesFromMaterial(m);   // the flame's live look, then dimmed
                    float fade = 1f - i * 0.18f;
                    if (dm.HasProperty(BrightnessId)) dm.SetFloat(BrightnessId, bright * 0.35f * k * fade);
                    if (dm.HasProperty(TemperatureId)) dm.SetFloat(TemperatureId, temp * 1.2f);
                }
            }
        }
    }
}
