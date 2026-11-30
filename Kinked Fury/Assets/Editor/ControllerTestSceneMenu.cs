using System.IO;
using KinkedFury.Controller;
using KinkedFury.Whip;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Sets up Assets/Scenes/ControllerTest.unity: a floor, a few obstacles of rising height, walls at both
    /// ends, the controllable placeholder player, and the whip (loadout, attack, drawing menu, test dummy).
    /// If the scene already exists it is opened and only missing pieces are added, so values tuned in the
    /// Inspector (jump height, gravity, ...) survive a re-run. Delete the scene file to rebuild the layout.
    /// </summary>
    public static class ControllerTestSceneMenu
    {
        private const string ScenePath = "Assets/Scenes/ControllerTest.unity";
        private const float FloorTopY = 0f;

        [MenuItem("Kinked Fury/Create or Update Controller Test Scene")]
        public static void CreateOrUpdate()
        {
            Scene scene;
            if (File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                BuildLevel();
            }

            EnsureWhip();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Controller test scene saved to " + ScenePath);
        }

        private static void BuildLevel()
        {
            PlaceholderSprites.EnsureAll();
            Sprite square = PlaceholderSprites.Square;

            ConfigureCamera();

            // Floor: 40 wide, top surface at y = 0.
            Block("Floor", new Vector2(0f, FloorTopY - 1f), new Vector2(40f, 2f), new Color(0.2f, 0.15f, 0.3f), square);

            // Walls keep the player inside the test area. 5-high is more than a full jump (2.75).
            Block("Wall Left", new Vector2(-19.5f, 2.5f), new Vector2(1f, 5f), new Color(0.2f, 0.15f, 0.3f), square);
            Block("Wall Right", new Vector2(19.5f, 2.5f), new Vector2(1f, 5f), new Color(0.2f, 0.15f, 0.3f), square);

            // Obstacles to the right of the start: hop-able, short jump, full jump, and a blocking wall.
            Obstacle("Obstacle 0.75 (hop)", 3f, 0.75f, square);
            Obstacle("Obstacle 1.5 (short jump)", 7f, 1.5f, square);
            Obstacle("Obstacle 2.25 (full jump)", 11f, 2.25f, square);
            Obstacle("Obstacle 4 (too tall)", 15f, 4f, square);

            CreatePlayer(square);
        }

        /// <summary>Adds whatever whip pieces the open scene is missing. Existing pieces are left untouched.</summary>
        private static void EnsureWhip()
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                Debug.LogError("No PlayerController in the scene; cannot add the whip.");
                return;
            }
            GameObject playerObject = player.gameObject;

            // Hand: just outside the player's right edge, a bit above centre (same spot the whip test scene uses).
            Transform hand = playerObject.transform.Find("Hand");
            if (hand == null)
            {
                hand = new GameObject("Hand").transform;
                hand.SetParent(playerObject.transform, false);
                hand.localPosition = new Vector3(0.55f, 0.1f, 0f);
            }

            WhipLoadoutHolder holder = Object.FindFirstObjectByType<WhipLoadoutHolder>();
            if (holder == null) holder = new GameObject("Whip Loadout").AddComponent<WhipLoadoutHolder>();

            WhipAttack attack = playerObject.GetComponent<WhipAttack>();
            if (attack == null) attack = playerObject.AddComponent<WhipAttack>();
            SetReference(attack, "hand", hand);
            SetReference(attack, "loadoutSource", holder);

            WhipDrawingMenu menu = Object.FindFirstObjectByType<WhipDrawingMenu>();
            if (menu == null) menu = new GameObject("Whip Drawing Menu").AddComponent<WhipDrawingMenu>();
            SetReference(menu, "loadoutHolder", holder);
            SetReference(menu, "playerVisual", playerObject.GetComponent<SpriteRenderer>());
            SetReference(menu, "hand", hand);
            var menuObject = new SerializedObject(menu);
            SerializedProperty disabled = menuObject.FindProperty("disableWhileOpen");
            disabled.arraySize = 2;
            disabled.GetArrayElementAtIndex(0).objectReferenceValue = player;
            disabled.GetArrayElementAtIndex(1).objectReferenceValue = attack;
            menuObject.ApplyModifiedPropertiesWithoutUndo();

            // A target for the whip: 6 units right of the player's start, within the 12-unit whip cap.
            if (Object.FindFirstObjectByType<TestDummy>() == null)
            {
                var dummy = new GameObject("Test Dummy");
                dummy.transform.position = new Vector3(-10f, 1.5f, 0f); // feet on the floor (dummy is 3 tall)
                dummy.transform.localScale = new Vector3(1.5f, 3f, 1f);
                var renderer = dummy.AddComponent<SpriteRenderer>();
                renderer.sprite = PlaceholderSprites.Square;
                renderer.color = new Color(0.55f, 0.15f, 0.2f);
                dummy.AddComponent<BoxCollider2D>();
                dummy.AddComponent<TestDummy>();
            }
        }

        private static void SetReference(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            camera.orthographic = true;
            camera.orthographicSize = 7f;
            camera.transform.position = new Vector3(0f, 5f, -10f);
        }

        private static void Obstacle(string name, float x, float height, Sprite square)
        {
            Block(name, new Vector2(x, FloorTopY + height * 0.5f), new Vector2(1.5f, height), new Color(0.45f, 0.2f, 0.25f), square);
        }

        private static void Block(string name, Vector2 center, Vector2 size, Color color, Sprite square)
        {
            var block = new GameObject(name);
            block.transform.position = center;
            block.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = block.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = color;
            block.AddComponent<BoxCollider2D>();
        }

        private static void CreatePlayer(Sprite square)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(-16f, 1f, 0f); // feet on the floor (player is 2 tall)
            player.transform.localScale = new Vector3(1f, 2f, 1f);
            var renderer = player.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = new Color(0.3f, 0.85f, 0.95f);
            player.AddComponent<Rigidbody2D>();
            player.AddComponent<BoxCollider2D>();
            player.AddComponent<PlayerController>();
        }
    }
}
