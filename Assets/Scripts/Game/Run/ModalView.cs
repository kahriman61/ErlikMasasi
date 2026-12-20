using System;
using System.Collections.Generic;
using ErlikMasasi.Game.Pixel;
using ErlikMasasi.Game.UI;
using UnityEngine;

namespace ErlikMasasi.Game.Run
{
    /// <summary>Seçenekli pencere: olaylar, ocak, sunak, tezgâh, kat geçişi, ölüm ve sonlar hep bununla gösterilir.</summary>
    public sealed class ModalView
    {
        public const int MaxOptions = 5;

        public readonly struct Option
        {
            public Option(string text, Action onChosen, bool enabled = true, string hint = null, Color? color = null)
            {
                Text = text;
                OnChosen = onChosen;
                Enabled = enabled;
                Hint = hint;
                Color = color;
            }

            public string Text { get; }
            public Action OnChosen { get; }
            public bool Enabled { get; }
            public string Hint { get; }
            public Color? Color { get; }
        }

        // Telefonda okunsun diye pencere sahnenin neredeyse tamamını kaplar; yazılar büyük puntoyla.
        private const int PanelX = 20;
        private const int PanelY = 8;
        private const int PanelW = 440;
        private const int PanelH = 254;
        private const int OptionH = 25;
        private const int HeaderH = 60;

        private readonly GameObject root;
        private readonly UnityEngine.UI.Image portraitFrame;
        private readonly UnityEngine.UI.Image portrait;
        private readonly PixelText speaker;
        private readonly PixelText title;
        private readonly PixelText body;
        private readonly UnityEngine.UI.Button[] buttons = new UnityEngine.UI.Button[MaxOptions];
        private readonly PixelText[] labels = new PixelText[MaxOptions];
        private readonly UnityEngine.UI.Image[] fills = new UnityEngine.UI.Image[MaxOptions];
        private readonly ButtonLabelTint[] tints = new ButtonLabelTint[MaxOptions];
        private Option[] current = Array.Empty<Option>();

        public bool IsOpen => root.activeSelf;

        public ModalView(Transform parent)
        {
            UnityEngine.UI.Image dim = PixelUi.Image(parent, "Modal", PixelArt.Pixel, 0, 0, PixelStage.ViewW, PixelStage.ViewH, Theme.Night.WithAlpha(0.82f));
            dim.raycastTarget = true;
            root = dim.gameObject;
            Transform t = root.transform;

            PixelUi.Panel(t, "Panel", PanelX, PanelY, PanelW, PanelH);
            portraitFrame = PixelUi.Image(t, "PortraitFrame", PixelArt.Pixel, PanelX + 8, PanelY + 8, 50, 50, Theme.Blood);
            portrait = PixelUi.Image(t, "Portrait", null, PanelX + 9, PanelY + 9, 48, 48);
            speaker = PixelUi.Label(t, "Speaker", "", PanelX + 64, PanelY + 9, PanelW - 72, 14, Theme.Gold, Align.Left, PixelUi.Large);
            title = PixelUi.Label(t, "Title", "", PanelX + 64, PanelY + 27, PanelW - 72, 28, Theme.Ink, Align.Left, 2);
            body = PixelUi.Label(t, "Body", "", PanelX + 12, PanelY + HeaderH + 6, PanelW - 24, 60, Theme.Ink, Align.Left, PixelUi.Large);

            for (int i = 0; i < MaxOptions; i++)
            {
                int index = i;
                buttons[i] = PixelUi.Button(t, "Option" + (i + 1), "", PanelX + 10, 0, PanelW - 20, OptionH - 3,
                    Theme.Iron, Theme.Ink, () => Choose(index), out labels[i]);
                fills[i] = buttons[i].GetComponent<UnityEngine.UI.Image>();
                tints[i] = buttons[i].GetComponent<ButtonLabelTint>();
            }
            root.SetActive(false);
        }

        /// <summary>Pencereyi açar. Seçenekler alttan yukarı dizilir; bir seçenek pencereyi kapatır, sonra eylemini çalıştırır.</summary>
        public void Show(string speakerText, string titleText, string bodyText, IList<Option> options, string portraitId = null, Color? frameColor = null)
        {
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            current = new Option[Math.Min(MaxOptions, options.Count)];
            for (int i = 0; i < current.Length; i++) current[i] = options[i];

            bool hasPortrait = portraitId != null;
            portraitFrame.gameObject.SetActive(hasPortrait);
            portrait.gameObject.SetActive(hasPortrait);
            if (hasPortrait)
            {
                Portraits.Apply(portrait, portraitId);
                portraitFrame.color = frameColor ?? Theme.Blood;
            }
            int textX = PanelX + (hasPortrait ? 66 : 12);
            bool hasSpeaker = !string.IsNullOrEmpty(speakerText);
            PixelUi.Place(speaker.rectTransform, textX, PanelY + 9, PanelX + PanelW - 10 - textX, 14);
            // Konuşan yoksa başlık yukarı kayar.
            PixelUi.Place(title.rectTransform, textX, PanelY + (hasSpeaker ? 27 : 14), PanelX + PanelW - 10 - textX, 28);

            speaker.Text = speakerText ?? "";
            title.Text = titleText ?? "";
            body.Text = bodyText ?? "";

            int bottom = PanelY + PanelH - 7;
            for (int i = 0; i < MaxOptions; i++)
            {
                bool used = i < current.Length;
                buttons[i].gameObject.SetActive(used);
                if (!used) continue;

                Option option = current[i];
                int y = bottom - (current.Length - i) * OptionH;
                PixelUi.Place((RectTransform)buttons[i].transform, PanelX + 10, y, PanelW - 20, OptionH - 3);
                labels[i].Text = option.Enabled || string.IsNullOrEmpty(option.Hint) ? option.Text : $"{option.Text}  ({option.Hint})";
                Color fill = option.Color ?? Theme.Ink;
                fills[i].color = fill;
                // Koyu dolguda (kan kırmızısı, demir) siyah yazı okunmaz: açık yazı.
                tints[i].SetColor(Luminance(fill) < 0.2f ? Theme.Ink : Theme.Night);
                buttons[i].interactable = option.Enabled;
            }

            // Gövde, başlıkla ilk seçenek arasındaki tüm boşluğu kullanır; uzun metin sığana dek küçülür.
            int bodyTop = PanelY + HeaderH + 6;
            int optionsTop = bottom - current.Length * OptionH;
            PixelUi.Place(body.rectTransform, PanelX + 12, bodyTop, PanelW - 24, Math.Max(14, optionsTop - 6 - bodyTop));
        }

        public void Hide() => root.SetActive(false);

        private static float Luminance(Color c) => 0.2126f * c.linear.r + 0.7152f * c.linear.g + 0.0722f * c.linear.b;

        private void Choose(int index)
        {
            if (index >= current.Length || !current[index].Enabled) return;
            Sfx.Play(Sfx.Click);
            Action action = current[index].OnChosen;
            Hide();
            action?.Invoke();
        }

        /// <summary>Klavye: 1-5 seçeneği seçer.</summary>
        public void HandleKey(int number)
        {
            if (IsOpen && number >= 1 && number <= current.Length) Choose(number - 1);
        }
    }

    /// <summary>Portre yükleme: dosyası olmayan karakter koyu bir siluet olarak görünür.</summary>
    public static class Portraits
    {
        public static void Apply(UnityEngine.UI.Image target, string id)
        {
            Texture2D tex = Resources.Load<Texture2D>("Art/portre_" + id);
            bool found = tex != null;
            target.sprite = PixelArt.Whole(found ? "portre_" + id : "portre_karas");
            target.color = found ? Color.white : new Color(0.12f, 0.1f, 0.1f);
        }
    }
}
