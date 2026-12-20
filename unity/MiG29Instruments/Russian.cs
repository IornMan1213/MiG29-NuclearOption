using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MiG29Instruments
{
    // Optional Russian text (Configuration Manager > Cockpit > Russian text, off by default): the MiG's encyclopedia description and its
    // loading-screen tips in Russian. The game has no languages of its own: everything is English, so this swaps our own text in at
    // load. Its fonts carry only Latin letters; Cyrillic needs the game's dynamic fallback font (LiberationSans, which has Cyrillic), so
    // it stays off until it is seen to render. The start-up text has its own switch (Start-up text in Russian).
    static class Russian
    {
        const string Description =
            "Двухдвигательный истребитель завоевания превосходства в воздухе четвёртого поколения. МиГ-29 жертвует дальностью и нагрузкой " +
            "ради манёвренности: высокая тяговооружённость и несущий корпус дают ему превосходную управляемость на малых скоростях в ближнем бою.";

        // the tips in MiG29Polish.Hints' order, English -> Russian
        static readonly Dictionary<string, string> Tips = new Dictionary<string, string>
        {
            ["Press Ctrl+C at low speed to pull Pugachev's Cobra. Change the key and how long it holds in Configuration Manager > Flight."] =
                "Нажмите Ctrl+C на малой скорости, чтобы выполнить «Кобру» Пугачёва. Клавиша и время настраиваются в Configuration Manager > Flight.",
            ["Press Ctrl+J to jettison the drop tanks, or let them drop on their own when empty (Configuration Manager > Drop tanks)."] =
                "Ctrl+J сбрасывает подвесные баки, или они сбрасываются сами, когда опустеют (Configuration Manager > Drop tanks).",
            ["The R-27R is guided by your radar all the way: keep the target locked until it hits. The lock cue reminds you."] =
                "Р-27Р наводится вашим радаром до самого попадания: держите захват цели. Подсказка на экране напомнит.",
            ["Press Ctrl+M to fold the cockpit mirrors away."] =
                "Ctrl+M складывает зеркала в кабине.",
            ["Give flares and chaff their own keys, keyboard or HOTAS, in Configuration Manager > Countermeasures."] =
                "Назначьте ловушкам и дипольным отражателям свои клавиши, на клавиатуре или РУС, в Configuration Manager > Countermeasures.",
            ["Install the NO Mirrors mod and the rear-view mirrors really reflect."] =
                "Установите мод NO Mirrors, и зеркала заднего вида будут отражать по-настоящему.",
            ["Rearrange the cockpit with the Cockpit Editor and load your own cockpit setup."] =
                "Переставьте приборы в Cockpit Editor и загрузите свою компоновку кабины.",
            ["Prefer the gauges? Hide the flight HUD in Configuration Manager > HUD and keep the weapon and damage readouts."] =
                "Любите стрелочные приборы? Скройте пилотажный HUD в Configuration Manager > HUD, оставив данные об оружии и повреждениях.",
            ["The SPO-15 panel shows which way radar threats are, how close, and when one has locked you."] =
                "Панель СПО-15 показывает направление радиолокационных угроз, их близость и момент захвата.",
            ["Turn the cockpit's night lighting up or down in Configuration Manager > Cockpit."] =
                "Яркость ночной подсветки кабины настраивается в Configuration Manager > Cockpit.",
        };

        internal static void ApplyDescription(AircraftDefinition def)
        {
            if (def == null || !MiG29InstrumentsPlugin.RussianText.Value) return;
            def.description = Description;
        }

        static readonly AccessTools.FieldRef<HintsTipsDisplay, IList> HintList = AccessTools.FieldRefAccess<HintsTipsDisplay, IList>("listHints");

        [HarmonyPatch(typeof(HintsTipsDisplay), "Awake")]
        internal static class RussianTips
        {
            static void Postfix(HintsTipsDisplay __instance)
            {
                try
                {
                    if (!MiG29InstrumentsPlugin.RussianText.Value) return;
                    var list = HintList(__instance);
                    if (list == null || list.Count == 0) return;
                    var type = list[0].GetType();
                    var textField = AccessTools.Field(type, "text");
                    for (int i = 0; i < list.Count; i++)
                    {
                        object h = list[i];
                        if (textField.GetValue(h) is string t && Tips.TryGetValue(t, out var ru)) { textField.SetValue(h, ru); list[i] = h; }
                    }
                }
                catch (Exception e) { MiG29InstrumentsPlugin.Log.LogWarning($"Russian tips: {e.Message}"); }
            }
        }
    }
}
