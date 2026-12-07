using System.Collections.Generic;
using System.IO;
using KinkedFury.Animation;
using UnityEditor;
using UnityEngine;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Imports the enemy sprite sheets (slime, flying eye, dark wizard) and sets up their animations.
    /// For each enemy it (1) cuts every sheet into equal frames with Point filtering and no compression,
    /// (2) writes a SpriteClipSet asset listing its animations, and (3) creates a visual-only prefab that plays
    /// the first one; for the slime and eye it then adds movement (see EnemyMovementSetup). Safe to re-run: slicing and clip sets are rebuilt, but an existing prefab is left alone so
    /// anything added to it later (colliders, behaviour) is not lost.
    ///
    /// Every sheet is a single row of equally sized frames, so the frame count is the sheet width divided by the
    /// frame width. Frame sizes, pivots and speeds were measured from the art (pivot y counts from the BOTTOM of
    /// the frame; the walkers pivot at their feet, the flying eye at its centre).
    /// </summary>
    public static class EnemySpriteSheets
    {
        private const string ArtRoot = "Assets/Art/Enemies";
        private const string ClipFolder = "Assets/Data/Enemies";
        private const string PrefabFolder = "Assets/Prefabs/Enemies";
        private const int EnemySortingOrder = 1; // in front of the level (-1) and the player (0), behind the whip (5)

        private struct ClipInfo
        {
            public string Name;
            public string File;
            public float FramesPerSecond;
            public bool Loop;
        }

        private class Enemy
        {
            public string Name;
            public string Folder;
            public int FrameWidth, FrameHeight;
            public float PixelsPerUnit;
            public Vector2 Pivot;
            public bool ArtFacesRight = true;
            public string StartClip;
            public ClipInfo[] Clips;
        }

        private static ClipInfo C(string name, string file, float fps, bool loop)
        {
            return new ClipInfo { Name = name, File = file, FramesPerSecond = fps, Loop = loop };
        }

        // The slime and the eye are drawn at the same pixel size as the player and level (23 pixels per unit):
        // the slime is about 1.9 x 0.8 units and the eye about 1.8 x 1.3. The wizard's art is about twice as
        // detailed (94 px tall), so at 23 he would be 4 units tall, twice the player's height. 40 keeps him
        // about 2.4 units tall, at the cost of finer pixels than the player. Change it here and re-run the menu.
        private static readonly Enemy[] Enemies =
        {
            new Enemy
            {
                Name = "slime", Folder = "Slime", FrameWidth = 156, FrameHeight = 156, PixelsPerUnit = 23f,
                Pivot = new Vector2(0.5f, 0.442f), StartClip = "idle",
                Clips = new[]
                {
                    C("idle", "idle.png", 10f, true), C("walk", "walk.png", 8f, true),
                    C("attack", "attack.png", 14f, false), C("hurt", "hurt.png", 10f, false),
                    C("death", "death.png", 10f, false),
                },
            },
            new Enemy
            {
                Name = "eye", Folder = "Flying eye", FrameWidth = 150, FrameHeight = 150, PixelsPerUnit = 23f,
                Pivot = new Vector2(0.5f, 0.5f), StartClip = "fly",
                Clips = new[]
                {
                    C("fly", "Flight.png", 12f, true), C("attack", "Attack.png", 12f, false),
                    C("hurt", "Take Hit.png", 12f, false), C("death", "Death.png", 8f, false),
                },
            },
            new Enemy
            {
                Name = "wizard", Folder = "EVil Wizard 2/Sprites", FrameWidth = 250, FrameHeight = 250, PixelsPerUnit = 40f,
                Pivot = new Vector2(0.5f, 0.332f), StartClip = "idle",
                Clips = new[]
                {
                    C("idle", "Idle.png", 8f, true), C("run", "Run.png", 10f, true),
                    C("attack1", "Attack1.png", 12f, false), C("attack2", "Attack2.png", 12f, false),
                    C("hurt", "Take hit.png", 10f, false), C("death", "Death.png", 8f, false),
                    C("jump", "Jump.png", 6f, true), C("fall", "Fall.png", 6f, true),
                },
            },
        };

        [MenuItem("Kinked Fury/Set Up Enemy Sprites")]
        public static void SetUp()
        {
            foreach (Enemy enemy in Enemies)
            {
                var frames = new List<Sprite[]>();
                bool ok = true;
                foreach (ClipInfo clip in enemy.Clips)
                {
                    Sprite[] cut = Slice(enemy, clip);
                    if (cut == null) { ok = false; break; }
                    frames.Add(cut);
                }
                if (!ok) continue;

                SpriteClipSet set = WriteClipSet(enemy, frames);
                CreatePrefabIfMissing(enemy, set, frames[0][0]);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Enemy sprites set up: slime, eye and wizard.");

            // The slime and eye prefabs are finished here too: a body, a collider and the patrol behaviour.
            EnemyMovementSetup.SetUp();
        }

        private static string SpriteName(Enemy enemy, ClipInfo clip, int index) => $"{enemy.Name}_{clip.Name}_{index}";

        /// <summary>Cuts one sheet into frames and returns them in order, or null if the sheet does not fit the frame size.</summary>
        private static Sprite[] Slice(Enemy enemy, ClipInfo clip)
        {
            string path = $"{ArtRoot}/{enemy.Folder}/{clip.File}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Enemy sheet not found: " + path);
                return null;
            }

            // Read the PNG's real size, so the frame count cannot drift from the art.
            var probe = new Texture2D(2, 2);
            probe.LoadImage(File.ReadAllBytes(path));
            int sheetWidth = probe.width, sheetHeight = probe.height;
            Object.DestroyImmediate(probe);
            if (sheetHeight != enemy.FrameHeight || sheetWidth % enemy.FrameWidth != 0)
            {
                Debug.LogError($"{path} is {sheetWidth}x{sheetHeight}, not a single row of {enemy.FrameWidth}x{enemy.FrameHeight} frames.");
                return null;
            }
            int count = sheetWidth / enemy.FrameWidth;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = enemy.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var slices = new SpriteMetaData[count];
            for (int i = 0; i < count; i++)
            {
                slices[i] = new SpriteMetaData
                {
                    name = SpriteName(enemy, clip, i),
                    rect = new Rect(i * enemy.FrameWidth, 0, enemy.FrameWidth, enemy.FrameHeight),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = enemy.Pivot,
                };
            }
#pragma warning disable CS0618 // simplest route; the data provider API is the non-obsolete one
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();

            var byName = new Dictionary<string, Sprite>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite) byName[sprite.name] = sprite;
            }
            var result = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                if (!byName.TryGetValue(SpriteName(enemy, clip, i), out result[i]))
                {
                    Debug.LogError($"Frame {SpriteName(enemy, clip, i)} was not created for {path}.");
                    return null;
                }
            }
            return result;
        }

        private static SpriteClipSet WriteClipSet(Enemy enemy, List<Sprite[]> frames)
        {
            EnsureFolder(ClipFolder);
            string path = $"{ClipFolder}/{enemy.Name}_clips.asset";
            var set = AssetDatabase.LoadAssetAtPath<SpriteClipSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SpriteClipSet>();
                AssetDatabase.CreateAsset(set, path);
            }

            var serialized = new SerializedObject(set);
            serialized.FindProperty("artFacesRight").boolValue = enemy.ArtFacesRight;
            SerializedProperty clips = serialized.FindProperty("clips");
            clips.arraySize = enemy.Clips.Length;
            for (int c = 0; c < enemy.Clips.Length; c++)
            {
                SerializedProperty element = clips.GetArrayElementAtIndex(c);
                element.FindPropertyRelative("name").stringValue = enemy.Clips[c].Name;
                element.FindPropertyRelative("framesPerSecond").floatValue = enemy.Clips[c].FramesPerSecond;
                element.FindPropertyRelative("loop").boolValue = enemy.Clips[c].Loop;
                SerializedProperty frameList = element.FindPropertyRelative("frames");
                frameList.arraySize = frames[c].Length;
                for (int f = 0; f < frames[c].Length; f++) frameList.GetArrayElementAtIndex(f).objectReferenceValue = frames[c][f];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            return set;
        }

        private static void CreatePrefabIfMissing(Enemy enemy, SpriteClipSet set, Sprite firstFrame)
        {
            EnsureFolder(PrefabFolder);
            string path = $"{PrefabFolder}/{char.ToUpper(enemy.Name[0])}{enemy.Name.Substring(1)}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                Debug.Log($"{path} already exists, left as it is.");
                return;
            }

            var go = new GameObject(char.ToUpper(enemy.Name[0]) + enemy.Name.Substring(1));
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = firstFrame;
            renderer.sortingOrder = EnemySortingOrder;
            var player = go.AddComponent<SpriteClipPlayer>();
            var serialized = new SerializedObject(player);
            serialized.FindProperty("clips").objectReferenceValue = set;
            serialized.FindProperty("startClip").stringValue = enemy.StartClip;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        private static void EnsureFolder(string folder)
        {
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
