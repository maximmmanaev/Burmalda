using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Burmalda.EditorTools
{
    /// <summary>
    /// Сборка WebGL из командной строки (<c>scripts/build-webgl.sh</c>, issue #326) —
    /// проверка платформы MVP (Яндекс Игры). Лимит платформы (100 МБ) считается по
    /// распакованным файлам, поэтому на время сборки сжатие отключается, после сборки
    /// значение из ProjectSettings возвращается.
    /// </summary>
    public static class WebGLBuild
    {
        public const string OutputPath = "Builds/WebGL";

        public static void Build() => BuildPlayer(false);

        public static void BuildCrazyGames() => BuildPlayer(true);

        private static void BuildPlayer(bool crazyGames)
        {
            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            var originalCompression = PlayerSettings.WebGL.compressionFormat;
            var originalFallback = PlayerSettings.WebGL.decompressionFallback;
            BuildReport report;
            try
            {
                PlayerSettings.WebGL.compressionFormat = crazyGames ? WebGLCompressionFormat.Brotli : WebGLCompressionFormat.Disabled;
                if (crazyGames) PlayerSettings.WebGL.decompressionFallback = true;
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = crazyGames ? "Builds/CrazyGames" : OutputPath,
                    extraScriptingDefines = crazyGames ? new[] { "BURMALDA_CRAZYGAMES_BASIC" } : System.Array.Empty<string>(),
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                });
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = originalCompression;
                PlayerSettings.WebGL.decompressionFallback = originalFallback;
            }

            if (crazyGames && report.summary.result == BuildResult.Succeeded)
            {
                const string page = "Builds/CrazyGames/index.html";
                System.IO.File.WriteAllText(page, System.IO.File.ReadAllText(page).Replace("<html lang=\"ru\">", "<html lang=\"en\">"));
            }

            Debug.Log($"[WebGLBuild] {report.summary.result}, ошибок {report.summary.totalErrors}, предупреждений {report.summary.totalWarnings}");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
