using KinkedFury.Enemies;
using UnityEditor;
using UnityEngine;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Gives the slime and flying eye prefabs a physics body, a collider, the left-right patrol behaviour,
    /// health, and a contact hitbox that hurts the player. Run after "Set Up Enemy Sprites" (which creates the
    /// prefabs and runs this itself). Safe to re-run: missing components are added and the values below are
    /// re-applied, so this is where to tune them.
    /// </summary>
    public static class EnemyMovementSetup
    {
        private const string PrefabFolder = "Assets/Prefabs/Enemies";

        private struct Setup
        {
            public string Prefab;
            public Vector2 ColliderSize, ColliderOffset;
            public float GravityScale;
            public float MoveSpeed;
            public bool TurnAtLedges;
            public string MoveClip;
            public float Health;
            public float ContactDamage;
            public bool FallOnDeath;
            public string IdleClip; // played during the pause after hitting the player; empty keeps the move clip
        }

        // Collider sizes come from the art: the slime's body is about 1.9 x 0.8 units with its feet on the pivot;
        // the eye's body is about 1.4 x 1.0 around its pivot. The slime walks (gravity, stops at ledges); the
        // eye flies (no gravity, so it keeps its height).
        private static readonly Setup[] Setups =
        {
            new Setup
            {
                Prefab = "Slime", ColliderSize = new Vector2(1.8f, 0.75f), ColliderOffset = new Vector2(0f, 0.39f),
                GravityScale = 1f, MoveSpeed = 1.5f, TurnAtLedges = true, MoveClip = "walk", IdleClip = "idle", Health = 50f, ContactDamage = 15f,
            },
            new Setup
            {
                Prefab = "Eye", ColliderSize = new Vector2(1.4f, 1f), ColliderOffset = new Vector2(0.05f, 0f),
                GravityScale = 0f, MoveSpeed = 2.5f, TurnAtLedges = false, MoveClip = "fly", IdleClip = "", Health = 30f, ContactDamage = 10f, FallOnDeath = true,
            },
        };

        [MenuItem("Kinked Fury/Set Up Enemy Movement")]
        public static void SetUp()
        {
            foreach (Setup setup in Setups)
            {
                string path = $"{PrefabFolder}/{setup.Prefab}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogError($"{path} not found. Run Kinked Fury > Set Up Enemy Sprites first.");
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Configure(root, setup);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Enemy movement and combat set up on the slime and eye prefabs.");
        }

        private static void Configure(GameObject root, Setup setup)
        {
            var body = GetOrAdd<Rigidbody2D>(root);
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = setup.GravityScale;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            // Trigger contact (the hitbox) is not reported while both bodies sleep, and a standing-still enemy would sleep.
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            var box = GetOrAdd<BoxCollider2D>(root);
            box.size = setup.ColliderSize;
            box.offset = setup.ColliderOffset;

            var patrol = GetOrAdd<EnemyPatrol>(root);
            var serialized = new SerializedObject(patrol);
            serialized.FindProperty("moveSpeed").floatValue = setup.MoveSpeed;
            serialized.FindProperty("turnAtLedges").boolValue = setup.TurnAtLedges;
            serialized.FindProperty("moveClip").stringValue = setup.MoveClip;
            serialized.FindProperty("idleClip").stringValue = setup.IdleClip;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Health: the body collider above is the hurtbox the whip hits.
            var health = new SerializedObject(GetOrAdd<EnemyHealth>(root));
            health.FindProperty("maxHealth").floatValue = setup.Health;
            health.FindProperty("fallOnDeath").boolValue = setup.FallOnDeath;
            health.ApplyModifiedPropertiesWithoutUndo();

            // Contact hitbox: a trigger on a child, a little bigger than the body.
            Transform hitbox = root.transform.Find("Hitbox");
            if (hitbox == null)
            {
                hitbox = new GameObject("Hitbox").transform;
                hitbox.SetParent(root.transform, false);
            }
            var hitboxCollider = GetOrAdd<BoxCollider2D>(hitbox.gameObject);
            hitboxCollider.isTrigger = true;
            hitboxCollider.size = setup.ColliderSize + Vector2.one * 0.1f;
            hitboxCollider.offset = setup.ColliderOffset;
            var contact = new SerializedObject(GetOrAdd<ContactDamage>(hitbox.gameObject));
            contact.FindProperty("damage").floatValue = setup.ContactDamage;
            contact.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }
    }
}
