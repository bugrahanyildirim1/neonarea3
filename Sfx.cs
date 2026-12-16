using System;
using UnityEngine;

namespace NeonArena
{
    /// <summary>
    /// Ses efektleri ve arka plan müziği çalışma anında sentezlenir; harici ses dosyası gerekmez.
    /// İsterseniz Sfx.Shoot vb. alanlara kendi AudioClip'lerinizi atayabilirsiniz.
    /// </summary>
    public static class Sfx
    {
        const int SR = 22050;
        public static AudioClip Shoot, Hit, Explosion, Dodge, Click, Music;
        static AudioSource sfxSrc, musicSrc;
        static readonly System.Random noise = new System.Random(7);
        const float MusicVolume = 0.3f;

        public static void Init(GameObject host)
        {
            const float TwoPi = Mathf.PI * 2f;
            Shoot = Make("shoot", 0.14f, (t, p) => Mathf.Sign(Mathf.Sin(TwoPi * (900f - 600f * p) * t)) * 0.22f * (1f - p));
            Hit = Make("hit", 0.18f, (t, p) => (Noise() * 0.5f + Mathf.Sin(TwoPi * 180f * t) * 0.3f) * (1f - p) * (1f - p));
            Explosion = Make("explosion", 0.5f, (t, p) =>
                (Noise() * 0.5f + Mathf.Sin(TwoPi * (80f - 50f * p) * t) * 0.6f) * Mathf.Pow(1f - p, 1.5f));
            Dodge = Make("dodge", 0.18f, (t, p) => Mathf.Sin(TwoPi * (400f + 800f * p) * t) * 0.3f * (1f - p));
            Click = Make("click", 0.05f, (t, p) => Mathf.Sin(TwoPi * 700f * t) * 0.3f * (1f - p));
            Music = BuildMusic();

            sfxSrc = host.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false;
            musicSrc = host.AddComponent<AudioSource>();
            musicSrc.playOnAwake = false;
            musicSrc.loop = true;
            musicSrc.clip = Music;
            musicSrc.volume = MusicVolume;
        }

        public static void Play(AudioClip c, float volume = 0.6f)
        {
            if (sfxSrc != null && c != null) sfxSrc.PlayOneShot(c, volume);
        }

        public static void StartMusic()
        {
            if (musicSrc == null) return;
            musicSrc.volume = MusicVolume;
            if (!musicSrc.isPlaying) musicSrc.Play();
        }

        public static void StopMusic() { if (musicSrc != null) musicSrc.Stop(); }
        public static void MusicLow(bool low) { if (musicSrc != null) musicSrc.volume = low ? 0.08f : MusicVolume; }

        static float Noise() { return (float)(noise.NextDouble() * 2.0 - 1.0); }

        static AudioClip Make(string name, float seconds, Func<float, float, float> gen)
        {
            int n = (int)(SR * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = gen(i / (float)SR, i / (float)n);
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildMusic()
        {
            float[] scale = { 220f, 261.63f, 293.66f, 329.63f, 392f, 440f };
            int[] pat = { 0,2,4,2, 5,4,2,4, 0,2,4,5, 4,2,1,2, 0,2,4,2, 5,4,2,4, 3,2,1,2, 0,1,2,0 };
            float[] bass = { 110f, 110f, 130.81f, 98f };
            const float step = 0.2f;
            float total = pat.Length * step;
            return Make("music", total, (t, p) =>
            {
                int idx = Mathf.Min(pat.Length - 1, (int)(t / step));
                float local = t - idx * step;
                float f = scale[pat[idx]];
                float v = (Mathf.Sin(Mathf.PI * 2f * f * t) * 0.5f + Mathf.Sin(Mathf.PI * 4f * f * t) * 0.15f) * Mathf.Exp(-local * 8f) * 0.25f;
                int bar = idx / 4;
                float bl = t - bar * step * 4f;
                v += Mathf.Sin(Mathf.PI * 2f * bass[bar % bass.Length] * t) * 0.2f * Mathf.Exp(-bl * 2f);
                return v;
            });
        }
    }
}
