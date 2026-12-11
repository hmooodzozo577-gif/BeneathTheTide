using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>Builds the main menu and the ending scene.</summary>
    public static class MenuEndingBuilder
    {
        static Camera NewCamera(string hexBackground, float size)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = PixelCanvas.Hex(hexBackground);
            go.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
            return cam;
        }

        static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, int order, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        public static string BuildMenu()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var menuBackdrop = ArtDb.Available ? ArtDb.Single("UI/Backgrounds/bg_menu_gate.png") : null;
            if (menuBackdrop != null) return BuildArtMenu(menuBackdrop);

            NewCamera("041a2b", 6.75f);
            var root = new GameObject("Scenery").transform;

            var gradient = Sprite(root, "Gradient", EditorAssets.Env("bg_gradient_s1"), -100, Vector3.zero);
            gradient.transform.localScale = new Vector3(60f / 0.125f, 24f / 4f, 1f);

            var far = Sprite(root, "Far", EditorAssets.Env("bg_far_s1"), -90, Vector3.zero);
            far.drawMode = SpriteDrawMode.Tiled;
            far.size = new Vector2(48f, 27f);

            var mid = Sprite(root, "Mid", EditorAssets.Env("bg_mid_s1"), -80, new Vector3(0f, -6.75f, 0f));
            mid.drawMode = SpriteDrawMode.Tiled;
            mid.size = new Vector2(48f, 9f);

            var floor = Sprite(root, "Seabed", EditorAssets.Env("tile_sand"), -10, new Vector3(0f, -6.5f, 0f));
            floor.drawMode = SpriteDrawMode.Tiled;
            floor.size = new Vector2(48f, 2f);

            for (int i = -9; i <= 9; i++)
            {
                var kelp = Sprite(root, "Kelp", EditorAssets.Env("kelp"), -20, new Vector3(i * 2.4f + (i % 3) * 0.4f, -5.5f, 0f));
                kelp.gameObject.AddComponent<SwayAnimator>().degrees = 6f;
            }

            for (int i = 0; i < 3; i++)
            {
                var shaft = Sprite(root, "Shaft", EditorAssets.Env("light_shaft"), -60, new Vector3(-8f + i * 7f, 7f, 0f));
                shaft.transform.localScale = Vector3.one * 1.6f;
                var pulse = shaft.gameObject.AddComponent<LightPulse>();
                pulse.target = shaft;
                pulse.minAlpha = 0.5f;
                pulse.maxAlpha = 1f;
                pulse.speed = 0.4f + i * 0.15f;
                pulse.scaleVariation = 0f;
            }

            var column = Sprite(root, "Column", EditorAssets.Env("arch"), -50, new Vector3(-9f, -5.5f, 0f));
            column.transform.localScale = Vector3.one * 2f;
            var diver = Sprite(root, "Explorer", EditorAssets.Char("player_idle_0"), 5, new Vector3(7.5f, 1f, 0f));
            diver.transform.localScale = Vector3.one * 2f;
            diver.gameObject.AddComponent<SwayAnimator>().degrees = 5f;
            var halo = Sprite(root, "Halo", EditorAssets.Mech("glow"), 4, new Vector3(7.5f, 1f, 0f));
            halo.sharedMaterial = EditorAssets.GlowMaterial;
            halo.color = new Color(0.5f, 0.9f, 1f, 0.3f);
            halo.transform.localScale = Vector3.one * 2.4f;

            var bubbles = new GameObject("Bubbles");
            bubbles.transform.position = new Vector3(0f, -6f, 0f);
            var amb = bubbles.AddComponent<AmbientParticles>();
            amb.material = EditorAssets.BubbleMaterial;
            amb.area = new Vector2(30f, 1f);
            amb.ratePerSecond = 5f;

            new GameObject("MenuController").AddComponent<MainMenuController>();
            return Save("MainMenu");
        }

        public static string BuildEnding()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // The endings use the readable skyline (a drowned city whose windows light up, or go dark) rather than the package's
            // abstract Resonance backdrops, whose meaning players could not read. BuildArtEnding stays for a future city backdrop.
            var cam = NewCamera("02070d", GameConstants.ReferenceHeight / (2f * GameConstants.PixelsPerUnit));
            var root = new GameObject("Scenery").transform;

            var dark = Sprite(root, "CityDark", EditorAssets.Env("city_dark"), 0, Vector3.zero);
            var lit = Sprite(root, "CityLit", EditorAssets.Env("city_lit"), 1, Vector3.zero);
            var beam = Sprite(root, "Beam", EditorAssets.Env("beam"), 2, new Vector3(0f, 0.4f, 0f));
            beam.sharedMaterial = EditorAssets.GlowMaterial;

            var bubbles = new GameObject("Bubbles");
            bubbles.transform.SetParent(root, false);
            bubbles.transform.position = new Vector3(0f, -5f, 0f);
            var amb = bubbles.AddComponent<AmbientParticles>();
            amb.material = EditorAssets.BubbleMaterial;
            amb.area = new Vector2(18f, 1f);
            amb.ratePerSecond = 3f;

            var controller = new GameObject("EndingController").AddComponent<EndingController>();
            controller.darkCity = dark;
            controller.litCity = lit;
            controller.glowBeam = beam;
            controller.sceneCamera = cam;
            return Save("Ending");
        }

        // The package's 480x270 backdrops fill the view exactly at an orthographic size of 270 / 16 / 2.
        const float BackdropOrthoSize = 270f / 16f / 2f;

        static string BuildArtMenu(Sprite backdrop)
        {
            NewCamera("06101a", BackdropOrthoSize);
            var root = new GameObject("Scenery").transform;
            Sprite(root, "MenuBackdrop", backdrop, -100, Vector3.zero);

            var bubbles = new GameObject("Bubbles");
            bubbles.transform.position = new Vector3(0f, -7f, 0f);
            var amb = bubbles.AddComponent<AmbientParticles>();
            amb.material = EditorAssets.BubbleMaterial;
            amb.area = new Vector2(28f, 1f);
            amb.ratePerSecond = 4f;
            amb.sheetColumns = 3;
            amb.color = new Color(1f, 1f, 1f, 0.8f);

            new GameObject("MenuController").AddComponent<MainMenuController>();
            return Save("MainMenu");
        }

        /// <summary>Ending B (sealed, dim) is the base; ending A (renewed) fades in over it, or out of it, as the story requires.</summary>
        static string BuildArtEnding(Sprite renewed, Sprite dim)
        {
            var cam = NewCamera("02070d", BackdropOrthoSize);
            var root = new GameObject("Scenery").transform;
            var dark = Sprite(root, "EndingDim", dim, 0, Vector3.zero);
            var lit = Sprite(root, "EndingRenewed", renewed, 1, Vector3.zero);

            var controller = new GameObject("EndingController").AddComponent<EndingController>();
            controller.darkCity = dark;
            controller.litCity = lit;
            controller.glowBeam = null;
            controller.sceneCamera = cam;
            return Save("Ending");
        }

        static string Save(string sceneName)
        {
            Directory.CreateDirectory(Path.GetFullPath("Assets/Scenes"));
            string path = "Assets/Scenes/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), path);
            return path;
        }
    }
}
