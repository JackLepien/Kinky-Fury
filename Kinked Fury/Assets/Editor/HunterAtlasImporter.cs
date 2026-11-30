using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Slices Assets/Art/hunter_transparent_atlas.png into named 96x96 frames and applies pixel-art import
    /// settings. Frames are sliced on the grid (not trimmed) with one shared pivot at the feet, so animations
    /// do not jitter as frame contents change size. Safe to re-run.
    ///
    /// Atlas layout, from the top: idle (8 frames), run (8), jump (4), rise (4), fall (4), landing (4), swing (8).
    /// Measured from the art: in every frame the feet rest 8 px above the bottom of the cell, and the body is
    /// centred horizontally, so the pivot is (0.5, 8/96).
    /// </summary>
    public static class HunterAtlasImporter
    {
        public const string AtlasPath = "Assets/Art/hunter_transparent_atlas.png";
        public const int CellSize = 96;

        /// <summary>
        /// 30 pixels per unit makes the hunter (about 60 px tall) about 2 world units tall, matching the
        /// player's 2-unit collider.
        /// </summary>
        public const float PixelsPerUnit = 30f;

        private const float FeetFromCellBottom = 8f;

        public static readonly (string name, int frames)[] Rows =
        {
            ("idle", 8), ("run", 8), ("jump", 4), ("rise", 4), ("fall", 4), ("landing", 4), ("swing", 8),
        };

        public static string FrameName(string row, int index) => $"hunter_{row}_{index}";

        /// <summary>
        /// Rows whose frames mix two poses that do not loop together, mapped to the frames that do.
        /// Rise and fall both alternate a knees-tucked pose (0, 2) with a legs-dropped pose (1, 3); looping all
        /// four flickers between them. Rise keeps the tucked pose (springing up), fall the dropped pose
        /// (reaching for the ground, which leads into the first landing frame).
        /// </summary>
        public static readonly Dictionary<string, int[]> LoopFrames = new Dictionary<string, int[]>
        {
            { "rise", new[] { 0, 2 } },
            { "fall", new[] { 1, 3 } },
        };

        /// <summary>The frames an animation should play: the whole row, or its <see cref="LoopFrames"/> subset.</summary>
        public static Sprite[] LoadAnimation(string rowName)
        {
            Sprite[] row = LoadRow(rowName);
            if (row.Length == 0 || !LoopFrames.TryGetValue(rowName, out int[] picks)) return row;

            var frames = new Sprite[picks.Length];
            for (int i = 0; i < picks.Length; i++) frames[i] = row[picks[i]];
            return frames;
        }

        /// <summary>Slice rectangle of a frame in texture pixels (origin at the bottom left, as Unity expects).</summary>
        public static Rect FrameRect(int rowIndex, int column)
        {
            return new Rect(column * CellSize, (Rows.Length - 1 - rowIndex) * CellSize, CellSize, CellSize);
        }

        [MenuItem("Kinked Fury/Slice Hunter Atlas")]
        public static void Slice()
        {
            var importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Hunter atlas not found at " + AtlasPath);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;                     // crisp pixels
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var pivot = new Vector2(0.5f, FeetFromCellBottom / CellSize);
            var slices = new List<SpriteMetaData>();
            for (int row = 0; row < Rows.Length; row++)
            {
                for (int column = 0; column < Rows[row].frames; column++)
                {
                    slices.Add(new SpriteMetaData
                    {
                        name = FrameName(Rows[row].name, column),
                        rect = FrameRect(row, column),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = pivot,
                    });
                }
            }
#pragma warning disable CS0618 // the 2D Sprite package's data provider is the non-obsolete route, but this is simplest and works
            importer.spritesheet = slices.ToArray();
#pragma warning restore CS0618
            importer.SaveAndReimport();
            Debug.Log($"Sliced {slices.Count} hunter frames.");
        }

        // Standalone idle sheet: 8 frames of 64x64 in one row. Feet rest 3 px above the bottom of each cell and
        // the body is centred, so the pivot is (0.5, 3/64). Same pixels-per-unit as the atlas (same art scale).
        public const string IdlePath = "Assets/Art/hunter_idle_64px.png";
        public const int IdleCellSize = 64;
        public const int IdleFrames = 8;
        private const float IdleFeetFromCellBottom = 3f;

        public static string IdleFrameName(int index) => $"hunter_idle_64px_{index}";

        /// <summary>Slices the standalone idle sheet on a uniform grid (keeping the existing sprite names). Safe to re-run.</summary>
        [MenuItem("Kinked Fury/Slice Hunter Idle Sheet")]
        public static void SliceIdle()
        {
            var importer = AssetImporter.GetAtPath(IdlePath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Hunter idle sheet not found at " + IdlePath);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var pivot = new Vector2(0.5f, IdleFeetFromCellBottom / IdleCellSize);
            var slices = new SpriteMetaData[IdleFrames];
            for (int i = 0; i < IdleFrames; i++)
            {
                slices[i] = new SpriteMetaData
                {
                    name = IdleFrameName(i),
                    rect = new Rect(i * IdleCellSize, 0, IdleCellSize, IdleCellSize),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = pivot,
                };
            }
#pragma warning disable CS0618
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();
            Debug.Log($"Sliced {IdleFrames} idle frames.");
        }

        /// <summary>The standalone idle frames in order, or an empty array if the sheet is missing or not sliced.</summary>
        public static Sprite[] LoadIdle()
        {
            var frames = new Sprite[IdleFrames];
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(IdlePath))
            {
                if (!(asset is Sprite sprite)) continue;
                for (int i = 0; i < IdleFrames; i++)
                {
                    if (sprite.name == IdleFrameName(i)) frames[i] = sprite;
                }
            }
            foreach (Sprite frame in frames)
            {
                if (frame == null) return new Sprite[0];
            }
            return frames;
        }

        /// <summary>The frames of one animation row, in order, or an empty array if the atlas has not been sliced.</summary>
        public static Sprite[] LoadRow(string rowName)
        {
            int count = 0;
            foreach (var row in Rows)
            {
                if (row.name == rowName) count = row.frames;
            }

            var frames = new Sprite[count];
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AtlasPath))
            {
                if (!(asset is Sprite sprite)) continue;
                for (int i = 0; i < count; i++)
                {
                    if (sprite.name == FrameName(rowName, i)) frames[i] = sprite;
                }
            }
            foreach (Sprite frame in frames)
            {
                if (frame == null) return new Sprite[0];
            }
            return frames;
        }
    }
}
