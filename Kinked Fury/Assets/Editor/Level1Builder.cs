using System.IO;
using KinkedFury.Cameras;
using KinkedFury.Controller;
using KinkedFury.Level;
using KinkedFury.Whip;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/Level1.unity: one long room of platforms, whip-shape targets, three enemy spots
    /// (TestDummy placeholders) and an exit door. The scene starts as a copy of ControllerTest, so the player,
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
        private const float Ppu = PlayerSpriteSheets.PixelsPerUnit;

        // Sorting: back panels, torches, then solid pieces, then the player (order 0) and whip (5).
        private const int PanelOrder = -3;
        private const int TorchOrder = -2;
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
        private static readonly Color DummyColour = new Color(0.55f, 0.15f, 0.2f);

        [MenuItem("Kinked Fury/Create or Update Level 1")]
        public static void CreateOrUpdate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!File.Exists(ScenePath))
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

            RemoveTestRoom();
            var level = new GameObject("Level").transform;
            BuildGroundAndWalls(level);
            BuildCeiling(level);
            BuildPlatforms(level);
            BuildWhipChallenges(level);
            BuildScenery(level);
            BuildExit(level);
            PlacePlayerAndCamera();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Level 1 saved to " + ScenePath);
        }

        // ---------- clearing ----------

        private static void RemoveTestRoom()
        {
            GameObject old = GameObject.Find("Level");
            if (old != null) Object.DestroyImmediate(old);

            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                bool testPiece = root.name == "Floor" || root.name == "Wall Left" || root.name == "Wall Right"
                                 || root.name.StartsWith("Obstacle ") || root.GetComponent<TestDummy>() != null;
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

        /// <summary>A floating ledge whose top surface is at topY. Only its top 12 px is solid.</summary>
        private static void Ledge(Transform parent, string sprite, float centreX, float topY)
        {
            GameObject ledge = Plain(parent, $"Ledge {sprite} ({centreX:0.#}, {topY:0.#})", sprite, new Vector2(centreX, topY), SolidOrder);
            float width = ledge.GetComponent<SpriteRenderer>().sprite.rect.width / Ppu;
            Box(ledge, new Vector2(width, Units(12f)), new Vector2(0f, -Units(6f)));
        }

        private static void Dummy(Transform parent, string name, Vector2 centre, Vector2 size)
        {
            var dummy = new GameObject(name);
            dummy.transform.SetParent(parent, false);
            dummy.transform.position = centre;
            dummy.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = dummy.AddComponent<SpriteRenderer>();
            renderer.sprite = PlaceholderSprites.Square;
            renderer.color = DummyColour;
            dummy.AddComponent<BoxCollider2D>();
            dummy.AddComponent<TestDummy>();
        }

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
        /// the ground, a flying one in the air, a ranged one on a far ledge); the other target is guarded by
        /// terrain. All are TestDummies until the real enemies exist.
        /// </summary>
        private static void BuildWhipChallenges(Transform level)
        {
            // Enemy spots.
            Dummy(level, "Enemy spot: melee (ground)", new Vector2(33f, 1.5f), new Vector2(1.5f, 3f));
            Dummy(level, "Enemy spot: flying (air)", new Vector2(47f, 5.5f), new Vector2(1.5f, 1.5f));

            // A tall wall (3.6, taller than the 2.75 jump) with a target behind it. Ledges lead up onto its cap
            // so it never blocks the way; the target behind it rewards a tall, arcing shape from the ground.
            float wallWidth = Units(96f);
            GameObject wall = Tiled(level, "Tall wall", "brick_tile", new Vector2(60f, 0f), new Vector2(wallWidth, 3.3f), SolidOrder);
            Box(wall, new Vector2(wallWidth, 3.3f), new Vector2(0f, 1.65f));
            Ledge(level, "ledge_plain_long", 60f, 3.6f);     // the wall's cap
            Ledge(level, "ledge_plain_short", 53.5f, 1.8f);  // a step up to the cap
            Dummy(level, "Target: behind the wall", new Vector2(65.5f, 1.5f), new Vector2(1.5f, 3f));

            // The ranged enemy's spot: a far ledge reached by a step, so it can be hit from a distance (long
            // shapes) or from close by after climbing.
            Ledge(level, "ledge_plain_short", 70.5f, 1.8f);
            Ledge(level, "ledge_plain_long", 77f, 3.6f);
            Dummy(level, "Enemy spot: ranged (far ledge)", new Vector2(77f, 5.1f), new Vector2(1.5f, 3f));
        }

        /// <summary>Back-wall pillar panels with torches. They have no collider and sit behind everything.</summary>
        private static void BuildScenery(Transform level)
        {
            var flame = new Sprite[DungeonTileset.TorchFrames];
            for (int i = 0; i < flame.Length; i++) flame[i] = DungeonTileset.Get($"torch_{i}");

            float[] panelX = { -5f, 30f, 58f, 84f };
            for (int i = 0; i < panelX.Length; i++)
            {
                Plain(level, $"Pillars {i + 1}", "pillars_b", new Vector2(panelX[i], 0f), PanelOrder);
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
