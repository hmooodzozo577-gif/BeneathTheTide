using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BeneathTheTide.Tests
{
    /// <summary>Captures in-game frames (with HUD) to Documentation/Screenshots for visual review. Never fails the build on its own.</summary>
    public class ScreenshotTests
    {
        static string Folder => Path.GetFullPath("Documentation/Screenshots");

        [SetUp]
        public void SetUp()
        {
            SaveSystem.OverridePath = Path.Combine(Path.GetTempPath(), "btt_shots_" + System.Guid.NewGuid().ToString("N") + ".json");
            GameManager.Instance.ResetSave();
            GameInput.OverrideMove = null;
            Time.timeScale = 1f;
            Loc.SetLanguage(Language.English, false);
            Directory.CreateDirectory(Folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(SaveSystem.FilePath)) File.Delete(SaveSystem.FilePath);
            SaveSystem.OverridePath = null;
            GameInput.OverrideMove = null;
            Time.timeScale = 1f;
        }

        internal static IEnumerator Load(string sceneName, bool needsLevel = true)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
            float t = 0f;
            while (needsLevel && LevelController.Instance == null && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>
        /// Renders the main camera (and the HUD canvases, temporarily switched to camera space) into a 1080-pixel-tall
        /// texture. ScreenCapture is avoided because it can stall in batch mode.
        /// </summary>
        internal static IEnumerator Shot(string fileName)
        {
            yield return null;
            var cam = Camera.main;
            Assert.IsNotNull(cam);

            var saved = new List<Canvas>();
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (c.renderMode != RenderMode.ScreenSpaceOverlay || c.name == "FadeCanvas") continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f;
                c.sortingOrder += 500; // keep the UI above world sprites, like an overlay canvas would be
                saved.Add(c);
            }

            float aspect = Mathf.Max(1f, (float)Screen.width / Mathf.Max(1, Screen.height));
            int h = 1080, w = Mathf.RoundToInt(h * aspect);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            float previousSize = cam.orthographicSize;
            cam.orthographicSize = h / (2f * GameConstants.PixelsPerUnit * 4f); // 1080 / 270 = integer scale 4
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Folder, fileName + ".png"), tex.EncodeToPNG());

            cam.targetTexture = null;
            cam.orthographicSize = previousSize;
            RenderTexture.active = null;
            foreach (var c in saved)
            {
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder -= 500;
            }
            Object.Destroy(rt);
            Object.Destroy(tex);
        }

        internal static T Find<T>(string objectName) where T : Component
        {
            foreach (var c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.gameObject.name == objectName) return c;
            Assert.Fail("Missing " + objectName);
            return null;
        }

        internal static IEnumerator Stand(Vector2 position, float seconds = 1.2f)
        {
            PlayerController.Instance.TeleportTo(position);
            LevelController.Instance.cameraRig.SnapTo(position);
            yield return new WaitForSeconds(seconds);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator CaptureGameplayFrames()
        {
            yield return Load(GameConstants.SceneMenu, false);
            yield return Shot("play_00_main_menu");

            yield return Load("Stage1");
            yield return Shot("play_01_stage1_title_card");
            yield return new WaitForSeconds(5f);
            yield return Stand(new Vector2(31f, 3.5f));
            var pillar = Find<Inscription>("Pillar_s1_pillar_eye");
            Assert.IsTrue(PlayerController.Instance.GetComponent<PlayerInteractor>().TryInteractWith(pillar));
            yield return new WaitForSeconds(0.6f);
            yield return Shot("play_02_stage1_inscription");
            yield return Stand(new Vector2(77f, 6.5f));
            yield return Shot("play_03_stage1_rings");

            GameManager.Instance.ResetSave();
            yield return Load("Stage2");
            yield return new WaitForSeconds(5f);
            yield return Stand(new Vector2(50f, 12f));
            Find<Valve>("Valve_s2_v1").SetOpen(true, false);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("play_04_stage2_overpressure");
            Find<Valve>("Valve_s2_v2").SetOpen(true, false);
            yield return new WaitForSeconds(2.5f);
            yield return Shot("play_05_stage2_balanced");

            GameManager.Instance.ResetSave();
            yield return Load("Stage3");
            yield return Stand(new Vector2(36f, 6f));
            yield return Shot("play_06_stage3_calibration");
            GameManager.Instance.Save.SetFlag("s3_calibration_lock", true);
            GameManager.Instance.Save.SetFlag("s3_balanced", true);
            yield return Load("Stage3");
            foreach (var id in new[] { "s3_vl", "s3_vm", "s3_vm1", "s3_vr" }) Find<Valve>("Valve_" + id).SetOpen(true, false);
            yield return Stand(new Vector2(93f, 12f), 3f);
            yield return Shot("play_07_stage3_hall");
            yield return Stand(new Vector2(95f, 37f), 1.5f);
            yield return Shot("play_08_stage3_core");

            GameManager.Instance.SetPendingEnding(EndingType.Restore);
            yield return Load(GameConstants.SceneEnding, false);
            yield return new WaitForSeconds(14f);
            yield return Shot("play_09_ending_restore");
            GameManager.Instance.SetPendingEnding(EndingType.Seal);
            yield return Load(GameConstants.SceneEnding, false);
            yield return new WaitForSeconds(2.5f);
            yield return Shot("play_10_ending_seal_start");
        }
    }
}
