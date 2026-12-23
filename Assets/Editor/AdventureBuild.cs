using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AdventureBuild
{
    // All packages enter through SDK login. The Mac define only enables keyboard navigation.
    public static void BuildMac()
    {
        string path = Environment.GetEnvironmentVariable("ADVENTURE_OUTPUT");
        if (string.IsNullOrEmpty(path)) throw new ArgumentException("Set ADVENTURE_OUTPUT to an .app path");
        BuildMacPlayer(path, new [] { "COMBO_ADVENTURE_MAC" });
    }

    internal static void BuildMacPlayer(string path, string[] defines)
    {
        var target=BuildTargetGroup.Standalone;
        var backend=PlayerSettings.GetScriptingBackend(target);
        var stripping=PlayerSettings.GetManagedStrippingLevel(target);
        var product=PlayerSettings.productName;
        var mode=PlayerSettings.fullScreenMode;
        int width=PlayerSettings.defaultScreenWidth, height=PlayerSettings.defaultScreenHeight;
        bool resize=PlayerSettings.resizableWindow;
        string id=PlayerSettings.GetApplicationIdentifier(target);
        try
        {
            // Mono resolves protocol handlers from machine.config by name. Stripping
            // FtpWebRequestCreator breaks WebRequest.Create even for HTTPS login.
            Debug.Log("[Demo] Building Mac player with Mono managed stripping disabled");
            PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(target,ManagedStrippingLevel.Disabled);
            PlayerSettings.productName="Combo Adventure";
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=1280;
            PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.SetApplicationIdentifier(target,"com.seayoo.combo.adventure.preview");
            var options = new BuildPlayerOptions
            {
                scenes=new[] {"Assets/Scenes/Login.unity","Assets/Scenes/Game.unity"},
                target=BuildTarget.StandaloneOSX,
                locationPathName=path,
                extraScriptingDefines=defines
            };
            var report=BuildPipeline.BuildPlayer(options);
            if(report.summary.result!=BuildResult.Succeeded)
                throw new Exception("Adventure build failed: "+report.summary.result);
            Debug.Log("[Demo] Built Adventure Mac player");
        }
        finally
        {
            PlayerSettings.SetManagedStrippingLevel(target,stripping);
            PlayerSettings.SetScriptingBackend(target,backend);
            PlayerSettings.SetApplicationIdentifier(target,id);
            PlayerSettings.productName=product;
            PlayerSettings.resizableWindow=resize;
            PlayerSettings.fullScreenMode=mode;
            PlayerSettings.defaultScreenWidth=width;
            PlayerSettings.defaultScreenHeight=height;
        }
    }
}
