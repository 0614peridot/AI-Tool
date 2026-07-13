using UnityEditor;
using UnityEngine;

public static class AssetInfoTool
{
    private const string MenuPath = "Tools/LLM Tools/Print Selected Asset Info";

    [MenuItem(MenuPath)]
    private static void PrintSelectedAssetInfo()
    {
        Object[] selectedAssets = Selection.GetFiltered<Object>(SelectionMode.Assets);

        if (selectedAssets == null || selectedAssets.Length == 0)
        {
            Debug.LogWarning("No assets are selected. Select one or more assets in the Project window.");
            return;
        }

        foreach (Object asset in selectedAssets)
        {
            string assetPath = AssetDatabase.GetAssetPath(asset);
            string assetType = asset != null ? asset.GetType().Name : "Unknown";
            string assetGuid = string.IsNullOrEmpty(assetPath)
                ? "N/A"
                : AssetDatabase.AssetPathToGUID(assetPath);

            Debug.Log(
                $"Asset Name: {asset.name}, Type: {assetType}, Path: {assetPath}, GUID: {assetGuid}",
                asset);
        }
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidatePrintSelectedAssetInfo()
    {
        Object[] selectedAssets = Selection.GetFiltered<Object>(SelectionMode.Assets);
        return selectedAssets != null && selectedAssets.Length > 0;
    }
}
