using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// Scene-building toolbox used by the three stage builders: terrain blocks, scenery, pipes, gates and prefab
    /// placement. Every call produces ordinary scene objects that can be moved or edited by hand afterwards.
    /// </summary>
    public class LevelKit
    {
        public const int OrderBackground = -100;
        public const int OrderFar = -90;
        public const int OrderMid = -80;
        public const int OrderScenery = -40;
        public const int OrderPipe = -20;
        public const int OrderMechanism = 3;
        public const int OrderSolid = 10;
        public const int OrderForeground = 30;

        static readonly string[] SkyBottom = { "041a2b", "03161d", "02060f" };

        public readonly int Stage;
        public readonly Rect Bounds;
        public Transform SolidsRoot { get; private set; }
        public Transform SceneryRoot { get; private set; }
        public Transform MechRoot { get; private set; }
        public LevelController Level { get; private set; }
        public CameraRig Camera { get; private set; }
        public PlayerController Player { get; private set; }

        readonly List<Checkpoint> checkpoints = new List<Checkpoint>();
        string stageId => "s" + Stage;

        /// <summary>True when the final art package is imported; otherwise every builder falls back to the placeholders.</summary>
        public bool UsesArt { get; }

        // terrain cells collected from Solid() and turned into tiles in Finish()
        readonly HashSet<Vector2Int> masonryCells = new HashSet<Vector2Int>();
        readonly HashSet<Vector2Int> bedrockCells = new HashSet<Vector2Int>();
        bool backWall;

        // conduit tiles collected from Pipe() and turned into sprites in Finish()
        class PipeCellData
        {
            public int mask;
            public readonly List<FlowChannel> owners = new List<FlowChannel>();
        }
        readonly Dictionary<Vector2Int, PipeCellData> pipeCells = new Dictionary<Vector2Int, PipeCellData>();

        LevelKit(int stage, Rect bounds)
        {
            Stage = stage;
            Bounds = bounds;
            UsesArt = ArtDb.Available;
        }

        /// <summary>Stage 2 and 3 are interiors: the wall behind the playable space is drawn with back-wall tiles.</summary>
        public void UseBackWall() => backWall = true;

        /// <summary>Centre of the 16-pixel cell containing a point (pipes and valves share this grid).</summary>
        public static Vector2 CellCenter(Vector2 p) => new Vector2(Mathf.Floor(p.x) + 0.5f, Mathf.Floor(p.y) + 0.5f);

        // ------------------------------------------------------------------------------------------ set-up

        public static LevelKit Begin(int stage, Rect bounds, Vector2 playerStart)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var kit = new LevelKit(stage, bounds);
            kit.BuildCamera();
            kit.BuildRoots();
            kit.BuildBackground();
            kit.BuildSystems(playerStart);
            return kit;
        }

        void BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = PixelCanvas.Hex(SkyBottom[Stage - 1]);
            go.AddComponent<AudioListener>();
            Camera = go.AddComponent<CameraRig>();
            Camera.bounds = Bounds;
        }

        void BuildRoots()
        {
            var solids = new GameObject("Solids");
            solids.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var composite = solids.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
            composite.sharedMaterial = EditorAssets.Slippery;
            SolidsRoot = solids.transform;
            SceneryRoot = new GameObject("Scenery").transform;
            MechRoot = new GameObject("Mechanisms").transform;
        }

        struct ParallaxSpec
        {
            public string file;
            public float speed; // package convention: 0 = fixed to the screen, 1 = moves with the world
            public int order;

            public ParallaxSpec(string file, float speed, int order)
            {
                this.file = file;
                this.speed = speed;
                this.order = order;
            }
        }

        // Layer files and speeds come from the package (README / import guide); the sorting orders place the back-wall
        // tilemap (stages 2 and 3) between the wall gradient and the rib / column silhouettes. The package draws its "near"
        // layer in front of everything; here it sits just behind the mechanisms and the explorer (order 1) because in the
        // first rendered frames it hid rings, valves and the player.
        static ParallaxSpec[] ParallaxFor(int stage)
        {
            switch (stage)
            {
                case 1:
                    return new[]
                    {
                        new ParallaxSpec("par_stage1_01_water", 0f, -100), new ParallaxSpec("par_stage1_02_far_ruins", 0.15f, -95),
                        new ParallaxSpec("par_stage1_03_rays", 0.25f, -90), new ParallaxSpec("par_stage1_04_mid_ruins", 0.4f, -85),
                        new ParallaxSpec("par_stage1_05_snow", 0.6f, -55), new ParallaxSpec("par_stage1_06_near_kelp", 1.25f, 1)
                    };
                case 2:
                    return new[]
                    {
                        new ParallaxSpec("par_stage2_01_wall", 0f, -100), new ParallaxSpec("par_stage2_02_far_ribs", 0.12f, -85),
                        new ParallaxSpec("par_stage2_03_mid_ribs", 0.3f, -80), new ParallaxSpec("par_stage2_04_snow", 0.5f, -55),
                        new ParallaxSpec("par_stage2_05_near_pipes", 1.3f, 1)
                    };
                default:
                    return new[]
                    {
                        new ParallaxSpec("par_stage3_01_void", 0f, -100), new ParallaxSpec("par_stage3_02_far_rings", 0.1f, -85),
                        new ParallaxSpec("par_stage3_03_mid_columns", 0.28f, -80), new ParallaxSpec("par_stage3_04_snow", 0.5f, -55),
                        new ParallaxSpec("par_stage3_05_near_pipes", 1.3f, 1)
                    };
            }
        }

        /// <summary>The package's 480x270 layers, tiled sideways, following the camera by (1 - speed) so far layers drift slowly.</summary>
        void BuildArtBackground()
        {
            var bg = new GameObject("Background").transform;
            const float layerHeight = 270f / 16f;
            foreach (var spec in ParallaxFor(Stage))
            {
                // the marine-snow layers are a screen full of single bright pixels: the busiest and most tiring part of the view
                if (spec.file.Contains("_snow")) continue;

                string rel = "Environment/Parallax/Stage" + Stage + "/" + spec.file + ".png";
                // the far layers are heavily dithered (a checker of two colours); at 4x that shimmers and tires the eyes, so they are
                // softened into smooth gradients (the near foreground layer keeps its crisp pixels)
                int passes = spec.file.Contains("_near_") ? 0 : spec.file.Contains("_mid_") ? 1 : spec.file.Contains("_far_") ? 2 : 3;
                var sprite = passes > 0 ? SoftArt.Get(rel, passes) : null;
                if (sprite == null) sprite = ArtDb.Single(rel);
                if (sprite == null) continue;
                var sr = NewSprite(spec.file, sprite, spec.order, bg);
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(Mathf.Max(64f, Bounds.width * Mathf.Abs(spec.speed) + 48f), layerHeight);
                sr.transform.position = new Vector3(Bounds.center.x, Bounds.center.y, 0f);
                sr.gameObject.AddComponent<ParallaxLayer>().follow = new Vector2(1f - spec.speed, 1f);
            }
        }

        void BuildBackground()
        {
            if (UsesArt)
            {
                BuildArtBackground();
                return;
            }

            var bg = new GameObject("Background").transform;

            var gradient = NewSprite("Gradient", EditorAssets.Env("bg_gradient_" + stageId), OrderBackground, bg);
            gradient.transform.position = Bounds.center;
            gradient.transform.localScale = new Vector3((Bounds.width + 60f) / 0.125f, (Bounds.height + 40f) / 4f, 1f);

            var far = NewSprite("FarLayer", EditorAssets.Env("bg_far_" + stageId), OrderFar, bg);
            far.drawMode = SpriteDrawMode.Tiled;
            far.tileMode = SpriteTileMode.Continuous;
            far.size = new Vector2(Bounds.width * 0.1f + 48f, 27f);
            far.transform.position = Bounds.center;
            far.gameObject.AddComponent<ParallaxLayer>().follow = new Vector2(0.9f, 0.9f);

            var mid = NewSprite("MidLayer", EditorAssets.Env("bg_mid_" + stageId), OrderMid, bg);
            mid.drawMode = SpriteDrawMode.Tiled;
            mid.tileMode = SpriteTileMode.Continuous;
            mid.size = new Vector2(Bounds.width * 0.5f + 48f, 9f);
            mid.transform.position = new Vector3(Bounds.center.x, Bounds.yMin + 1f, 0f);
            mid.gameObject.AddComponent<ParallaxLayer>().follow = new Vector2(0.5f, 0f);
        }

        void BuildSystems(Vector2 playerStart)
        {
            var systems = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.Load("GameSystems"));
            systems.name = "GameSystems";

            var player = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.Load("Player"));
            player.name = "Player";
            player.transform.position = playerStart;
            Player = player.GetComponent<PlayerController>();

            var levelGo = new GameObject("LevelController");
            Level = levelGo.AddComponent<LevelController>();
            Level.stage = Stage;
            Level.subtitleKey = "stage." + Stage + ".subtitle";
            Level.player = Player;
            Level.cameraRig = Camera;
            var start = new GameObject("PlayerStart");
            start.transform.SetParent(levelGo.transform, false);
            start.transform.position = playerStart;
            Level.playerStart = start.transform;

            Camera.target = player.transform;
        }

        public string Finish(string sceneName)
        {
            if (UsesArt)
            {
                BuildTerrainTiles();
                BuildBackWallTiles();
                BuildPipeCells();
            }
            Level.checkpoints = checkpoints.ToArray();
            Directory.CreateDirectory(Path.GetFullPath("Assets/Scenes"));
            string path = "Assets/Scenes/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), path);
            return path;
        }

        // ------------------------------------------------------------------------------------- primitives

        SpriteRenderer NewSprite(string objectName, Sprite sprite, int order, Transform parent)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        Sprite StoneSprite => EditorAssets.Env("tile_stone_" + stageId);

        /// <summary>Solid terrain block from (x0,y0) to (x1,y1). Merged into one composite collider.</summary>
        public GameObject Solid(float x0, float y0, float x1, float y1, bool sand = false, bool visible = true)
        {
            if (UsesArt)
            {
                // the collider and the tiles share the 16-pixel grid
                x0 = TerrainTiles.Snap(x0); y0 = TerrainTiles.Snap(y0); x1 = TerrainTiles.Snap(x1); y1 = TerrainTiles.Snap(y1);
                if (visible) AddTerrainCells((int)x0, (int)y0, (int)x1, (int)y1, sand);
            }

            float w = x1 - x0, h = y1 - y0;
            var go = new GameObject(sand ? "Seabed" : "Rock");
            go.transform.SetParent(SolidsRoot, false);
            go.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(w, h);
            box.compositeOperation = Collider2D.CompositeOperation.Merge;

            if (visible && !UsesArt)
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sand ? EditorAssets.Env("tile_sand") : StoneSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(w, h);
                sr.sortingOrder = OrderSolid;
            }
            return go;
        }

        /// <summary>Seabed: sand block with a ragged sandy cap on top.</summary>
        public void Seabed(float x0, float y0, float x1, float topY)
        {
            Solid(x0, y0, x1, topY, true);
            if (UsesArt) return; // the bedrock tiles carry their own top edge
            var cap = NewSprite("SandCap", EditorAssets.Env("sand_cap"), OrderSolid + 1, SceneryRoot);
            cap.drawMode = SpriteDrawMode.Tiled;
            cap.tileMode = SpriteTileMode.Continuous;
            cap.size = new Vector2(x1 - x0, 0.5f);
            cap.transform.position = new Vector3((x0 + x1) / 2f, topY, 0f);
        }

        // ------------------------------------------------------------------------------------------ scenery

        // placeholder decor name -> package prop (the variant is picked by position so repeated props differ)
        static readonly Dictionary<string, string[]> DecorMap = new Dictionary<string, string[]>
        {
            { "column", new[] { "Environment/Props/pillar_full_64.png", "Environment/Props/pillar_cracked_64.png" } },
            { "column_broken", new[] { "Environment/Props/pillar_broken_a.png", "Environment/Props/pillar_broken_b.png", "Environment/Props/pillar_stub.png" } },
            { "arch", new[] { "Environment/Props/arch_64.png" } },
            { "rubble", new[] { "Environment/Props/rubble_a.png", "Environment/Props/rubble_b.png", "Environment/Props/rubble_c.png" } },
            { "coral", new[] { "Environment/Flora/tube_coral.png", "Environment/Flora/sea_fan_coral.png", "Environment/Flora/tube_coral_warm.png" } },
        };

        // decor the package has no counterpart for and the game does not need (a carved head, hanging chains)
        static readonly HashSet<string> DecorSkippedWithArt = new HashSet<string> { "statue", "chain", "mural" };

        public SpriteRenderer Decor(string spriteName, float x, float baseY, int order = OrderScenery, bool flipX = false, float scale = 1f)
        {
            if (UsesArt)
            {
                if (DecorSkippedWithArt.Contains(spriteName)) return null;
                if (DecorMap.TryGetValue(spriteName, out var files))
                {
                    var art = ArtDb.Single(files[Mathf.Abs(Mathf.RoundToInt(x)) % files.Length]);
                    if (art != null)
                    {
                        var prop = NewSprite(spriteName, art, order, SceneryRoot);
                        // sink the prop by the sprite's empty bottom rows so its base touches the ground instead of hovering
                        prop.transform.position = new Vector3(x, baseY - ArtDb.BottomPadUnits(art), 0f);
                        prop.flipX = flipX;
                        return prop;
                    }
                }
            }

            var sr = NewSprite(spriteName, EditorAssets.Env(spriteName), order, SceneryRoot);
            sr.transform.position = new Vector3(x, baseY, 0f);
            sr.transform.localScale = Vector3.one * scale;
            sr.flipX = flipX;
            return sr;
        }

        public void Kelp(float x, float baseY, float scale = 1f)
        {
            if (UsesArt)
            {
                // kelp, seagrass and the odd glowing anemone, all animated sheets from the package
                int pick = Mathf.Abs(Mathf.RoundToInt(x * 7f)) % 10;
                string file = pick < 6 ? "Environment/Flora/kelp_tall_sway.png" : pick < 9 ? "Environment/Flora/seagrass_sway.png" : "Environment/Flora/anemone_glow_sway.png";
                var frames = ArtDb.Sheet(file);
                if (frames.Length > 0)
                {
                    var plant = NewSprite("Flora", frames[0], OrderScenery + 5, SceneryRoot);
                    plant.transform.position = new Vector3(x, baseY - ArtDb.BottomPadUnits(frames[0]), 0f);
                    plant.flipX = pick % 2 == 0;
                    var anim = plant.gameObject.AddComponent<SpriteAnimator>();
                    anim.target = plant;
                    anim.frames = frames;
                    anim.fps = 6f;
                    anim.randomizePhase = true;
                    return;
                }
            }

            var sr = Decor("kelp", x, baseY, OrderScenery + 5, false, scale);
            var sway = sr.gameObject.AddComponent<SwayAnimator>();
            sway.degrees = 5f;
            sway.speed = 0.8f + (x % 3) * 0.1f;
        }

        /// <summary>A soft light. With the package art this is one of its dithered halos (baked, palette-locked).</summary>
        public SpriteRenderer Glow(Vector2 position, float scale, Color color, int order = OrderForeground, bool pulse = true)
        {
            SpriteRenderer sr;
            var halo = UsesArt ? ArtDb.Slice("VFX/halos.png", "halo_cyan_L") : null;
            if (halo != null)
            {
                sr = NewSprite("Glow", halo, order, SceneryRoot);
                sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(color.a * 2f));
                sr.transform.localScale = Vector3.one * (scale * 4f / 3.125f);
            }
            else
            {
                sr = NewSprite("Glow", EditorAssets.Mech("glow"), order, SceneryRoot);
                sr.sharedMaterial = EditorAssets.GlowMaterial;
                sr.color = color;
                sr.transform.localScale = Vector3.one * scale;
            }
            sr.transform.position = position;
            if (pulse) sr.gameObject.AddComponent<LightPulse>().target = sr;
            return sr;
        }

        public void LightShaft(float x, float topY, float scale = 1f)
        {
            SpriteRenderer sr;
            var shaft = UsesArt ? ArtDb.Slice("VFX/light_shafts.png", "shaft_" + (Mathf.Abs(Mathf.RoundToInt(x)) % 3)) : null;
            if (shaft != null)
            {
                sr = NewSprite("LightShaft", shaft, OrderScenery - 10, SceneryRoot);
                sr.transform.position = new Vector3(x, topY, 0f);
            }
            else
            {
                sr = NewSprite("LightShaft", EditorAssets.Env("light_shaft"), OrderScenery - 10, SceneryRoot);
                sr.transform.position = new Vector3(x, topY, 0f);
                sr.transform.localScale = Vector3.one * scale;
            }
            var pulse = sr.gameObject.AddComponent<LightPulse>();
            pulse.target = sr;
            pulse.minAlpha = 0.5f;
            pulse.maxAlpha = 1f;
            pulse.speed = 0.5f;
            pulse.scaleVariation = 0f;
        }

        public void Bubbles(float x0, float x1, float y, float height, float rate)
        {
            var go = new GameObject("AmbientBubbles");
            go.transform.SetParent(SceneryRoot, false);
            go.transform.position = new Vector3((x0 + x1) / 2f, y, 0f);
            var amb = go.AddComponent<AmbientParticles>();
            amb.material = EditorAssets.BubbleMaterial;
            amb.area = new Vector2(x1 - x0, height);
            amb.ratePerSecond = rate;
            if (UsesArt)
            {
                amb.sheetColumns = 3;
                amb.color = new Color(1f, 1f, 1f, 0.8f);
            }
        }

        // ------------------------------------------------------------------------ terrain, back wall, conduits

        void AddTerrainCells(int x0, int y0, int x1, int y1, bool bedrock)
        {
            var set = bedrock ? bedrockCells : masonryCells;
            int minX = Mathf.FloorToInt(Bounds.xMin) - 4, maxX = Mathf.CeilToInt(Bounds.xMax) + 4;
            int minY = Mathf.FloorToInt(Bounds.yMin) - 4, maxY = Mathf.CeilToInt(Bounds.yMax) + 4;
            for (int x = Mathf.Max(x0, minX); x < Mathf.Min(x1, maxX); x++)
                for (int y = Mathf.Max(y0, minY); y < Mathf.Min(y1, maxY); y++)
                    set.Add(new Vector2Int(x, y));
        }

        Tilemap NewTilemap(string objectName, int order, Transform parent)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var tilemap = go.AddComponent<Tilemap>();
            var renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = order;
            return tilemap;
        }

        /// <summary>Blob-47 autotiles for rock (masonry) and seabed (bedrock). The existing colliders are not touched.</summary>
        void BuildTerrainTiles()
        {
            var masonry = TerrainTiles.LoadOrCreate("Environment/Tilesets/tiles_masonry_blob47.png", "masonry");
            var bedrock = TerrainTiles.LoadOrCreate("Environment/Tilesets/tiles_bedrock_blob47.png", "bedrock");
            if (masonry.Count == 0 || bedrock.Count == 0) return;

            var all = new HashSet<Vector2Int>(masonryCells);
            all.UnionWith(bedrockCells);

            var grid = new GameObject("TerrainGrid");
            grid.AddComponent<Grid>().cellSize = Vector3.one;
            var tilemap = NewTilemap("Terrain", OrderSolid, grid.transform);
            foreach (var cell in all)
            {
                bool isBedrock = bedrockCells.Contains(cell) && !masonryCells.Contains(cell);
                var tile = TerrainTiles.Pick(isBedrock ? bedrock : masonry, TerrainTiles.Mask(all, cell));
                if (tile != null) tilemap.SetTile(new Vector3Int(cell.x, cell.y, 0), tile);
            }
        }

        void BuildBackWallTiles()
        {
            if (!backWall) return;
            var tiles = TerrainTiles.LoadOrCreate("Environment/Tilesets/tiles_backwall_blob47.png", "backwall");
            if (!tiles.TryGetValue(255, out var full)) return;

            var grid = new GameObject("BackWallGrid");
            grid.AddComponent<Grid>().cellSize = Vector3.one;
            var tilemap = NewTilemap("BackWall", -90, grid.transform);
            for (int x = Mathf.FloorToInt(Bounds.xMin) - 2; x < Mathf.CeilToInt(Bounds.xMax) + 2; x++)
                for (int y = Mathf.FloorToInt(Bounds.yMin) - 2; y < Mathf.CeilToInt(Bounds.yMax) + 2; y++)
                    tilemap.SetTile(new Vector3Int(x, y, 0), full);
        }

        // 4-bit conduit masks of the package: N = 1, E = 2, S = 4, W = 8
        void AddPipeConnection(Vector2Int cell, int bit, FlowChannel owner)
        {
            if (!pipeCells.TryGetValue(cell, out var data)) pipeCells[cell] = data = new PipeCellData();
            data.mask |= bit;
            if (!data.owners.Contains(owner)) data.owners.Add(owner);
        }

        void ConnectPipeCells(Vector2Int a, Vector2Int b, FlowChannel owner)
        {
            var step = new Vector2Int(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
            if (step == Vector2Int.zero) return;
            int bitForward = step.y > 0 ? 1 : step.x > 0 ? 2 : step.y < 0 ? 4 : 8;
            int bitBack = step.y > 0 ? 4 : step.x > 0 ? 8 : step.y < 0 ? 1 : 2;
            for (var c = a; c != b; c += step)
            {
                AddPipeConnection(c, bitForward, owner);
                AddPipeConnection(c + step, bitBack, owner);
            }
        }

        void AddPipeCells(Vector2[] points, FlowChannel owner)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = Vector2Int.FloorToInt(CellCenter(points[i - 1]));
                var b = Vector2Int.FloorToInt(CellCenter(points[i]));
                if (a.x != b.x && a.y != b.y)
                {
                    var corner = new Vector2Int(b.x, a.y);
                    ConnectPipeCells(a, corner, owner);
                    ConnectPipeCells(corner, b, owner);
                }
                else
                {
                    ConnectPipeCells(a, b, owner);
                }
            }
        }

        static Sprite[] ConduitByMask(string file, string prefix)
        {
            var result = new Sprite[16];
            foreach (var s in ArtDb.Sheet(file))
            {
                if (!s.name.StartsWith(prefix, System.StringComparison.Ordinal)) continue;
                if (int.TryParse(s.name.Substring(prefix.Length), out int mask) && mask >= 0 && mask < 16) result[mask] = s;
            }
            return result;
        }

        /// <summary>One conduit tile per pipe cell, wired to a PipeNetworkView that swaps tiles with the real flow state.</summary>
        void BuildPipeCells()
        {
            if (pipeCells.Count == 0) return;
            var inactive = ConduitByMask("Mechanisms/Conduits/conduit_inactive.png", "conduit_inactive_m");
            var unstable = ConduitByMask("Mechanisms/Conduits/conduit_unstable.png", "conduit_unstable_m");
            var pulse = ArtDb.Sheet("Mechanisms/Conduits/conduit_active_pulse.png");
            var active = new List<Sprite>();
            const int frames = 4;
            for (int f = 0; f < frames; f++)
                for (int m = 0; m < 16; m++)
                    active.Add(pulse.FirstOrDefault(s => s.name == "conduit_active_pulse_f" + f + "_m" + m));

            var root = new GameObject("PipeCells");
            root.transform.SetParent(MechRoot, false);
            var view = root.AddComponent<PipeNetworkView>();
            view.inactiveByMask = inactive;
            view.unstableByMask = unstable;
            view.activeFrames = active.ToArray();
            view.activeFrameCount = frames;
            view.activeFps = 6f;

            var cells = new List<PipeCell>();
            foreach (var kv in pipeCells)
            {
                int mask = kv.Value.mask;
                if (mask <= 0 || mask > 15 || inactive[mask] == null) continue;
                var sr = NewSprite("Conduit", inactive[mask], OrderPipe, root.transform);
                sr.transform.position = new Vector3(kv.Key.x + 0.5f, kv.Key.y + 0.5f, 0f);
                cells.Add(new PipeCell { renderer = sr, mask = mask, owners = kv.Value.owners.ToArray() });
            }
            view.cells = cells.ToArray();
        }
        // --------------------------------------------------------------------------------- prefab placement

        GameObject Place(string prefabName, Vector2 position, string objectName = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFactory.Load(prefabName));
            go.transform.SetParent(MechRoot, false);
            go.transform.position = position;
            if (objectName != null) go.name = objectName;
            return go;
        }

        public Checkpoint AddCheckpoint(int index, Vector2 basePosition)
        {
            var go = Place("Checkpoint", basePosition, "Checkpoint_" + index);
            var cp = go.GetComponent<Checkpoint>();
            cp.index = index;
            checkpoints.Add(cp);
            return cp;
        }

        /// <summary>Tablet whose text is in the localization table under "{id}.title" and "{id}.1" ... "{id}.{pageCount}".</summary>
        public Inscription Tablet(string id, Vector2 basePosition, int pageCount)
        {
            var go = Place("Tablet", basePosition, "Tablet_" + id);
            var ins = go.GetComponent<Inscription>();
            ins.inscriptionId = id;
            ins.pageCount = pageCount;
            return ins;
        }

        public Inscription Pillar(string id, Vector2 basePosition, SymbolId symbol, int notches, int pageCount = 1)
        {
            var go = Place("PillarClue", basePosition, "Pillar_" + id);
            var ins = go.GetComponent<Inscription>();
            ins.inscriptionId = id;
            ins.pageCount = pageCount;
            ins.promptKey = "prompt.read_pillar";

            // the pillar shows the same clear generated symbol that the rings cycle through, so the clue can be matched by eye
            go.transform.Find("Symbol").GetComponent<SpriteRenderer>().sprite = EditorAssets.Mech("sym_" + symbol.ToString().ToLowerInvariant());

            // notch marks carved on the pillar's base: the count tells the order of the voice
            float spacing = 5f / 16f;
            float startX = -(notches - 1) * spacing / 2f;
            for (int i = 0; i < notches; i++)
            {
                SpriteRenderer sr;
                if (UsesArt)
                {
                    sr = PrefabFactory.AddSprite(go, "Notch" + (i + 1), EditorAssets.Mech("pixel"), 4, new Vector3(startX + i * spacing, 1.25f, 0f));
                    sr.color = new Color32(219, 169, 79, 255); // palette amber m4
                }
                else
                {
                    sr = PrefabFactory.AddSprite(go, "Notch" + (i + 1), EditorAssets.Mech("pixel"), 4,
                        new Vector3(startX + i * spacing, 0.95f, 0f), EditorAssets.GlowMaterial, new Color(0.35f, 1f, 0.9f, 1f));
                }
                sr.transform.localScale = new Vector3(3f, 6f, 1f);
            }
            return ins;
        }

        public SymbolRing Ring(string id, Vector2 position, SymbolId start)
        {
            var go = Place("SymbolRing", position, "Ring_" + id);
            var ring = go.GetComponent<SymbolRing>();
            ring.startSymbol = start;
            return ring;
        }

        public SymbolLock Seal(string persistentId, Vector2 position)
        {
            var go = Place("SymbolSeal", position, "Seal_" + persistentId);
            var seal = go.GetComponent<SymbolLock>();
            seal.persistentId = persistentId;
            return seal;
        }

        // notches carved above a stage 2 valve: one to four, matching "valve I" to "valve IV" in the texts (stage 3 valves are named)
        static int ValveNotches(string id)
        {
            switch (id)
            {
                case "s2_v1": return 1;
                case "s2_v2": return 2;
                case "s2_v3": return 3;
                case "s2_v4": return 4;
                default: return 0;
            }
        }

        public Valve Valve(string id, Vector2 position, FlowNetwork network, bool startsPowered = true)
        {
            if (UsesArt) position = CellCenter(position); // sits exactly on its conduit tile
            var go = Place("Valve", position, "Valve_" + id);
            var valve = go.GetComponent<Valve>();
            valve.valveId = id;
            valve.labelKey = "valve." + id;
            // carved notches above the wheel count the valve (the same notch language as the pillars of stage 1)
            int notches = ValveNotches(id);
            float spacing = 6f / 16f;
            for (int i = 0; i < notches; i++)
            {
                var notch = PrefabFactory.AddSprite(go, "Notch" + (i + 1), EditorAssets.Mech("pixel"), 4,
                    new Vector3(-(notches - 1) * spacing / 2f + i * spacing, 1.5f, 0f));
                notch.color = new Color32(219, 169, 79, 255); // palette amber m4, like the pillar notches
                notch.transform.localScale = new Vector3(3f, 7f, 1f);
            }
            valve.network = network;
            valve.startsPowered = startsPowered;
            return valve;
        }

        public PressureGauge Gauge(Vector2 position, FlowNode node, FlowSink sink, float max, float width = 2.4f)
        {
            var go = Place("PressureGauge", position, "Gauge");
            var gauge = go.GetComponent<PressureGauge>();
            gauge.node = node;
            gauge.sink = sink;
            gauge.maxValue = max;
            gauge.width = width;
            return gauge;
        }

        // ------------------------------------------------------------------------------------ mechanisms

        /// <summary>A stone gate slab that slides by openOffset when activated.</summary>
        public SlidingGate Gate(string gateName, Vector2 center, Vector2 size, Vector2 openOffset)
        {
            var root = new GameObject("Gate_" + gateName);
            root.transform.SetParent(MechRoot, false);
            root.transform.position = center;
            var gate = root.AddComponent<SlidingGate>();
            gate.openOffset = openOffset;

            var slab = new GameObject("Slab");
            slab.transform.SetParent(root.transform, false);
            slab.transform.position = center;
            var rb = slab.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = slab.AddComponent<BoxCollider2D>();
            box.size = size;
            box.sharedMaterial = EditorAssets.Slippery;
            var sr = slab.AddComponent<SpriteRenderer>();
            // the package has no tall sliding-slab design: the slab is built from the masonry tile until one is drawn
            var masonry = UsesArt ? ArtDb.BlobTiles("Environment/Tilesets/tiles_masonry_blob47.png") : null;
            sr.sprite = masonry != null && masonry.TryGetValue(255, out var wall) ? wall : EditorAssets.Mech("gate_slab");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            sr.sortingOrder = 5;

            bool vertical = size.y >= size.x;
            var seam = PrefabFactory.AddSprite(slab, "Seam", EditorAssets.Mech("pixel"), 6, Vector3.zero, EditorAssets.GlowMaterial, new Color(0.3f, 1f, 0.9f, 0.5f));
            seam.transform.localScale = vertical
                ? new Vector3(3f, Mathf.Max(1f, size.y * 16f - 8f), 1f)
                : new Vector3(Mathf.Max(1f, size.x * 16f - 8f), 3f, 1f);

            var visual = slab.AddComponent<MechanismVisual>();
            visual.body = sr;
            visual.glow = seam;
            visual.shakeAmount = 0.03f;
            visual.tintBody = !UsesArt;

            gate.slab = rb;
            gate.visual = visual;
            return gate;
        }

        /// <summary>Pipe drawn along the points (axis-aligned segments) with a pulse animation component.</summary>
        public FlowChannel Pipe(string pipeName, params Vector2[] points)
        {
            var root = new GameObject("Pipe_" + pipeName);
            root.transform.SetParent(MechRoot, false);
            var channel = root.AddComponent<FlowChannel>();
            channel.path = points;
            channel.pulseSprite = EditorAssets.Mech("pulse");

            if (UsesArt)
            {
                channel.showPulses = false;
                AddPipeCells(points, channel);
                return channel;
            }

            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = points[i - 1], b = points[i];
                float length = Vector2.Distance(a, b);
                if (length < 0.01f) continue;
                var sr = NewSprite("Segment", EditorAssets.Mech("pipe_h"), OrderPipe, root.transform);
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(length, 1f);
                sr.transform.position = (a + b) / 2f;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }
            foreach (var p in points)
            {
                var joint = NewSprite("Joint", EditorAssets.Mech("pipe_joint"), OrderPipe + 1, root.transform);
                joint.transform.position = p;
            }
            return root.GetComponent<FlowChannel>();
        }

        /// <summary>A node GO (junction / sink / source) at a position; visual is optional.</summary>
        public FlowNode Node(string nodeName, FlowNodeKind kind, Vector2 position, FlowNetwork network, float sourcePressure = 0f)
        {
            var go = new GameObject("Node_" + nodeName);
            go.transform.SetParent(MechRoot, false);
            go.transform.position = position;
            var node = go.AddComponent<FlowNode>();
            node.kind = kind;
            node.sourcePressure = sourcePressure;
            node.network = network;
            return node;
        }

        public Transform NewGroup(string groupName)
        {
            var go = new GameObject(groupName);
            go.transform.SetParent(MechRoot, false);
            return go.transform;
        }

        public CurrentZone Current(string zoneName, Rect area, Vector2 flowVelocity)
        {
            var go = new GameObject("Current_" + zoneName);
            go.transform.SetParent(MechRoot, false);
            go.transform.position = area.center;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            var zone = go.AddComponent<CurrentZone>();
            zone.flowVelocity = flowVelocity;
            zone.dashSprite = EditorAssets.Mech("dash");
            if (UsesArt)
            {
                zone.dashFrames = ArtDb.Frames("VFX/current_flow.png", "current_flow_");
                zone.dashFps = 10f;
            }
            return zone;
        }

        public StageExit Exit(Rect area, string label)
        {
            var go = new GameObject("StageExit_" + label);
            go.transform.SetParent(MechRoot, false);
            go.transform.position = area.center;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            var exit = go.AddComponent<StageExit>();
            exit.stage = Stage;
            Glow(area.center, Mathf.Max(area.width, area.height) / 3.2f, new Color(0.3f, 1f, 0.9f, 0.45f), OrderForeground - 5);
            return exit;
        }

        /// <summary>Invisible boundary box around the level so the explorer can never leave it.</summary>
        public void Boundary(float thickness = 4f)
        {
            float x0 = Bounds.xMin, x1 = Bounds.xMax, y0 = Bounds.yMin, y1 = Bounds.yMax;
            Solid(x0 - thickness, y0 - thickness, x0, y1 + thickness, false, false);
            Solid(x1, y0 - thickness, x1 + thickness, y1 + thickness, false, false);
            Solid(x0 - thickness, y1, x1 + thickness, y1 + thickness, false, false);
        }
    }
}
