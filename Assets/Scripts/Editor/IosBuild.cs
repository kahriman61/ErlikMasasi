using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ErlikMasasi.EditorTools
{
    /// <summary>
    /// iPhone için Xcode projesi üretir (Builds/iOS). Projeyi .ipa'ya çevirmek Mac'te Xcode ile olur;
    /// bkz. Docs/IPHONE.md. Menü: Erlik > iPhone Xcode projesi üret.
    /// </summary>
    public static class IosBuild
    {
        public const string OutputPath = "Builds/iOS";

        [MenuItem("Erlik/iPhone Xcode projesi üret")]
        public static string Build()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            string result = $"{summary.result}: {summary.totalErrors} hata, {summary.totalWarnings} uyarı, " +
                            $"{summary.totalTime.TotalMinutes:0.0} dk -> {Path.GetFullPath(OutputPath)}";
            Debug.Log("iOS derlemesi " + result);
            return result;
        }
    }
}
