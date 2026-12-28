using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Arena.EditorTools
{
    /// Puts the game's icon (Assets/Editor/Icon, drawn by Tools/Icon/icon.py) on the built game: its file, its window and the taskbar.
    /// ProjectSettings aren't in git, so it's set here, when the project opens and before a build. One you've picked yourself in the Player settings stays.
    [InitializeOnLoad]
    public class GameIcon : IPreprocessBuildWithReport
    {
        const string Folder = "Assets/Editor/Icon/", Big = Folder + "Icon.png", Small = Folder + "IconSmall.png";

        static GameIcon()
        {
            EditorApplication.delayCall += Apply;
        }

        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) => Apply();

        static void Apply()
        {
            Texture2D big = Load(Big), small = Load(Small);
            if (big == null || small == null)
                return;
            var target = NamedBuildTarget.Standalone;
            var now = PlayerSettings.GetIcons(target, IconKind.Any);
            foreach (var icon in now)
                if (icon != null && !AssetDatabase.GetAssetPath(icon).StartsWith(Folder))
                    return;
            var sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
            var icons = new Texture2D[sizes.Length];
            bool same = now.Length == sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                icons[i] = sizes[i] <= 48 ? small : big;
                same = same && now[i] == icons[i];
            }
            if (!same)
                PlayerSettings.SetIcons(target, icons, IconKind.Any);
        }

        static Texture2D Load(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None || !importer.alphaIsTransparency))
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
