#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Run from Tools > Trollhunters > Build Starter Prefabs in a Unity project.
// This creates *visual blockout prefabs*, NOT finished ThunderRoad items.
public static class TrollhuntersStarterPrefabs
{
    [MenuItem("Tools/Trollhunters/Build Starter Prefabs")]
    public static void Build()
    {
        const string folder = "Assets/Trollhunters";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Trollhunters");
        if (!AssetDatabase.IsValidFolder(folder + "/Prefabs")) AssetDatabase.CreateFolder(folder, "Prefabs");
        string[] names = { "SwordOfDaylight", "SwordOfEclipse", "AmuletOfDaylight", "DecimaarBlade", "AngorRotBlade", "DaylightArmor", "EclipseArmor" };
        foreach (string name in names)
        {
            string modelPath = folder + "/Models/" + name + ".obj";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) { Debug.LogWarning("Missing model: " + modelPath); continue; }
            GameObject root = new GameObject(name + "_Starter");
            GameObject mesh = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (mesh == null) mesh = Object.Instantiate(model);
            mesh.name = "VisualMesh"; mesh.transform.SetParent(root.transform, false);
            // Only static visual blockouts for armor. Rig and skin them to Manikin before use.
            if (!name.EndsWith("Armor"))
            {
                Rigidbody rb = root.AddComponent<Rigidbody>(); rb.mass = name == "DecimaarBlade" ? 3.2f : 1.2f;
                BoxCollider box = root.AddComponent<BoxCollider>();
                Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 0.1f);
                bool found = false;
                foreach (Renderer r in mesh.GetComponentsInChildren<Renderer>())
                {
                    if (!found) { bounds = r.bounds; found = true; } else bounds.Encapsulate(r.bounds);
                }
                if (found) { box.center = root.transform.InverseTransformPoint(bounds.center); box.size = bounds.size; }
                new GameObject("HandlePoint_TODO").transform.SetParent(root.transform, false);
                new GameObject("SpawnPoint_TODO").transform.SetParent(root.transform, false);
                new GameObject("ParryPoint_TODO").transform.SetParent(root.transform, false);
            }
            PrefabUtility.SaveAsPrefabAsset(root, folder + "/Prefabs/" + name + "_Starter.prefab");
            Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("Trollhunters visual starter prefabs generated. Add SDK Item/Manikin components, handles, damagers, colliders and Android Addressables before exporting.");
    }
}
#endif
