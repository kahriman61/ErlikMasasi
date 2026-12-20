using System.Collections;
using System.IO;
using System.Reflection;
using ErlikMasasi.Game.Pixel;
using ErlikMasasi.Game.Run;
using ErlikMasasi.Game.UI;
using ErlikMasasi.Map;
using ErlikMasasi.Run;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ErlikMasasi.Tests
{
    /// <summary>
    /// iPhone 15 (yatay 2556x1179, çentik ve ev çubuğu güvenli alanıyla) ekranlarının görüntüsünü Builds/Screenshots'a yazar.
    /// Yazıların telefonda okunup okunmadığını Mac'siz denetlemek için: unity test . --mode PlayMode
    /// </summary>
    public sealed class IphoneScreenshotTests
    {
        private const int W = 2556;
        private const int H = 1179;

        // iOS yatay: solda ve sağda 59 pt, altta 21 pt güvenli alan payı (3x).
        private static readonly Rect Safe = new Rect(177, 63, W - 354, H - 63);

        private Camera cam;
        private RenderTexture rt;
        private string outDir;

        [UnityTest]
        public IEnumerator Iphone15Screens()
        {
            PixelStage.ScreenOverride = new Vector2Int(W, H);
            PixelStage.SafeAreaOverride = Safe;
            outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Screenshots"));
            Directory.CreateDirectory(outDir);

            SceneManager.LoadScene("Masa");
            yield return null;
            yield return null;

            var runner = Object.FindAnyObjectByType<RunController>();
            Assert.NotNull(runner, "Masa sahnesinde RunController yok");
            PixelStage stage = Object.FindAnyObjectByType<PixelStage>();
            Assert.AreEqual(4, stage.Scale, "iPhone 15'te sahne 4x olmalı");
            AttachCamera(stage);

            yield return Shot("01_kopru");
            runner.Modal.HandleKey(1);
            yield return Shot("02_harita");

            runner.Modal.Show("Tamga Tezgâhı", "Tezgâh",
                "Tezgâhtaki yaşlı kam kemik zarlarını ve tamgalarını sermiş. İyeler de burada, bir sahip arıyor.\n\nKut: 0   Joker slotu: 0/2",
                new[]
                {
                    new ModalView.Option("Zarlara bak (3)", null),
                    new ModalView.Option("İyelere ve tamgalara bak (2)", null, color: Theme.Teal),
                    new ModalView.Option("Ateşin başında dinlen (+1 can)", null, false, "canın dolu", Theme.Gold),
                    new ModalView.Option("Tezgâhtan ayrıl", null, color: Theme.Muted),
                });
            yield return Shot("03_tezgah");

            runner.Modal.Show("Erlik Han", "Bir can gitti", "Erlik canlarından birini aldı. Kalan canın: 2.",
                new[] { new ModalView.Option("Devam", null), new ModalView.Option("Saçı ver", null, color: Theme.Accent) }, "erlik", Theme.Blood);
            yield return Shot("04_can");
            runner.Modal.Hide();

            MethodInfo playTable = typeof(RunController).GetMethod("PlayTable", BindingFlags.Instance | BindingFlags.NonPublic);
            playTable.Invoke(runner, new object[] { Encounters.Table(runner.State, MapNodeType.Masa) });
            yield return Wait(1f);
            yield return Shot("05_masa");

            runner.Masa.OnRollPressed();
            float until = Time.realtimeSinceStartup + 6f;
            while (runner.Masa.Busy && Time.realtimeSinceStartup < until) yield return null;
            yield return Wait(0.5f);
            yield return Shot("06_masa_atis");

            PixelStage.ScreenOverride = null;
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        private void AttachCamera(PixelStage stage)
        {
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            cam = new GameObject("ScreenshotCamera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.targetTexture = rt;
            var canvas = stage.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
        }

        private IEnumerator Shot(string name)
        {
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
