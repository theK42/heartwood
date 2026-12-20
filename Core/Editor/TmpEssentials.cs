using System.IO;
using UnityEditor;
using UnityEngine;

namespace Heartwood
{
    // TextMeshPro's code comes with com.unity.ugui, but its default font, settings and
    // shaders have to be imported into the project, and Heartwood's default UI needs them.
    public static class TmpEssentials
    {
        private const string PackagePath =
            "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        public static bool Present => AssetDatabase.FindAssets("t:TMP_Settings").Length > 0;

        public static void Import() => UnityEditor.AssetPackage.Package.Import(Path.GetFullPath(PackagePath), false);

        // Covers projects set up before Heartwood imported these. Batch runs are left to
        // ProjectSetup, so they only change what they were asked to.
        [InitializeOnLoadMethod]
        private static void ImportOnLoad()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (Present) return;
                Debug.Log("Heartwood: importing TMP Essential Resources, which its UI needs.");
                Import();
            };
        }
    }
}
