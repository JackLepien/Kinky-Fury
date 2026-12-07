using KinkedFury.Enemies;
using UnityEditor;
using UnityEngine;

namespace KinkedFury.EditorTools
{
    internal static class WizardSetup
    {
        private const string WizardPath = "Assets/Prefabs/Enemies/Wizard.prefab";
        private const string ProjectilePath = "Assets/Prefabs/Enemies/WizardProjectile.prefab";
        private const string VfxPath = "Assets/Art/VFX/Necro_VFX/Frames/Necromancer_skill4_frame13.png";
        private const string BoltSprite = "Necromancer_skill4_frame13_1";

        public static void SetUp()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(WizardPath) == null)
            {
                Debug.LogError("Wizard prefab is missing. Run Kinked Fury > Set Up Enemy Sprites.");
                return;
            }

            Sprite sprite = PrepareBoltSprite();
            if (sprite == null) return;
            WizardProjectile projectile = EnsureProjectilePrefab(sprite);
            if (projectile == null) return;

            GameObject wizard = PrefabUtility.LoadPrefabContents(WizardPath);
            try
            {
                var collider = GetOrAdd<BoxCollider2D>(wizard);
                collider.size = new Vector2(1.15f, 2.3f);
                collider.offset = new Vector2(0.075f, 1.15f);
                // A hurtbox with no solid body lets the player and patrolling enemies pass.
                collider.isTrigger = true;
                GetOrAdd<EnemyHealth>(wizard);

                var casting = new SerializedObject(GetOrAdd<StationaryWizard>(wizard));
                casting.FindProperty("projectilePrefab").objectReferenceValue = projectile;
                casting.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(wizard, WizardPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(wizard);
            }
            Debug.Log("Wizard animations and projectile set up.");
        }

        private static Sprite PrepareBoltSprite()
        {
            var importer = AssetImporter.GetAtPath(VfxPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Wizard projectile VFX is missing: " + VfxPath);
                return null;
            }

#pragma warning disable CS0618 // Keep the existing sprite rectangles and their names.
            SpriteMetaData[] slices = importer.spritesheet;
            int index = System.Array.FindIndex(slices, slice => slice.name == BoltSprite);
            if (index < 0)
            {
                Debug.LogError("Wizard projectile sprite slice is missing: " + BoltSprite);
                return null;
            }

            // Put the sprite origin on the bright head so the collider follows it in either direction.
            Rect rect = slices[index].rect;
            slices[index].alignment = (int)SpriteAlignment.Custom;
            slices[index].pivot = new Vector2((84f - rect.x) / rect.width, (97f - rect.y) / rect.height);
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.spritePixelsPerUnit = 23f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(VfxPath))
            {
                if (asset is Sprite sprite && sprite.name == BoltSprite) return sprite;
            }
            Debug.LogError("Wizard projectile sprite did not import: " + BoltSprite);
            return null;
        }

        private static WizardProjectile EnsureProjectilePrefab(Sprite sprite)
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePath) != null;
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(ProjectilePath)
                : new GameObject("WizardProjectile");
            try
            {
                GetOrAdd<WizardProjectile>(root);
                var renderer = root.GetComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = 2;

                var collider = root.GetComponent<CircleCollider2D>();
                collider.isTrigger = true;
                collider.radius = 0.32f;

                var body = root.GetComponent<Rigidbody2D>();
                body.gravityScale = 0f;
                body.freezeRotation = true;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ProjectilePath);
                return prefab != null ? prefab.GetComponent<WizardProjectile>() : null;
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        private static T GetOrAdd<T>(GameObject root) where T : Component
        {
            T component = root.GetComponent<T>();
            return component != null ? component : root.AddComponent<T>();
        }
    }
}
