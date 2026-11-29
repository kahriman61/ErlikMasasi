using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ErlikMasasi.Game.Pixel
{
    /// <summary>
    /// 480x270 sanal piksellik sahne. Ekrana tam sayı ölçekle büyür (pikseller eşit kalır), kalan alan siyah.
    /// </summary>
    public sealed class PixelStage : MonoBehaviour
    {
        public const int ViewW = 480;
        public const int ViewH = 270;

        private UnityEngine.UI.CanvasScaler scaler;
        private Vector2Int lastScreen;

        public RectTransform Root { get; private set; }
        public int Scale { get; private set; } = 1;

        public static PixelStage Create(Transform parent)
        {
            var canvasGo = new GameObject("PixelCanvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            var stage = canvasGo.AddComponent<PixelStage>();
            stage.scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            stage.scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;

            var rootGo = new GameObject("Stage", typeof(RectTransform));
            stage.Root = (RectTransform)rootGo.transform;
            stage.Root.SetParent(canvasGo.transform, false);
            stage.Root.anchorMin = stage.Root.anchorMax = stage.Root.pivot = new Vector2(0.5f, 0.5f);
            stage.Root.sizeDelta = new Vector2(ViewW, ViewH);

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(parent, false);
                es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            // Telefonda pil için 60 kare yeter (varsayılan 30 animasyonları kesik gösterir).
            if (IsTouchDevice) Application.targetFrameRate = 60;

            stage.ApplyScale();
            return stage;
        }

        private Rect lastSafeArea;

        private void Update()
        {
            if (Screen.width != lastScreen.x || Screen.height != lastScreen.y || Screen.safeArea != lastSafeArea) ApplyScale();
        }

        /// <summary>
        /// Sahne, ekranın güvenli alanına sığdırılır (iPhone'da çentik ve ev çubuğu kesmesin) ve o alanın ortasına konur.
        /// </summary>
        private void ApplyScale()
        {
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            lastSafeArea = Screen.safeArea;
            Rect safe = lastSafeArea.width > 0 && lastSafeArea.height > 0 ? lastSafeArea : new Rect(0, 0, Screen.width, Screen.height);

            float fit = Mathf.Min(safe.width / ViewW, safe.height / ViewH);
            // Tam sayı ölçek siyah boşluğu çeyrekten fazla büyütürse ekranı doldur (Point filtre keskin kalır).
            Scale = Mathf.Max(1, Mathf.FloorToInt(fit));
            bool wasteful = fit < 1f || Scale / fit < 0.8f;
            scaler.scaleFactor = wasteful ? fit : Scale;

            // Güvenli alanın merkezi ekran merkezinden kaymışsa sahneyi oraya taşı (kanvas birimiyle).
            Vector2 offset = safe.center - new Vector2(Screen.width / 2f, Screen.height / 2f);
            Root.anchoredPosition = offset / scaler.scaleFactor;
            baseOffset = Root.anchoredPosition;
        }

        private Vector2 baseOffset;

        /// <summary>Sahnenin güvenli alana göre dinlenme konumu (sarsıntı efektleri buna göre sapar).</summary>
        public Vector2 BaseOffset => baseOffset;

        /// <summary>Dokunmatik cihaz mı (telefon/tablet): fareyle "üstüne gelme" yok, klavye yok.</summary>
        public static bool IsTouchDevice => Application.isMobilePlatform;
    }
}
