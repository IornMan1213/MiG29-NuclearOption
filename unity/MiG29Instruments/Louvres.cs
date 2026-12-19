using System;
using System.Collections.Generic;
using MiG29Tools;
using UnityEngine;

namespace MiG29Instruments
{
    // The 9.12's overwing louvres. With the intake FOD doors shut on the ground the RD-33s breathe through louvres on top of the wing root
    // extensions. The builder cuts five slats per side out of the LERX's top skin (MiG29Builder.Louvres: MiG29_louvre_L0..R4, each a
    // hinge on the bay's front edge with its "slat" child, the skin's own texture on top and a dark underside, over a dark recess): shut,
    // they are the skin. Here they tilt open (trailing edges down, into their recess) whenever the doors are closed (the same rule as IntakeDriver) and close flush at take-off.
    // With the "Overwing louvres" setting off they stay shut. Every MiG, player or AI.
    public class LouvreDriver : MonoBehaviour
    {
        const float OpenDeg = 40f;   // trailing edges down into the recess, as the real doors open inward
        Aircraft ac;
        readonly List<Transform> slats = new List<Transform>();
        Cockpit cockpit;
        float amount, nextTry;
        int tries;
        bool built;

        void Start() => ac = GetComponent<Aircraft>();

        void LateUpdate()
        {
            if (ac == null) return;
            try
            {
                if (!built)
                {
                    if (Time.time < nextTry || tries > 15) return;
                    nextTry = Time.time + 1f; tries++;
                    foreach (var h in MiGParts.Named(ac, "MiG29_louvre_"))
                    {
                        var slat = h.Find("slat");
                        if (slat != null) slats.Add(slat);
                    }
                    built = slats.Count > 0;
                    return;
                }
                bool open = false;
                if (MiG29InstrumentsPlugin.Louvres.Value)
                {
                    if (cockpit == null && ac.cockpit != null) cockpit = ((Component)ac.cockpit).GetComponentInChildren<Cockpit>(true);
                    var engines = cockpit != null ? cockpit.GetEngineStates() : null;
                    float rl = engines != null && engines.Count > 0 ? MiGParts.RpmPercent(engines[0].GetRPMRatio()) : 0f;
                    float rr = engines != null && engines.Count > 1 ? MiGParts.RpmPercent(engines[1].GetRPMRatio()) : rl;
                    open = MiG29InstrumentMath.FodClosed(MiGParts.OnGround(ac), MiGParts.IasKmh(ac), rl, rr);
                }
                float target = open ? 1f : 0f;
                if (Mathf.Approximately(amount, target)) return;
                amount = Mathf.MoveTowards(amount, target, Time.deltaTime / 0.8f);
                var turn = Quaternion.Euler(-OpenDeg * Mathf.SmoothStep(0f, 1f, amount), 0f, 0f);   // -x turns the trailing edge (local -z) down
                foreach (var s in slats) if (s != null) s.localRotation = turn;
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }
    }
}
