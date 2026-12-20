using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
#if HEARTWOOD_PIPELINE
using Unity.Pipeline.Commands;
#endif

namespace Heartwood.Cheats
{
    // Saves the default cheat menu and picker as prefabs for a game to restyle. Addressable
    // under the addresses the menu looks for, they replace the ones built in code.
    public static class CheatMenuOverride
    {
        private const string Folder = "Assets/Prefabs";

        public static string Create()
        {
            var created = Save(CheatUI.MenuAddress, CheatUI.BuildMenu) + ", " +
                          Save(CheatUI.PickerAddress, CheatUI.BuildPicker);
            AssetDatabase.SaveAssets();
            return "Created " + created;
        }

        private static string Save(string address, Func<Transform, GameObject> build)
        {
            var path = $"{Folder}/{address}";
            if (File.Exists(path)) throw new InvalidOperationException($"{path} already exists.");

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            // Under a temporary Canvas, as UI prefabs are built.
            var parent = new GameObject("CheatOverrideParent", typeof(Canvas));
            try
            {
                PrefabUtility.SaveAsPrefabAsset(build(parent.transform), path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parent);
            }

            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), settings.DefaultGroup).address = address;
            return path;
        }

        [MenuItem("Heartwood/Create Cheat Menu Override")]
        private static void CreateFromMenu()
        {
            try { Debug.Log(Create()); }
            catch (InvalidOperationException e) { EditorUtility.DisplayDialog("Cheat menu override", e.Message, "OK"); }
        }

#if HEARTWOOD_PIPELINE
        [CliCommand("heartwood", "create_cheat_menu_override", "Make this game's own cheat menu prefabs from the defaults.")]
        private static object CreateFromCli() => new { created = Create() };
#endif
    }
}
