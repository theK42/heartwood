using System;
using System.IO;
using Heartwood.UI;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace Heartwood
{
    // Gives a game its own GenericModal to restyle: a variant of the default, so it keeps
    // picking up anything the default gains.
    public static class ModalOverride
    {
        public const string PrefabPath = "Assets/Prefabs/GenericModal.prefab";

        public static string Create()
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            foreach (var group in settings.groups)
                if (group != null)
                    foreach (var existing in group.entries)
                        if (existing.address == GenericModal.OverrideAddress)
                            throw new InvalidOperationException(
                                $"{existing.AssetPath} already has the address {GenericModal.OverrideAddress}.");

            if (File.Exists(PrefabPath))
                throw new InvalidOperationException($"{PrefabPath} already exists.");

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            AssetDatabase.Refresh();

            var source = Resources.Load<GameObject>(GenericModal.DefaultResource);
            // Under a temporary Canvas: a root Canvas drives its RectTransform, and the variant
            // would save that as a zero scale, which leaves the popup invisible.
            var parent = new GameObject("ModalOverrideParent", typeof(Canvas));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.transform);
            try
            {
                instance.name = Path.GetFileNameWithoutExtension(PrefabPath);
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parent);
            }

            var entry = settings.CreateOrMoveEntry(
                AssetDatabase.AssetPathToGUID(PrefabPath), settings.DefaultGroup);
            entry.address = GenericModal.OverrideAddress;
            AssetDatabase.SaveAssets();
            return $"Created {PrefabPath} at address {GenericModal.OverrideAddress}.";
        }

        [MenuItem("Heartwood/Create Modal Override")]
        private static void CreateFromMenu()
        {
            try
            {
                Debug.Log(Create());
            }
            catch (InvalidOperationException e)
            {
                EditorUtility.DisplayDialog("Modal override", e.Message, "OK");
            }
        }
    }
}
