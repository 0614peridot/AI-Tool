using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class OrganizeAssetsTool
{
    private const string MenuPath = "Tools/LLM Tools/Organize Selected Assets";
    private const string MeshesFolder = "Assets/Meshes";

    private static readonly Dictionary<Type, string> TypeFolderMap = new Dictionary<Type, string>
    {
        { typeof(Texture2D), "Assets/Textures" },
        { typeof(AudioClip), "Assets/Audio" },
        { typeof(AnimationClip), "Assets/Animations" },
        { typeof(Material), "Assets/Materials" },
    };

    [MenuItem(MenuPath)]
    private static void OrganizeSelectedAssets()
    {
        UnityEngine.Object[] selectedAssets = Selection.GetFiltered<UnityEngine.Object>(SelectionMode.Assets);

        if (selectedAssets == null || selectedAssets.Length == 0)
        {
            Debug.LogWarning("No assets are selected. Select one or more assets in the Project window.");
            return;
        }

        var moveOperations = new List<(string SourcePath, string TargetFolder)>();
        var targetFolders = new HashSet<string>();

        foreach (UnityEngine.Object asset in selectedAssets)
        {
            string assetPath = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(assetPath) || AssetDatabase.IsValidFolder(assetPath))
            {
                continue;
            }

            if (!TryGetTargetFolder(asset, assetPath, out string targetFolder))
            {
                continue;
            }

            moveOperations.Add((assetPath, targetFolder));
            targetFolders.Add(targetFolder);
        }

        if (moveOperations.Count == 0)
        {
            Debug.LogWarning("No selected assets matched the supported organization rules.");
            return;
        }

        var createdFolders = new List<string>();
        foreach (string folder in targetFolders)
        {
            EnsureFolderExists(folder, createdFolders);
        }

        if (createdFolders.Count > 0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            foreach (string createdFolder in createdFolders)
            {
                Debug.Log($"Created folder: {createdFolder}");
            }
        }

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach ((string sourcePath, string targetFolder) in moveOperations)
            {
                string fileName = Path.GetFileName(sourcePath);
                string destinationPath = AssetDatabase.GenerateUniqueAssetPath($"{targetFolder}/{fileName}");
                string moveError = AssetDatabase.MoveAsset(sourcePath, destinationPath);

                if (!string.IsNullOrEmpty(moveError))
                {
                    Debug.LogError($"Failed to move asset from '{sourcePath}' to '{destinationPath}'. {moveError}");
                    continue;
                }

                Debug.Log($"Moved asset: {sourcePath} -> {destinationPath}");
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateOrganizeSelectedAssets()
    {
        UnityEngine.Object[] selectedAssets = Selection.GetFiltered<UnityEngine.Object>(SelectionMode.Assets);
        return selectedAssets != null && selectedAssets.Length > 0;
    }

    private static bool TryGetTargetFolder(UnityEngine.Object asset, string assetPath, out string targetFolder)
    {
        if (string.Equals(Path.GetExtension(assetPath), ".fbx", StringComparison.OrdinalIgnoreCase))
        {
            targetFolder = MeshesFolder;
            return true;
        }

        Type assetType = asset.GetType();
        if (TypeFolderMap.TryGetValue(assetType, out targetFolder))
        {
            return true;
        }

        targetFolder = null;
        return false;
    }

    private static void EnsureFolderExists(string folderPath, List<string> createdFolders)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string[] parts = folderPath.Split('/');
        string currentPath = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string nextPath = $"{currentPath}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                string guid = AssetDatabase.CreateFolder(currentPath, parts[i]);
                if (!string.IsNullOrEmpty(guid))
                {
                    createdFolders.Add(nextPath);
                }
            }

            currentPath = nextPath;
        }
    }
}
