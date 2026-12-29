using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ahoy.EditorTools
{
    /// <summary>Ahoy > Build Windows. The result goes in Builds/Windows beside Assets.</summary>
    static class BuildGame
    {
        [MenuItem("Ahoy/Build Windows", priority = 20)]
        static void Windows()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ahoy: stop playing before building."); return; }
            ProjectSetup.Ensure();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            { Debug.LogError("Ahoy: Windows build support is not installed. Add it in Unity Hub > Installs > Add modules."); return; }
            // Mono comes with every Windows editor; IL2CPP needs a module and Visual Studio.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath }, locationPathName = "Builds/Windows/Ahoy.exe",
                target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone
            });
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Ahoy: built in " + Path.GetFullPath("Builds/Windows"));
                EditorUtility.RevealInFinder("Builds/Windows/Ahoy.exe");
            }
            else Debug.LogError("Ahoy: build " + report.summary.result + " with " + report.summary.totalErrors + " errors. See the messages above.");
        }
    }
}
