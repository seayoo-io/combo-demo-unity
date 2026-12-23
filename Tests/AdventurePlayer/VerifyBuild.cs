// Editor-only helper for an isolated verification copy.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

public static class VerifyBuild
{
    public static void Run()
    {
        Players();
        Compile();
    }

    public static void Players()
    {
        string folder=Environment.GetEnvironmentVariable("ADVENTURE_CHECK_DIR");
        Directory.CreateDirectory(folder);
        AdventureBuild.BuildMacPlayer(Path.Combine(folder,"Combo Adventure.app"),
            new [] { "COMBO_ADVENTURE_MAC", "ADVENTURE_SMOKE" });
        Debug.Log("ADVENTURE_TEST_BUILD_OK");
        AdventureBuild.BuildMac();
        Debug.Log("ADVENTURE_RELEASE_BUILD_OK");
    }

    public static void Compile()
    {
        foreach (var target in new[] { BuildTarget.Android, BuildTarget.iOS, BuildTarget.WebGL, BuildTarget.StandaloneWindows64 })
        {
            // The Windows support module installed on Mac ships only Mono reference assemblies.
            bool windowsMono=target==BuildTarget.StandaloneWindows64 && Application.platform==RuntimePlatform.OSXEditor;
            var backend=PlayerSettings.GetScriptingBackend(BuildTargetGroup.Standalone);
            string path=Path.Combine("Temp","AdventureScripts",target.ToString());
            Directory.CreateDirectory(path);
            var settings=new ScriptCompilationSettings { group=BuildPipeline.GetBuildTargetGroup(target), target=target };
            try
            {
                if(windowsMono) PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
                var result=PlayerBuildInterface.CompilePlayerScripts(settings,path);
                bool compiled=result.assemblies!=null && result.assemblies.Any(a=>Path.GetFileName(a)=="Assembly-CSharp.dll");
                Debug.Log($"ADVENTURE_COMPILE {target} {compiled}");
            }
            catch(Exception e) { Debug.LogError($"ADVENTURE_COMPILE {target} {e.Message}"); }
            finally
            {
                if(windowsMono) PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,backend);
            }
        }
    }
}
