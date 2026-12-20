using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiG29Instruments
{
    // OEPS-29 infrared search and track: the ball in front of the MiG's windscreen. It sees aircraft ahead of the nose by their heat, without
    // sending anything, so a target it finds gets no radar warning. Like the game's own eyes-on spotting (TargetDetector.DetectTarget),
    // a find is reported to your side's picture, which makes it a target you can select. With your radar switched off (the game's radar key)
    // you can then fight with R-73s and R-27Ts without lighting up anyone's warner.
    // It runs where the game's detection runs: on the server (the host, or single player), for every MiG, AI ones too.
    // Range: about 15 km against a target facing you, up to 25 km from behind its hot nozzles; within 60 degrees of the nose; not through hills.
    public class IrstSensor : MonoBehaviour
    {
        const float HeadOn = 15000f, TailOn = 25000f, Cone = 60f, Interval = 1f;
        readonly System.Collections.Generic.HashSet<PersistentID> seen = new System.Collections.Generic.HashSet<PersistentID>();   // the player's finds, logged once each
        static List<Aircraft> all = new List<Aircraft>();
        static float allAt = -10f;
        Aircraft ac;
        float next;
        internal static int PlayerTracks;   // aircraft the player's own OEPS-29 saw in its last sweep, for the HUD

        void Start() { ac = GetComponent<Aircraft>(); next = Time.time + UnityEngine.Random.Range(0f, Interval); }

        void Update()
        {
            if (ac == null || Time.time < next) return;
            next = Time.time + Interval;
            try { Sweep(); }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }

        void Sweep()
        {
            bool player = IsPlayer(ac);
            if (player) PlayerTracks = 0;
            if (!MiG29InstrumentsPlugin.Irst.Value || ac.disabled || ac.NetworkHQ == null || ac.cockpit == null) return;
            var net = NuclearOption.Networking.NetworkManagerNuclearOption.i;
            if (net == null || !net.Server.Active) return;
            if (Time.time - allAt > 5f) { all = new List<Aircraft>(UnityEngine.Object.FindObjectsByType<Aircraft>(FindObjectsSortMode.None)); allAt = Time.time; }
            var eye = ((Component)ac.cockpit).transform;
            Vector3 from = eye.position + eye.forward * 3f;
            foreach (var t in all)
            {
                if (t == null || t == ac || t.disabled || t.NetworkHQ == null || t.NetworkHQ == ac.NetworkHQ) continue;
                Vector3 to = t.transform.position - from;
                float dist = to.magnitude;
                if (dist > TailOn || Vector3.Angle(eye.forward, to) > Cone) continue;
                // aspect: 0 looking at its nose, 1 looking up its tailpipes
                float tail = Mathf.Clamp01((Vector3.Dot(t.transform.forward, to.normalized) + 1f) / 2f);
                if (dist > Mathf.Lerp(HeadOn, TailOn, tail)) continue;
                if (Physics.Linecast(from, t.transform.position, PhysicsLayers.StaticsMask)) continue;   // hills and buildings in the way
                ac.NetworkHQ.RpcUpdateTrackingInfo(t.persistentID);
                if (player) PlayerTracks++;
                if (player && seen.Add(t.persistentID)) MiG29InstrumentsPlugin.Log.LogInfo($"IRST: {t.name} found at {dist / 1000f:0.0} km, {(tail > 0.5f ? "from behind" : "head-on")}");
            }
        }

        static bool IsPlayer(Aircraft a) { var h = SceneSingleton<CombatHUD>.i; return h != null && h.aircraft == a; }
    }

    // Shchel-3UM helmet-mounted sight. With it switched on (its key) and a heat-seeking missile selected, the enemy aircraft you look at
    // becomes your target: within 45 degrees of the nose and a few degrees of where you look, among those your side can see. Fire as usual.
    // It selects through the game's own target selection (CombatHUD.SelectUnit), so it works online like a click on the target.
    public class HelmetSight : MonoBehaviour
    {
        const float NoseLimit = 45f, LookCone = 6f;
        bool on;
        float next;
        Unit slaved;
        GUIStyle style;
        Texture2D diamond;

        void Update()
        {
            try
            {
                var hud = SceneSingleton<CombatHUD>.i;
                var ac = hud != null ? hud.aircraft : null;
                if (ac == null || !Holes.IsMiG(ac)) { on = false; slaved = null; return; }
                if (Hotkeys.Down(MiG29InstrumentsPlugin.HelmetSightKey))
                {
                    on = !on;
                    SceneSingleton<AircraftActionsReport>.i?.ReportText(on ? "Helmet sight on: look at a target" : "Helmet sight off", 2f);
                }
                if (!on || Time.unscaledTime < next) return;
                next = Time.unscaledTime + 0.2f;
                slaved = null;
                var info = ac.weaponManager?.currentWeaponStation?.WeaponInfo;
                if (!IsHeatSeeker(info) || ac.NetworkHQ == null) return;
                var cam = SceneSingleton<CameraStateManager>.i?.mainCamera;
                if (cam == null) return;
                var nose = ((Component)ac.cockpit).transform.forward;
                float maxRange = info.targetRequirements.maxRange > 0f ? info.targetRequirements.maxRange : 10000f;
                Unit best = null; float bestAngle = LookCone;
                foreach (var t in UnityEngine.Object.FindObjectsByType<Aircraft>(FindObjectsSortMode.None))
                {
                    if (t == ac || t.disabled || t.NetworkHQ == null || t.NetworkHQ == ac.NetworkHQ) continue;
                    var to = t.transform.position - cam.transform.position;
                    if (to.magnitude > maxRange || Vector3.Angle(nose, to) > NoseLimit) continue;
                    if (ac.NetworkHQ.GetTrackingData(t.persistentID) == null) continue;   // only what your side can see
                    float a = Vector3.Angle(cam.transform.forward, to);
                    if (a < bestAngle) { bestAngle = a; best = t; }
                }
                slaved = best;
                // the sight slaves one target, so the list holds that one only: re-selecting it (the game inserts, it does not move)
                // piled copies into the list, a trigger press then fired one missile per copy, and the salvo collided just off the
                // nose (user report and logs, 2026-12-19: 2 rounds per press with the sight on)
                var list = ac.weaponManager.GetTargetList();
                if (best != null && !(list.Count == 1 && list[0] == best))
                {
                    foreach (var u in list.ToArray()) if (u != null) hud.DeSelectUnit(u);
                    list.RemoveAll(u => u == null || u == best);
                    hud.SelectUnit(best);
                }
            }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }

        static bool IsHeatSeeker(WeaponInfo info)
        {
            if (info == null || !info.missile || info.weaponPrefab == null) return false;
            var seeker = info.weaponPrefab.GetComponent<MissileSeeker>();
            return seeker != null && seeker.GetSeekerType() == "IR";
        }

        void OnGUI()
        {
            if (!on) return;
            var cam = SceneSingleton<CameraStateManager>.i?.mainCamera;
            if (cam == null) return;
            float scale = Screen.height / 1080f;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            if (diamond == null) diamond = Diamond(64);
            style.fontSize = Mathf.RoundToInt(15 * scale);
            var col = new Color(0.55f, 1f, 0.6f, 0.95f);
            style.normal.textColor = col;
            var old = GUI.color; GUI.color = col;
            // the sight's reticle: a small cross where you look (screen centre in the cockpit view)
            float cx = Screen.width / 2f, cy = Screen.height / 2f, r = 14f * scale;
            float w = Mathf.Max(2f, 2f * scale);   // the cross's lines, as thick at 4K as at 1080p
            GUI.DrawTexture(new Rect(cx - r, cy - w / 2f, 2f * r, w), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - w / 2f, cy - r, w, 2f * r), Texture2D.whiteTexture);
            GUI.Label(new Rect(cx - 100f * scale, cy + r + 4f * scale, 200f * scale, 22f * scale), slaved != null ? "SHCHEL  LOCK" : "SHCHEL", style);
            if (slaved != null)
            {
                var s = cam.WorldToScreenPoint(slaved.transform.position);
                if (s.z > 0f) { float d = 40f * scale; GUI.DrawTexture(new Rect(s.x - d / 2f, Screen.height - s.y - d / 2f, d, d), diamond); }
            }
            GUI.color = old;
        }

        static Texture2D Diamond(int px)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            float c = (px - 1) / 2f;
            for (int y = 0; y < px; y++)
                for (int x = 0; x < px; x++)
                {
                    float d = Mathf.Abs(x - c) + Mathf.Abs(y - c);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(2f - Mathf.Abs(d - c * 0.9f))));
                }
            tex.Apply();
            return tex;
        }
    }
}
