using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BeneathTheTide.Tests
{
    /// <summary>Checks that the game is fully bilingual: no missing translations, correct Arabic layout, Arabic gameplay UI.</summary>
    public class LocalizationTests
    {
        [SetUp]
        public void SetUp()
        {
            Loc.SetLanguage(Language.English, false);
            SaveSystem.OverridePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "btt_loc_" + System.Guid.NewGuid().ToString("N") + ".json");
            GameManager.Instance.ResetSave();
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Loc.SetLanguage(Language.English, false);
            if (System.IO.File.Exists(SaveSystem.FilePath)) System.IO.File.Delete(SaveSystem.FilePath);
            SaveSystem.OverridePath = null;
            Time.timeScale = 1f;
        }

        static string Arabic(string key) => Loc.Get(key, Language.Arabic);

        [Test]
        public void EveryTableEntry_HasEnglishAndArabic_AndArabicReallyIsArabic()
        {
            int count = 0;
            foreach (var key in Loc.Keys)
            {
                count++;
                string en = Loc.Get(key, Language.English);
                string ar = Loc.Get(key, Language.Arabic);
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), "English missing for " + key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(ar), "Arabic missing for " + key);
                Assert.IsTrue(RtlText.ContainsArabic(ar), "Arabic text for " + key + " contains no Arabic letters");
                if (!key.StartsWith("menu.language") && !key.StartsWith("settings.language"))
                    Assert.IsFalse(RtlText.ContainsArabic(en), "English text for " + key + " contains Arabic letters");
            }
            Assert.Greater(count, 100, "Expected a full string table");
        }

        [Test]
        public void ArabicStrings_HaveNoDiacritics_BecauseUnityTextCannotPlaceCombiningMarks()
        {
            foreach (var key in Loc.Keys)
            {
                foreach (char c in Arabic(key))
                    Assert.IsFalse((c >= 0x064B && c <= 0x0652) || c == 0x0670, key + " contains a diacritic (U+" + ((int)c).ToString("X4") + ")");
            }
        }

        [Test]
        public void ShapedArabic_NeverContainsEmptyCharacters()
        {
            foreach (var key in Loc.Keys)
            {
                foreach (char c in RtlText.ToVisual(Arabic(key).Replace("\n", " ")))
                    Assert.AreNotEqual('\0', c, key + " produced an empty glyph");
            }
            // hamza after a joining letter: isolated form, not nothing
            Assert.AreEqual((char)0xFE80, ArabicShaper.ShapeLogical("شيء")[2]);
        }

        [Test]
        public void ArabicStrings_OnlyUseGlyphsTheArabicFontHas()
        {
            var font = UiKit.Arabic;
            Assert.IsNotNull(font);
            var missing = new List<string>();
            foreach (var key in Loc.Keys)
            {
                string visual = RtlText.ToVisual(Arabic(key).Replace("\n", " "));
                foreach (char c in visual)
                {
                    if (c == ' ' || c == '\n') continue;
                    if (!font.HasCharacter(c)) missing.Add(key + ": U+" + ((int)c).ToString("X4"));
                }
            }
            Assert.IsEmpty(missing, "Glyphs missing in font " + font.name + ":\n" + string.Join("\n", missing));
        }

        [Test]
        public void RtlText_ReversesWordOrder_ShapesLetters_AndKeepsLatinRunsLeftToRight()
        {
            string visual = RtlText.ToVisual("E التالي");
            Assert.IsTrue(visual.EndsWith("E"), "The key hint E must sit at the right edge: " + visual);
            Assert.AreEqual((char)0xFEF2, visual[0], "Last letter (final yeh) must be drawn leftmost");

            string run = RtlText.ToVisual("اضغط W A S D الآن");
            int w = run.IndexOf("W A S D", System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(w, 0, "Latin run must stay in left-to-right order: " + run);

            string brackets = RtlText.ToVisual("(أو)");
            Assert.AreEqual('(', brackets[0]);
            Assert.AreEqual(')', brackets[brackets.Length - 1]);
        }

        [Test]
        public void RtlText_Layout_WrapsLongTextIntoSeveralLines()
        {
            string longText = Arabic("s3_log_experiment.1"); // one of the longest Arabic entries
            string wrapped = RtlText.Layout(longText, UiKit.Arabic, 22, 300f);
            Assert.Greater(wrapped.Split('\n').Length, 2, "Long Arabic text should wrap: " + wrapped);

            string single = RtlText.Layout(Arabic("menu.quit"), UiKit.Arabic, 22, 300f);
            Assert.AreEqual(1, single.Split('\n').Length);
        }

        [Test]
        public void LigaturesAndHamzaForms_AreShaped()
        {
            // lam + alef must become one ligature glyph (FEFB isolated / FEFC final)
            Assert.AreEqual(1, ArabicShaper.ShapeLogical("لا").Length);
            Assert.AreEqual((char)0xFEFB, ArabicShaper.ShapeLogical("لا")[0]);
            Assert.AreEqual((char)0xFEF7, ArabicShaper.ShapeLogical("لأ")[0]);
        }

        [Test]
        public void SwitchingLanguage_ChangesLookups_AndRaisesTheEvent()
        {
            int changed = 0;
            System.Action handler = () => changed++;
            Loc.Changed += handler;
            Loc.SetLanguage(Language.Arabic, false);
            Assert.AreEqual(Arabic("menu.quit"), Loc.T("menu.quit"));
            Assert.AreEqual("اكتملت المرحلة 2", Loc.T("hud.stage_complete", 2));
            Loc.SetLanguage(Language.English, false);
            Assert.AreEqual("Quit", Loc.T("menu.quit"));
            Assert.AreEqual("Stage 2 complete", Loc.T("hud.stage_complete", 2));
            Loc.Changed -= handler;
            Assert.AreEqual(2, changed);
        }

        // -----------------------------------------------------------------------------------------------

        static IEnumerator Load(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
            float t = 0f;
            while (LevelController.Instance == null && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSeconds(0.5f);
        }

        static void AssertKey(string key, List<string> problems)
        {
            if (string.IsNullOrEmpty(key) || !Loc.Has(key)) { problems.Add("missing key '" + key + "'"); return; }
            if (string.IsNullOrWhiteSpace(Loc.Get(key, Language.English))) problems.Add(key + " has no English");
            if (string.IsNullOrWhiteSpace(Loc.Get(key, Language.Arabic))) problems.Add(key + " has no Arabic");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AllTextKeysUsedByTheStages_ExistInBothLanguages()
        {
            var problems = new List<string>();
            foreach (var stage in new[] { "Stage1", "Stage2", "Stage3" })
            {
                yield return Load(stage);
                AssertKey("stage." + LevelController.Instance.stage + ".name", problems);
                AssertKey(LevelController.Instance.subtitleKey, problems);

                foreach (var ins in Object.FindObjectsByType<Inscription>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    AssertKey(ins.inscriptionId + ".title", problems);
                    for (int i = 1; i <= ins.pageCount; i++) AssertKey(ins.inscriptionId + "." + i, problems);
                    AssertKey(ins.promptKey, problems);
                }
                foreach (var v in Object.FindObjectsByType<Valve>(FindObjectsInactive.Include, FindObjectsSortMode.None)) AssertKey(v.labelKey, problems);
                foreach (var s in Object.FindObjectsByType<SymbolLock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    AssertKey(s.solvedKey, problems);
                    AssertKey(s.failKey, problems);
                    AssertKey(s.hintKey, problems);
                    AssertKey(s.sealPromptKey, problems);
                }
                foreach (var f in Object.FindObjectsByType<FlowSink>(FindObjectsInactive.Include, FindObjectsSortMode.None)) AssertKey(f.overMessageKey, problems);
                foreach (var r in Object.FindObjectsByType<RevealOnActivate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!string.IsNullOrEmpty(r.toastKey)) AssertKey(r.toastKey, problems);
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ArabicGameplay_ShowsShapedRightToLeftTextInTheHud()
        {
            Loc.SetLanguage(Language.Arabic, false);
            yield return Load("Stage1");
            yield return ScreenshotTests.Stand(new Vector2(31f, 3.5f));

            var pillar = ScreenshotTests.Find<Inscription>("Pillar_s1_pillar_eye");
            var interactor = PlayerController.Instance.GetComponent<PlayerInteractor>();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(interactor.TryInteractWith(pillar));
            yield return new WaitForSeconds(0.5f);

            Text body = null, title = null;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.transform.parent != null && t.transform.parent.name == "InscriptionPanel")
                {
                    if (t.name == "Body") body = t;
                    if (t.name == "Title") title = t;
                }
            }
            Assert.IsNotNull(body);
            Assert.IsTrue(HasShapedArabic(body.text), "Body should contain shaped Arabic forms, got: " + body.text);
            Assert.IsTrue(HasShapedArabic(title.text));
            Assert.AreEqual(UiKit.Arabic, body.font, "Arabic text must use the Arabic font");
            Assert.AreEqual(TextAnchor.UpperRight, body.alignment, "Arabic body text must be right-aligned");

            // switching back to English restores the left-aligned Latin text on the same open panel
            Loc.SetLanguage(Language.English, false);
            yield return null;
            yield return null;
        }

        static bool HasShapedArabic(string s)
        {
            foreach (char c in s) if (c >= 0xFE70 && c <= 0xFEFF) return true;
            return false;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator CaptureArabicFrames()
        {
            Loc.SetLanguage(Language.Arabic, false);

            yield return ScreenshotTests.Load(GameConstants.SceneMenu, false);
            yield return ScreenshotTests.Shot("ar_00_main_menu");

            yield return ScreenshotTests.Load("Stage1");
            yield return ScreenshotTests.Shot("ar_01_stage1_title_card");
            yield return new WaitForSeconds(5f);
            yield return ScreenshotTests.Stand(new Vector2(31f, 3.5f));
            var pillar = ScreenshotTests.Find<Inscription>("Pillar_s1_pillar_eye");
            PlayerController.Instance.GetComponent<PlayerInteractor>().TryInteractWith(pillar);
            yield return new WaitForSeconds(0.6f);
            yield return ScreenshotTests.Shot("ar_02_stage1_inscription");
            yield return ScreenshotTests.Stand(new Vector2(77f, 6.5f));
            yield return ScreenshotTests.Shot("ar_03_stage1_rings_prompt");

            var pause = Object.FindFirstObjectByType<PauseMenu>();
            pause.Pause();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return ScreenshotTests.Shot("ar_04_pause_menu");
            pause.Resume();

            GameManager.Instance.ResetSave();
            yield return ScreenshotTests.Load("Stage2");
            yield return new WaitForSeconds(5f);
            yield return ScreenshotTests.Stand(new Vector2(50f, 12f));
            ScreenshotTests.Find<Valve>("Valve_s2_v1").SetOpen(true, false);
            yield return new WaitForSeconds(1.5f);
            yield return ScreenshotTests.Shot("ar_05_stage2_overpressure_toast");
            ScreenshotTests.Find<Valve>("Valve_s2_v2").SetOpen(true, false);
            yield return ScreenshotTests.Stand(new Vector2(46f, 19f), 0.5f);
            yield return ScreenshotTests.Shot("ar_06_stage2_valve_prompt");

            GameManager.Instance.ResetSave();
            GameManager.Instance.Save.SetFlag("s3_calibration_lock", true);
            GameManager.Instance.Save.SetFlag("s3_balanced", true);
            yield return ScreenshotTests.Load("Stage3");
            yield return new WaitForSeconds(5f);
            yield return ScreenshotTests.Stand(new Vector2(88f, 35.2f), 1.2f);
            yield return ScreenshotTests.Shot("ar_07_stage3_core_prompt");
            yield return ScreenshotTests.Stand(new Vector2(91f, 35f), 0.5f);
            var logExp = ScreenshotTests.Find<Inscription>("Tablet_s3_log_experiment");
            PlayerController.Instance.GetComponent<PlayerInteractor>().TryInteractWith(logExp);
            yield return new WaitForSeconds(0.6f);
            yield return ScreenshotTests.Shot("ar_08_stage3_log_page1");

            GameManager.Instance.SetPendingEnding(EndingType.Restore);
            yield return ScreenshotTests.Load(GameConstants.SceneEnding, false);
            yield return new WaitForSeconds(7f);
            yield return ScreenshotTests.Shot("ar_09_ending_line");
            yield return new WaitForSeconds(16f);
            yield return ScreenshotTests.Shot("ar_10_ending_title");
        }
    }
}
