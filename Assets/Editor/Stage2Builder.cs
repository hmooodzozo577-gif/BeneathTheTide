using System.Collections.Generic;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Stage 2 - The Drowned Network. A pump feeds four valves; at every junction the pressure is shared equally
    /// between the open valves. Three gates each need a measured pressure.
    ///   G1 needs 1.5-2.5, G2 needs 1.5-2.5, G3 (the exit) needs 3.5-4.5. Pump = 4.
    /// Solution: open V1+V2 (G1 = 2), open V3 (G2 = 2), then V4 open, V3 closed, V1 closed (G3 = 4).
    /// </summary>
    public static class Stage2Builder
    {
        public static string Build()
        {
            var bounds = new Rect(0f, 0f, 140f, 44f);
            var kit = LevelKit.Begin(2, bounds, new Vector2(4f, 8f));

            BuildTerrain(kit);
            BuildScenery(kit);
            BuildNetwork(kit);
            BuildLore(kit);
            return kit.Finish("Stage2");
        }

        static void BuildTerrain(LevelKit kit)
        {
            kit.UseBackWall();
            kit.Boundary();
            kit.Seabed(-4f, -4f, 144f, 2f);

            // ceilings of each room
            kit.Solid(-4f, 30f, 28f, 44f);
            kit.Solid(28f, 34f, 64f, 44f);
            kit.Solid(64f, 40f, 92f, 44f);
            kit.Solid(92f, 40f, 114f, 44f);
            kit.Solid(114f, 20f, 144f, 44f);

            // doorway from the entry cave into the pump hall (the broken turbine sits in it)
            kit.Solid(26f, 16f, 28f, 44f);

            // G1 wall: pump hall | junction chamber
            kit.Solid(64f, 14f, 66f, 44f);

            // archive: floor, left wall (G2 sits in the gap y=20..28) and right wall shared with the exit door
            kit.Solid(90f, 18f, 112f, 20f);
            kit.Solid(90f, 28f, 92f, 44f);
            kit.Solid(112f, 14f, 114f, 44f);

            // rubble and low ruins to weave around
            kit.Solid(10f, 2f, 15f, 4f, true);
            kit.Solid(34f, 2f, 36f, 8f);
            kit.Solid(56f, 2f, 59f, 4f, true);
            kit.Solid(72f, 2f, 77f, 4f, true);
            kit.Solid(98f, 2f, 104f, 4f, true);
            kit.Solid(122f, 2f, 128f, 4f, true);
        }

        static void BuildScenery(LevelKit kit)
        {
            kit.LightShaft(14f, 30f, 1.0f);
            kit.Bubbles(0f, 26f, 2f, 1f, 1.5f);
            kit.Bubbles(30f, 62f, 2f, 1f, 2f);
            kit.Bubbles(68f, 88f, 2f, 1f, 1.5f);
            kit.Bubbles(116f, 140f, 2f, 1f, 1.5f);

            kit.Decor("column", 8f, 2f);
            kit.Decor("column_broken", 20f, 2f);
            kit.Decor("column", 40f, 2f);
            kit.Decor("column_broken", 52f, 2f, LevelKit.OrderScenery, true);
            kit.Decor("column", 70f, 2f);
            kit.Decor("column_broken", 85f, 2f);
            kit.Decor("rubble", 31f, 2f);
            kit.Decor("rubble", 82f, 2f);
            kit.Decor("rubble", 119f, 2f);
            kit.Decor("statue", 110.5f, 20f);
            kit.Decor("coral", 24f, 2f);
            kit.Decor("coral", 124f, 4f);
            kit.Decor("chain", 60f, 34f);
            kit.Decor("chain", 88f, 40f);
            for (float x = 4f; x < 138f; x += 9f) kit.Kelp(x + (x % 3), 2f, 0.8f);
        }

        static FlowEdge Edge(string label, FlowNode from, FlowNode to, Valve valve, FlowChannel channel)
        {
            return new FlowEdge { label = label, from = from, to = to, valve = valve, channel = channel };
        }

        static FlowSink Sink(LevelKit kit, string name, FlowNode node, float min, float max, string id, SlidingGate gate)
        {
            var sink = node.gameObject.AddComponent<FlowSink>();
            sink.node = node;
            sink.minPressure = min;
            sink.maxPressure = max;
            sink.latch = true;
            sink.holdSeconds = 1.2f;
            sink.persistentId = id;
            sink.targets = new MonoBehaviour[] { gate };
            sink.visual = gate.visual;
            sink.overMessageKey = "sink.over.gate";
            sink.underMessageKey = "sink.under.gate";
            return sink;
        }

        static void BuildNetwork(LevelKit kit)
        {
            var netGo = new GameObject("FlowNetwork");
            netGo.transform.SetParent(kit.MechRoot, false);
            var network = netGo.AddComponent<FlowNetwork>();

            // gates
            var g1 = kit.Gate("Cistern", new Vector2(65f, 8f), new Vector2(2f, 12f), new Vector2(0f, 12f));
            var g2 = kit.Gate("Archive", new Vector2(91f, 24f), new Vector2(2f, 8f), new Vector2(0f, 8f));
            var g3 = kit.Gate("Descent", new Vector2(113f, 8f), new Vector2(2f, 12f), new Vector2(0f, 12f));

            // nodes
            var source = kit.Node("Pump", FlowNodeKind.Source, new Vector2(46f, 3.5f), network, 4f);
            var pumpSprite = PrefabFactory.AddSprite(source.gameObject, "Pump", EditorAssets.Mech("pump"), 3, new Vector3(0f, -1.5f, 0f));
            var pumpGlow = PrefabFactory.AddSprite(source.gameObject, "Glow", EditorAssets.Mech("glow"), 2, Vector3.zero, EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.4f));
            pumpGlow.transform.localScale = Vector3.one * 1.1f;
            var pumpVisual = source.gameObject.AddComponent<MechanismVisual>();
            pumpVisual.body = pumpSprite;
            pumpVisual.glow = pumpGlow;
            source.visual = pumpVisual;

            var j1 = kit.Node("J1", FlowNodeKind.Junction, new Vector2(46f, 16f), network);
            var j2 = kit.Node("J2", FlowNodeKind.Junction, new Vector2(80f, 26f), network);
            var n1 = kit.Node("G1", FlowNodeKind.Sink, new Vector2(61f, 11f), network);
            var n2 = kit.Node("G2", FlowNodeKind.Sink, new Vector2(88.5f, 23f), network);
            var n3 = kit.Node("G3", FlowNodeKind.Sink, new Vector2(108f, 12f), network);

            var s1 = Sink(kit, "G1", n1, 1.5f, 2.5f, "s2_gate_cistern", g1);
            var s2 = Sink(kit, "G2", n2, 1.5f, 2.5f, "s2_gate_archive", g2);
            var s3 = Sink(kit, "G3", n3, 3.5f, 4.5f, "s2_gate_descent", g3);

            // valves
            var v1 = kit.Valve("s2_v1", new Vector2(53f, 16f), network);
            var v2 = kit.Valve("s2_v2", new Vector2(46f, 21f), network);
            var v3 = kit.Valve("s2_v3", new Vector2(84f, 26f), network);
            var v4 = kit.Valve("s2_v4", new Vector2(97f, 36f), network);

            // pipes (drawn behind everything; pulses show the flow)
            var pSrc = kit.Pipe("Pump", new Vector2(46f, 4f), new Vector2(46f, 16f));
            var p1 = kit.Pipe("V1", new Vector2(46f, 16f), new Vector2(61f, 16f), new Vector2(61f, 11f));
            var p2 = kit.Pipe("V2", new Vector2(46f, 16f), new Vector2(46f, 26f), new Vector2(80f, 26f));
            var p3 = kit.Pipe("V3", new Vector2(80f, 26f), new Vector2(88.5f, 26f), new Vector2(88.5f, 23f));
            var p4 = kit.Pipe("V4", new Vector2(80f, 26f), new Vector2(80f, 36f), new Vector2(108f, 36f), new Vector2(108f, 12f));

            // the pipe feeding a gate shows its unstable look while that gate is over-pressured
            p1.endSink = s1;
            p3.endSink = s2;
            p4.endSink = s3;

            network.nodes = new[] { source, j1, j2, n1, n2, n3 };
            network.edges = new[]
            {
                Edge("Pump to J1", source, j1, null, pSrc),
                Edge("V1", j1, n1, v1, p1),
                Edge("V2", j1, j2, v2, p2),
                Edge("V3", j2, n2, v3, p3),
                Edge("V4", j2, n3, v4, p4),
            };

            // gauges: junction pressures and every gate's safe band
            kit.Gauge(new Vector2(50f, 6.5f), source, null, 6f);
            kit.Gauge(new Vector2(44f, 18.6f), j1, null, 6f);
            kit.Gauge(new Vector2(80f, 28.6f), j2, null, 6f);
            kit.Gauge(new Vector2(59.8f, 8.5f), n1, s1, 6f);
            kit.Gauge(new Vector2(87.2f, 19.8f), n2, s2, 6f);
            kit.Gauge(new Vector2(108.8f, 9.2f), n3, s3, 6f);

            // consequences of too much pressure: an unstable corridor in front of each gate
            kit.Current("CisternSurge", new Rect(50f, 2f, 14f, 12f), new Vector2(-3.4f, 0f)).drivenBySink = s1;
            kit.Current("ArchiveSurge", new Rect(76f, 16f, 14f, 14f), new Vector2(-3.4f, 0f)).drivenBySink = s2;
            kit.Current("DescentSurge", new Rect(94f, 2f, 18f, 16f), new Vector2(-3.4f, 0f)).drivenBySink = s3;

            // malfunctioning turbine in the doorway: pulses on a timer, passable in the quiet moments
            var pulse = kit.Current("BrokenTurbine", new Rect(20f, 2f, 10f, 14f), new Vector2(-3.4f, 0f));
            pulse.pulsing = true;
            pulse.pulseOnSeconds = 2.2f;
            pulse.pulseOffSeconds = 3.6f;
            var turbine = PrefabFactory.AddSprite(kit.MechRoot.gameObject, "BrokenTurbine", EditorAssets.Mech("turbine"),
                LevelKit.OrderSolid + 2, new Vector3(27f, 17.2f, 0f));
            turbine.transform.localScale = Vector3.one * 1.3f;
            var sway = turbine.gameObject.AddComponent<SwayAnimator>();
            sway.degrees = 40f;
            sway.speed = 7f;

            kit.Exit(new Rect(130f, 2f, 8f, 14f), "Descent");
        }

        static void BuildLore(LevelKit kit)
        {
            kit.AddCheckpoint(0, new Vector2(20f, 2f));
            kit.AddCheckpoint(1, new Vector2(38f, 2f));
            kit.AddCheckpoint(2, new Vector2(70f, 2f));
            kit.AddCheckpoint(3, new Vector2(118f, 2f));

            // text for every tablet is in Resources/Localization/strings.json
            kit.Tablet("s2_network", new Vector2(8f, 2f), 2);
            kit.Tablet("s2_surge_day", new Vector2(33f, 2f), 2);
            // what each valve feeds (the valves hang high in the pump hall; this tablet stands below them)
            kit.Tablet("s2_valve_map", new Vector2(42f, 2f), 1);
            kit.Tablet("s2_gate_rule", new Vector2(57f, 4f), 2);
            kit.Tablet("s2_junction", new Vector2(73f, 4f), 2);
            kit.Tablet("s2_log_council", new Vector2(95f, 20f), 2);
            kit.Tablet("s2_log_surge", new Vector2(100f, 20f), 2);
            kit.Tablet("s2_log_veyra", new Vector2(104.5f, 20f), 2);
            // the exit door's own sign: how to send it the whole pump
            kit.Tablet("s2_exit_rule", new Vector2(106.5f, 2f), 1);
            kit.Tablet("s2_descent", new Vector2(122f, 4f), 2);
        }
    }
}