using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
#if POTIONLAB_FUSION
using Fusion;
using PotionLab.Multiplayer;
#endif

// The project can open before the separately distributed Photon SDK is imported.
// These editor commands activate the optional integration and build its one network prefab.
public static class PotionRaceSetup
{
    const string Symbol = "POTIONLAB_FUSION";

    [MenuItem("Potion Lab/Multiplayer/1 - Enable Fusion Integration")]
    static void EnableIntegration()
    {
        bool installed = AppDomain.CurrentDomain.GetAssemblies()
            .Any(assembly => assembly.GetType("Fusion.NetworkRunner") != null);
        if (!installed)
        {
            EditorUtility.DisplayDialog("Photon Fusion required",
                "Import the Fusion 2 SDK from Photon before enabling the multiplayer scripts.", "OK");
            return;
        }

        // Enable for both the Editor/desktop target and the assignment's itch.io WebGL build.
        Enable(NamedBuildTarget.Standalone);
        Enable(NamedBuildTarget.WebGL);
        PlayerSettings.runInBackground = true;
        Debug.Log("[Potion Race] Fusion enabled. After Unity finishes compiling, run Multiplayer > 2 - Generate Race Prefab.");
    }

    static void Enable(NamedBuildTarget target)
    {
        string current = PlayerSettings.GetScriptingDefineSymbols(target);
        if (current.Split(';').Contains(Symbol)) return;
        PlayerSettings.SetScriptingDefineSymbols(target, string.IsNullOrWhiteSpace(current) ? Symbol : current + ";" + Symbol);
    }

    [MenuItem("Potion Lab/Multiplayer/2 - Generate Race Prefab")]
    static void GeneratePrefab()
    {
#if POTIONLAB_FUSION
        const string folder = "Assets/Multiplayer/Resources";
        const string path = folder + "/PotionRaceState.prefab";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Multiplayer", "Resources");

        // Save a normal Fusion prefab; Fusion's importer bakes the NetworkObject and registers its ID.
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing == null)
        {
            var temp = new GameObject("PotionRaceState");
            try
            {
                temp.AddComponent<NetworkObject>();
                temp.AddComponent<PotionRaceState>();
                PrefabUtility.SaveAsPrefabAsset(temp, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(temp); }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        EditorGUIUtility.PingObject(Selection.activeObject);
        EditorUtility.DisplayDialog("Potion Race",
            "Prefab generated. Confirm Is Spawnable is checked on NetworkObject, and rebuild the Fusion Object Table if necessary. See Multiplayer_Assignment.md for testing.", "OK");
#else
        EditorUtility.DisplayDialog("Potion Race", "Enable Fusion integration first, then wait for compilation.", "OK");
#endif
    }
}
