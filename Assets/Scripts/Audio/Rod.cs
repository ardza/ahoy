using UnityEngine;

namespace Ahoy.Audio
{
    /// <summary>
    /// The line of a fishing pole, for each of the two captains: running out over its wooden winder, being wound in, and creaking when it's near
    /// the end of its strength. What happens once (the float, the fish, the line parting) goes through Sfx.PlayAt.
    /// </summary>
    public static class Rod
    {
        internal static RodSound It;

        /// Every frame while the line is out, in flight too. who: 0 this captain, 1 the friend. tip: the end of the pole. end: the float or the fish.
        /// line: metres from the captain to it, level. tension: 0 to 1, and 0 while nothing is on. Not told for a quarter of a second, it is quiet.
        public static void Tell(int who, Vector3 tip, Vector3 end, float line, float tension) => It?.Tell(who, tip, line, tension);
    }

    sealed class RodSound
    {
        /// Pulling as one should settles at 0.65 at most. From here on it creaks, and at Danger nobody can miss it.
        const float Creaks = 0.7f, Danger = 0.85f;

        sealed class Line { public AudioSource Run, Wind, Creak; public Vector3 At; public float Told = -9f, Out, Smooth, Speed, Tension, Load; public bool On; }
        readonly Line[] _all = new Line[2];

        public RodSound(AudioRoot root)
        {
            Rod.It = this;
            for (int i = 0; i < 2; i++) _all[i] = new Line { Run = Source(root, "line_run"), Wind = Source(root, "line_wind"), Creak = Source(root, "line_creak") };
        }

        static AudioSource Source(AudioRoot root, string name)
        {
            var s = root.Bed("Rod " + name, "Audio/Loops/" + name, true); s.spatialBlend = 1f; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = 3.5f; s.maxDistance = 60f; s.spread = 20f; s.priority = 60; s.reverbZoneMix = 1f; return s;
        }

        public void Tell(int who, Vector3 tip, float line, float tension)
        {
            if (who < 0 || who > 1) return; var l = _all[who];
            if (!l.On) { l.On = true; l.Smooth = line; l.Speed = l.Load = 0f; }
            l.At = tip; l.Out = line; l.Tension = Mathf.Clamp01(tension); l.Told = Time.unscaledTime;
        }

        public void Clear() { foreach (var l in _all) { l.On = false; l.Load = l.Speed = 0f; Set(l.Run, 0f, 1f, 1f); Set(l.Wind, 0f, 1f, 1f); Set(l.Creak, 0f, 1f, 1f); } }

        public void Tick(float dt, float gain)
        {
            if (dt <= 0f) return;
            foreach (var l in _all)
            {
                if (l.On && Time.unscaledTime - l.Told > 0.25f) l.On = false;
                if (!l.On && !l.Run.isPlaying && !l.Wind.isPlaying && !l.Creak.isPlaying) continue;
                float run = 0f, wind = 0f, creak = 0f, load = 0f;
                if (l.On)
                {
                    // The friend's line comes in small steps, at the pace of the network.
                    float was = l.Smooth; l.Smooth = Mathf.Lerp(l.Out, was, Mathf.Exp(-9f * dt)); l.Speed = Mathf.Lerp((l.Smooth - was) / dt, l.Speed, Mathf.Exp(-9f * dt)); l.Load = Mathf.Lerp(l.Tension, l.Load, Mathf.Exp(-9f * dt));
                    bool fish = l.Tension > 0f; // without one only the cast moves the line: whoever walks isn't winding
                    if (l.Speed > (fish ? 0.12f : 3f)) run = Mathf.Pow(Mathf.Clamp01(l.Speed / 2.2f), 0.6f) * (fish ? 0.8f : 0.45f);
                    else if (fish && l.Speed < -0.25f) wind = Mathf.Lerp(0.45f, 0.8f, -l.Speed / 3.5f);
                    load = Mathf.InverseLerp(Creaks, 1f, l.Load); if (l.Load > Creaks) creak = Mathf.Lerp(0.12f, 1f, Mathf.InverseLerp(Creaks, Danger + 0.03f, l.Load));
                    l.Run.transform.position = l.Wind.transform.position = l.Creak.transform.position = l.At;
                }
                float ease = 1f - Mathf.Exp(-(l.On ? 14f : 24f) * dt);
                Set(l.Run, Mathf.Lerp(l.Run.volume, run * gain, ease), Mathf.Lerp(0.72f, 1.45f, l.Speed / 3f), ease); Set(l.Wind, Mathf.Lerp(l.Wind.volume, wind * gain, ease), Mathf.Lerp(0.8f, 1.5f, (-l.Speed - 0.5f) / 3f), ease); Set(l.Creak, Mathf.Lerp(l.Creak.volume, creak * gain, ease), Mathf.Lerp(0.82f, 1.5f, load), ease);
            }
        }

        static void Set(AudioSource s, float volume, float pitch, float ease)
        {
            if (volume < 0.003f) { s.volume = 0f; if (s.isPlaying) s.Stop(); return; }
            if (!s.isPlaying && s.clip != null) { s.pitch = pitch; s.time = Random.Range(0f, s.clip.length * 0.9f); s.Play(); }
            s.volume = volume; s.pitch = Mathf.Lerp(s.pitch, pitch, ease);
        }
    }
}
