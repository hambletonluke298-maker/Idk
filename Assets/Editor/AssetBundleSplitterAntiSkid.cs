using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class AssetBundleSplitterAntiSkid : EditorWindow
{
    private static string assetBundleFolder = "Assets/AssetBundles/";
    private static string buildOutputFolder = "Builds/Android";
    
    // Key names for EditorPrefs
    private static string versionNameKey = "VerN";
    private static string versionCodeKey = "VerCK";
    private static string apkNameKey = "VerApkName";
    private static string keystorePasswordKey = "3432423423";
    private static string keyAliasKey = "234234234";
    private static string keyAliasPasswordKey = "234234";
    private static string includeChunkBasedCompressionKey = "2342324342";

    private static List<string> scenePaths = new List<string>();
    private static bool includeChunkBasedCompression = true;

    // APK settings
    private static string versionName = "PhysicsGame";
    private static int versionCode = 1;
    private static string apkName = "PhysicsGame.apk";

    // Keystore settings
    private static string keystorePassword = "glock1010";
    private static string keyAlias = "glock1010";
    private static string keyAliasPassword = "glock1010";

    [MenuItem("Build/AssetBundle Splitter AntiSkid V3")]
    public static void ShowWindow()
    {
        EditorWindow.GetWindow(typeof(AssetBundleSplitterAntiSkid));
    }

    private void OnEnable()
    {
        LoadSettings();
    }

    private void OnGUI()
    {
        GUILayout.Label("AssetBundle Splitter AntiSkid", EditorStyles.boldLabel);

        // APK version and name fields
        GUILayout.Label("APK Settings", EditorStyles.label);
        versionName = EditorGUILayout.TextField("Version Name", versionName);
        versionCode = EditorGUILayout.IntField("Version Code", versionCode);
        apkName = EditorGUILayout.TextField("APK Name", apkName);

        // Keystore settings
        GUILayout.Label("Keystore Settings", EditorStyles.label);
        keystorePassword = EditorGUILayout.PasswordField("Keystore Password", keystorePassword);
        keyAlias = EditorGUILayout.TextField("Key Alias", keyAlias);
        keyAliasPassword = EditorGUILayout.PasswordField("Alias Password", keyAliasPassword);

        // Scene selection
        GUILayout.Label("Scenes In Build", EditorStyles.label);
        foreach (var scene in EditorBuildSettings.scenes)
        {
            bool isEnabled = scene.enabled;
            bool newEnabled = GUILayout.Toggle(isEnabled, Path.GetFileName(scene.path));
            if (newEnabled != isEnabled)
            {
                scene.enabled = newEnabled;
            }
        }

        // Compression option
        includeChunkBasedCompression = GUILayout.Toggle(includeChunkBasedCompression, "Use Chunk-Based Compression");

        // Build button
        if (GUILayout.Button("Build AssetBundles and APK"))
        {
            FullGameBuild();
        }
    }

    static void FullGameBuild()
    {
        SetVersionInfo();
        BuildAssetBundlesForAndroid();
        BuildPlayerUsingActiveSettings();
        SaveSettings();
    }

    static void SetVersionInfo()
    {
        PlayerSettings.bundleVersion = versionName;
        PlayerSettings.Android.bundleVersionCode = versionCode;

        // Keystore settings
        PlayerSettings.Android.keystorePass = keystorePassword;
        PlayerSettings.Android.keyaliasName = keyAlias;
        PlayerSettings.Android.keyaliasPass = keyAliasPassword;

        Debug.Log($"Setting version to: {versionName} (Code: {versionCode})");
    }

    static void BuildAssetBundlesForAndroid()
    {
        if (!Directory.Exists(assetBundleFolder))
        {
            Directory.CreateDirectory(assetBundleFolder);
        }

        BuildAssetBundleOptions options = includeChunkBasedCompression
            ? BuildAssetBundleOptions.ChunkBasedCompression
            : BuildAssetBundleOptions.None;

        BuildPipeline.BuildAssetBundles(assetBundleFolder, options, BuildTarget.Android);
        Debug.Log("AssetBundles have been created for Android.");
    }

    static void BuildPlayerUsingActiveSettings()
    {
        string[] scenes = GetScenesFromBuildSettings();
        string buildPath = Path.Combine(buildOutputFolder, apkName);
        BuildTarget currentBuildTarget = BuildTarget.Android;
        BuildPipeline.BuildPlayer(scenes, buildPath, currentBuildTarget, BuildOptions.None);
        Debug.Log("Player build done. Output: " + buildPath);
    }

    static string[] GetScenesFromBuildSettings()
    {
        var scenesInBuild = EditorBuildSettings.scenes;
        List<string> enabledScenes = new List<string>();

        foreach (var scene in scenesInBuild)
        {
            if (scene.enabled)
            {
                enabledScenes.Add(scene.path);
            }
        }

        return enabledScenes.ToArray();
    }

    static void SaveSettings()
    {
        // Save settings to EditorPrefs
        EditorPrefs.SetString(versionNameKey, versionName);
        EditorPrefs.SetInt(versionCodeKey, versionCode);
        EditorPrefs.SetString(apkNameKey, apkName);
        EditorPrefs.SetString(keystorePasswordKey, keystorePassword);
        EditorPrefs.SetString(keyAliasKey, keyAlias);
        EditorPrefs.SetString(keyAliasPasswordKey, keyAliasPassword);
        EditorPrefs.SetBool(includeChunkBasedCompressionKey, includeChunkBasedCompression);

        Debug.Log("Settings saved to EditorPrefs");
    }

    static void LoadSettings()
    {
        // Load settings from EditorPrefs if they exist
        if (EditorPrefs.HasKey(versionNameKey))
        {
            versionName = EditorPrefs.GetString(versionNameKey);
            versionCode = EditorPrefs.GetInt(versionCodeKey);
            apkName = EditorPrefs.GetString(apkNameKey);
            keystorePassword = EditorPrefs.GetString(keystorePasswordKey);
            keyAlias = EditorPrefs.GetString(keyAliasKey);
            keyAliasPassword = EditorPrefs.GetString(keyAliasPasswordKey);
            includeChunkBasedCompression = EditorPrefs.GetBool(includeChunkBasedCompressionKey);

            Debug.Log("Settings loaded from EditorPrefs");
        }
        else
        {
            Debug.LogWarning("No settings found in EditorPrefs. Using default values.");
        }
    }
}
