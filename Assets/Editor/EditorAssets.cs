using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>Loads generated sprites and creates the shared materials used by prefabs and scenes.</summary>
    public static class EditorAssets
    {
        public const string MaterialsFolder = "Assets/Materials";

        public static Sprite Get(string folder, string spriteName)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtGenerator.PathFor(folder, spriteName));
            if (s == null) Debug.LogError("Missing generated sprite: " + folder + "/" + spriteName);
            return s;
        }

        public static Sprite Env(string n) => Get("Environment", n);
        public static Sprite Mech(string n) => Get("Mechanisms", n);
        public static Sprite Char(string n) => Get("Characters", n);
        public static Sprite Ui(string n) => Get("UI", n);

        public static Material SpriteMaterial => AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/SpriteUnlit.mat");
        public static Material GlowMaterial => AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/GlowAdditive.mat");
        public static Material BubbleMaterial => AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/Bubble.mat");
        public static PhysicsMaterial2D Slippery => AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialsFolder + "/Slippery.physicsMaterial2D");

        public static void CreateMaterials()
        {
            Directory.CreateDirectory(Path.GetFullPath(MaterialsFolder));

            var sprites = Shader.Find("Sprites/Default");
            var additive = Shader.Find("Legacy Shaders/Particles/Additive");
            if (additive == null) additive = sprites;

            MakeMaterial("SpriteUnlit", sprites, null);
            MakeMaterial("GlowAdditive", additive, null);
            var packageBubbles = ArtDb.Available ? ArtDb.Sheet("VFX/bubbles_3_5_7.png") : null;
            var bubbleTexture = packageBubbles != null && packageBubbles.Length > 0 ? packageBubbles[0].texture : Mech("bubble").texture;
            var bubbleMat = MakeMaterial("Bubble", sprites, bubbleTexture);
            bubbleMat.color = Color.white;

            const string slipperyPath = MaterialsFolder + "/Slippery.physicsMaterial2D";
            if (AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(slipperyPath) == null)
            {
                var pm = new PhysicsMaterial2D("Slippery") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(pm, slipperyPath);
            }
            AssetDatabase.SaveAssets();
        }

        static Material MakeMaterial(string materialName, Shader shader, Texture texture)
        {
            string path = MaterialsFolder + "/" + materialName + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            if (texture != null) m.mainTexture = texture;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
