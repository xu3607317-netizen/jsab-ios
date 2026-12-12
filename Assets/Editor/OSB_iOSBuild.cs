#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// iOS（iPad）打包辅助：一键把工程配置成 iPad 横屏、IL2CPP + Metal，然后导出 Xcode 工程。
/// 菜单位置：OSB ▸ iOS ▸ ...
/// </summary>
public static class OSB_iOSBuild
{
    const string BundleId = "com.gamesharp.openshapesandbeats";
    const string OutputDir = "Builds/iOS";

    [MenuItem("OSB/iOS/① 一键配置 + 切换平台")]
    public static void Configure()
    {
        ApplyPlayerSettings();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
        }

        Debug.Log("[OSB-iOS] 配置完成：Bundle ID = " + BundleId + "；目标设备 = iPad；横屏；IL2CPP + Metal。");
    }

    [MenuItem("OSB/iOS/② 构建 Xcode 工程")]
    public static void Build()
    {
        ApplyPlayerSettings();

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("OSB iOS", "Build Settings 里没有启用任何场景。", "好");
            return;
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputDir,
            target = BuildTarget.iOS,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            EditorUtility.RevealInFinder(OutputDir);
            Debug.Log("[OSB-iOS] 构建成功：" + OutputDir + "（用 Xcode 打开里面的 Unity-iPhone.xcodeproj 签名后安装）");
        }
        else
        {
            Debug.LogError("[OSB-iOS] 构建失败：" + report.summary.result);
        }
    }

    static void ApplyPlayerSettings()
    {
        PlayerSettings.companyName = "GameSharp";
        PlayerSettings.productName = "Open Shapes & Beats";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, BundleId);

        // 触屏 + 横屏
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // iPad 专属
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPadOnly;
        PlayerSettings.iOS.targetOSVersionString = "13.0";
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.hideHomeButton = true;
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        PlayerSettings.iOS.appleDeveloperTeamID = ""; // 改成你自己的 Apple Team ID

        // 运行后端
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.iOS, ApiCompatibilityLevel.NET_Standard);
        PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.iOS, Il2CppCompilerConfiguration.Release);

        // Metal
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });

        AssetDatabase.SaveAssets();
    }
}
#endif
