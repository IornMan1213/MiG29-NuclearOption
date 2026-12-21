using System;
using System.Collections.Generic;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace MiG29Instruments
{
    // The MiG's own readouts on game 0.35's 3D HUD: fuel time left, drop tank fuel and the R-27R lock cue.
    // The game collects every PhysicalHUDApp under the jet's HUD object when it sets the HUD up, so apps added just before are run like its
    // own: updated every frame, scaled, hidden with the HUD and animated in at start-up. Their text is a copy of the Mach readout's, which
    // brings the HUD font, size and the player's colour. On the flat HUD (F8) the same readouts are drawn by HudFlat below.
    [HarmonyPatch(typeof(PhysicalHUDAppManager), nameof(PhysicalHUDAppManager.Initialize))]
    static class HudAppsAdd
    {
        static void Prefix(PhysicalHUDAppManager __instance, Aircraft aircraft)
        {
            try
            {
                if (!Holes.IsMiG(aircraft) || __instance.GetComponentInChildren<MiGHudApp>(true) != null) return;
                var mach = __instance.GetComponentInChildren<PhysicalMachIndicator>(true);
                var text = mach != null ? mach.GetComponentInChildren<TextMeshPro>(true) : null;
                if (text == null) { MiG29InstrumentsPlugin.Log.LogWarning("HUD: no Mach readout to copy, MiG readouts left out"); return; }
                Add<FuelTimeApp>(__instance, text, "MiG_FuelTime", new Vector3(-30f, -14f, 0f), TextAlignmentOptions.Center);
                Add<TankFuelApp>(__instance, text, "MiG_TankFuel", new Vector3(-30f, -18f, 0f), TextAlignmentOptions.Center);
                Add<R27RCueApp>(__instance, text, "MiG_R27RCue", new Vector3(0f, -24f, 0f), TextAlignmentOptions.Center);
                Add<BeamCueApp>(__instance, text, "MiG_BeamCue", new Vector3(0f, 16f, 0f), TextAlignmentOptions.Center);
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); }
        }

        static void Add<T>(PhysicalHUDAppManager manager, TextMeshPro source, string name, Vector3 at, TextAlignmentOptions align) where T : MiGHudApp
        {
            var go = new GameObject(name); go.SetActive(false);
            go.transform.SetParent(manager.transform, false);
            go.transform.localPosition = at;
            var label = UnityEngine.Object.Instantiate(source, go.transform, false);
            label.transform.localPosition = Vector3.zero;
            label.alignment = align; label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = "";
            var app = go.AddComponent<T>(); app.label = label;
            go.SetActive(true);
        }
    }

    // A text readout. "Hide flight HUD" hides the flight readouts (fuel), and the R-27R cue unless "Keep weapon and damage readouts" is on.
    public abstract class MiGHudApp : PhysicalHUDApp
    {
        public TextMeshPro label;
        public override Type LegacyAppType => null;
        protected abstract bool Combat { get; }
        protected abstract string Text();

        public override void Refresh()
        {
            if (label == null) return;
            bool hide = MiG29InstrumentsPlugin.HideGlassHud.Value && (!Combat || !MiG29InstrumentsPlugin.KeepCombatReadouts.Value);
            string t = hide ? null : Text();
            label.renderer.forceRenderingOff = string.IsNullOrEmpty(t);
            if (!string.IsNullOrEmpty(t) && label.text != t) label.text = t;
        }
    }

    public class FuelTimeApp : MiGHudApp
    {
        protected override bool Combat => false;
        protected override string Text() => MiG29InstrumentsPlugin.FuelTimeReadout.Value ? HudData.FuelTime(aircraft) : null;
    }

    public class TankFuelApp : MiGHudApp
    {
        protected override bool Combat => false;
        protected override string Text() => MiG29InstrumentsPlugin.TankFuelReadout.Value ? HudData.TankFuel(aircraft) : null;
    }

    public class R27RCueApp : MiGHudApp
    {
        protected override bool Combat => true;
        protected override string Text() => R27RCue.Text;
    }

    // The readouts' data, shared by the 3D and flat HUDs.
    static class HudData
    {
        static Aircraft fuelFor; static float lastFuel = -1f, lastTime, perSecond; static string fuelText;

        // minutes and seconds of fuel left (internal and drop tanks) at the present burn, smoothed over a few seconds
        internal static string FuelTime(Aircraft ac)
        {
            if (ac == null) return null;
            if (ac != fuelFor) { fuelFor = ac; lastFuel = -1f; perSecond = 0f; fuelText = null; }
            if (Time.time - lastTime >= 1f)
            {
                var stores = ac.GetComponent<StoresDriver>();
                float fuel = ac.GetFuelQuantity() + (stores != null ? stores.ExternalFuel : 0f), dt = Time.time - lastTime;
                lastTime = Time.time;
                if (lastFuel >= 0f && fuel < lastFuel && dt < 5f)
                {
                    float rate = (lastFuel - fuel) / dt;
                    perSecond = perSecond <= 0f ? rate : Mathf.Lerp(perSecond, rate, 0.2f);
                }
                // nothing burnt (engines off, refuelling): the old rate fades out, so the readout goes to --:-- instead of counting
                // down from a burn that has stopped
                else if (lastFuel >= 0f) perSecond = perSecond < 0.002f ? 0f : perSecond * 0.6f;
                lastFuel = fuel;
                if (perSecond <= 1e-4f) fuelText = "TIME --:--";
                else { int s = Mathf.Min(5999, (int)(fuel / perSecond)); fuelText = $"TIME {s / 60:00}:{s % 60:00}"; }
            }
            return fuelText;
        }

        // kilograms left in the drop tanks while any hang; "EMPTY" once they are dry and worth dropping
        internal static string TankFuel(Aircraft ac)
        {
            var stores = ac != null ? ac.GetComponent<StoresDriver>() : null;
            if (stores == null || !stores.Carrying) return null;
            return stores.TanksEmpty ? "TANKS EMPTY" : $"TANKS {Mathf.RoundToInt(stores.ExternalFuel / 10f) * 10} KG";
        }
    }

    // The same readouts on the flat HUD (F8), which is drawn on screen rather than in the cockpit: fuel time and tank fuel low on the left,
    // the R-27R cue under the crosshair (R27RCue draws that one itself).
    public class HudFlat : MonoBehaviour
    {
        GUIStyle style, shadow;
        string fuel, tanks;
        float nextUpdate;

        internal static bool FlatHud
        {
            get { var m = SceneSingleton<HUDModeManager>.i; return m == null || !m.IsPhysical3D; }
        }

        static Aircraft PlayerMiG()
        {
            var hud = SceneSingleton<CombatHUD>.i;
            var ac = hud != null ? hud.aircraft : null;
            return ac != null && Holes.IsMiG(ac) ? ac : null;
        }

        void Update()
        {
            if (Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + 0.25f;
            fuel = tanks = null;
            try
            {
                var ac = PlayerMiG();
                if (ac == null || !FlatHud || MiG29InstrumentsPlugin.HideGlassHud.Value) return;
                if (MiG29InstrumentsPlugin.FuelTimeReadout.Value) fuel = HudData.FuelTime(ac);
                if (MiG29InstrumentsPlugin.TankFuelReadout.Value) tanks = HudData.TankFuel(ac);
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); nextUpdate = Time.unscaledTime + 10f; }
        }

        void OnGUI()
        {
            if (fuel == null && tanks == null) return;
            float scale = Screen.height / 1080f;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
                shadow = new GUIStyle(style);
                shadow.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
                style.normal.textColor = new Color(0.55f, 1f, 0.6f);
            }
            style.fontSize = shadow.fontSize = Mathf.RoundToInt(18 * scale);
            float x = Screen.width * 0.30f, y = Screen.height * 0.70f, h = 26f * scale;
            if (fuel != null) Label(new Rect(x, y, 400f * scale, h), fuel);
            if (tanks != null) Label(new Rect(x, y + h, 400f * scale, h), tanks);
        }

        void Label(Rect r, string t)
        {
            float k = Screen.height / 1080f;
            GUI.Label(new Rect(r.x + 2f * k, r.y + 2f * k, r.width, r.height), t, shadow);
            GUI.Label(r, t, style);
        }
    }

    // The MiG's own start-up text on the radar screen when you start cold on the ground (the cockpit's boot sequence, see BootHandler).
    // Short lines: the screen is small. The game fills in the {...} fields; {hud_start} is where the HUD comes on.
    [HarmonyPatch(typeof(BootHandler), "Start")]
    static class StartUpText
    {
        static void Prefix(BootHandler __instance)
        {
            try
            {
                if (!MiG29InstrumentsPlugin.OwnStartUp.Value || !GameManager.GetLocalAircraft(out var ac) || !Holes.IsMiG(ac)) return;
                var f = AccessTools.Field(typeof(BootHandler), "bootSequence");
                var stock = (BootSequence)f.GetValue(__instance);
                if (stock == null || stock.name.StartsWith("MiG29_")) return;
                var own = UnityEngine.Object.Instantiate(stock);   // keeps the stock sounds and animation
                own.name = "MiG29_" + stock.name;
                bool ru = MiG29InstrumentsPlugin.StartUpRussian.Value;
                own.bootTitleText = ru ? "МИГ-29  Н019 / ОЭПС-29" : "MIG-29  N019 / OEPS-29";   // the game's {platform_name} is its key, MIG_29_FULCRUM
                own.sequence = new List<BootSequence.BootSequenceElement>
                {
                    El(BootSequence.BootSequenceElementType.LINE_BY_LINE, 2.5f, ru
                        ? "ПИТАНИЕ ........ OK\nГИДРОСИСТЕМА ... OK\nРД-33 ЛЕВ ...... OK\nРД-33 ПРАВ ..... OK"
                        : "POWER ......... OK\nHYDRAULICS .... OK\nRD-33 LEFT .... OK\nRD-33 RIGHT ... OK"),
                    El(BootSequence.BootSequenceElementType.LINE_BY_LINE, 2.5f, ru
                        ? "РЛС Н019 ....... {radar_status}\nОЭПС-29 ........ OK\nСУВ ПОДВЕСКА ... {hardpoint_status}\nСПО-15 ......... OK{hud_start}"
                        : "N019 RADAR .... {radar_status}\nOEPS-29 IRST .. OK\nSTORES ........ {hardpoint_status}\nSPO-15 RWR .... OK{hud_start}"),
                    El(BootSequence.BootSequenceElementType.LINE_BY_LINE, 2f, ru
                        ? "{new_line}\nЛЁТЧИК {player_name}\nРАЙОН {map_name}"
                        : "{new_line}\nPILOT {player_name}\nAREA {map_name}"),
                    El(BootSequence.BootSequenceElementType.INSTANTANEOUS, 1.5f, ru ? "ГОТОВ" : "READY"),
                };
                f.SetValue(__instance, own);
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); }
        }

        static BootSequence.BootSequenceElement El(BootSequence.BootSequenceElementType type, float duration, string text) =>
            new BootSequence.BootSequenceElement { type = type, duration = duration, text = text };
    }
}
