using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Stage 3 - The City's Heart. Combines both earlier rules.
    ///  1. Calibration lock (symbols from stage 1): Eye (the Source), Wave (the flow), Anchor (balance).
    ///  2. The Heart's source gives 6 measures, divided between three conduits that each need 1.5-2.5, all at once.
    ///     Open vL, vR, vM and vM1 with vM2 closed -> 2 / 2 / 2. Holding it opens the core chamber.
    ///  3. In the core: Restore (needs the three conduits balanced) or Seal (needs vL, vR, vM closed).
    /// </summary>
    public static class Stage3Builder
    {
        public static readonly SymbolId[] Solution = { SymbolId.Eye, SymbolId.Wave, SymbolId.Anchor };

        public static string Build()
        {
            var bounds = new Rect(0f, 0f, 140f, 48f);
            var kit = LevelKit.Begin(3, bounds, new Vector2(4f, 8f));

            BuildTerrain(kit);
            BuildScenery(kit);
            BuildCalibration(kit, out var heartGate, out var calibrationTargets);
            BuildHeart(kit, heartGate, calibrationTargets);
            return kit.Finish("Stage3");
        }

        static void BuildTerrain(LevelKit kit)
        {
            kit.UseBackWall();
            kit.Boundary();
            kit.Seabed(-4f, -4f, 144f, 2f);

            kit.Solid(-4f, 28f, 22f, 48f);                // entry ceiling
            kit.Solid(22f, 12f, 24f, 48f);                // wall between entry and calibration room (doorway below y=12)
            kit.Solid(24f, 30f, 50f, 48f);                // calibration ceiling
            kit.Solid(50f, 14f, 52f, 48f);                // wall above the heart gate (gate fills y=2..14)
            kit.Solid(52f, 46f, 144f, 48f);               // heart hall ceiling

            // the core chamber: floor with a door gap (x=92..98), side walls
            kit.Solid(84f, 32f, 92f, 34f);
            kit.Solid(98f, 32f, 106f, 34f);
            kit.Solid(82f, 34f, 84f, 46f);
            kit.Solid(106f, 34f, 108f, 46f);

            // ledge carrying the middle conduit
            kit.Solid(78f, 22f, 92f, 24f);

            // ruins to swim around in the hall
            kit.Solid(68f, 2f, 73f, 6f, true);
            kit.Solid(117f, 2f, 122f, 6f, true);
            kit.Solid(106f, 18f, 110f, 20f);
            kit.Solid(66f, 30f, 72f, 32f);
            kit.Solid(116f, 30f, 122f, 32f);
            kit.Solid(10f, 2f, 15f, 4f, true);
            kit.Solid(35f, 2f, 40f, 4f, true);
        }

        static void BuildScenery(LevelKit kit)
        {
            kit.LightShaft(94f, 46f, 1.8f);
            kit.Bubbles(0f, 22f, 2f, 1f, 1.5f);
            kit.Bubbles(24f, 50f, 2f, 1f, 1.5f);
            kit.Bubbles(54f, 138f, 2f, 1f, 2.5f);

            kit.Decor("column", 6f, 2f);
            kit.Decor("column_broken", 18f, 2f);
            kit.Decor("column", 26f, 2f);
            kit.Decor("column", 47f, 2f);
            kit.Decor("arch", 56f, 2f, LevelKit.OrderScenery - 5);
            kit.Decor("column_broken", 76f, 2f);
            kit.Decor("column", 112f, 2f);
            kit.Decor("arch", 128f, 2f, LevelKit.OrderScenery - 5);
            kit.Decor("statue", 8f, 2f);
            kit.Decor("statue", 41f, 4f);
            kit.Decor("rubble", 22f, 2f);
            kit.Decor("rubble", 100f, 2f);
            for (float x = 4f; x < 138f; x += 10f) kit.Kelp(x + (x % 4), 2f, 0.8f);
        }

        // ------------------------------------------------------------------------------------ calibration

        static void BuildCalibration(LevelKit kit, out SlidingGate heartGate, out MonoBehaviour[] pendingTargets)
        {
            kit.AddCheckpoint(0, new Vector2(18f, 2f));
            kit.AddCheckpoint(1, new Vector2(44f, 2f));

            kit.Tablet("s3_heart", new Vector2(12f, 4f), 2);

            kit.Tablet("s3_calibration", new Vector2(28f, 2f), 2);

            heartGate = kit.Gate("Heart", new Vector2(51f, 8f), new Vector2(2f, 12f), new Vector2(0f, 12f));

            var rings = new SymbolRing[3];
            var starts = new[] { SymbolId.Star, SymbolId.Wave, SymbolId.Spiral };
            for (int i = 0; i < 3; i++) rings[i] = kit.Ring("s3_" + (i + 1), new Vector2(32f + i * 3.6f, 9f), starts[i]);

            var seal = kit.Seal("s3_calibration_lock", new Vector2(35.6f, 5.2f));
            seal.rings = rings;
            seal.solution = Solution;
            seal.solvedKey = "lock.solved.s3";
            seal.failKey = "lock.fail";
            seal.hintKey = "lock.hint.s3";

            kit.Tablet("s3_hall_rule", new Vector2(46f, 2f), 2);

            pendingTargets = new MonoBehaviour[] { seal };
        }

        // ---------------------------------------------------------------------------------------- heart

        static FlowSink Conduit(LevelKit kit, string name, float x, float baseY, FlowNode node, string id, out MechanismVisual visual)
        {
            var go = new GameObject("Conduit_" + name);
            go.transform.SetParent(kit.MechRoot, false);
            go.transform.position = new Vector3(x, baseY, 0f);
            var body = PrefabFactory.AddSprite(go, "Body", EditorAssets.Mech("conduit"), LevelKit.OrderMechanism, Vector3.zero);
            var glow = PrefabFactory.AddSprite(go, "Glow", EditorAssets.Mech("glow"), 2, new Vector3(0f, 1.25f, 0f), EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.4f));
            glow.transform.localScale = Vector3.one * 0.9f;
            visual = go.AddComponent<MechanismVisual>();
            visual.body = body;
            visual.glow = glow;

            var sink = node.gameObject.AddComponent<FlowSink>();
            sink.node = node;
            sink.minPressure = 1.5f;
            sink.maxPressure = 2.5f;
            sink.latch = false;
            sink.persistentId = id;
            sink.visual = visual;
            sink.overMessageKey = "sink.over.conduit";
            sink.underMessageKey = "sink.under.conduit";
            return sink;
        }

        static MechanismVisual Lamp(LevelKit kit, Vector2 position)
        {
            var go = new GameObject("BalanceLamp");
            go.transform.SetParent(kit.MechRoot, false);
            go.transform.position = position;

            const string lamps = "Mechanisms/Indicators/lamps.png";
            var off = kit.UsesArt ? ArtDb.Slice(lamps, "lamp_off") : null;
            if (off != null)
            {
                // package lamps: off / on / warn / error, 9 px each, shown at 2x so they read at a glance
                var lampBody = PrefabFactory.AddSprite(go, "Body", off, LevelKit.OrderMechanism, Vector3.zero);
                lampBody.transform.localScale = Vector3.one * 2f;
                var lampVisual = go.AddComponent<MechanismVisual>();
                lampVisual.body = lampBody;
                lampVisual.useSpriteStates = true;
                lampVisual.inactiveSprite = off;
                lampVisual.activeSprite = ArtDb.Slice(lamps, "lamp_on");
                lampVisual.solvedSprite = lampVisual.activeSprite;
                lampVisual.blockedSprite = ArtDb.Slice(lamps, "lamp_warn");
                lampVisual.unstableSprite = ArtDb.Slice(lamps, "lamp_error");
                return lampVisual;
            }

            var body = PrefabFactory.AddSprite(go, "Body", EditorAssets.Mech("pipe_joint"), LevelKit.OrderMechanism, Vector3.zero);
            var glow = PrefabFactory.AddSprite(go, "Glow", EditorAssets.Mech("glow"), 2, Vector3.zero, EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.5f));
            glow.transform.localScale = Vector3.one * 0.5f;
            var visual = go.AddComponent<MechanismVisual>();
            visual.body = body;
            visual.glow = glow;
            return visual;
        }

        static EndingTerminal EndingPost(LevelKit kit, EndingType type, Vector2 position, SymbolId mark)
        {
            var go = new GameObject("Terminal_" + type);
            go.transform.SetParent(kit.MechRoot, false);
            go.transform.position = position;

            const string touch = "Mechanisms/Switches/touch_panel.png";
            var touchInactive = kit.UsesArt ? ArtDb.Slice(touch, "touch_inactive") : null;
            var visual = go.AddComponent<MechanismVisual>();
            visual.startState = MechanismState.Active;
            if (touchInactive != null)
            {
                // package touch panel (inactive / active / blocked / unstable) with the matching glyph plate above it:
                // "resonance" for restarting the Heart, "seal" for sealing the Source
                var panel = PrefabFactory.AddSprite(go, "Body", touchInactive, LevelKit.OrderMechanism, new Vector3(0f, 0.9f, 0f));
                visual.body = panel;
                visual.useSpriteStates = true;
                visual.inactiveSprite = touchInactive;
                visual.activeSprite = ArtDb.Slice(touch, "touch_active");
                visual.solvedSprite = visual.activeSprite;
                visual.blockedSprite = ArtDb.Slice(touch, "touch_blocked");
                visual.unstableSprite = ArtDb.Slice(touch, "touch_unstable");
                var markSprite = PrefabFactory.GlyphByName(type == EndingType.Restore ? "resonance" : "seal", "solved");
                if (markSprite != null) PrefabFactory.AddSprite(go, "Mark", markSprite, 4, new Vector3(0f, 2.4f, 0f));
            }
            else
            {
                var body = PrefabFactory.AddSprite(go, "Body", EditorAssets.Mech("terminal"), LevelKit.OrderMechanism, Vector3.zero);
                var glow = PrefabFactory.AddSprite(go, "Glow", EditorAssets.Mech("glow"), 2, new Vector3(0f, 0.9f, 0f), EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.4f));
                glow.transform.localScale = Vector3.one * 0.6f;
                PrefabFactory.AddSprite(go, "Mark", EditorAssets.Mech("sym_" + mark.ToString().ToLowerInvariant()), 4, new Vector3(0f, 2.3f, 0f));
                visual.body = body;
                visual.glow = glow;
            }
            var terminal = go.AddComponent<EndingTerminal>();
            terminal.ending = type;
            terminal.visual = visual;
            terminal.interactRadius = 2f;
            return terminal;
        }

        static void BuildHeart(LevelKit kit, SlidingGate heartGate, MonoBehaviour[] calibrationTargets)
        {
            var seal = (SymbolLock)calibrationTargets[0];

            var netGo = new GameObject("FlowNetwork");
            netGo.transform.SetParent(kit.MechRoot, false);
            var network = netGo.AddComponent<FlowNetwork>();

            // nodes
            var source = kit.Node("HeartSource", FlowNodeKind.Source, new Vector2(95f, 3.5f), network, 6f);
            source.startsPowered = false;
            var pumpSprite = PrefabFactory.AddSprite(source.gameObject, "Pump", EditorAssets.Mech("pump"), 3, new Vector3(0f, -1.5f, 0f));
            var pumpGlow = PrefabFactory.AddSprite(source.gameObject, "Glow", EditorAssets.Mech("glow"), 2, Vector3.zero, EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.4f));
            pumpGlow.transform.localScale = Vector3.one * 1.2f;
            var pumpVisual = source.gameObject.AddComponent<MechanismVisual>();
            pumpVisual.body = pumpSprite;
            pumpVisual.glow = pumpGlow;
            source.visual = pumpVisual;

            var j0 = kit.Node("J0", FlowNodeKind.Junction, new Vector2(95f, 16f), network);
            var j1 = kit.Node("J1", FlowNodeKind.Junction, new Vector2(95f, 28f), network);
            var nL = kit.Node("CondL", FlowNodeKind.Sink, new Vector2(60f, 4.8f), network);
            var nR = kit.Node("CondR", FlowNodeKind.Sink, new Vector2(130f, 4.8f), network);
            var nM = kit.Node("CondM", FlowNodeKind.Sink, new Vector2(86f, 26.5f), network);
            var nV = kit.Node("Overflow", FlowNodeKind.Sink, new Vector2(104f, 28f), network);

            var sL = Conduit(kit, "Left", 60f, 2f, nL, "s3_cond_left", out var visL);
            var sR = Conduit(kit, "Right", 130f, 2f, nR, "s3_cond_right", out var visR);
            var sM = Conduit(kit, "Middle", 86f, 24f, nM, "s3_cond_middle", out var visM);

            var vent = PrefabFactory.AddSprite(nV.gameObject, "Vent", EditorAssets.Mech("vent"), LevelKit.OrderMechanism, Vector3.zero);
            vent.transform.localScale = Vector3.one * 1.2f;

            // valves (dead until the calibration lock is solved)
            var vL = kit.Valve("s3_vl", new Vector2(78f, 16f), network, false);
            var vR = kit.Valve("s3_vr", new Vector2(112f, 16f), network, false);
            var vM = kit.Valve("s3_vm", new Vector2(95f, 22f), network, false);
            var vM1 = kit.Valve("s3_vm1", new Vector2(90.5f, 28f), network, false);
            var vM2 = kit.Valve("s3_vm2", new Vector2(100f, 28f), network, false);

            // pipes
            var pSrc = kit.Pipe("Source", new Vector2(95f, 4f), new Vector2(95f, 16f));
            var pL = kit.Pipe("Left", new Vector2(95f, 16f), new Vector2(60f, 16f), new Vector2(60f, 4.8f));
            var pR = kit.Pipe("Right", new Vector2(95f, 16f), new Vector2(130f, 16f), new Vector2(130f, 4.8f));
            var pM = kit.Pipe("Main", new Vector2(95f, 16f), new Vector2(95f, 28f));
            var pM1 = kit.Pipe("Middle", new Vector2(95f, 28f), new Vector2(86f, 28f), new Vector2(86f, 26.5f));
            var pM2 = kit.Pipe("Overflow", new Vector2(95f, 28f), new Vector2(104f, 28f));

            // the pipe feeding a conduit shows its unstable look while that conduit is over-pressured
            pL.endSink = sL;
            pR.endSink = sR;
            pM1.endSink = sM;

            network.nodes = new[] { source, j0, j1, nL, nR, nM, nV };
            network.edges = new[]
            {
                new FlowEdge { label = "Source", from = source, to = j0, channel = pSrc },
                new FlowEdge { label = "Left", from = j0, to = nL, valve = vL, channel = pL },
                new FlowEdge { label = "Right", from = j0, to = nR, valve = vR, channel = pR },
                new FlowEdge { label = "Main", from = j0, to = j1, valve = vM, channel = pM },
                new FlowEdge { label = "Middle", from = j1, to = nM, valve = vM1, channel = pM1 },
                new FlowEdge { label = "Overflow", from = j1, to = nV, valve = vM2, channel = pM2 },
            };

            // gauges
            kit.Gauge(new Vector2(99f, 6f), source, null, 6f);
            kit.Gauge(new Vector2(91.4f, 19.4f), j0, null, 6f);
            kit.Gauge(new Vector2(99.6f, 25.6f), j1, null, 6f);
            kit.Gauge(new Vector2(63.6f, 5.4f), nL, sL, 6f);
            kit.Gauge(new Vector2(126.4f, 5.4f), nR, sR, 6f);
            kit.Gauge(new Vector2(89.8f, 25.2f), nM, sM, 6f);

            // consequences of an over-pressured conduit
            kit.Current("LeftSurge", new Rect(54f, 2f, 14f, 16f), new Vector2(3.4f, 0f)).drivenBySink = sL;
            kit.Current("RightSurge", new Rect(122f, 2f, 14f, 16f), new Vector2(-3.4f, 0f)).drivenBySink = sR;
            kit.Current("MiddleSurge", new Rect(76f, 24f, 20f, 10f), new Vector2(0f, -3.2f)).drivenBySink = sM;

            // balance indicators under the core door, and the core chamber itself
            var lamps = new[]
            {
                Lamp(kit, new Vector2(92.5f, 30.6f)), Lamp(kit, new Vector2(95f, 30.6f)), Lamp(kit, new Vector2(97.5f, 30.6f))
            };
            var coreGate = kit.Gate("Core", new Vector2(95f, 33f), new Vector2(6f, 2f), new Vector2(6.5f, 0f));

            var balanceGo = new GameObject("BalanceGroup");
            balanceGo.transform.SetParent(kit.MechRoot, false);
            var balance = balanceGo.AddComponent<BalanceGroup>();
            balance.persistentId = "s3_balanced";
            balance.sinks = new[] { sL, sM, sR };
            balance.indicators = lamps;
            balance.targets = new MonoBehaviour[] { coreGate };
            balance.holdSeconds = 2.5f;

            // the calibration lock wakes the hall: opens the gate, powers the source and every valve
            seal.targets = new MonoBehaviour[] { heartGate, source, vL, vR, vM, vM1, vM2 };

            BuildCore(kit, source, balance, new[] { vL, vR, vM });
        }

        /// <summary>
        /// The Heart's Resonance. With the art package it is the animated standing wave (dim / unstable / stable) that follows the
        /// real state of the system; without it, the generated placeholder disc.
        /// </summary>
        static void BuildResonance(LevelKit kit, FlowNode source, BalanceGroup balance)
        {
            var position = new Vector3(95f, 41f, 0f);
            var dim = kit.UsesArt ? ArtDb.Frames("VFX/Resonance/resonance_dim_96.png", "resonance_dim_96_") : new Sprite[0];
            if (dim.Length == 0)
            {
                var core = PrefabFactory.AddSprite(kit.MechRoot.gameObject, "HeartCore", EditorAssets.Mech("heart_core"), 2, position);
                core.transform.localScale = Vector3.one * 1.5f;
                return;
            }

            var go = new GameObject("Resonance");
            go.transform.SetParent(kit.MechRoot, false);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dim[0];
            sr.sortingOrder = 2;
            var animator = go.AddComponent<SpriteAnimator>();
            animator.target = sr;
            var view = go.AddComponent<ResonanceView>();
            view.animator = animator;
            view.dimFrames = dim;
            view.unstableFrames = ArtDb.Frames("VFX/Resonance/resonance_unstable_96.png", "resonance_unstable_96_");
            view.stableFrames = ArtDb.Frames("VFX/Resonance/resonance_stable_96.png", "resonance_stable_96_");
            view.renewedFrames = ArtDb.Frames("VFX/Resonance/resonance_renewed_96.png", "resonance_renewed_96_");
            view.fps = 8f;
            view.source = source;
            view.balance = balance;
        }
        static void BuildCore(LevelKit kit, FlowNode source, BalanceGroup balance, Valve[] conduitValves)
        {
            kit.AddCheckpoint(2, new Vector2(56f, 2f));
            kit.AddCheckpoint(3, new Vector2(95f, 34f));

            BuildResonance(kit, source, balance);
            kit.Glow(new Vector2(95f, 41f), 3.5f, new Color(0.3f, 1f, 0.9f, 0.35f), 1);

            // the two logs and the two ending terminals stand close together: nearest wins, so a modest radius is enough
            kit.Tablet("s3_log_experiment", new Vector2(91f, 34f), 2).interactRadius = 1.6f;

            kit.Tablet("s3_log_choice", new Vector2(99f, 34f), 2).interactRadius = 1.6f;

            var restore = EndingPost(kit, EndingType.Restore, new Vector2(87f, 34f), SymbolId.Anchor);
            restore.balance = balance;
            var seal = EndingPost(kit, EndingType.Seal, new Vector2(103f, 34f), SymbolId.Eye);
            seal.conduitValves = conduitValves;
        }
    }
}
