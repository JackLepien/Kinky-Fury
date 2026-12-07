using System.IO;
using KinkedFury.Cameras;
using KinkedFury.Controller;
using KinkedFury.Enemies;
using KinkedFury.Level;
using KinkedFury.Whip;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/Level1.unity: one long room of platforms, enemies and an exit door.
    /// The scene starts as a copy of ControllerTest, so the player,
    /// whip, drawing menu, pixel-perfect camera and camera follow arrive already wired; the test room's floor,
    /// walls, blocks and dummy are removed and replaced. Safe to re-run: it deletes and rebuilds the "Level"
    /// object, and leaves the player's Inspector tweaks alone. Run it from Kinked Fury > Create or Update Level 1.
    ///
    /// All sizes are world units (23 pixels per unit): the floor top is y = 0, the player is 1x2, a full jump
    /// reaches 2.75, the whip reaches at most 12.
    /// </summary>
    public static class Level1Builder
    {
        private const string SourceScene = "Assets/Scenes/ControllerTest.unity";
        private const string ScenePath = "Assets/Scenes/Level1.unity";
        private const string EnemyPrefabFolder = "Assets/Prefabs/Enemies";
        private const float Ppu = PlayerSpriteSheets.PixelsPerUnit;
        private static readonly Vector2 WizardLedgePosition = new Vector2(77f, 3.6f);

        // Sorting: back panels, torches, then solid pieces, then the player (order 0) and whip (5).
        private const int BackgroundOrder = -5;
        private const int ShadeOrder = -4;
        private const int PanelOrder = -3;
        private const int TorchOrder = -2;
        private const int VineOrder = -2;
        private const int SolidOrder = -1;

        private const float GroundTiles = 13f;          // slab tiles across the floor
        private const float GroundCentreX = 42f;
        private const float PlayerStartX = -8f;
        private const float UndergroundHeight = 12f;
        private static readonly float WallWidth = Units(64f * 6f); // six brick tiles, about 16.7 units

        // The ceiling's underside is 11.5 above the floor. The highest the player's head can get is about 10.2
        // (standing on the 5.4 ledge, jumping 2.75, and 2 tall), so there is always headroom, and the top edge of
        // the screen shows the ceiling when the player stands on the floor. The beam is 32 px thick.
        private const float CeilingBottomY = 11.5f;
        private static readonly float CeilingTopY = CeilingBottomY + 32f / Ppu;

        private static readonly Color Underground = new Color(10f / 255f, 2f / 255f, 13f / 255f); // the slab's own bottom colour
        // The back wall uses the same brick as the end walls, darkened so the platforms and the player stand out.
        private static readonly Color BackWall = new Color(0.6f, 0.6f, 0.7f);
        private static readonly Color Shade = new Color(Underground.r, Underground.g, Underground.b, 0.85f);
        private const float ShadeDepth = 3.5f; // how far the soft shadow reaches into the room

        [MenuItem("Kinked Fury/Create or Update Level 1")]
        public static void CreateOrUpdate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            bool copiedTestScene = !File.Exists(ScenePath);
            if (copiedTestScene)
            {
                if (!AssetDatabase.CopyAsset(SourceScene, ScenePath))
                {
                    Debug.LogError("Could not copy " + SourceScene + " to " + ScenePath);
                    return;
                }
            }
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            PlaceholderSprites.EnsureAll();
            DungeonTileset.Slice(); // always re-apply the import settings so the sprites match this code

            RemoveTestRoom(copiedTestScene);
            ControllerTestSceneMenu.EnsurePlayerVisual(); // this scene's player gets the newest animation frames and health
            var level = new GameObject("Level").transform;
            BuildGroundAndWalls(level);
            BuildBackWall(level);
            BuildCeiling(level);
            BuildCeilingVines(level);
            BuildPlatforms(level);
            BuildWhipChallenges(level);
            BuildScenery(level);
            BuildExit(level);
            PlacePlayerAndCamera();
            GameplayAudioSetup.EnsureAudio();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (tilesetPixels != null) Object.DestroyImmediate(tilesetPixels);
            tilesetPixels = null;
            Debug.Log("Level 1 saved to " + ScenePath);
        }

        // ---------- clearing ----------

        private static void RemoveTestRoom(bool copiedTestScene)
        {
            GameObject old = GameObject.Find("Level");
            if (old != null) Object.DestroyImmediate(old);

            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                bool testPiece = root.name == "Floor" || root.name == "Wall Left" || root.name == "Wall Right"
                                 || root.name.StartsWith("Obstacle ") || root.GetComponent<TestDummy>() != null
                                 || (copiedTestScene && root.GetComponent<EnemyPatrol>() != null);
                if (testPiece) Object.DestroyImmediate(root);
            }
        }

        // ---------- building blocks ----------

        private static float Units(float pixels) => pixels / Ppu;

        /// <summary>A sprite drawn tiled over a size (world units) at a position.</summary>
        private static GameObject Tiled(Transform parent, string name, string sprite, Vector2 position, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = DungeonTileset.Get(sprite);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = size;
            renderer.sortingOrder = order;
            return go;
        }

        private static GameObject Plain(Transform parent, string name, string sprite, Vector2 position, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = DungeonTileset.Get(sprite);
            renderer.sortingOrder = order;
            return go;
        }

        private static void Box(GameObject go, Vector2 size, Vector2 offset)
        {
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = size;
            collider.offset = offset;
        }

        private const int LedgeSolidRows = 12; // only the top 12 px of a ledge is solid; the dripping underside is decoration

        private static Texture2D tilesetPixels; // the tileset's pixels, read straight from the PNG for shaping colliders

        /// <summary>
        /// A floating ledge whose top surface is at topY. Its collider follows the visible pixels of the top 12 px,
        /// so cut-away corners and cleared areas of the art are not solid.
        /// </summary>
        private static void Ledge(Transform parent, string sprite, float centreX, float topY)
        {
            GameObject ledge = Plain(parent, $"Ledge {sprite} ({centreX:0.#}, {topY:0.#})", sprite, new Vector2(centreX, topY), SolidOrder);
            var collider = ledge.AddComponent<PolygonCollider2D>();
            Vector2[][] paths = LedgePaths(ledge.GetComponent<SpriteRenderer>().sprite);
            collider.pathCount = paths.Length;
            for (int i = 0; i < paths.Length; i++) collider.SetPath(i, paths[i]);
        }

        /// <summary>
        /// Outline(s) of the opaque pixels in the sprite's top rows, in the sprite's local space (top-centre pivot):
        /// along each column group, the first opaque pixel gives the top edge and the last opaque pixel within the
        /// solid rows gives the bottom edge. Runs of columns with the same edges are merged into single segments.
        /// </summary>
        private static Vector2[][] LedgePaths(Sprite sprite)
        {
            if (tilesetPixels == null)
            {
                tilesetPixels = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tilesetPixels.LoadImage(File.ReadAllBytes(DungeonTileset.Path));
            }

            var rect = sprite.rect;
            int width = (int)rect.width, height = (int)rect.height, left = (int)rect.x, top = (int)rect.yMax;
            int rows = Mathf.Min(LedgeSolidRows, height);

            // Per column: first and last opaque row (counted down from the sprite's top), or -1 when empty.
            var first = new int[width];
            var last = new int[width];
            for (int x = 0; x < width; x++)
            {
                first[x] = last[x] = -1;
                for (int row = 0; row < rows; row++)
                {
                    if (tilesetPixels.GetPixel(left + x, top - 1 - row).a < 0.5f) continue;
                    if (first[x] < 0) first[x] = row;
                    last[x] = row;
                }
            }

            var paths = new System.Collections.Generic.List<Vector2[]>();
            int start = 0;
            while (start < width)
            {
                if (first[start] < 0) { start++; continue; }
                int end = start;
                while (end + 1 < width && first[end + 1] >= 0) end++;

                // Left to right along the top edge, then right to left along the bottom edge, one step per column.
                var outline = new System.Collections.Generic.List<Vector2>();
                for (int x = start; x <= end; x++)
                {
                    outline.Add(LedgePoint(x, first[x], width));
                    outline.Add(LedgePoint(x + 1, first[x], width));
                }
                for (int x = end; x >= start; x--)
                {
                    outline.Add(LedgePoint(x + 1, last[x] + 1, width));
                    outline.Add(LedgePoint(x, last[x] + 1, width));
                }
                RemoveRedundantPoints(outline);
                paths.Add(outline.ToArray());
                start = end + 1;
            }
            return paths.ToArray();
        }

        /// <summary>Drops repeated points and points on a straight run, so a stepped edge keeps only its corners.</summary>
        private static void RemoveRedundantPoints(System.Collections.Generic.List<Vector2> points)
        {
            for (int i = points.Count - 1; i >= 0; i--)
            {
                Vector2 previous = points[(i + points.Count - 1) % points.Count];
                Vector2 next = points[(i + 1) % points.Count];
                Vector2 point = points[i];
                bool repeated = (point - previous).sqrMagnitude < 1e-10f;
                bool straight = Mathf.Abs((point.x - previous.x) * (next.y - point.y) - (point.y - previous.y) * (next.x - point.x)) < 1e-8f;
                if ((repeated || straight) && points.Count > 3) points.RemoveAt(i);
            }
        }

        /// <summary>A corner at pixel column x (the left edge of that column) and pixel row y (the top edge of that row).</summary>
        private static Vector2 LedgePoint(int x, int row, int width) => new Vector2((x - width * 0.5f) / Ppu, -row / Ppu);

        // ---------- sections ----------

        private static void BuildGroundAndWalls(Transform level)
        {
            float tileWidth = Units(192f);
            float slabHeight = Units(64f);
            float width = tileWidth * GroundTiles;
            float depth = 14f;

            // The floor: a cobbled slab whose top surface is y = 0, with a solid collider reaching well below.
            GameObject ground = Tiled(level, "Ground", "slab", new Vector2(GroundCentreX, 0f), new Vector2(width, slabHeight), SolidOrder);
            Box(ground, new Vector2(width, depth), new Vector2(0f, -depth * 0.5f));

            // Everything below the floor is the slab's own near-black, so the floor fades into the dark.
            // The block sits behind the slab and starts at the slab's top surface (y = 0), so it also fills the
            // transparent gaps in the slab's cobbled underside instead of letting the background show through.
            const float fillHeight = UndergroundHeight;
            var fill = new GameObject("Underground");
            fill.transform.SetParent(level, false);
            fill.transform.position = new Vector2(GroundCentreX, -fillHeight * 0.5f);
            fill.transform.localScale = new Vector3(width + 8f, fillHeight, 1f);
            var fillRenderer = fill.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = PlaceholderSprites.Square;
            fillRenderer.color = Underground;
            fillRenderer.sortingOrder = SolidOrder - 1;

            // End walls, up to the ceiling's top.
            // The walls are far wider than the camera can see past the room's edge (half a view is about 14
            // units), and reach down into the underground, so no edge or gap is ever on screen.
            float wallWidth = WallWidth;
            float wallBottom = -UndergroundHeight;
            float wallHeight = CeilingTopY - wallBottom;
            float leftEdge = GroundCentreX - width * 0.5f;
            float rightEdge = GroundCentreX + width * 0.5f;
            GameObject left = Tiled(level, "Wall Left", "brick_tile", new Vector2(leftEdge - wallWidth * 0.5f, wallBottom), new Vector2(wallWidth, wallHeight), SolidOrder);
            Box(left, new Vector2(wallWidth, wallHeight), new Vector2(0f, wallHeight * 0.5f));
            GameObject right = Tiled(level, "Wall Right", "brick_tile", new Vector2(rightEdge + wallWidth * 0.5f, wallBottom), new Vector2(wallWidth, wallHeight), SolidOrder);
            Box(right, new Vector2(wallWidth, wallHeight), new Vector2(0f, wallHeight * 0.5f));
        }

        /// <summary>The brick back wall filling the room between the floor and the ceiling, behind everything else.</summary>
        private static void BuildBackWall(Transform level)
        {
            float width = Units(192f) * GroundTiles;
            GameObject back = Tiled(level, "Back wall", "brick_tile", new Vector2(GroundCentreX, 0f), new Vector2(width, CeilingBottomY), BackgroundOrder);
            back.GetComponent<SpriteRenderer>().color = BackWall;

            // Soft shadows where the back wall meets the solid pieces, so the brightness steps down gradually
            // instead of in one hard line. Drawn above the back wall and below the pillars and torches.
            float half = width * 0.5f;
            float roomHeight = CeilingBottomY;
            Shadow(level, "Shade left", new Vector2(GroundCentreX - half + ShadeDepth * 0.5f, roomHeight * 0.5f), new Vector2(ShadeDepth, roomHeight), 0f);
            Shadow(level, "Shade right", new Vector2(GroundCentreX + half - ShadeDepth * 0.5f, roomHeight * 0.5f), new Vector2(ShadeDepth, roomHeight), 180f);
            Shadow(level, "Shade floor", new Vector2(GroundCentreX, ShadeDepth * 0.5f), new Vector2(ShadeDepth, width), 90f);
            Shadow(level, "Shade ceiling", new Vector2(GroundCentreX, roomHeight - ShadeDepth * 0.5f), new Vector2(ShadeDepth, width), -90f);
        }

        /// <summary>
        /// A black-to-clear strip: its solid side faces the edge it shades. The sprite is solid on its left, so
        /// the rotation turns that side towards the edge; size is (depth across the fade, length along the edge).
        /// </summary>
        private static void Shadow(Transform parent, string name, Vector2 centre, Vector2 size, float rotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            go.transform.rotation = Quaternion.Euler(0f, 0f, rotation);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = PlaceholderSprites.FadeRight;
            renderer.color = Shade;
            renderer.sortingOrder = ShadeOrder;
        }

        /// <summary>
        /// A solid ceiling over the whole room, capping the end walls too: a left end piece, a middle that tiles
        /// across, and a right end piece. One collider covers the lot.
        /// </summary>
        private static void BuildCeiling(Transform level)
        {
            float floorWidth = Units(192f) * GroundTiles;
            float wallWidth = WallWidth;
            float endWidth = Units(32f);
            float thickness = Units(32f);
            float left = GroundCentreX - floorWidth * 0.5f - wallWidth;   // outer edge of the left wall
            float right = GroundCentreX + floorWidth * 0.5f + wallWidth;  // outer edge of the right wall

            var ceiling = new GameObject("Ceiling");
            ceiling.transform.SetParent(level, false);
            Box(ceiling, new Vector2(right - left, thickness), new Vector2((left + right) * 0.5f, CeilingBottomY + thickness * 0.5f));

            Plain(ceiling.transform, "Ceiling left", "ceiling_L", new Vector2(left, CeilingBottomY), SolidOrder);
            Tiled(ceiling.transform, "Ceiling middle", "ceiling_mid", new Vector2(left + endWidth, CeilingBottomY),
                new Vector2(right - left - 2f * endWidth, thickness), SolidOrder);
            Plain(ceiling.transform, "Ceiling right", "ceiling_R", new Vector2(right - endWidth, CeilingBottomY), SolidOrder);
        }

        /// <summary>
        /// Set dressing: vine garlands hanging from the ceiling's underside along the whole room. Pieces, flips and
        /// gaps are picked with a fixed seed, so the layout is the same every time the builder runs.
        /// </summary>
        private static void BuildCeilingVines(Transform level)
        {
            string[] pieces = { "vine_a", "vine_b", "vine_c" };
            float roomLeft = GroundCentreX - Units(192f) * GroundTiles * 0.5f;
            float roomRight = GroundCentreX + Units(192f) * GroundTiles * 0.5f;
            var random = new System.Random(11);
            var vines = new GameObject("Ceiling vines").transform;
            vines.SetParent(level, false);

            float x = roomLeft;
            int index = 0;
            while (true)
            {
                string name = pieces[random.Next(pieces.Length)];
                float width = DungeonTileset.Get(name).rect.width / Ppu;
                if (x + width > roomRight) break;

                GameObject vine = Plain(vines, $"Vine {++index}", name, new Vector2(x + width * 0.5f, CeilingBottomY), VineOrder);
                vine.GetComponent<SpriteRenderer>().flipX = random.Next(2) == 0;
                x += width + (float)random.NextDouble() * 4f; // a gap of up to 4 units before the next garland
            }
        }

        /// <summary>
        /// Section 2: a staircase of ledges up and back down. Each step is 1.8 above the last, comfortably inside
        /// the 2.75 jump, and the gaps are 1.8 to 3.8 wide.
        /// </summary>
        private static void BuildPlatforms(Transform level)
        {
            Ledge(level, "ledge_plain_short", 17f, 1.8f);
            Ledge(level, "ledge_moss_long", 22.5f, 3.6f);
            Ledge(level, "ledge_plain_short", 28.5f, 5.4f);
            Ledge(level, "ledge_moss_long", 36f, 3.6f);
            Ledge(level, "ledge_plain_short", 42.5f, 1.8f);
        }

        /// <summary>
        /// Section 3: where different shapes pay off. The three enemy spots follow the pitch (a melee enemy on
        /// the ground, a flying one in the air and a ranged one on a far ledge).
        /// </summary>
        private static void BuildWhipChallenges(Transform level)
        {
            // A high ledge (3.6, taller than the 2.75 jump) reached by a step, with a slime beyond it.
            Ledge(level, "ledge_plain_long", 60f, 3.6f);
            Ledge(level, "ledge_plain_short", 53.5f, 1.8f);  // a step up to the high ledge

            // The ranged enemy's spot: a far ledge reached by a step, so it can be hit from a distance (long
            // shapes) or from close by after climbing.
            Ledge(level, "ledge_plain_short", 70.5f, 1.8f);
            Ledge(level, "ledge_plain_long", WizardLedgePosition.x, WizardLedgePosition.y);
            PlacePatrollingEnemies(level);
            PlaceEnemy(level, "Wizard", WizardLedgePosition);
        }

        internal static void PlacePatrollingEnemies(Transform level)
        {
            PlaceEnemy(level, "Slime", new Vector2(33f, 0.02f));
            PlaceEnemy(level, "Eye", new Vector2(47f, 5.5f));
            PlaceEnemy(level, "Slime", new Vector2(65.5f, 0.02f));
        }

        private static void PlaceEnemy(Transform level, string prefabName, Vector2 position)
        {
            string path = $"{EnemyPrefabFolder}/{prefabName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError($"{path} is missing. Run Kinked Fury > Set Up Enemy Sprites.");
                return;
            }

            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, level);
            enemy.transform.localPosition = position;
        }

        /// <summary>Back-wall pillar panels with torches. They have no collider and sit behind everything.</summary>
        private static void BuildScenery(Transform level)
        {
            var flame = new Sprite[DungeonTileset.TorchFrames];
            for (int i = 0; i < flame.Length; i++) flame[i] = DungeonTileset.Get($"torch_{i}");

            float[] panelX = { -5f, 30f, 58f, 84f };
            for (int i = 0; i < panelX.Length; i++)
            {
                Plain(level, $"Pillars {i + 1}", "pillars_a", new Vector2(panelX[i], 0f), PanelOrder);
                for (int side = -1; side <= 1; side += 2)
                {
                    string label = side < 0 ? "L" : "R";
                    GameObject torch = Plain(level, $"Torch {i + 1}{label}", "torch_0", new Vector2(panelX[i] + side * 3.2f, 1.6f), TorchOrder);
                    var flipbook = torch.AddComponent<SpriteFlipbook>();
                    var serialized = new SerializedObject(flipbook);
                    SerializedProperty frames = serialized.FindProperty("frames");
                    frames.arraySize = flame.Length;
                    for (int f = 0; f < flame.Length; f++) frames.GetArrayElementAtIndex(f).objectReferenceValue = flame[f];
                    serialized.FindProperty("startOffsetSeconds").floatValue = (i * 2 + (side + 1) / 2) * 0.37f;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void BuildExit(Transform level)
        {
            GameObject door = Plain(level, "Exit door", "door_gold", new Vector2(90f, 0f), PanelOrder + 1);
            var trigger = door.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(Units(64f) * 0.6f, Units(96f));
            trigger.offset = new Vector2(0f, Units(96f) * 0.5f);
            door.AddComponent<LevelExit>();
        }

        private static void PlacePlayerAndCamera()
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player != null) player.transform.position = new Vector3(PlayerStartX, 1.02f, 0f); // feet just above the floor

            Camera camera = Camera.main;
            if (camera == null) return;
            camera.transform.position = new Vector3(PlayerStartX, 4f, -10f);

            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null) return;

            // Keep the view inside the room: between the end walls' inner edges, from just under the floor slab up.
            float width = Units(192f) * GroundTiles;
            var serialized = new SerializedObject(follow);
            serialized.FindProperty("boundsMin").vector2Value = new Vector2(GroundCentreX - width * 0.5f, -3.5f);
            serialized.FindProperty("boundsMax").vector2Value = new Vector2(GroundCentreX + width * 0.5f, CeilingTopY);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
