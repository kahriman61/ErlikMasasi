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

        private const int PanelX = 50;
        private const int PanelY = 22;
        private const int PanelW = 380;
        private const int PanelH = 226;
        private const int OptionH = 19;

        private readonly GameObject root;
        private readonly UnityEngine.UI.Image portraitFrame;
        private readonly UnityEngine.UI.Image portrait;
        private readonly PixelText speaker;
        private readonly PixelText title;
        private readonly PixelText body;
        private readonly UnityEngine.UI.Button[] buttons = new UnityEngine.UI.Button[MaxOptions];
        private readonly PixelText[] labels = new PixelText[MaxOptions];
        private readonly UnityEngine.UI.Image[] fills = new UnityEngine.UI.Image[MaxOptions];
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
            speaker = PixelUi.Label(t, "Speaker", "", PanelX + 64, PanelY + 8, PanelW - 72, 13, Theme.Gold);
            title = PixelUi.Label(t, "Title", "", PanelX + 64, PanelY + 22, PanelW - 72, 26, Theme.Ink, Align.Left, 2);
            body = PixelUi.Label(t, "Body", "", PanelX + 10, PanelY + 64, PanelW - 20, 70, Theme.Ink);

            for (int i = 0; i < MaxOptions; i++)
            {
                int index = i;
                buttons[i] = PixelUi.Button(t, "Option" + (i + 1), "", PanelX + 10, 0, PanelW - 20, OptionH - 2,
                    Theme.Iron, Theme.Ink, () => Choose(index), out labels[i]);
                fills[i] = buttons[i].GetComponent<UnityEngine.UI.Image>();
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
            int textX = PanelX + (hasPortrait ? 64 : 10);
            PixelUi.Place(speaker.rectTransform, textX, PanelY + 8, PanelX + PanelW - 8 - textX, 13);
            PixelUi.Place(title.rectTransform, textX, PanelY + 22, PanelX + PanelW - 8 - textX, 26);

            speaker.Text = speakerText ?? "";
            title.Text = titleText ?? "";
            body.Text = bodyText ?? "";

            int bottom = PanelY + PanelH - 8;
            for (int i = 0; i < MaxOptions; i++)
            {
                bool used = i < current.Length;
                buttons[i].gameObject.SetActive(used);
                if (!used) continue;

                Option option = current[i];
                int y = bottom - (current.Length - i) * OptionH;
                PixelUi.Place((RectTransform)buttons[i].transform, PanelX + 10, y, PanelW - 20, OptionH - 2);
                labels[i].Text = option.Enabled || string.IsNullOrEmpty(option.Hint) ? option.Text : $"{option.Text}  ({option.Hint})";
                labels[i].color = option.Enabled ? Theme.Night : Theme.Muted;
                fills[i].color = option.Color ?? Theme.Ink;
                buttons[i].interactable = option.Enabled;
            }
        }

        public void Hide() => root.SetActive(false);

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
