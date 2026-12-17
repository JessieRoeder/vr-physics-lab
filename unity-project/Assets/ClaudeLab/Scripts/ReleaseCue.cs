using System.Collections.Generic;
using UnityEngine;

namespace ClaudeLab
{
    /// <summary>
    /// Makes a release hard to miss: a short chime played from where the objects are (3D sound, so heads turn
    /// toward it) and a quick bright flash on each released object. In the teacher demo and the first student
    /// try-out, people pressed Release while looking at the panel and missed the drop.
    /// Called by ReleaseObjectsTool.ReleaseAll(), so it plays for the panel's Release button and when Claude
    /// calls release_objects. Needs no assets: the chime is generated in code.
    /// </summary>
    public static class ReleaseCue
    {
        const int SampleRate = 44100;
        static AudioClip _chime;

        /// <summary>Chime at the objects' center and flash each one. Does nothing for an empty list.</summary>
        public static void Play(IReadOnlyList<GameObject> released, float volume = 0.8f, float flashSeconds = 0.6f)
        {
            if (released == null || released.Count == 0) return;

            var center = Vector3.zero;
            int n = 0;
            foreach (var go in released)
            {
                if (go == null) continue;
                center += go.transform.position;
                n++;
                if (flashSeconds > 0f)
                {
                    // Not "??": Unity's destroyed or missing components only compare equal to null with == .
                    var flash = go.GetComponent<ReleaseFlash>();
                    if (flash == null) flash = go.AddComponent<ReleaseFlash>();
                    flash.Begin(flashSeconds);
                }
            }
            if (n == 0 || volume <= 0f) return;
            // PlayClipAtPoint makes a temporary, fully 3D AudioSource there and cleans it up afterwards.
            AudioSource.PlayClipAtPoint(Chime(), center / n, volume);
        }

        /// <summary>A soft rising two-note chime, about a quarter of a second, made once and reused.</summary>
        static AudioClip Chime()
        {
            if (_chime != null) return _chime;
            const float noteSeconds = 0.12f;
            int noteSamples = (int)(SampleRate * noteSeconds);
            var data = new float[noteSamples * 2];
            float[] freqs = { 660f, 990f }; // E5 then B5: rising, so it reads as "go"
            for (int note = 0; note < 2; note++)
            {
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    // Quick attack, smooth decay: no clicks at either end.
                    float attack = Mathf.Clamp01(i / (SampleRate * 0.005f));
                    float decay = 1f - i / (float)noteSamples;
                    float envelope = attack * decay * decay;
                    data[note * noteSamples + i] = 0.5f * envelope * Mathf.Sin(2f * Mathf.PI * freqs[note] * t);
                }
            }
            _chime = AudioClip.Create("Release Chime", data.Length, 1, SampleRate, false);
            _chime.SetData(data, 0);
            return _chime;
        }
    }

    /// <summary>
    /// Briefly brightens an object's color, then fades it back. Added at runtime by ReleaseCue; removes nothing
    /// and leaves the color alone if something else (a tool, a student's paint) changed it during the flash.
    /// </summary>
    public class ReleaseFlash : MonoBehaviour
    {
        static readonly Color FlashColor = new Color(1f, 0.97f, 0.75f); // warm white

        class Target
        {
            public Renderer renderer;
            public Color original;  // the color to fade back to
            public Color lastSet;   // what this flash last wrote; anything else means someone else changed it
            public bool active;
        }

        readonly List<Target> _targets = new List<Target>();
        float _duration, _elapsed;
        bool _running;

        public void Begin(float seconds)
        {
            if (_running) Restore(); // a second release while still flashing: start over from the true colors
            _targets.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                // Only renderers with a tintable material; skip lines (a pendulum's string).
                if (r is LineRenderer) continue;
                var m = r.material;
                if (m == null || (!m.HasProperty("_BaseColor") && !m.HasProperty("_Color"))) continue;
                _targets.Add(new Target { renderer = r, original = m.color, lastSet = m.color, active = true });
            }
            _duration = Mathf.Max(0.05f, seconds);
            _elapsed = 0f;
            _running = _targets.Count > 0;
        }

        void Update()
        {
            if (!_running) return;
            _elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(_elapsed / _duration);
            // Jump to bright, then ease back: strongest at the moment of release.
            float brightness = 1f - k * k;
            foreach (var t in _targets)
            {
                if (!t.active || t.renderer == null) continue;
                if (t.renderer.material.color != t.lastSet)
                {
                    t.active = false; // recolored during the flash (paint, set_property): leave it alone
                    continue;
                }
                t.lastSet = k >= 1f ? t.original : Color.Lerp(t.original, FlashColor, brightness);
                t.renderer.material.color = t.lastSet;
            }
            if (k >= 1f) _running = false;
        }

        void Restore()
        {
            foreach (var t in _targets)
                if (t.active && t.renderer != null && t.renderer.material.color == t.lastSet)
                    t.renderer.material.color = t.original;
        }

        void OnDisable()
        {
            if (_running) Restore();
            _running = false;
        }
    }
}
