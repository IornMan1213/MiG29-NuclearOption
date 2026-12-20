using System;
using UnityEngine;

namespace MiG29Instruments
{
    // SPO-15 tones and the beam cue for chaff, for the player's MiG.
    // The SPO-15 panel's lamps already follow the game's warnings (InstrumentDriver); this gives it its sounds: a short chirp when a new
    // radar starts painting you, a steady beep while one is locked on, and a fast warble while a missile is inbound.
    // Beam cue: chaff only works when you fly side-on to a radar missile (Chaff.cs). While one is tracking you and your flight path is
    // within 15 degrees of side-on to it, the HUD says BEAM (with a short tone as you get there), so you know chaff will work now.
    public class Threats : MonoBehaviour
    {
        const float BeamTolerance = 15f;
        AudioSource audioSource;
        AudioClip chirp, lockTone, launchTone, beamTone;
        int lastEmitters;
        float nextLock, nextLaunch, nextCheck;
        bool wasBeaming;
        internal static string BeamText { get; private set; }
        GUIStyle style, shadow;

        void Start()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false; audioSource.spatialBlend = 0f;
            chirp = Tones.Make("MiG29_spo_new", new[] { 1400f, 1700f }, 0.05f, 0.02f);
            lockTone = Tones.Make("MiG29_spo_lock", new[] { 1000f }, 0.12f, 0f);
            launchTone = Tones.Make("MiG29_spo_launch", new[] { 1300f, 900f }, 0.06f, 0.01f);
            beamTone = Tones.Make("MiG29_beam", new[] { 700f, 700f }, 0.07f, 0.05f);
        }

        void Update()
        {
            try { Run(); }
            catch (Exception e) { MiG29InstrumentsPlugin.Log.LogError(e); enabled = false; }
        }

        void Run()
        {
            var hud = SceneSingleton<CombatHUD>.i;
            var ac = hud != null ? hud.aircraft : null;
            if (ac == null || !Holes.IsMiG(ac) || ac.disabled) { BeamText = null; lastEmitters = 0; wasBeaming = false; return; }
            float vol = MiG29InstrumentsPlugin.SpoVolume.Value;
            audioSource.volume = vol;
            // through the game's radar warning channel, so its volume settings apply (unrouted, the tones ignored them)
            if (audioSource.outputAudioMixerGroup == null && SoundManager.i != null) audioSource.outputAudioMixerGroup = SoundManager.i.RadarWarningMixer;

            var st = InstrumentDriver.CurrentFor == ac ? InstrumentDriver.Current : null;
            if (st != null && vol > 0f)
            {
                int emitters = 0;
                foreach (var r in st.rwr) if (r.type >= 0) emitters++;
                if (emitters > lastEmitters) audioSource.PlayOneShot(chirp);
                lastEmitters = emitters;
                if (st.missileIncoming)
                {
                    if (Time.time >= nextLaunch) { audioSource.PlayOneShot(launchTone); nextLaunch = Time.time + 0.25f; }
                }
                else if (st.lockedOn && Time.time >= nextLock) { audioSource.PlayOneShot(lockTone); nextLock = Time.time + 0.6f; }
            }

            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.2f;
            BeamText = null;
            if (!MiG29InstrumentsPlugin.BeamCue.Value) { wasBeaming = false; return; }
            var mw = ac.GetMissileWarningSystem();
            if (mw == null || mw.knownMissiles.Count == 0) { wasBeaming = false; return; }
            var vel = Vector3.ProjectOnPlane(ac.rb.linearVelocity, Vector3.up);
            if (vel.sqrMagnitude < 100f) { wasBeaming = false; return; }
            bool radarMissile = false, beaming = true;
            foreach (var m in mw.knownMissiles)
            {
                if (m == null) continue;
                var type = m.GetSeekerType();
                if (type != "SARH" && type != "ARH") continue;
                radarMissile = true;
                var los = Vector3.ProjectOnPlane(ac.transform.position - m.transform.position, Vector3.up);
                float off = Mathf.Abs(90f - Vector3.Angle(los, vel));
                if (off > BeamTolerance) beaming = false;
            }
            beaming &= radarMissile;
            if (beaming) BeamText = "BEAM  -  CHAFF";
            if (beaming != wasBeaming) MiG29InstrumentsPlugin.Log.LogInfo(beaming ? "beam cue on" : "beam cue off");
            if (beaming && !wasBeaming && vol > 0f) audioSource.PlayOneShot(beamTone);
            wasBeaming = beaming;
        }

        // the flat HUD (F8): drawn on screen above the crosshair; on the 3D HUD BeamCueApp shows it on the glass
        void OnGUI()
        {
            if (string.IsNullOrEmpty(BeamText) || !HudFlat.FlatHud || MiG29InstrumentsPlugin.HideGlassHud.Value && !MiG29InstrumentsPlugin.KeepCombatReadouts.Value) return;
            float scale = Screen.height / 1080f;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                shadow = new GUIStyle(style);
                shadow.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
                style.normal.textColor = new Color(0.55f, 1f, 0.6f);
            }
            style.fontSize = shadow.fontSize = Mathf.RoundToInt(22 * scale);
            var r = new Rect(0f, Screen.height * 0.36f, Screen.width, 30f * scale);
            GUI.Label(new Rect(r.x + 2f * scale, r.y + 2f * scale, r.width, r.height), BeamText, shadow);
            GUI.Label(r, BeamText, style);
        }
    }

    public class BeamCueApp : MiGHudApp
    {
        protected override bool Combat => true;
        protected override string Text() => Threats.BeamText;
    }

    // short sine tones with soft edges, made here so the plugin ships no sound files
    static class Tones
    {
        internal static AudioClip Make(string name, float[] freqs, float len, float gap)
        {
            const int rate = 44100;
            int per = (int)(rate * len), step = (int)(rate * (len + gap));
            var data = new float[step * (freqs.Length - 1) + per];
            for (int k = 0; k < freqs.Length; k++)
                for (int i = 0; i < per; i++)
                {
                    float env = Mathf.Min(1f, Mathf.Min(i, per - i) / (rate * 0.006f));
                    data[k * step + i] = 0.5f * env * Mathf.Sin(2f * Mathf.PI * freqs[k] * i / rate);
                }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
