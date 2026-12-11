using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Stage 1 - The Sunken Gate. Teaches swimming, reading inscriptions and the rule that symbols have meanings.
    /// Puzzle: three pillars carry a symbol and a notch count; the seal wants Eye, Wave, Spiral (notch order).
    /// All text is in Resources/Localization/strings.json under the inscription ids used below.
    /// </summary>
    public static class Stage1Builder
    {
        public static readonly SymbolId[] Solution = { SymbolId.Eye, SymbolId.Wave, SymbolId.Spiral };

        public static string Build()
        {
            var bounds = new Rect(0f, 0f, 104f, 40f);
            var kit = LevelKit.Begin(1, bounds, new Vector2(4f, 12f));

            BuildTerrain(kit);
            BuildScenery(kit);
            BuildPuzzle(kit);
            return kit.Finish("Stage1");
        }

        static void BuildTerrain(LevelKit kit)
        {
            kit.Boundary();
            kit.Seabed(-4f, -4f, 108f, 2f);

            // overhang above the colonnade and the gate plaza
            kit.Solid(28f, 28f, 84f, 40f);
            kit.Solid(24f, 33f, 28f, 40f);

            // seabed mounds in the cove
            kit.Solid(9f, 2f, 14f, 3f, true);
            kit.Solid(19f, 2f, 23f, 4f, true);
            kit.Solid(33f, 2f, 36f, 3f, true);

            // colonnade: three broken walls force a gentle weave (over, under, over)
            kit.Solid(38f, 2f, 40f, 12f);
            kit.Solid(46f, 17f, 48f, 28f);
            kit.Solid(54f, 2f, 56f, 14f);

            // side chamber holding the third pillar (open on its left side)
            kit.Solid(58f, 12f, 72f, 15f);
            kit.Solid(58f, 23f, 72f, 25f);
            kit.Solid(70f, 15f, 72f, 23f);

            // the gate wall; the slab itself closes the opening between y=2 and y=14
            kit.Solid(84f, 14f, 88f, 40f);
        }

        static void BuildScenery(LevelKit kit)
        {
            kit.LightShaft(9f, 40f, 1.4f);
            kit.LightShaft(21f, 40f, 1.1f);
            kit.LightShaft(95f, 40f, 1.3f);
            kit.Bubbles(0f, 26f, 2f, 1f, 2.5f);
            kit.Bubbles(30f, 84f, 2f, 1f, 1.8f);
            kit.Bubbles(88f, 104f, 2f, 1f, 2f);

            kit.Decor("column", 16f, 2f);
            kit.Decor("column_broken", 25f, 2f);
            kit.Decor("arch", 31f, 2f, LevelKit.OrderScenery - 5);
            kit.Decor("column", 44f, 2f);
            kit.Decor("column_broken", 50f, 2f, LevelKit.OrderScenery, true);
            kit.Decor("statue", 61f, 2f);
            kit.Decor("column", 76f, 2f, LevelKit.OrderScenery - 5);
            kit.Decor("rubble", 13f, 2f);
            kit.Decor("rubble", 67f, 2f);
            kit.Decor("coral", 6f, 2f);
            kit.Decor("coral", 39f, 12f);
            kit.Decor("chain", 47f, 17f);
            for (float x = 3f; x < 100f; x += 7.5f) kit.Kelp(x + (x % 4), 2f, 0.9f);

            kit.Glow(new Vector2(86f, 8f), 3.2f, new Color(0.3f, 1f, 0.9f, 0.18f), LevelKit.OrderScenery - 3);
        }

        static void BuildPuzzle(LevelKit kit)
        {
            kit.AddCheckpoint(0, new Vector2(24f, 2f));
            kit.AddCheckpoint(1, new Vector2(68f, 2f));

            kit.Tablet("s1_intro", new Vector2(11f, 3f), 2);

            kit.Pillar("s1_pillar_eye", new Vector2(31f, 2f), SymbolId.Eye, 1);
            kit.Pillar("s1_pillar_anchor", new Vector2(42f, 2f), SymbolId.Anchor, 0);
            kit.Pillar("s1_pillar_wave", new Vector2(52f, 2f), SymbolId.Wave, 2);
            kit.Pillar("s1_pillar_star", new Vector2(62f, 2f), SymbolId.Star, 0);
            kit.Pillar("s1_pillar_spiral", new Vector2(66f, 15f), SymbolId.Spiral, 3);

            kit.Tablet("s1_seal_rule", new Vector2(74f, 2f), 2);

            var gate = kit.Gate("Entrance", new Vector2(86f, 8f), new Vector2(4f, 12f), new Vector2(0f, 12f));

            // distant central structure, revealed when the gate opens
            var tower = kit.Decor("tower_far", 112f, 2f, LevelKit.OrderMid + 5, false, 1.6f);
            tower.gameObject.AddComponent<ParallaxLayer>().follow = new Vector2(0.7f, 0f);
            var towerGlow = kit.Glow(new Vector2(112f, 14f), 7f, new Color(0.3f, 1f, 0.9f, 0.25f), LevelKit.OrderMid + 4, false);
            towerGlow.gameObject.AddComponent<ParallaxLayer>().follow = new Vector2(0.7f, 0f);
            var reveal = tower.gameObject.AddComponent<RevealOnActivate>();
            reveal.renderers = new[] { tower, towerGlow };
            reveal.toastKey = "reveal.tower";

            var rings = new SymbolRing[3];
            var starts = new[] { SymbolId.Anchor, SymbolId.Star, SymbolId.Anchor };
            for (int i = 0; i < 3; i++) rings[i] = kit.Ring("s1_" + (i + 1), new Vector2(74f + i * 3.6f, 9f), starts[i]);

            var seal = kit.Seal("s1_seal_open", new Vector2(77.6f, 5.2f));
            seal.rings = rings;
            seal.solution = Solution;
            seal.targets = new MonoBehaviour[] { gate, reveal };
            seal.solvedKey = "lock.solved.s1";
            seal.failKey = "lock.fail";
            seal.hintKey = "lock.hint.s1";

            kit.Tablet("s1_descent", new Vector2(92f, 2f), 2);

            kit.Exit(new Rect(98f, 2f, 6f, 12f), "Descent");
        }
    }
}
