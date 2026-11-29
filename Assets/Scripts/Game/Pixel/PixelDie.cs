using System;
using System.Collections;
using ErlikMasasi.Game.UI;
using ErlikMasasi.Zar;
using UnityEngine;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>Masadaki tek zar: kaplamalı sprite, seçim (kalkma + turkuaz taban), karanlık ve yanık durumları, yuvarlanma.</summary>
    public sealed class PixelDie : MonoBehaviour
    {
        private const int Lift = 5;

        private RectTransform body;
        private UnityEngine.UI.Image image;
        private UnityEngine.UI.Image shadow;
        private UnityEngine.UI.Image underline;
        private UnityEngine.UI.Button button;
        private PixelText mark;
        private DieDef def;
        private bool selected;
        private bool dark;
        private bool burned;

        public int Index { get; private set; }
        public int Value { get; private set; }

        public static PixelDie Create(Transform parent, int index, int x, int y, Action<int> onClick)
        {
            RectTransform root = PixelUi.Node(parent, "Die" + (index + 1), x, y, PixelArt.DieSize, PixelArt.DieSize + Lift);
            var die = root.gameObject.AddComponent<PixelDie>();
            die.Build(index, onClick);
            return die;
        }

        private void Build(int index, Action<int> onClick)
        {
            Index = index;
            shadow = PixelUi.Image(transform, "Shadow", PixelArt.Pixel, 3, PixelArt.DieSize + 1, PixelArt.DieSize - 6, 3, Theme.Night.WithAlpha(0.6f));
            underline = PixelUi.Image(transform, "Selected", PixelArt.Pixel, 4, PixelArt.DieSize + 3, PixelArt.DieSize - 8, 2, Theme.Teal);
            image = PixelUi.Image(transform, "Face", null, 0, Lift, PixelArt.DieSize, PixelArt.DieSize);
            body = image.rectTransform;
            mark = PixelUi.Label(body, "Mark", "?", 0, 10, PixelArt.DieSize, 13, Theme.Ink, Align.Center);
            mark.gameObject.SetActive(false);

            if (onClick != null)
            {
                image.raycastTarget = true;
                button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.transition = UnityEngine.UI.Selectable.Transition.None;
                button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                button.onClick.AddListener(() => onClick(Index));
            }
            Hide();
        }

        public void Show(DieDef die, int value, bool isDark = false, bool isBurned = false, bool isSelected = false)
        {
            gameObject.SetActive(true);
            def = die;
            Value = value;
            dark = isDark;
            burned = isBurned;
            selected = isSelected;
            Refresh(PixelArt.Die(def, Mathf.Clamp(value, 0, 6)));
        }

        public void Hide() => gameObject.SetActive(false);

        public void SetSelected(bool value)
        {
            selected = value;
            if (def != null) Refresh(PixelArt.Die(def, Mathf.Clamp(Value, 0, 6)));
        }

        public void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value;
            image.raycastTarget = value && button != null;
        }

        private void Refresh(Sprite sprite)
        {
            image.sprite = sprite;
            image.color = dark ? new Color(0.16f, 0.13f, 0.13f) : burned ? new Color(1f, 0.55f, 0.5f) : Color.white;
            mark.gameObject.SetActive(dark);
            underline.enabled = selected;
            body.anchoredPosition = new Vector2(0, selected ? 0 : -Lift);
            shadow.enabled = true;
        }

        /// <summary>Atış: yuvarlanma kareleri ve küçük zıplama, sonra gerçek yüze oturma.</summary>
        public IEnumerator Tumble(DieDef die, int value, bool isDark, bool isBurned, float duration, float delay)
        {
            def = die;
            selected = false;
            dark = false;
            burned = false;
            gameObject.SetActive(true);
            image.enabled = false;
            shadow.enabled = false;
            underline.enabled = false;
            mark.gameObject.SetActive(false);
            if (delay > 0) yield return new WaitForSeconds(delay);

            image.enabled = true;
            image.color = Color.white;
            int skin = PixelArt.SkinOf(die);
            float t = 0;
            int frame = 0;
            float nextFrame = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                if (t >= nextFrame)
                {
                    image.sprite = PixelArt.Die(skin, PixelArt.FirstTumbleFrame + frame % PixelArt.TumbleFrames);
                    frame++;
                    nextFrame = t + 0.055f;
                }
                float k = t / duration;
                int hop = Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2.5f)) * 10f * (1 - k));
                body.anchoredPosition = new Vector2(Mathf.RoundToInt((1 - k) * -6), -Lift + hop);
                yield return null;
            }

            Sfx.Play(Sfx.Clack, 0.55f);
            Show(die, value, isDark, isBurned);
        }

        public IEnumerator Pop()
        {
            body.anchoredPosition += new Vector2(0, 2);
            yield return new WaitForSeconds(0.06f);
            if (def != null) Refresh(image.sprite);
        }
    }
}
