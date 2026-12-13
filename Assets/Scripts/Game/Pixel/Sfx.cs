using System;
using UnityEngine;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>
    /// Oyun sesleri. Önce Resources/Audio altındaki kayıtlı (CC0) sesler yüklenir: "ad.ogg" ya da çeşitleme için
    /// "ad_1.ogg", "ad_2.ogg"…; bulunamayan her ses için kodla sentezlenen retro yedek çalar.
    /// "ambiyans" dosyası varsa sürekli dönen ortam sesi olarak çalar. Kaynaklar: Assets/Resources/Audio/KAYNAKLAR.md
    /// </summary>
    public static class Sfx
    {
        private const int Rate = 22050;

        public static AudioClip Click;
        public static AudioClip Rattle;
        public static AudioClip Clack;
        public static AudioClip Coin;
        public static AudioClip Bust;
        public static AudioClip Hot;
        public static AudioClip Win;
        public static AudioClip Lose;
        public static AudioClip Magic;
        public static AudioClip Drum;

        private static AudioSource source;
        private static AudioSource ambience;
        private static readonly System.Random Rng = new System.Random(7);
        private static readonly System.Collections.Generic.Dictionary<AudioClip, AudioClip[]> Variants =
            new System.Collections.Generic.Dictionary<AudioClip, AudioClip[]>();

        /// <summary>Ortam sesinin seviyesi (0-1).</summary>
        public const float AmbienceVolume = 0.35f;

        public static void Init(GameObject host)
        {
            // Unity nesnelerinde ?? kullanılmaz: yok edilmiş/eksik bileşen "sahte null" döner.
            source = host.GetComponent<AudioSource>();
            if (source == null) source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            StartAmbience(host);
            if (Click != null) return;

            Click = Make("click", 0.04f, t => Square(900, t) * Fade(t, 0.04f) * 0.25f);
            Clack = Make("clack", 0.07f, t => (Noise() * 0.6f + Square(420, t) * 0.4f) * Fade(t, 0.07f) * 0.5f);
            Rattle = Make("rattle", 0.42f, t =>
            {
                float gate = Mathf.Sin(t * 95f) > 0.2f ? 1f : 0f;
                return Noise() * gate * Fade(t, 0.42f) * 0.3f;
            });
            Coin = Make("coin", 0.28f, t => Square(t < 0.07f ? 988 : 1319, t) * Fade(t, 0.28f) * 0.28f);
            Bust = Make("bust", 0.5f, t => Saw(220f - 330f * t, t) * Fade(t, 0.5f) * 0.4f);
            Magic = Make("magic", 0.32f, t => Square(520f + 1400f * t, t) * Fade(t, 0.32f) * 0.2f);
            Hot = Make("hot", 0.5f, t => Square(Arpeggio(t, 0.08f, 523, 659, 784, 1047, 1319), t) * Fade(t, 0.5f) * 0.28f);
            Win = Make("win", 0.9f, t => Square(Arpeggio(t, 0.14f, 523, 659, 784, 1047, 784, 1047), t) * Fade(t, 0.9f) * 0.28f);
            Lose = Make("lose", 0.9f, t => Square(Arpeggio(t, 0.2f, 392, 349, 311, 233), t) * Fade(t, 0.9f) * 0.28f);
            // Şaman davulu: alçak, hızla sönen bir vuruş.
            Drum = Make("drum", 0.35f, t => (Mathf.Sin(2 * Mathf.PI * (90f - 60f * t) * t) * 0.8f + Noise() * 0.15f) * Mathf.Exp(-t * 11f) * 0.6f);

            Click = Recorded("tik", Click);
            Clack = Recorded("zar_carpma", Clack);
            Rattle = Recorded("zar_sallama", Rattle);
            Coin = Recorded("kut", Coin);
            Bust = Recorded("batma", Bust);
            Magic = Recorded("buyu", Magic);
            Hot = Recorded("sicak_zar", Hot);
            Win = Recorded("kazanma", Win);
            Lose = Recorded("kaybetme", Lose);
            Drum = Recorded("davul", Drum);
        }

        /// <summary>Sesi çalar; kayıtlı çeşitlemeleri varsa her seferinde birini rastgele seçer.</summary>
        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (source == null || clip == null) return;
            if (Variants.TryGetValue(clip, out AudioClip[] options)) clip = options[Rng.Next(options.Length)];
            source.PlayOneShot(clip, volume);
        }

        /// <summary>Resources/Audio/ad (ya da ad_1, ad_2…) varsa onu, yoksa yedeği döndürür.</summary>
        private static AudioClip Recorded(string name, AudioClip fallback)
        {
            AudioClip single = Resources.Load<AudioClip>("Audio/" + name);
            var list = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; i <= 9; i++)
            {
                AudioClip variant = Resources.Load<AudioClip>("Audio/" + name + "_" + i);
                if (variant == null) break;
                list.Add(variant);
            }
            if (single != null) list.Insert(0, single);
            if (list.Count == 0) return fallback;
            if (list.Count > 1) Variants[list[0]] = list.ToArray();
            return list[0];
        }

        private static void StartAmbience(GameObject host)
        {
            if (ambience != null) return;
            AudioClip loop = Resources.Load<AudioClip>("Audio/ambiyans");
            if (loop == null) return;
            ambience = host.AddComponent<AudioSource>();
            ambience.clip = loop;
            ambience.loop = true;
            ambience.playOnAwake = false;
            ambience.spatialBlend = 0f;
            ambience.volume = AmbienceVolume;
            ambience.Play();
        }

        private static float Noise() => (float)Rng.NextDouble() * 2f - 1f;
        private static float Fade(float t, float length) => Mathf.Clamp01(1f - t / length);
        private static float Square(float freq, float t) => Mathf.Repeat(t * freq, 1f) < 0.5f ? 1f : -1f;
        private static float Saw(float freq, float t) => Mathf.Repeat(t * Mathf.Max(30f, freq), 1f) * 2f - 1f;

        private static float Arpeggio(float t, float step, params float[] notes)
        {
            int i = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / step));
            return notes[i];
        }

        private static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            int samples = Mathf.CeilToInt(seconds * Rate);
            var data = new float[samples];
            for (int i = 0; i < samples; i++) data[i] = wave((float)i / Rate);
            AudioClip clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
