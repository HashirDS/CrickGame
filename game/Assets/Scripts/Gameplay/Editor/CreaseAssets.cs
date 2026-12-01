// Creates the materials the code-built scene uses. Shapes made with GameObject.CreatePrimitive get
// Unity's built-in default material, which renders magenta in a URP player build, and materials made
// from scratch at run time can lose their shader in a build. Material assets in Resources are always
// included, so the scene copies these instead.
// Run from the menu: xcricket > Create Placeholder Materials (only needed if the assets are missing).
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Crease.Game.EditorTools
{
    public static class CreaseAssets
    {
        public const string LitPath = "Assets/Resources/Crease/PlaceholderLit.mat";
        public const string UnlitPath = "Assets/Resources/Crease/PlaceholderUnlit.mat";

        [MenuItem("xcricket/Create Placeholder Materials")]
        public static void CreatePlaceholderMaterial()
        {
            Make(LitPath, "Universal Render Pipeline/Lit");
            Make(UnlitPath, "Universal Render Pipeline/Unlit");
            AssetDatabase.SaveAssets();
            Debug.Log("xcricket: placeholder materials ready");
        }

        static void Make(string path, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException(shaderName + " shader not found");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null) AssetDatabase.CreateAsset(new Material(shader) { name = Path.GetFileNameWithoutExtension(path) }, path);
            else existing.shader = shader;
        }
    }
}
