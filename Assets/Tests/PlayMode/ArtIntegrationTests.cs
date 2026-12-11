using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

namespace BeneathTheTide.Tests
{
    /// <summary>
    /// Checks that the final art is actually wired into the generated scenes and follows the real game state. These tests
    /// assume the art package was imported and the scenes rebuilt with "Beneath the Tide > Art > Integrate art package".
    /// </summary>
    public class ArtIntegrationTests
    {
        [SetUp]
        public void SetUp()
        {
            Loc.SetLanguage(Language.English, false);
            SaveSystem.OverridePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "btt_art_" + System.Guid.NewGuid().ToString("N") + ".json");
            GameManager.Instance.ResetSave();
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            if (System.IO.File.Exists(SaveSystem.FilePath)) System.IO.File.Delete(SaveSystem.FilePath);
            SaveSystem.OverridePath = null;
            Time.timeScale = 1f;
        }

        static IEnumerator Load(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
            float t = 0f;
            while (LevelController.Instance == null && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(0.5f);
        }

        static T Find<T>(string objectName) where T : Component
        {
            foreach (var c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.gameObject.name == objectName) return c;
            Assert.Fail("Missing " + objectName);
            return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Interaction_ReachesRingsAndPillars_FromTheSideAndAbove()
        {
            yield return Load("Stage1");
            var interactor = PlayerController.Instance.GetComponent<PlayerInteractor>();

            // a ring can be used from either side and from above, not only from below
            var ring = Find<SymbolRing>("Ring_s1_2");
            var body = ring.GetComponentInChildren<SpriteRenderer>().bounds;
            var spots = new[]
            {
                new Vector2(body.min.x - 1.2f, body.center.y),
                new Vector2(body.max.x + 1.2f, body.center.y),
                new Vector2(body.center.x, body.max.y + 1.2f)
            };
            foreach (var spot in spots)
            {
                PlayerController.Instance.TeleportTo(spot);
                yield return null;
                Assert.IsTrue(interactor.TryInteractWith(ring), "the ring should be usable from " + spot);
            }

            // a pillar clue can be read from beside its glyph, high above the pillar's base
            var pillar = Find<Inscription>("Pillar_s1_pillar_eye");
            var glyph = pillar.transform.Find("Symbol").GetComponent<SpriteRenderer>().bounds;
            PlayerController.Instance.TeleportTo(new Vector2(glyph.max.x + 1.5f, glyph.center.y));
            yield return null;
            Assert.IsTrue(interactor.TryInteractWith(pillar), "the pillar should be readable from beside its glyph");

            // but not from far away
            PlayerController.Instance.TeleportTo(new Vector2(body.center.x, body.max.y + 6f));
            yield return null;
            Assert.IsFalse(interactor.TryInteractWith(ring), "a ring six units away must not react");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Player_UsesTheExplorerSheet_AndAnimates()
        {
            yield return Load("Stage1");
            var animator = Object.FindFirstObjectByType<PlayerAnimator>();
            Assert.IsNotNull(animator);
            Assert.IsTrue(animator.swimHorizontal != null && animator.swimHorizontal.frames.Length == 8, "swim_h has 8 frames");
            Assert.AreEqual(6, animator.idle.frames.Length);
            Assert.AreEqual(6, animator.swimUp.frames.Length);
            Assert.AreEqual(6, animator.swimDown.frames.Length);
            Assert.AreEqual(5, animator.turn.frames.Length);
            Assert.AreEqual(4, animator.startle.frames.Length);
            StringAssert.StartsWith("explorer_", animator.body.sprite.name);

            // moving right plays the swim clip; moving up switches to the upward clip
            GameInput.OverrideMove = Vector2.right;
            yield return new WaitForSeconds(0.5f);
            StringAssert.StartsWith("explorer_swim_h_", animator.body.sprite.name);
            GameInput.OverrideMove = Vector2.up;
            yield return new WaitForSeconds(0.6f);
            StringAssert.StartsWith("explorer_swim_up_", animator.body.sprite.name);
            GameInput.OverrideMove = null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Stage1_HasTilemapTerrain_ParallaxAndFlora()
        {
            yield return Load("Stage1");
            var terrain = Find<Tilemap>("Terrain");
            // GetUsedTilesCount() counts distinct tile assets, so the painted cells are counted one by one
            int cells = 0;
            foreach (var position in terrain.cellBounds.allPositionsWithin)
                if (terrain.HasTile(position)) cells++;
            Assert.Greater(cells, 500, "terrain should be drawn with tiles");
            Assert.GreaterOrEqual(terrain.GetUsedTilesCount(), 10, "the blob-47 set should use many different edge tiles");
            Assert.IsNull(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).FirstOrDefault(s => s.name == "Rock"),
                "rock blocks should have no placeholder sprite renderer");
            Assert.GreaterOrEqual(Object.FindObjectsByType<ParallaxLayer>(FindObjectsSortMode.None).Length, 6, "six package parallax layers");
            Assert.IsNotNull(Object.FindObjectsByType<SpriteAnimator>(FindObjectsSortMode.None).FirstOrDefault(a => a.name == "Flora"), "animated flora");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Stage1_RingsAndSeal_ShowSolvedState()
        {
            yield return Load("Stage1");
            var ring = Find<SymbolRing>("Ring_s1_1");
            Assert.IsTrue(ring.visual.useSpriteStates);
            var before = ring.visual.body.sprite;
            ring.visual.SetState(MechanismState.Unstable);
            Assert.AreNotEqual(before, ring.visual.body.sprite, "unstable ring must look different");
            ring.visual.SetState(MechanismState.Inactive);

            // a wrong combination flashes the unstable look, a right one shows the solved (amber) glyphs
            var seal = Find<SymbolLock>("Seal_s1_seal_open");
            var rings = new[] { ring, Find<SymbolRing>("Ring_s1_2"), Find<SymbolRing>("Ring_s1_3") };
            var solution = new[] { SymbolId.Eye, SymbolId.Wave, SymbolId.Spiral };
            for (int i = 0; i < 3; i++) rings[i].SetSymbol(solution[i]);
            var player = PlayerController.Instance.GetComponent<PlayerInteractor>();
            PlayerController.Instance.TeleportTo(seal.transform.position + Vector3.down * 0.5f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(player.TryInteractWith(seal));
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(seal.IsSolved);
            Assert.IsTrue(ring.IsLocked);
            Assert.AreEqual(ring.solvedColor, ring.glyph.color, "a solved ring shows its glyph in the solved (amber) colour");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Stage2_Conduits_FollowTheRealFlow_AndValvesShowTheirState()
        {
            GameManager.Instance.Save.currentStage = 2;
            yield return Load("Stage2");
            var view = Object.FindFirstObjectByType<PipeNetworkView>();
            Assert.IsNotNull(view, "conduit tiles");
            Assert.Greater(view.cells.Length, 60);
            var v1 = Find<Valve>("Valve_s2_v1");
            var v2 = Find<Valve>("Valve_s2_v2");
            Assert.IsTrue(v1.visual.useSpriteStates);

            // closed valve: inactive sprite; open: active sprite (the real state, not a decoration)
            var closed = v1.wheel.sprite;
            v1.SetOpen(true, false);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual("valve_active", v1.wheel.sprite.name);
            Assert.AreNotEqual(closed, v1.wheel.sprite);

            // pump -> J1 pipe is always flowing; opening V1 and V2 puts flow on their pipes
            v2.SetOpen(true, false);
            yield return new WaitForSeconds(0.6f);
            int flowing = view.cells.Count(c => c.owners.Any(o => o != null && o.IsFlowing));
            Assert.Greater(flowing, 10, "flowing pipes must show active tiles");
            var activeCell = view.cells.First(c => c.owners.Any(o => o != null && o.IsFlowing));
            StringAssert.StartsWith("conduit_active_pulse_", activeCell.renderer.sprite.name);
            var dryCell = view.cells.First(c => c.owners.All(o => o == null || !o.IsFlowing));
            StringAssert.StartsWith("conduit_inactive_", dryCell.renderer.sprite.name);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Stage3_Resonance_FollowsTheHeartsState()
        {
            GameManager.Instance.Save.currentStage = 3;
            yield return Load("Stage3");
            var view = Object.FindFirstObjectByType<ResonanceView>();
            Assert.IsNotNull(view, "the Resonance");
            Assert.AreEqual(ResonanceState.Dim, view.State, "unpowered Heart is dim");

            // waking the Heart's source (what the calibration lock does) turns the Resonance unstable until it is balanced
            Find<FlowNode>("Node_HeartSource").Activate(true);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(ResonanceState.Unstable, view.State);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Menu_And_Ending_UseThePackageBackdrops()
        {
            SceneManager.LoadScene(GameConstants.SceneMenu);
            yield return null;
            yield return null;
            var menuBackdrop = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).FirstOrDefault(s => s.name == "MenuBackdrop");
            Assert.IsNotNull(menuBackdrop);
            Assert.AreEqual("bg_menu_gate", menuBackdrop.sprite.name);
            Assert.IsNotNull(UiSkin.Instance);
            Assert.IsNotNull(UiSkin.Instance.buttonNormal);

            GameManager.Instance.SetPendingEnding(EndingType.Restore);
            SceneManager.LoadScene(GameConstants.SceneEnding);
            yield return null;
            yield return null;
            // the endings show the readable skyline (lights come on, or go out), not the abstract Resonance backdrop
            var renewed = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).FirstOrDefault(s => s.name == "CityLit");
            Assert.IsNotNull(renewed);
            Assert.AreEqual("city_lit", renewed.sprite.name);
            Assert.AreEqual(480f, renewed.sprite.rect.width, "the skyline fills the 480x270 view");
        }
    }
}
