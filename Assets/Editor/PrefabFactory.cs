using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Builds the reusable prefabs (player, checkpoint, tablets, rings, valves, gauges, HUD systems). When the art package is
    /// imported every prefab uses it; any single missing sprite falls back to the generated placeholder for that object.
    /// </summary>
    public static class PrefabFactory
    {
        public const string Folder = "Assets/Prefabs";

        const string Explorer = "Characters/Explorer/explorer_sheet.png";
        const string Glyphs = "Mechanisms/Symbols/symbol_tiles_12x5.png";

        public static string PathOf(string prefabName) => Folder + "/" + prefabName + ".prefab";

        public static GameObject Load(string prefabName) => AssetDatabase.LoadAssetAtPath<GameObject>(PathOf(prefabName));

        public static SpriteRenderer AddSprite(GameObject parent, string childName, Sprite sprite, int order, Vector3 localPos, Material material = null, Color? color = null)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(parent.transform, false);
            child.transform.localPosition = localPos;
            var sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (material != null) sr.sharedMaterial = material;
            if (color.HasValue) sr.color = color.Value;
            return sr;
        }

        static GameObject Save(GameObject go, string prefabName)
        {
            Directory.CreateDirectory(Path.GetFullPath(Folder));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PathOf(prefabName));
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static void BuildAll()
        {
            Player();
            Checkpoint();
            Tablet();
            PillarClue();
            SymbolRing();
            SymbolSeal();
            Valve();
            PressureGauge();
            GameSystems();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------------------------------------- art lookup

        /// <summary>
        /// Glyph plates of the package, by how the game's five symbols map onto the package's twelve glyphs:
        /// Wave = tide (wave lines), Spiral = cycle (a turning arc), Eye = origin ("it watches the Source"),
        /// Anchor = seed (an anchor-shaped mark), Star = break (an unfinished, cracked mark).
        /// </summary>
        public static Sprite GlyphSprite(SymbolId symbol, string state)
        {
            string name;
            switch (symbol)
            {
                case SymbolId.Wave: name = "tide"; break;
                case SymbolId.Spiral: name = "cycle"; break;
                case SymbolId.Eye: name = "origin"; break;
                case SymbolId.Anchor: name = "seed"; break;
                default: name = "break"; break;
            }
            return ArtDb.Slice(Glyphs, "tile_" + name + "_" + state);
        }

        /// <summary>A glyph plate by its package name (tide, depth, pressure, resonance, gate, cycle, flow, origin, city, seed, seal, break).</summary>
        public static Sprite GlyphByName(string glyphName, string state) => ArtDb.Slice(Glyphs, "tile_" + glyphName + "_" + state);

        static Sprite[] GlyphSet(string state)
        {
            var set = new Sprite[5];
            for (int i = 0; i < 5; i++) set[i] = GlyphSprite((SymbolId)i, state);
            return set;
        }

        static AnimClip Clip(string prefix, float fps, bool loop)
        {
            var frames = ArtDb.Frames(Explorer, prefix);
            return new AnimClip { frames = frames, fps = fps, loop = loop };
        }

        static Sprite Halo(string name) => ArtDb.Slice("VFX/halos.png", name);

        // --------------------------------------------------------------------------------------------------- player

        static void Player()
        {
            var go = new GameObject("Player");
            go.AddComponent<Rigidbody2D>();
            var cap = go.AddComponent<CapsuleCollider2D>();
            cap.direction = CapsuleDirection2D.Horizontal;
            cap.size = new Vector2(1.05f, 0.72f);
            cap.sharedMaterial = EditorAssets.Slippery;
            var controller = go.AddComponent<PlayerController>();

            bool art = ArtDb.Frames(Explorer, "explorer_swim_h_").Length > 0;
            var firstFrame = art ? ArtDb.Frames(Explorer, "explorer_idle_float_").FirstOrDefault() : EditorAssets.Char("player_swim_0");
            var body = AddSprite(go, "Visual", firstFrame, 20, Vector3.zero);
            var animator = body.gameObject.AddComponent<PlayerAnimator>();
            animator.body = body;
            animator.controller = controller;

            if (art)
            {
                // clip table from the package sidecar (explorer_sheet.json)
                animator.idle = Clip("explorer_idle_float_", 8f, true);
                animator.swimHorizontal = Clip("explorer_swim_h_", 12f, true);
                animator.swimUp = Clip("explorer_swim_up_", 10f, true);
                animator.swimDown = Clip("explorer_swim_down_", 10f, true);
                animator.turn = Clip("explorer_turn_", 14f, false);
                animator.interact = Clip("explorer_interact_", 10f, false);
                animator.inspect = Clip("explorer_inspect_", 8f, true);
                animator.discovery = Clip("explorer_discovery_", 10f, false);
                animator.startle = Clip("explorer_startle_", 12f, false);
            }
            else
            {
                animator.idle = new AnimClip { frames = new[] { EditorAssets.Char("player_idle_0"), EditorAssets.Char("player_idle_1") }, fps = 2.5f, loop = true };
                animator.swimHorizontal = new AnimClip
                {
                    frames = new[]
                    {
                        EditorAssets.Char("player_swim_0"), EditorAssets.Char("player_swim_1"),
                        EditorAssets.Char("player_swim_2"), EditorAssets.Char("player_swim_3")
                    },
                    fps = 9f,
                    loop = true
                };
                animator.interact = new AnimClip { frames = new[] { EditorAssets.Char("player_interact") }, fps = 2.5f, loop = false };
                animator.maxTiltDegrees = 38f;
            }

            // a faint halo keeps the dark-teal explorer readable against dark water
            var halo = art ? Halo("halo_cyan_S") : null;
            var light = halo != null
                ? AddSprite(go, "Light", halo, 19, Vector3.zero, null, new Color(1f, 1f, 1f, 0.55f))
                : AddSprite(go, "Light", EditorAssets.Mech("glow"), 19, Vector3.zero, EditorAssets.GlowMaterial, new Color(0.5f, 0.9f, 1f, 0.22f));
            light.transform.localScale = Vector3.one * (halo != null ? 1.2f : 1.6f);

            var bubbles = new GameObject("Bubbles");
            bubbles.transform.SetParent(go.transform, false);
            var trail = bubbles.AddComponent<BubbleTrail>();
            trail.material = EditorAssets.BubbleMaterial;
            trail.animator = animator;
            if (art)
            {
                trail.sheetColumns = 3;
                trail.color = new Color(1f, 1f, 1f, 0.8f);
                trail.tankOffset = new Vector2(-0.75f, 0.45f);
            }

            var interactor = go.AddComponent<PlayerInteractor>();
            interactor.animator = animator;
            Save(go, "Player");
        }

        // ------------------------------------------------------------------------------------------------ checkpoint

        static void Checkpoint()
        {
            var go = new GameObject("Checkpoint");
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2.4f, 3.2f);
            box.offset = new Vector2(0f, 1.3f);
            var cp = go.AddComponent<Checkpoint>();

            var lanternOff = ArtDb.Slice("Interactables/tide_lantern.png", "lantern_inactive");
            var lanternOn = ArtDb.Frames("Interactables/tide_lantern.png", "lantern_active_");
            bool art = lanternOff != null && lanternOn.Length > 0;

            cp.offSprite = art ? lanternOff : EditorAssets.Mech("checkpoint_off");
            cp.onSprite = art ? lanternOn[0] : EditorAssets.Mech("checkpoint_on");
            if (art) { cp.onFrames = lanternOn; cp.onFps = 6f; }
            // the lantern's empty bottom rows are sunk into the ground so it stands on it instead of hovering
            cp.crystal = AddSprite(go, "Crystal", cp.offSprite, 3, new Vector3(0f, art ? -ArtDb.BottomPadUnits(lanternOff) : 0f, 0f));

            var halo = art ? Halo("halo_cyan_S") : null;
            cp.glow = halo != null
                ? AddSprite(go, "Glow", halo, 2, new Vector3(0f, 1.5f, 0f), null, new Color(1f, 1f, 1f, 0.9f))
                : AddSprite(go, "Glow", EditorAssets.Mech("glow"), 2, new Vector3(0f, 1.1f, 0f), EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.5f));
            cp.glow.transform.localScale = Vector3.one * (halo != null ? 0.8f : 0.8f);
            cp.glow.gameObject.AddComponent<LightPulse>();
            var spawn = new GameObject("Spawn");
            spawn.transform.SetParent(go.transform, false);
            spawn.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            cp.spawnPoint = spawn.transform;
            Save(go, "Checkpoint");
        }

        // ----------------------------------------------------------------------------------------- tablets / pillars

        static void Tablet()
        {
            var go = new GameObject("Tablet");
            var ins = go.AddComponent<Inscription>();
            ins.interactRadius = 1.8f; // measured from the drawn body (see Interactable.DistanceTo)

            var idle = ArtDb.Slice("Interactables/tablet_small.png", "tablet_idle");
            var read = ArtDb.Slice("Interactables/tablet_small.png", "tablet_read");
            bool art = idle != null && read != null;
            var body = AddSprite(go, "Sprite", art ? idle : EditorAssets.Mech("terminal"), 2, new Vector3(0f, art ? -ArtDb.BottomPadUnits(idle) : 0f, 0f));
            if (art)
            {
                ins.visual = body;
                ins.idleSprite = idle;
                ins.readSprite = read;
            }

            var halo = art ? Halo("halo_amber") : null;
            var glow = halo != null
                ? AddSprite(go, "Glow", halo, 1, new Vector3(0f, 0.9f, 0f), null, new Color(1f, 1f, 1f, 0.6f))
                : AddSprite(go, "Glow", EditorAssets.Mech("glow"), 1, new Vector3(0f, 0.9f, 0f), EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.35f));
            glow.transform.localScale = Vector3.one * (halo != null ? 0.45f : 0.5f);
            glow.gameObject.AddComponent<LightPulse>().target = glow;
            Save(go, "Tablet");
        }

        static void PillarClue()
        {
            var go = new GameObject("PillarClue");
            var ins = go.AddComponent<Inscription>();
            ins.interactRadius = 2.2f; // from the drawn pillar and its glyph, so the glyph can be read from beside it

            var pillar = ArtDb.Single("Environment/Props/pillar_full_64.png");
            bool art = pillar != null;
            // the package pillar has 3 empty rows under its base: sink them so the pillar stands on the seabed
            AddSprite(go, "Sprite", art ? pillar : EditorAssets.Mech("pillar"), 2, new Vector3(0f, art ? -ArtDb.BottomPadUnits(pillar) : 0f, 0f));

            float symbolY = art ? 5.0f : 3.1f;
            var halo = art ? Halo("halo_amber") : null;
            var haloSr = halo != null
                ? AddSprite(go, "Halo", halo, 3, new Vector3(0f, symbolY, 0f), null, new Color(1f, 1f, 1f, 0.6f))
                : AddSprite(go, "Halo", EditorAssets.Mech("glow"), 3, new Vector3(0f, symbolY, 0f), EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.45f));
            haloSr.transform.localScale = Vector3.one * (halo != null ? 0.55f : 0.55f);
            haloSr.gameObject.AddComponent<LightPulse>();
            // the five puzzle symbols are the clear generated icons (the package glyph plates were too abstract to tell apart)
            var symbol = AddSprite(go, "Symbol", EditorAssets.Mech("sym_wave"), 4, new Vector3(0f, symbolY, 0f));
            symbol.transform.localScale = Vector3.one * 1.5f;
            Save(go, "PillarClue");
        }

        // --------------------------------------------------------------------------------------- rings / seal / valve

        static void SymbolRing()
        {
            var go = new GameObject("SymbolRing");
            var ring = go.AddComponent<SymbolRing>();
            ring.interactRadius = 2f; // from the ring's edge: beside it, above it or below it
            var visual = go.AddComponent<MechanismVisual>();

            var states = "Mechanisms/Rings/ring_R24_states.png";
            var inactive = ArtDb.Slice(states, "ring_R24_inactive");
            bool art = inactive != null;

            var rotor = AddSprite(go, "Rotor", art ? inactive : EditorAssets.Mech("ring_base"), 3, Vector3.zero);
            // the glyph sits in a scaled holder: SymbolRing pulses the glyph's own scale back to 1 after a turn
            var holder = new GameObject("GlyphHolder");
            holder.transform.SetParent(go.transform, false);
            holder.transform.localScale = Vector3.one * (art ? 1.3f : 1f);
            var glyph = AddSprite(holder, "Glyph", EditorAssets.Mech("sym_anchor"), 4, Vector3.zero);

            if (art)
            {
                // the five symbols are the clear generated icons; state is shown by colour (aqua / amber when solved / rust when refused)
                ring.symbolSprites = new[]
                {
                    EditorAssets.Mech("sym_wave"), EditorAssets.Mech("sym_spiral"), EditorAssets.Mech("sym_eye"),
                    EditorAssets.Mech("sym_anchor"), EditorAssets.Mech("sym_star")
                };
                ring.solvedColor = new Color32(240, 205, 130, 255);
                ring.unstableColor = new Color32(201, 84, 58, 255);
                ring.rotateBody = false;
                visual.useSpriteStates = true;
                visual.inactiveSprite = inactive;
                visual.activeSprite = ArtDb.Slice(states, "ring_R24_active");
                visual.blockedSprite = ArtDb.Slice(states, "ring_R24_blocked");
                visual.unstableSprite = ArtDb.Slice(states, "ring_R24_unstable");
                visual.solvedSprite = visual.activeSprite;
            }
            else
            {
                var glow = AddSprite(go, "Glow", EditorAssets.Mech("glow"), 2, Vector3.zero, EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.4f));
                glow.transform.localScale = Vector3.one * 0.9f;
                ring.symbolSprites = new[]
                {
                    EditorAssets.Mech("sym_wave"), EditorAssets.Mech("sym_spiral"), EditorAssets.Mech("sym_eye"),
                    EditorAssets.Mech("sym_anchor"), EditorAssets.Mech("sym_star")
                };
                visual.glow = glow;
            }

            ring.rotor = rotor.transform;
            ring.glyph = glyph;
            ring.visual = visual;
            visual.body = rotor;
            Save(go, "SymbolRing");
        }

        static void SymbolSeal()
        {
            var go = new GameObject("SymbolSeal");
            var seal = go.AddComponent<SymbolLock>();
            seal.interactRadius = 2f;
            var visual = go.AddComponent<MechanismVisual>();

            var touch = "Mechanisms/Switches/touch_panel.png";
            var inactive = ArtDb.Slice(touch, "touch_inactive");
            bool art = inactive != null;
            var body = AddSprite(go, "Plate", art ? inactive : EditorAssets.Mech("seal_plate"), 3, Vector3.zero);
            visual.body = body;
            if (art)
            {
                visual.useSpriteStates = true;
                visual.inactiveSprite = inactive;
                visual.activeSprite = ArtDb.Slice(touch, "touch_active");
                visual.blockedSprite = ArtDb.Slice(touch, "touch_blocked");
                visual.unstableSprite = ArtDb.Slice(touch, "touch_unstable");
                visual.solvedSprite = visual.activeSprite;
            }
            else
            {
                var glow = AddSprite(go, "Glow", EditorAssets.Mech("glow"), 2, Vector3.zero, EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.4f));
                glow.transform.localScale = Vector3.one * 0.8f;
                visual.glow = glow;
            }
            seal.visual = visual;
            Save(go, "SymbolSeal");
        }

        static void Valve()
        {
            var go = new GameObject("Valve");
            var valve = go.AddComponent<Valve>();
            valve.interactRadius = 2f;
            var visual = go.AddComponent<MechanismVisual>();

            var states = "Mechanisms/Valves/valve_states.png";
            var inactive = ArtDb.Slice(states, "valve_inactive");
            var turn = ArtDb.Frames("Mechanisms/Valves/valve_active_turn.png", "valve_active_turn_");
            bool art = inactive != null;

            var wheel = AddSprite(go, "Wheel", art ? inactive : EditorAssets.Mech("valve_closed"), 3, Vector3.zero);
            valve.wheel = wheel;
            valve.visual = visual;
            visual.body = wheel;

            if (art)
            {
                valve.closedSprite = inactive;
                valve.openSprite = ArtDb.Slice(states, "valve_active");
                valve.turnFrames = turn;
                valve.turnFps = 16f;
                visual.useSpriteStates = true;
                visual.inactiveSprite = inactive;
                visual.activeSprite = valve.openSprite;
                visual.blockedSprite = ArtDb.Slice(states, "valve_blocked");
                visual.unstableSprite = ArtDb.Slice(states, "valve_unstable");
            }
            else
            {
                var glow = AddSprite(go, "Glow", EditorAssets.Mech("glow"), 2, Vector3.zero, EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.4f));
                glow.transform.localScale = Vector3.one * 0.6f;
                valve.closedSprite = EditorAssets.Mech("valve_closed");
                valve.openSprite = EditorAssets.Mech("valve_open");
                visual.glow = glow;
            }
            Save(go, "Valve");
        }

        static void PressureGauge()
        {
            var go = new GameObject("PressureGauge");
            var gauge = go.AddComponent<PressureGauge>();
            gauge.pixel = EditorAssets.Mech("pixel");
            Save(go, "PressureGauge");
        }

        static void GameSystems()
        {
            var go = new GameObject("GameSystems");
            var hud = go.AddComponent<GameHud>();
            hud.vignetteSprite = EditorAssets.Ui("vignette");
            go.AddComponent<PauseMenu>();
            Save(go, "GameSystems");
        }
    }
}
