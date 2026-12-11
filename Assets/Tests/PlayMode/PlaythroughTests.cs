using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BeneathTheTide.Tests
{
    /// <summary>
    /// End-to-end play tests: a bot swims the real levels with the real physics, solves every puzzle with the
    /// documented solutions and reaches both endings. Run from Window > General > Test Runner (Play Mode) or in batch.
    /// </summary>
    public class PlaythroughTests
    {
        const float TestTimeScale = 3f;

        string savePath;

        [SetUp]
        public void SetUp()
        {
            savePath = Path.Combine(Path.GetTempPath(), "btt_test_save_" + System.Guid.NewGuid().ToString("N") + ".json");
            SaveSystem.OverridePath = savePath;
            GameManager.Instance.ResetSave();
            GameInput.OverrideMove = null;
            Time.timeScale = 1f;
            Loc.SetLanguage(Language.English, false);
        }

        [TearDown]
        public void TearDown()
        {
            GameInput.OverrideMove = null;
            Time.timeScale = 1f;
            if (File.Exists(savePath)) File.Delete(savePath);
            SaveSystem.OverridePath = null;
        }

        static IEnumerator LoadScene(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
            float t = 0f;
            while ((LevelController.Instance == null || PlayerController.Instance == null) && t < 10f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsNotNull(LevelController.Instance, "LevelController missing in " + sceneName);
            yield return new WaitForSeconds(0.3f);
            Time.timeScale = TestTimeScale;
        }

        static T Find<T>(string objectName) where T : Component
        {
            foreach (var c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c.gameObject.name == objectName) return c;
            }
            Assert.Fail("Could not find " + typeof(T).Name + " named " + objectName);
            return null;
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string what)
        {
            float t = 0f;
            while (!condition() && t < seconds)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(condition(), "Timed out waiting for: " + what);
        }

        static IEnumerator WaitForSceneChange(string expected, float realSeconds)
        {
            float t = 0f;
            while (SceneManager.GetActiveScene().name != expected && t < realSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(expected, SceneManager.GetActiveScene().name);
            yield return null;
            yield return null;
        }

        // ---------------------------------------------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator Stage1_WrongCombinationDoesNotOpenGate_ThenSolutionDoes_ThenExit()
        {
            yield return LoadScene("Stage1");
            var bot = new PlaytestBot();
            var gate = Find<SlidingGate>("Gate_Entrance");
            var seal = Find<SymbolLock>("Seal_s1_seal_open");
            var rings = new[] { Find<SymbolRing>("Ring_s1_1"), Find<SymbolRing>("Ring_s1_2"), Find<SymbolRing>("Ring_s1_3") };

            // the gate really blocks the way to the exit until it is solved
            Assert.IsFalse(bot.CanReach(new Vector2(100f, 6f), 1f), "Exit must be unreachable while the gate is closed");

            // every clue is reachable before the gate
            foreach (var name in new[] { "Pillar_s1_pillar_eye", "Pillar_s1_pillar_wave", "Pillar_s1_pillar_spiral", "Pillar_s1_pillar_anchor", "Pillar_s1_pillar_star", "Tablet_s1_seal_rule" })
            {
                var ins = Find<Inscription>(name);
                yield return bot.Use(ins);
                Assert.IsTrue(ins.IsOpen, name + " should be showing text");
                Assert.IsTrue(GameManager.Instance.Save.discovered.Contains(ins.inscriptionId), name + " should be recorded as discovered");
            }

            // wrong attempt: nothing opens, nothing breaks, rings stay usable
            yield return bot.Use(seal);
            Assert.IsFalse(seal.IsSolved);
            Assert.IsFalse(gate.IsOpening || gate.IsOpen);

            // right attempt: Eye, Wave, Spiral from left to right
            for (int i = 0; i < 3; i++)
            {
                int guard = 0;
                while (rings[i].Current != Stage1Solution(i) && guard++ < 8) yield return bot.Use(rings[i]);
                Assert.AreEqual(Stage1Solution(i), rings[i].Current);
            }
            yield return bot.Use(seal);
            Assert.IsTrue(seal.IsSolved, "Seal should accept Eye, Wave, Spiral");
            yield return WaitUntil(() => gate.IsOpen, 12f, "gate to open");

            // progress is saved and survives a reload
            Assert.IsTrue(GameManager.Instance.Save.HasFlag("s1_seal_open"));
            Time.timeScale = 1f;
            yield return LoadScene("Stage1");
            bot = new PlaytestBot();
            gate = Find<SlidingGate>("Gate_Entrance");
            yield return WaitUntil(() => gate.IsOpen, 3f, "gate to be open after reload");

            // walk to the exit; the stage completes and stage 2 loads
            Assert.IsTrue(bot.CanReach(new Vector2(101f, 8f), 0.8f), "Exit should be reachable once the gate is open");
            yield return bot.GoTo(new Vector2(101f, 8f), 0.8f, "stage exit");
            Time.timeScale = 1f;
            yield return WaitForSceneChange("Stage2", 15f);
            Assert.AreEqual(2, GameManager.Instance.Save.currentStage);
        }

        static SymbolId Stage1Solution(int i) => new[] { SymbolId.Eye, SymbolId.Wave, SymbolId.Spiral }[i];

        // ---------------------------------------------------------------------------------------------

        [UnityTest, Timeout(900000)]
        public IEnumerator Stage2_ValvePuzzle_FromStartToExit()
        {
            GameManager.Instance.Save.currentStage = 2;
            yield return LoadScene("Stage2");
            var bot = new PlaytestBot();

            var v1 = Find<Valve>("Valve_s2_v1");
            var v2 = Find<Valve>("Valve_s2_v2");
            var v3 = Find<Valve>("Valve_s2_v3");
            var v4 = Find<Valve>("Valve_s2_v4");
            var g1 = Find<FlowSink>("Node_G1");
            var g2 = Find<FlowSink>("Node_G2");
            var g3 = Find<FlowSink>("Node_G3");
            var zoneG1 = Find<CurrentZone>("Current_CisternSurge");
            var network = Object.FindFirstObjectByType<FlowNetwork>();

            Assert.IsFalse(bot.CanReach(new Vector2(134f, 8f), 1f), "Stage exit must be locked at the start");
            Assert.IsFalse(bot.CanReach(new Vector2(70f, 8f), 1f), "Junction chamber must be locked behind the cistern door");

            // learn the rule: opening V1 alone sends the whole pump pressure (4) to the cistern door -> unstable, not solved
            yield return bot.Use(v1);
            yield return WaitUntil(() => g1.State == SinkState.Over, 3f, "G1 over-pressure");
            Assert.IsTrue(zoneG1.IsActive, "An over-pressured gate should create a current in its corridor");
            Assert.AreEqual(4f, g1.node.Pressure, 0.01f);
            Assert.IsFalse(g1.IsLatched);

            // share the flow: V1 + V2 -> 2 each -> the cistern door opens
            yield return bot.Use(v2);
            yield return WaitUntil(() => g1.IsLatched, 10f, "G1 to latch");
            Assert.AreEqual(2f, g1.node.Pressure, 0.01f);
            Assert.IsFalse(zoneG1.IsActive);
            yield return WaitUntil(() => Find<SlidingGate>("Gate_Cistern").IsOpen, 12f, "cistern door to open");

            // through the cistern door into the junction chamber: open V3 -> archive door
            yield return bot.Use(v3);
            yield return WaitUntil(() => g2.IsLatched, 15f, "G2 to latch");
            Assert.IsTrue(network != null);
            yield return WaitUntil(() => Find<SlidingGate>("Gate_Archive").IsOpen, 12f, "archive door to open");

            // inside the archive: V4 is there. Opening it splits the share (1 each) - the exit is not satisfied yet
            yield return bot.Use(v4);
            Assert.IsFalse(g3.IsLatched);
            Assert.AreEqual(1f, g3.node.Pressure, 0.01f);

            // close V3 (2 for G3), then close V1 so the whole pump pressure (4) flows through V2 and V4
            yield return bot.Use(v3);
            Assert.AreEqual(2f, g3.node.Pressure, 0.01f);
            yield return bot.Use(v1);
            Assert.AreEqual(4f, g3.node.Pressure, 0.01f);
            yield return WaitUntil(() => g3.IsLatched, 10f, "G3 to latch");
            yield return WaitUntil(() => Find<SlidingGate>("Gate_Descent").IsOpen, 12f, "descent door to open");

            // valve states are saved
            Assert.IsTrue(GameManager.Instance.Save.HasFlag("valve_s2_v2"));
            Assert.IsTrue(GameManager.Instance.Save.HasFlag("valve_s2_v4"));
            Assert.IsFalse(GameManager.Instance.Save.HasFlag("valve_s2_v1"));

            yield return bot.GoTo(new Vector2(134f, 8f), 0.8f, "stage 2 exit");
            Time.timeScale = 1f;
            yield return WaitForSceneChange("Stage3", 15f);
            Assert.AreEqual(3, GameManager.Instance.Save.currentStage);
        }

        // ---------------------------------------------------------------------------------------------

        IEnumerator SolveStage3Balance(PlaytestBot bot)
        {
            var rings = new[] { Find<SymbolRing>("Ring_s3_1"), Find<SymbolRing>("Ring_s3_2"), Find<SymbolRing>("Ring_s3_3") };
            var solution = new[] { SymbolId.Eye, SymbolId.Wave, SymbolId.Anchor };
            var seal = Find<SymbolLock>("Seal_s3_calibration_lock");
            var heartGate = Find<SlidingGate>("Gate_Heart");

            Assert.IsFalse(bot.CanReach(new Vector2(95f, 10f), 1f), "Heart hall must be locked until the calibration seal is solved");

            yield return bot.Use(Find<Inscription>("Tablet_s3_calibration"));
            for (int i = 0; i < 3; i++)
            {
                int guard = 0;
                while (rings[i].Current != solution[i] && guard++ < 8) yield return bot.Use(rings[i]);
            }
            yield return bot.Use(seal);
            Assert.IsTrue(seal.IsSolved);
            yield return WaitUntil(() => heartGate.IsOpen, 12f, "heart gate");

            var vL = Find<Valve>("Valve_s3_vl");
            var vR = Find<Valve>("Valve_s3_vr");
            var vM = Find<Valve>("Valve_s3_vm");
            var vM1 = Find<Valve>("Valve_s3_vm1");
            var balance = Object.FindFirstObjectByType<BalanceGroup>();
            var coreGate = Find<SlidingGate>("Gate_Core");

            Assert.IsFalse(bot.CanReach(new Vector2(95f, 36f), 1f), "Core chamber must be locked until the conduits are balanced");

            yield return bot.Use(vL);
            yield return bot.Use(vM);
            yield return bot.Use(vM1);
            yield return bot.Use(vR);
            yield return WaitUntil(() => balance.IsLatched, 15f, "conduits balanced");
            yield return WaitUntil(() => coreGate.IsOpen, 12f, "core chamber to open");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Stage3_RestoreTheBalance_Ending()
        {
            GameManager.Instance.Save.currentStage = 3;
            yield return LoadScene("Stage3");
            var bot = new PlaytestBot();
            yield return SolveStage3Balance(bot);

            // premature seal is refused (valves are open)
            var seal = Find<EndingTerminal>("Terminal_Seal");
            var restore = Find<EndingTerminal>("Terminal_Restore");
            Assert.IsFalse(seal.ConditionMet());
            Assert.IsTrue(restore.ConditionMet());

            yield return bot.Use(restore);
            Time.timeScale = 1f;
            yield return WaitForSceneChange("Ending", 15f);
            Assert.AreEqual(EndingType.Restore, GameManager.Instance.PendingEnding);
            Assert.AreEqual((int)EndingType.Restore, GameManager.Instance.Save.endingReached);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Stage3_SealTheSource_Ending()
        {
            GameManager.Instance.Save.currentStage = 3;
            yield return LoadScene("Stage3");
            var bot = new PlaytestBot();
            yield return SolveStage3Balance(bot);

            var restore = Find<EndingTerminal>("Terminal_Restore");
            var seal = Find<EndingTerminal>("Terminal_Seal");

            // seal needs the source isolated: close the three conduit valves
            yield return bot.Use(seal);
            Assert.AreNotEqual(EndingType.Seal, GameManager.Instance.PendingEnding, "Sealing with open valves must be refused");

            yield return bot.Use(Find<Valve>("Valve_s3_vl"));
            yield return bot.Use(Find<Valve>("Valve_s3_vr"));
            yield return bot.Use(Find<Valve>("Valve_s3_vm"));
            Assert.IsFalse(restore.ConditionMet(), "Restore must be refused once the conduits are closed");
            Assert.IsTrue(seal.ConditionMet());

            yield return bot.Use(seal);
            Time.timeScale = 1f;
            yield return WaitForSceneChange("Ending", 15f);
            Assert.AreEqual(EndingType.Seal, GameManager.Instance.PendingEnding);
        }

        // ---------------------------------------------------------------------------------------------

        [UnityTest, Timeout(300000)]
        public IEnumerator Checkpoint_IsSaved_AndRestartReturnsThere()
        {
            yield return LoadScene("Stage1");
            var bot = new PlaytestBot();
            var cp = Find<Checkpoint>("Checkpoint_0");
            yield return bot.GoTo(cp.transform.position + Vector3.up * 1.2f, 0.6f, "checkpoint 0");
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, GameManager.Instance.Save.checkpointIndex);
            Vector2 checkpointSpawn = cp.SpawnPosition;

            Time.timeScale = 1f;
            GameManager.Instance.RestartFromCheckpoint();
            yield return new WaitForSecondsRealtime(2f);
            yield return LoadSceneWait();
            var player = PlayerController.Instance;
            Assert.Less(Vector2.Distance(player.Position, checkpointSpawn), 1.5f, "Player should respawn at the checkpoint");
        }

        static IEnumerator LoadSceneWait()
        {
            float t = 0f;
            while ((LevelController.Instance == null || PlayerController.Instance == null) && t < 10f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PauseMenu_PausesAndResumes_AndInputIsIgnoredWhilePaused()
        {
            yield return LoadScene("Stage1");
            Time.timeScale = 1f;
            var pause = Object.FindFirstObjectByType<PauseMenu>();
            Assert.IsNotNull(pause);
            yield return new WaitForSeconds(0.3f);

            pause.Pause();
            Assert.IsTrue(PauseMenu.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            Vector2 before = PlayerController.Instance.Position;
            GameInput.OverrideMove = Vector2.right;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(before.x, PlayerController.Instance.Position.x, 0.01f, "Explorer must not move while paused");

            pause.Resume();
            Assert.IsFalse(PauseMenu.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(PlayerController.Instance.Position.x, before.x + 0.3f, "Explorer should swim again after resuming");
        }

        [Test]
        public void Save_RoundTrips_Flags_Discoveries_AndStage()
        {
            var data = new SaveData { currentStage = 2, highestStage = 2, checkpointIndex = 3 };
            data.SetFlag("s1_seal_open", true);
            data.SetFlag("valve_s2_v1", true);
            data.MarkDiscovered("s1_intro");
            SaveSystem.Write(data);

            var loaded = SaveSystem.Load();
            Assert.AreEqual(2, loaded.currentStage);
            Assert.AreEqual(3, loaded.checkpointIndex);
            Assert.IsTrue(loaded.HasFlag("s1_seal_open"));
            Assert.IsTrue(loaded.HasFlag("valve_s2_v1"));
            Assert.IsTrue(loaded.discovered.Contains("s1_intro"));
            Assert.IsFalse(loaded.HasFlag("nothing"));
        }

        [Test]
        public void FlowRule_PressureIsSharedEquallyBetweenOpenValves()
        {
            // pure model check on the arabic shaper and the equal-split rule via a tiny network
            var go = new GameObject("TestNet");
            var net = go.AddComponent<FlowNetwork>();
            var src = new GameObject("S").AddComponent<FlowNode>();
            src.kind = FlowNodeKind.Source; src.sourcePressure = 6f; src.startsPowered = true;
            var a = new GameObject("A").AddComponent<FlowNode>();
            var b = new GameObject("B").AddComponent<FlowNode>();
            var c = new GameObject("C").AddComponent<FlowNode>();
            net.nodes = new[] { src, a, b, c };
            net.edges = new[]
            {
                new FlowEdge { from = src, to = a }, new FlowEdge { from = src, to = b }, new FlowEdge { from = src, to = c }
            };
            // Powered is set in Awake which ran on AddComponent in play mode
            net.Recalculate();
            Assert.AreEqual(2f, a.Pressure, 0.001f);
            Assert.AreEqual(2f, b.Pressure, 0.001f);
            Assert.AreEqual(2f, c.Pressure, 0.001f);
            Object.Destroy(go);
        }

        [Test]
        public void ArabicShaper_JoinsLetters_AndReverses()
        {
            string shaped = ArabicShaper.Shape("مدينة");
            Assert.AreEqual(5, shaped.Length);
            // visual order is reversed: last letter (final teh marbuta) first, first letter (initial meem) last
            Assert.AreEqual((char)0xFE94, shaped[0]);
            Assert.AreEqual((char)0xFEE3, shaped[4]);
        }
    }
}

