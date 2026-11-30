using System.IO;
using KinkedFury.Controller;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/ControllerTest.unity: a floor, a few obstacles of rising height, walls at both
    /// ends, and the controllable placeholder player. Re-running rebuilds the scene from scratch, so the
    /// scene is a generated test fixture: tune the controller on the player's Inspector, not the layout.
    /// </summary>
    public static class ControllerTestSceneMenu
    {
        private const string ScenePath = "Assets/Scenes/ControllerTest.unity";
        private const float FloorTopY = 0f;

        [MenuItem("Kinked Fury/Create or Update Controller Test Scene")]
        public static void CreateOrUpdate()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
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

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Controller test scene saved to " + ScenePath);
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
