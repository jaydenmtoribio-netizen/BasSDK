#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

/// <summary>
/// Non-destructive CI helpers for Trollhunters. Generated objects are visual starter
/// prefabs only; they are not ThunderRoad-ready items or skinned armor.
/// </summary>
public static class TrollhuntersCiAutomation
{
    private const string Root = "Assets/Trollhunters";
    private const string Models = Root + "/Models";
    private const string Prefabs = Root + "/Automation/GeneratedPrefabs";
    private const string AddressablesGroupName = "TrollhuntersAndroid";
    private const string AddressablesBuildPathVariable = "DefaultBuildPath";
    private const string AddressablesLoadPathVariable = "ModLoadPath";
    private const string AddressablesOutputFolderName = "Trollhunters";

    private static readonly string[] ModelNames =
    {
        "DaylightArmor", "EclipseArmor",
        "AmuletOfDaylight", "AmuletOfEclipse",
        "SwordOfDaylight", "SwordOfEclipse",
        "DaylightDagger", "EclipseDagger"
    };

    [MenuItem("Tools/Trollhunters/Validate, Generate Prefabs, Build Android Addressables")]
    public static void RunFromMenu() { RunCi(); }

    // Invoke in Unity batch mode with -executeMethod TrollhuntersCiAutomation.RunCi
    public static void RunCi()
    {
        ValidateAssets();
        GenerateVisualPrefabs();
        BuildAndroidAddressables();
        Debug.Log("Trollhunters CI automation completed. Prefabs are visual starters only; test SDK gameplay and Quest compatibility separately.");
    }

    public static void ValidateAssets()
    {
        if (!AssetDatabase.IsValidFolder(Root))
            throw new InvalidOperationException("Missing project folder: " + Root);

        var errors = new List<string>();
        foreach (string modelName in ModelNames) ValidateObj(Models + "/" + modelName + ".obj", errors);
        ValidatePng(Root + "/textures/Arcane_Atlas.png", errors);

        if (errors.Count > 0)
            throw new InvalidOperationException("Trollhunters asset validation failed:\n - " + string.Join("\n - ", errors.ToArray()));

        Debug.Log("Trollhunters source asset validation passed for " + ModelNames.Length + " OBJ files and Arcane_Atlas.png.");
    }

    private static void ValidateObj(string assetPath, List<string> errors)
    {
        string fullPath = Path.GetFullPath(assetPath);
        if (!File.Exists(fullPath)) { errors.Add("Missing model: " + assetPath); return; }
        string text = File.ReadAllText(fullPath);
        if (text.StartsWith("version https://git-lfs.github.com/spec/v1", StringComparison.Ordinal))
        {
            errors.Add("Git LFS pointer checked out instead of model data: " + assetPath + " (ensure Actions fetches LFS objects)");
            return;
        }
        bool vertices = false, faces = false;
        foreach (string line in text.Split('\n'))
        {
            string trimmed = line.TrimStart();
            if (trimmed.StartsWith("v ", StringComparison.Ordinal)) vertices = true;
            if (trimmed.StartsWith("f ", StringComparison.Ordinal)) faces = true;
            if (vertices && faces) break;
        }
        if (!vertices || !faces) errors.Add("OBJ must contain vertex and face records (geometry appears absent/incomplete): " + assetPath);
    }

    private static void ValidatePng(string assetPath, List<string> errors)
    {
        string fullPath = Path.GetFullPath(assetPath);
        if (!File.Exists(fullPath)) { errors.Add("Missing texture: " + assetPath); return; }
        byte[] bytes = File.ReadAllBytes(fullPath);
        byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        if (bytes.Length < 24 || !signature.SequenceEqual(bytes.Take(8)))
        {
            errors.Add("Texture is not a valid PNG or is still an LFS pointer: " + assetPath);
            return;
        }
        int width = ReadBigEndianInt(bytes, 16), height = ReadBigEndianInt(bytes, 20);
        if (width <= 0 || height <= 0) errors.Add("PNG has invalid dimensions: " + assetPath);
    }

    private static int ReadBigEndianInt(byte[] bytes, int offset)
    {
        return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
    }

    public static void GenerateVisualPrefabs()
    {
        EnsureFolder(Root + "/Automation");
        EnsureFolder(Prefabs);
        foreach (string modelName in ModelNames)
        {
            string modelPath = Models + "/" + modelName + ".obj";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) throw new InvalidOperationException("Unity could not import model as a prefab source: " + modelPath);

            string prefabPath = Prefabs + "/" + modelName + "_VisualStarter.prefab";
            GameObject root = new GameObject(modelName + "_VisualStarter");
            try
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
                if (instance == null) instance = UnityEngine.Object.Instantiate(model);
                instance.name = "VisualMesh";
                instance.transform.SetParent(root.transform, false);
                bool saveSucceeded;
GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(
    root, prefabPath, out saveSucceeded);

if (!saveSucceeded || savedPrefab == null)
{
    throw new System.InvalidOperationException(
        "Failed to save generated prefab: " + prefabPath);
}

            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated/updated visual-only starter prefabs in " + Prefabs);
    }

    public static void BuildAndroidAddressables()
    {
        if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            throw new InvalidOperationException("Could not switch active Unity build target to Android. Install Android Build Support.");

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
            throw new InvalidOperationException("Addressables settings are missing. Open Addressables Groups in Unity once to initialize project settings.");

        ThunderRoad.AssetBundleBuilder.exportFolderName = AddressablesOutputFolderName;
        settings.profileSettings.SetValue(
            settings.activeProfileId,
            AddressablesLoadPathVariable,
            "{ThunderRoad.FileManager.aaModPath}/" + AddressablesOutputFolderName);
        settings.OverridePlayerVersion = AddressablesOutputFolderName;
        settings.ShaderBundleNaming = ShaderBundleNaming.Custom;
        settings.ShaderBundleCustomNaming = AddressablesOutputFolderName;
        settings.BuildRemoteCatalog = true;

        AddressableAssetGroup group = settings.FindGroup(AddressablesGroupName);
        if (group == null)
            group = settings.CreateGroup(AddressablesGroupName, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
        BundledAssetGroupSchema schema = group.GetSchema<BundledAssetGroupSchema>();
        if (schema == null) schema = group.AddSchema<BundledAssetGroupSchema>();
        if (!schema.BuildPath.SetVariableByName(settings, AddressablesBuildPathVariable))
            throw new InvalidOperationException("Addressables profile is missing build path variable: " + AddressablesBuildPathVariable);
        if (!schema.LoadPath.SetVariableByName(settings, AddressablesLoadPathVariable))
            throw new InvalidOperationException("Addressables profile is missing load path variable: " + AddressablesLoadPathVariable);
        string buildPath = schema.BuildPath.GetValue(settings);
        string loadPath = schema.LoadPath.GetValue(settings);
        if (string.IsNullOrWhiteSpace(buildPath) || string.IsNullOrWhiteSpace(loadPath))
            throw new InvalidOperationException("Android Addressables build or load path resolved to an empty value.");
        schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;

        foreach (string modelName in ModelNames)
        {
            string prefabPath = Prefabs + "/" + modelName + "_VisualStarter.prefab";
            string guid = AssetDatabase.AssetPathToGUID(prefabPath);
            if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Generated prefab has no asset GUID: " + prefabPath);
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
            entry.address = modelName;
            entry.SetLabel("trollhunters", true, true, false);
        }
        settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, null, true, true);
        AssetDatabase.SaveAssets();

        AddressablesPlayerBuildResult result;
        AddressableAssetSettings.BuildPlayerContent(out result);
        if (result == null || !string.IsNullOrEmpty(result.Error))
            throw new InvalidOperationException("Android Addressables build failed: " + (result == null ? "No build result returned" : result.Error));
        Debug.Log("Android Addressables build succeeded. Build path: " + buildPath + "; load path: " + loadPath);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
