using System;
using UnityEngine;

namespace MiG29Instruments
{
    // The nose-bay seal (MiG29Polish.SetupBaySeal): the belly skin over the nose-gear bay, 1 cm inside the outer skin, built hidden.
    // It closes the gaps the shut nose doors leave at the bay's front and along the intake walls, so it shows only while the gear is
    // locked up, and hides as soon as the gear starts down. Every MiG, player or AI.
    public class BaySealDriver : MonoBehaviour
    {
        Aircraft ac;
        Renderer seal;
        float nextTry;
        int tries;

        void Start() => ac = GetComponent<Aircraft>();

        void LateUpdate()
        {
            if (ac == null) return;
            try
            {
                if (seal == null)
                {
                    if (Time.time < nextTry || tries > 15) return;
                    nextTry = Time.time + 1f; tries++;
                    foreach (var t in MiGParts.Named(ac, "MiG29_bay_seal"))
                    {
                        seal = t.GetComponent<Renderer>();
                        if (seal != null) break;
                    }
                    if (seal == null) return;
                }
                bool show = ac.gearState == LandingGear.GearState.LockedRetracted;
                if (seal.enabled != show) seal.enabled = show;
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }
    }
}
