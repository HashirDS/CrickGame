// Creates the material the placeholder scene uses. Shapes made with GameObject.CreatePrimitive
// get Unity's built-in default material, which renders magenta in a URP player build. A material
// asset in Resources that uses the URP Lit shader is always included in the build.
// Run from the menu: xcricket > Create Placeholder Material (only needed if the asset is missing).
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Crease.Game.EditorTools
{
    public static class CreaseAssets
    {
        public const string MaterialPath = "Assets/Resources/Crease/PlaceholderLit.mat";

        [MenuItem("xcricket/Create Placeholder Material")]
        public static void CreatePlaceholderMaterial()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new System.InvalidOperationException("URP Lit shader not found");
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));
            var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (existing == null) AssetDatabase.CreateAsset(new Material(lit) { name = "PlaceholderLit" }, MaterialPath);
            else existing.shader = lit;
            AssetDatabase.SaveAssets();
            Debug.Log("xcricket: placeholder material ready at " + MaterialPath);
        }
    }
}
