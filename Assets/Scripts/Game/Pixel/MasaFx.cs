using System.Collections.Generic;
using ErlikMasasi.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>
    /// Masa sahnesinin atmosferi. Arka katman (arka planın hemen üstü): titreyen mum/mangal ışığı,
    /// nabız atan kızıl güneş, süzülen duman ve toz. Ön katman (arayüzün üstü): kenar karartması,
    /// yükselen kor kıvılcımları, ekran flaşı ve kıvılcım patlamaları. Konumlar tam piksele yuvarlanır.
    /// </summary>
    public sealed class MasaFx : MonoBehaviour
    {
        private sealed class Flicker
        {
            public Image Image;
            public float BaseAlpha;
            public float Amplitude;
            public float Speed;
            public float Seed;
        }

        private sealed class Mote
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Age;
            public float Life;
            public float Alpha;
            public float Sway;
            public float Seed;
            public float Gravity;
            public bool Alive;
        }

        // Arka plandaki (bg_erlik_salonu) ışık kaynakları, 480x270 sahne koordinatında.
        private static readonly Vector2 Sun = new Vector2(242, 33);
        private static readonly Vector2[] Candles = { new Vector2(73, 137), new Vector2(387, 138), new Vector2(425, 143), new Vector2(451, 120), new Vector2(459, 186) };
        private static readonly Vector2[] Braziers = { new Vector2(160, 98), new Vector2(325, 100) };

        private readonly List<Flicker> flickers = new List<Flicker>();
        private readonly List<Mote> smoke = new List<Mote>();
        private readonly List<Mote> dust = new List<Mote>();
        private readonly List<Mote> embers = new List<Mote>();
        private readonly List<Mote> sparks = new List<Mote>();
        private readonly System.Random rng = new System.Random(11);

        private Image flash;
        private float flashAlpha;
        private Image sunGlow;

        private static int W => PixelStage.ViewW;
        private static int H => PixelStage.ViewH;

        /// <summary>Arka katmanı kurar; arka plan görselinden hemen sonra çağrılmalı.</summary>
        public static MasaFx CreateBack(Transform root)
        {
            RectTransform node = PixelUi.Node(root, "FxBack", 0, 0, W, H);
            var fx = node.gameObject.AddComponent<MasaFx>();
            fx.BuildBack(node);
            return fx;
        }

        private void BuildBack(Transform node)
        {
            // Karartma arayüzün altında kalır: köşeler kararır ama yazılar soluklaşmaz.
            PixelUi.Image(node, "Vignette", PixelArt.Vignette, 0, 0, W, H);
            sunGlow = AddFlicker(node, "SunGlow", Sun, 72, Theme.Accent, 0.32f, 0.1f, 0.35f).Image;
            foreach (Vector2 b in Braziers) AddFlicker(node, "Brazier", b, 28, Theme.Accent, 0.34f, 0.12f, 3.2f);
            foreach (Vector2 c in Candles) AddFlicker(node, "Candle", c, 20, Theme.Gold, 0.3f, 0.1f, 4.5f);

            for (int i = 0; i < 9; i++) smoke.Add(NewMote(node, "Smoke", PixelArt.Glow(24), 24, Theme.Muted));
            for (int i = 0; i < 26; i++) dust.Add(NewMote(node, "Dust", PixelArt.Pixel, 1, Theme.Ink));
            foreach (Mote m in smoke) SpawnSmoke(m, true);
            foreach (Mote m in dust) SpawnDust(m, true);
        }

        /// <summary>Ön katmanı kurar; arayüzden sonra, oyun sonu perdesinden önce çağrılmalı.</summary>
        public void BuildFront(Transform root)
        {
            RectTransform node = PixelUi.Node(root, "FxFront", 0, 0, W, H);
            for (int i = 0; i < 16; i++) embers.Add(NewMote(node, "Ember", PixelArt.Pixel, 1, Theme.Accent));
            foreach (Mote m in embers) SpawnEmber(m, true);
            for (int i = 0; i < 48; i++)
            {
                Mote spark = NewMote(node, "Spark", PixelArt.Pixel, 1, Theme.Gold);
                spark.Rect.gameObject.SetActive(false);
                sparks.Add(spark);
            }
            flash = PixelUi.Image(node, "Flash", PixelArt.Pixel, 0, 0, W, H, Color.clear);
        }

        // ------------------------------------------------------------ olaylar

        /// <summary>Tüm sahneyi bir an renge boyar, sonra söner.</summary>
        public void Flash(Color color, float strength)
        {
            if (flash == null) return;
            flashAlpha = Mathf.Max(flashAlpha, strength);
            flash.color = color.WithAlpha(flashAlpha);
        }

        /// <summary>Bir noktadan dışa saçılan, yerçekimiyle düşen kıvılcımlar.</summary>
        public void Burst(Vector2 center, Color color, int count, float speed = 70f)
        {
            foreach (Mote m in sparks)
            {
                if (count <= 0) break;
                if (m.Alive) continue;
                count--;
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float v = speed * (0.4f + (float)rng.NextDouble() * 0.8f);
                m.Pos = center;
                m.Vel = new Vector2(Mathf.Cos(angle) * v, Mathf.Sin(angle) * v - speed * 0.5f);
                m.Gravity = speed * 1.8f;
                m.Age = 0;
                m.Life = 0.45f + (float)rng.NextDouble() * 0.45f;
                m.Alpha = 1f;
                m.Image.color = Vary(color);
                int size = rng.Next(4) == 0 ? 2 : 1;
                m.Rect.sizeDelta = new Vector2(size, size);
                m.Alive = true;
                m.Rect.gameObject.SetActive(true);
            }
        }

        // ------------------------------------------------------------ kare kare

        private void Update()
        {
            float t = Time.time;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            foreach (Flicker f in flickers)
            {
                float n = Mathf.PerlinNoise(t * f.Speed, f.Seed) * 2f - 1f;
                float a = f.BaseAlpha + n * f.Amplitude;
                f.Image.color = f.Image.color.WithAlpha(Mathf.Round(a * 20f) / 20f);
            }
            if (sunGlow != null)
            {
                // Güneş: yavaş nabız (titreme yerine nefes).
                float a = 0.3f + Mathf.Sin(t * 0.9f) * 0.08f;
                sunGlow.color = sunGlow.color.WithAlpha(Mathf.Round(a * 20f) / 20f);
            }

            foreach (Mote m in smoke)
            {
                if (!Step(m, dt, t, 6f)) SpawnSmoke(m, false);
                else m.Image.color = m.Image.color.WithAlpha(m.Alpha * Mathf.Sin(Mathf.PI * m.Age / m.Life));
            }
            foreach (Mote m in dust)
            {
                if (!Step(m, dt, t, 2f)) SpawnDust(m, false);
                else
                {
                    float twinkle = 0.6f + 0.4f * Mathf.Sin(t * 3f + m.Seed * 10f);
                    m.Image.color = m.Image.color.WithAlpha(m.Alpha * twinkle * Mathf.Sin(Mathf.PI * m.Age / m.Life));
                }
            }
            foreach (Mote m in embers)
            {
                if (!Step(m, dt, t, 5f)) SpawnEmber(m, false);
                else m.Image.color = m.Image.color.WithAlpha(m.Alpha * Mathf.Clamp01((m.Life - m.Age) / (m.Life * 0.4f)));
            }
            foreach (Mote m in sparks)
            {
                if (!m.Alive) continue;
                m.Vel.y += m.Gravity * dt;
                if (!Step(m, dt, t, 0f))
                {
                    m.Alive = false;
                    m.Rect.gameObject.SetActive(false);
                }
                else m.Image.color = m.Image.color.WithAlpha(Mathf.Clamp01((m.Life - m.Age) / (m.Life * 0.5f)));
            }

            if (flash != null && flashAlpha > 0)
            {
                flashAlpha = Mathf.Max(0, flashAlpha - dt * 1.6f);
                flash.color = flash.color.WithAlpha(Mathf.Round(flashAlpha * 16f) / 16f);
            }
        }

        /// <summary>Hareket ettirir ve tam piksele yerleştirir; ömrü bittiyse false.</summary>
        private static bool Step(Mote m, float dt, float t, float swayAmount)
        {
            m.Age += dt;
            if (m.Age >= m.Life) return false;
            m.Pos += m.Vel * dt;
            float sway = swayAmount > 0 ? Mathf.Sin(t * m.Sway + m.Seed * 6.28f) * swayAmount : 0f;
            m.Rect.anchoredPosition = new Vector2(Mathf.Round(m.Pos.x + sway - m.Rect.sizeDelta.x / 2f), -Mathf.Round(m.Pos.y - m.Rect.sizeDelta.y / 2f));
            return true;
        }

        // ------------------------------------------------------------ doğum

        private void SpawnSmoke(Mote m, bool anywhere)
        {
            Vector2 from = rng.Next(3) == 0 ? Braziers[rng.Next(Braziers.Length)] : new Vector2(Range(40, W - 40), Range(120, 230));
            m.Pos = from + new Vector2(Range(-8, 8), anywhere ? Range(-40, 0) : 0);
            m.Vel = new Vector2(Range(-1.5f, 1.5f), -Range(3f, 7f));
            m.Life = Range(6f, 11f);
            m.Age = anywhere ? Range(0, m.Life) : 0;
            m.Alpha = Range(0.05f, 0.1f);
            m.Sway = Range(0.2f, 0.5f);
            m.Seed = (float)rng.NextDouble();
        }

        private void SpawnDust(Mote m, bool anywhere)
        {
            // Tozun çoğu güneşin önündeki ışık sütununda.
            bool inBeam = rng.Next(3) > 0;
            m.Pos = inBeam ? new Vector2(Range(180, 300), Range(20, 140)) : new Vector2(Range(10, W - 10), Range(10, H - 10));
            m.Vel = new Vector2(Range(-2.5f, 2.5f), Range(-2f, 1.5f));
            m.Life = Range(5f, 9f);
            m.Age = anywhere ? Range(0, m.Life) : 0;
            m.Alpha = Range(0.25f, 0.55f);
            m.Sway = Range(0.3f, 0.8f);
            m.Seed = (float)rng.NextDouble();
            m.Image.color = rng.Next(3) == 0 ? Theme.Gold : Theme.Ink;
        }

        private void SpawnEmber(Mote m, bool anywhere)
        {
            m.Pos = new Vector2(Range(0, W), anywhere ? Range(60, H + 10) : H + Range(2, 20));
            m.Vel = new Vector2(Range(-3f, 3f), -Range(10f, 24f));
            m.Life = Range(4f, 8f);
            m.Age = anywhere ? Range(0, m.Life * 0.6f) : 0;
            m.Alpha = Range(0.55f, 0.95f);
            m.Sway = Range(0.8f, 1.8f);
            m.Seed = (float)rng.NextDouble();
            m.Image.color = Vary(rng.Next(3) == 0 ? Theme.Gold : Theme.Accent);
            m.Rect.sizeDelta = new Vector2(1, rng.Next(4) == 0 ? 2 : 1);
        }

        // ------------------------------------------------------------ yardımcılar

        private Flicker AddFlicker(Transform parent, string name, Vector2 center, int size, Color color, float alpha, float amplitude, float speed)
        {
            Image image = PixelUi.Image(parent, name, PixelArt.Glow(size), Mathf.RoundToInt(center.x - size / 2f), Mathf.RoundToInt(center.y - size / 2f), size, size, color.WithAlpha(alpha));
            var flicker = new Flicker { Image = image, BaseAlpha = alpha, Amplitude = amplitude, Speed = speed, Seed = (float)rng.NextDouble() * 100f };
            flickers.Add(flicker);
            return flicker;
        }

        private static Mote NewMote(Transform parent, string name, Sprite sprite, int size, Color color)
        {
            Image image = PixelUi.Image(parent, name, sprite, 0, 0, size, size, color.WithAlpha(0));
            return new Mote { Rect = image.rectTransform, Image = image, Life = 1f };
        }

        private Color Vary(Color c)
        {
            float k = 0.85f + (float)rng.NextDouble() * 0.3f;
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
        }

        private float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
