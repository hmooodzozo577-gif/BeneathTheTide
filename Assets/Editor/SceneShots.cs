using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Renders each scene's whole level to a PNG (Documentation/Screenshots) so the layout can be reviewed without
    /// playing. Needs a graphics device, so run it without -nographics:
    ///   Unity.exe -batchmode -projectPath . -executeMethod BeneathTheTide.EditorTools.SceneShots.CaptureAllBatch
    /// </summary>
    public static class SceneShots
    {
        static readonly string[] Scenes = { "MainMenu", "Stage1", "Stage2", "Stage3", "Ending" };

        [MenuItem("Beneath the Tide/Capture Level Overviews")]
        public static void CaptureAll()
        {
            Directory.CreateDirectory(Path.GetFullPath("Documentation/Screenshots"));
            foreach (var name in Scenes) Capture(name);
        }

        public static void CaptureAllBatch()
        {
            try { CaptureAll(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Capture(string sceneName)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + sceneName + ".unity", OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam == null) return;

            Rect bounds = new Rect(0f, 0f, 20f, 11.25f);
            var rig = cam.GetComponent<CameraRig>();
            if (rig != null) bounds = rig.bounds;

            float ppu = 12f;
            int w = Mathf.Min(4096, Mathf.RoundToInt(bounds.width * ppu));
            int h = Mathf.Min(4096, Mathf.RoundToInt(bounds.height * ppu));
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.filterMode = FilterMode.Point;

            cam.orthographic = true;
            cam.orthographicSize = bounds.height / 2f;
            cam.transform.position = new Vector3(bounds.center.x, bounds.center.y, -10f);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath("Documentation/Screenshots/" + sceneName + "_overview.png"), tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
