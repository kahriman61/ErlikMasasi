using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace ErlikMasasi.Game.UI
{
    /// <summary>Tek bir zar: noktalar, seçili/karanlık/yanık durumları ve küçük animasyonlar.</summary>
    public sealed class DieView : MonoBehaviour
    {
        // Noktaların 3x3 ızgaradaki yerleri: sol-üst, sağ-üst, sol-orta, orta, sağ-orta, sol-alt, sağ-alt.
        private static readonly Vector2[] PipSlots =
        {
            new Vector2(-1, 1), new Vector2(1, 1), new Vector2(-1, 0), new Vector2(0, 0), new Vector2(1, 0), new Vector2(-1, -1), new Vector2(1, -1),
        };

        private static readonly int[][] PipsForValue =
        {
            new int[0],
            new[] { 3 },
            new[] { 0, 6 },
            new[] { 0, 3, 6 },
            new[] { 0, 1, 5, 6 },
            new[] { 0, 1, 3, 5, 6 },
            new[] { 0, 1, 2, 4, 5, 6 },
        };

        private UnityEngine.UI.Image face;
        private UnityEngine.UI.Button button;
        private RectTransform body;
        private UnityEngine.UI.Image[] pips;
        private TextMeshProUGUI hiddenMark;
        private bool selected;
        private bool dark;
        private bool burned;

        public int Value { get; private set; }
        public int Index { get; private set; }

        public static DieView Create(Transform parent, int index, float size, Action<int> onClick)
        {
            RectTransform root = UiFactory.Rect($"Die{index + 1}", parent);
            root.sizeDelta = new Vector2(size, size);
            var view = root.gameObject.AddComponent<DieView>();
            view.Build(index, size, onClick);
            return view;
        }

        private void Build(int index, float size, Action<int> onClick)
        {
            Index = index;

            UnityEngine.UI.Image shadow = UiFactory.Panel("Shadow", transform, Color.black.WithAlpha(0.45f));
            shadow.rectTransform.Stretch(-4, 4, 10, -14);

            face = UiFactory.Panel("Face", transform, Theme.DieFace, raycast: onClick != null);
            body = face.rectTransform;
            body.Stretch();

            if (onClick != null)
            {
                button = face.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = face;
                button.transition = UnityEngine.UI.Selectable.Transition.None;
                button.onClick.AddListener(() => onClick(Index));
            }

            float spacing = size * 0.27f;
            float pipSize = size * 0.17f;
            pips = new UnityEngine.UI.Image[PipSlots.Length];
            for (int i = 0; i < PipSlots.Length; i++)
            {
                RectTransform pipRect = UiFactory.Rect($"Pip{i}", body);
                pipRect.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(pipSize, pipSize));
                pipRect.pivot = new Vector2(0.5f, 0.5f);
                pipRect.anchoredPosition = PipSlots[i] * spacing;
                var pip = pipRect.gameObject.AddComponent<UnityEngine.UI.Image>();
                pip.sprite = UiFactory.Circle;
                pip.color = Theme.DiePip;
                pip.raycastTarget = false;
                pips[i] = pip;
            }

            hiddenMark = UiFactory.Label("Hidden", body, "?", size * 0.55f, Theme.Muted, TextAlignmentOptions.Center, FontStyles.Bold);
            hiddenMark.rectTransform.Stretch();
            hiddenMark.gameObject.SetActive(false);
        }

        public void Show(int value, bool isDark = false, bool isBurned = false)
        {
            gameObject.SetActive(true);
            Value = value;
            dark = isDark;
            burned = isBurned;
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        public void SetSelected(bool value)
        {
            selected = value;
            Refresh();
        }

        public void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value;
            if (face != null) face.raycastTarget = value && button != null;
        }

        private void Refresh()
        {
            bool showPips = !dark;
            int[] active = PipsForValue[Mathf.Clamp(Value, 0, 6)];
            for (int i = 0; i < pips.Length; i++) pips[i].enabled = showPips && Array.IndexOf(active, i) >= 0;

            hiddenMark.gameObject.SetActive(dark);
            face.color = dark ? Theme.DieFaceDark : selected ? Theme.DieFaceSelected : burned ? Theme.DieFace * 0.62f + Theme.Accent * 0.38f : Theme.DieFace;
            body.anchoredPosition = selected ? new Vector2(0, 18) : Vector2.zero;
        }

        /// <summary>Atış animasyonu: rastgele yüzler, sonra gerçek değere oturma.</summary>
        public IEnumerator RollTo(int value, bool isDark, bool isBurned, float duration, float delay)
        {
            gameObject.SetActive(true);
            selected = false;
            dark = false;
            burned = false;

            if (delay > 0) yield return new WaitForSeconds(delay);

            float t = 0;
            float nextFace = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                if (t >= nextFace)
                {
                    Value = UnityEngine.Random.Range(1, 7);
                    Refresh();
                    nextFace = t + 0.06f;
                }
                body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 40f) * 14f * (1 - t / duration));
                yield return null;
            }

            body.localRotation = Quaternion.identity;
            Show(value, isDark, isBurned);
            yield return Pop(1.18f, 0.16f);
        }

        public IEnumerator Pop(float scale = 1.15f, float duration = 0.14f)
        {
            float t = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
                transform.localScale = Vector3.one * Mathf.Lerp(1f, scale, k);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }
}
