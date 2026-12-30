// ====================================================================================================
// NE YAPAR     : Windows için exe üretir.
// ALGORİTMA    : Algoritma yok, editör aracı.
// NASIL ÇALIŞIR: World sahnesini derler.
// NEREDE KULLANILIR: Unity menüsü: Iron Caravan.
// ====================================================================================================
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IronCaravan.EditorTools
{
    // Menü: Iron Caravan > Windows Build. Komut satırı:
    // Unity -batchmode -executeMethod IronCaravan.EditorTools.OyunDerleme.BuildWindows -quit -buildOut <klasör>
    public static class OyunDerleme
    {
        const string DefaultOut = "Builds/Windows";
        const string DevOut = "Builds/WindowsDev";

        // Windows exe'sini üretir
        [MenuItem("Iron Caravan/Windows Build")]
        public static void BuildWindows()
        {
            Build(Arg("-buildOut") ?? DefaultOut, "IronCaravan.exe");
        }

        // Dev exe'sini üretir: dev menüsü ve savaş modu açık (IRON_DEV)
        [MenuItem("Iron Caravan/Windows Build (Dev)")]
        public static void BuildWindowsDev()
        {
            Build(Arg("-buildOut") ?? DevOut, "IronCaravanDev.exe", "IRON_DEV");
        }

        // Ortak derleme adımı; defines sadece bu derlemede geçerli kod anahtarlarıdır
        static void Build(string dir, string exe, params string[] defines)
        {
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/World.unity" },
                locationPathName = System.IO.Path.Combine(dir, exe),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
                extraScriptingDefines = defines,
            });

            var s = report.summary;
            Debug.Log($"[IronCaravan] Build {s.result}: {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} hata -> {dir}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        // Komut satırından bir değer okur
        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
