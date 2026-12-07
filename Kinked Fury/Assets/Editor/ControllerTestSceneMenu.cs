using System.IO;
using KinkedFury.Cameras;
using KinkedFury.Controller;
using KinkedFury.Whip;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Sets up Assets/Scenes/ControllerTest.unity: a floor, a few obstacles of rising height, walls at both
    /// ends, the controllable player (a physics root with the animated hunter sprite as a child), a pixel-perfect
    /// camera, and the whip (loadout, attack, drawing menu, test dummy).
    /// If the scene already exists it is opened and only missing pieces are added, so values tuned in the
    /// Inspector (jump height, gravity, ...) survive a re-run. Delete the scene file to rebuild the layout.
    /// </summary>
    public static class ControllerTestSceneMenu
    {
        private const string ScenePath = "Assets/Scenes/ControllerTest.unity";
        private const float FloorTopY = 0f;

        // Where the character's hand is, relative to the centre of the 2-unit collider. Measured from the first
        // idle frame: the fist is 10 px right of the pivot and 23 px above the feet; at 23 pixels per unit that is
        // (0.43, 1.0) from the feet, and the collider centre is 1 unit above the feet.
        private static readonly Vector3 HandLocalPosition = new Vector3(0.43f, 0f, 0f);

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

            EnsurePlayerVisual();
            EnsureWhip();
            EnsurePixelPerfectCamera();
            EnsureCameraFollow();
            GameplayAudioSetup.EnsureAudio();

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

            CreatePlayer();
        }

        /// <summary>
        /// Gives the player the hunter art: the physics root keeps the collider and controller at scale 1, and a
        /// child "Visual" holds the sprite and its animator, positioned so the sprite's feet pivot sits on the
        /// bottom of the collider. An older scene whose root carried a scaled placeholder sprite is converted
        /// without changing the collider's world size.
        /// </summary>
        public static void EnsurePlayerVisual()
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                Debug.LogError("No PlayerController in the scene; cannot add the player sprite.");
                return;
            }
            GameObject root = player.gameObject;

            // Convert the old placeholder: a sprite on the root, with the root scaled to make it 1x2.
            bool converted = false;
            SpriteRenderer legacySprite = root.GetComponent<SpriteRenderer>();
            if (legacySprite != null)
            {
                Object.DestroyImmediate(legacySprite);
                converted = true;
            }
            if (root.transform.localScale != Vector3.one)
            {
                Vector3 oldScale = root.transform.localScale;
                root.transform.localScale = Vector3.one;
                BoxCollider2D oldBox = root.GetComponent<BoxCollider2D>();
                if (oldBox != null) oldBox.size = Vector2.Scale(oldBox.size, oldScale); // same world size as before
                converted = true;
            }

            if (PlayerSpriteSheets.Load("idle").Length == 0) PlayerSpriteSheets.SliceAll();

            Transform visual = root.transform.Find("Visual");
            bool created = visual == null;
            if (created)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
            }
            if (created || converted) visual.localPosition = new Vector3(0f, -1f, 0f); // feet on the collider's bottom

            SpriteRenderer spriteRenderer = visual.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) spriteRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
            PlayerAnimator animator = visual.GetComponent<PlayerAnimator>();
            if (animator == null) animator = visual.gameObject.AddComponent<PlayerAnimator>();

            var serialized = new SerializedObject(animator);
            foreach (string row in new[] { "idle", "run", "jump", "rise", "fall", "landing", "whip", "hurt", "death" })
            {
                SetSprites(serialized.FindProperty(row), PlayerSpriteSheets.Load(row));
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (spriteRenderer.sprite == null) spriteRenderer.sprite = animator.IdleSprite;
            if (root.GetComponent<PlayerHealth>() == null) root.AddComponent<PlayerHealth>();

            Transform hand = root.transform.Find("Hand");
            if (hand != null && converted) hand.localPosition = HandLocalPosition;
        }

        private static void SetSprites(SerializedProperty array, Sprite[] sprites)
        {
            array.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }

        /// <summary>
        /// Pixel-perfect camera: 640x360 reference at 23 pixels per unit (the player sheets' scale; it must match
        /// the sprites). It only allows whole-number zooms, so at 1080p each art pixel is exactly 3 screen pixels
        /// and the view is about 15.7 units tall and 27.8 wide (a 4K screen gets 6 screen pixels per art pixel,
        /// the same view). Larger reference sizes show more of the level but make the player smaller: 960x540
        /// would show about 23.5 units tall. Added once; later tweaks are kept.
        /// The camera is moved left so the player's start is in view; the camera does not follow the player.
        /// </summary>
        private static void EnsurePixelPerfectCamera()
        {
            Camera camera = Camera.main;
            if (camera == null || camera.GetComponent<PixelPerfectCamera>() != null) return;

            var pixelPerfect = camera.gameObject.AddComponent<PixelPerfectCamera>();
            pixelPerfect.assetsPPU = (int)PlayerSpriteSheets.PixelsPerUnit;
            pixelPerfect.refResolutionX = 640;
            pixelPerfect.refResolutionY = 360;
            camera.transform.position = new Vector3(-4f, 4f, -10f); // view spans x -20..12 and y -5..13
        }

        /// <summary>
        /// Makes the camera follow the player, kept inside the level: the walls' outer edges at x = -20 and 20,
        /// from below the floor upward. Added once; its settings are then edited in the Inspector.
        /// </summary>
        private static void EnsureCameraFollow()
        {
            Camera camera = Camera.main;
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (camera == null || player == null) return;

            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null) follow = camera.gameObject.AddComponent<CameraFollow>();
            SetReference(follow, "target", player.transform);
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
                hand.localPosition = HandLocalPosition;
            }

            WhipLoadoutHolder holder = Object.FindFirstObjectByType<WhipLoadoutHolder>();
            if (holder == null) holder = new GameObject("Whip Loadout").AddComponent<WhipLoadoutHolder>();

            WhipAttack attack = playerObject.GetComponent<WhipAttack>();
            if (attack == null) attack = playerObject.AddComponent<WhipAttack>();
            SetReference(attack, "hand", hand);
            SetReference(attack, "loadoutSource", holder);

            // The player's throw animation moves the Hand to the fist, so the whip starts from it.
            PlayerAnimator animator = playerObject.GetComponentInChildren<PlayerAnimator>();
            SetReference(animator, "hand", hand);
            var animatorObject = new SerializedObject(animator);
            SerializedProperty handOffsets = animatorObject.FindProperty("whipHandOffsets");
            Vector2[] offsets = PlayerSpriteSheets.WhipHandOffsets();
            handOffsets.arraySize = offsets.Length;
            for (int i = 0; i < offsets.Length; i++) handOffsets.GetArrayElementAtIndex(i).vector2Value = offsets[i];
            animatorObject.ApplyModifiedPropertiesWithoutUndo();

            WhipDrawingMenu menu = Object.FindFirstObjectByType<WhipDrawingMenu>();
            if (menu == null) menu = new GameObject("Whip Drawing Menu").AddComponent<WhipDrawingMenu>();
            SetReference(menu, "loadoutHolder", holder);
            SpriteRenderer visualRenderer = playerObject.GetComponentInChildren<SpriteRenderer>();
            SetReference(menu, "playerVisual", visualRenderer);
            SetReference(menu, "playerRoot", playerObject.transform);
            SetReference(menu, "portrait", visualRenderer.GetComponent<PlayerAnimator>().IdleSprite);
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

        private static void CreatePlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(-16f, 1f, 0f); // feet on the floor (player is 2 tall)
            player.AddComponent<Rigidbody2D>();
            player.AddComponent<BoxCollider2D>().size = new Vector2(1f, 2f);
            player.AddComponent<PlayerController>();
            // The sprite is added by EnsurePlayerVisual.
        }
    }
}
