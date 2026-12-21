using System;
using UnityEngine;

namespace MiG29Instruments
{
    // Two aiming cues for the player's MiG, drawn over the view (so they show on both the 3D and the flat HUD):
    //  - Gunsight: with the GSh-30-1 selected and a target in your list within 2.5 km, a ring where to put the target so a burst fired now
    //    meets it, if it keeps flying as it does. The game's own bullet sum (gravity and drag per WeaponInfo, as in BulletSim) is run
    //    forward from the gun; the ring is where the bullets will be when they have flown the target's range, moved back by how far
    //    the target travels in that time.
    //  - Bombing and rocket cue (CCIP): with an unguided bomb or rocket selected, a mark on the ground where it lands if released now.
    //    The fall is summed with gravity and a little drag, so it is close, not exact: check it against your own hits.
    public class AimCues : MonoBehaviour
    {
        const float GunMaxRange = 2500f, BombDrag = 2.5e-5f, RocketSpeed = 600f;
        Vector3? gunAim, groundAim;
        WeaponInfo lastInfo; bool muzzleLogged;
        string gunLabel, groundLabel;
        Texture2D ring, dot;
        GUIStyle style;

        static readonly System.Reflection.FieldInfo MuzzlesField = typeof(Gun).GetField("muzzles", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static readonly string[] Unguided = { "FAB", "OFAB", "ODAB", "BetAB", "ZAB", "RBK", "PBK", "KMGU", "RN-40" };
        static readonly string[] Rockets = { "S-5", "S-8", "S-13", "S-24", "S-25", "B-8", "B-13", "UB-32" };

        void LateUpdate()
        {
            gunAim = groundAim = null; gunLabel = groundLabel = null;
            try { Run(); }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }

        void Run()
        {
            var hud = SceneSingleton<CombatHUD>.i;
            var ac = hud != null ? hud.aircraft : null;
            if (ac == null || !Holes.IsMiG(ac) || ac.disabled || ac.weaponManager == null) return;
            if (MiG29InstrumentsPlugin.HideGlassHud.Value && !MiG29InstrumentsPlugin.KeepCombatReadouts.Value) return;
            var station = ac.weaponManager.currentWeaponStation;
            var info = station != null ? station.WeaponInfo : null;
            if (info == null) return;
            if (info.gun) { if (MiG29InstrumentsPlugin.Gunsight.Value) Gun(ac, station, info); }
            else if (MiG29InstrumentsPlugin.Ccip.Value && IsUnguided(info, out bool rocket)) Ground(ac, rocket);
            if (info != lastInfo)
            {
                lastInfo = info;
                bool ug = IsUnguided(info, out bool rk);
                MiG29InstrumentsPlugin.Log.LogInfo($"aim cues: {info.weaponName} selected: gun {info.gun}, bomb {info.bomb}, unguided {ug}, rocket {rk}, ground mark {(groundAim.HasValue ? "yes" : "no")}");
            }
        }

        static bool IsUnguided(WeaponInfo info, out bool rocket)
        {
            rocket = false;
            string n = info.weaponName ?? "";
            foreach (var r in Rockets) if (n.StartsWith(r)) { rocket = true; return true; }
            // Taiga's free-fall bombs are built as missiles with a tiny seeker (the game has no seekerless bomb), so the name decides
            if (info.glideBomb || info.laserGuided) return false;
            foreach (var u in Unguided) if (n.StartsWith(u)) return true;
            return false;
        }

        void Gun(Aircraft ac, WeaponStation station, WeaponInfo info)
        {
            var targets = ac.weaponManager.GetTargetList();
            if (targets == null || targets.Count == 0 || targets[0] == null || !(targets[0] is Aircraft || targets[0].rb != null)) return;
            var target = targets[0];
            // the rounds leave each muzzle along its forward (Gun.SpawnBullet), not along the gun's own transform
            var weapon = station.Weapons.Count > 0 ? station.Weapons[0] : null;
            var muzzles = weapon is Gun g ? MuzzlesField?.GetValue(g) as Transform[] : null;
            var gun = muzzles != null && muzzles.Length > 0 && muzzles[0] != null ? muzzles[0] : weapon != null ? weapon.transform : ac.transform;
            if (!muzzleLogged)
            {
                muzzleLogged = true;
                var lf = ac.transform.InverseTransformDirection(gun.forward);
                MiG29InstrumentsPlugin.Log.LogInfo($"gunsight: muzzle {gun.name}, {(muzzles != null ? muzzles.Length : 0)} muzzles, forward in the jet's frame ({lf.x:F3}, {lf.y:F3}, {lf.z:F3}): {Mathf.Atan2(lf.x, lf.z) * Mathf.Rad2Deg:F1} deg right, {Mathf.Atan2(lf.y, lf.z) * Mathf.Rad2Deg:F1} deg up");
            }
            Vector3 own = gun.position, tpos = target.transform.position;
            float range = Vector3.Distance(own, tpos);
            if (range > GunMaxRange) { gunLabel = $"GUN  {range / 1000f:0.0} KM"; return; }
            Vector3 tvel = target.rb != null ? target.rb.linearVelocity : Vector3.zero;
            Vector3 p = own, v = ac.rb.linearVelocity + gun.forward * info.muzzleVelocity;
            const float dt = 0.01f;
            for (float t = dt; t < 4f; t += dt)
            {
                v.y -= 9.81f * dt * info.gravMult;
                v -= v.magnitude * v * (info.dragCoef * dt / info.muzzleVelocity);
                p += v * dt;
                // where the bullets are, less the target's travel in that time: with the target on this point now, they meet
                var q = p - tvel * t;
                if ((q - own).magnitude >= range)
                {
                    gunAim = q;
                    gunLabel = $"{range:0} M";
                    return;
                }
            }
        }

        void Ground(Aircraft ac, bool rocket)
        {
            var mask = PhysicsLayers.StaticsMask;
            Vector3 p = ac.transform.position - ac.transform.up * 2f;
            Vector3 v = ac.rb.linearVelocity + (rocket ? ac.transform.forward * RocketSpeed : Vector3.zero);
            const float dt = 0.05f;
            for (float t = 0f; t < 90f; t += dt)
            {
                v.y -= 9.81f * dt;
                if (!rocket) v -= v.magnitude * v * BombDrag * dt;
                var next = p + v * dt;
                if (Physics.Linecast(p, next, out var hit, mask)) { groundAim = hit.point; break; }
                if (next.y < Datum.LocalSeaY) { groundAim = new Vector3(next.x, Datum.LocalSeaY, next.z); break; }
                p = next;
            }
            if (groundAim.HasValue) groundLabel = rocket ? "RKT" : "CCIP";
        }

        void OnGUI()
        {
            if (gunAim == null && groundAim == null && gunLabel == null) return;
            var cams = SceneSingleton<CameraStateManager>.i;
            var cam = cams != null ? cams.mainCamera : null;
            if (cam == null) return;
            if (ring == null) { ring = Circle(64, 28f, 3f, false); dot = Circle(16, 6f, 6f, true); }
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
            float scale = Screen.height / 1080f;
            style.fontSize = Mathf.RoundToInt(16 * scale);
            var col = new Color(0.55f, 1f, 0.6f, 0.95f);
            style.normal.textColor = col;
            var old = GUI.color; GUI.color = col;
            if (gunAim.HasValue) Mark(cam, gunAim.Value, 48f * scale, gunLabel);
            else if (gunLabel != null) GUI.Label(new Rect(0f, Screen.height * 0.62f, Screen.width, 24f * scale), gunLabel, style);   // below the game's gun cross (at 0.56 it sat on it)
            if (groundAim.HasValue) Mark(cam, groundAim.Value, 36f * scale, groundLabel);
            GUI.color = old;
        }

        void Mark(Camera cam, Vector3 world, float size, string label)
        {
            var s = cam.WorldToScreenPoint(world);
            if (s.z <= 0f) return;
            float x = s.x, y = Screen.height - s.y;
            GUI.DrawTexture(new Rect(x - size / 2f, y - size / 2f, size, size), ring);
            float d = size * 0.18f;
            GUI.DrawTexture(new Rect(x - d / 2f, y - d / 2f, d, d), dot);
            float k = Screen.height / 1080f;   // the label box grows with the font (a fixed 24 px cut the text off from 1440p up)
            if (label != null) GUI.Label(new Rect(x - 100f * k, y + size / 2f + 2f * k, 200f * k, 26f * k), label, style);
        }

        // a white ring (or disc) with soft edges, tinted by GUI.color
        static Texture2D Circle(int px, float radius, float width, bool filled)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float c = (px - 1) / 2f, r = radius * px / 64f, w = width * px / 64f;
            for (int y = 0; y < px; y++)
                for (int x = 0; x < px; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = filled ? Mathf.Clamp01(r - d + 0.5f) : Mathf.Clamp01(w / 2f - Mathf.Abs(d - r) + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return tex;
        }
    }
}
