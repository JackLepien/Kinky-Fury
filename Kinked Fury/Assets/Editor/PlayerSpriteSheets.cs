using UnityEditor;
using UnityEngine;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// The player's sprite sheets and which frames each animation state plays.
    ///
    /// The sheets are cut from rows of Assets/Art/Player/Spearwoman-Sheet_NOSPEAR.psd (a 128x115 grid) into 64x64 cells
    /// with the feet 3 px above the cell bottom and the body centred, so one shared pivot at the feet keeps the
    /// character from jittering between frames:
    ///   spearwoman_idle_64px  PSD row 1 (8 frames)
    ///   spearwoman_run_64px   PSD row 3 (8 frames)
    ///   spearwoman_air_64px   PSD rows 7, 8 and 9 (3 frames each, 9 in total)
    ///   spearwoman_whip_64px  the whip throw (6 frames): AI-generated, then edited by Tools/build_whip_throw_sheet.py
    ///   spearwoman_hurt_64px  PSD row 24 (4 frames: a white flash, then the recoil)
    ///   spearwoman_death_96x64 PSD row 25 (9 frames in wider 96x64 cells: the flash, then the fall to the floor)
    /// The air sheet's frames are shared out between jump, rise, fall and landing by <see cref="States"/>.
    /// The PSD has no dedicated landing row, so landing is a single frame.
    /// </summary>
    public static class PlayerSpriteSheets
    {
        public const int CellSize = 64;
        private const float FeetFromCellBottom = 3f;

        /// <summary>
        /// About 46 px tall, so 23 pixels per unit makes the character about 2 world units tall, matching the
        /// player's 2-unit collider.
        /// </summary>
        public const float PixelsPerUnit = 23f;

        private struct Sheet
        {
            public string Name;
            public int Frames;
            public int CellWidth;   // cells are always 64 tall
            public float PivotX;    // 0..1 across the cell
        }

        private static readonly Sheet[] Sheets =
        {
            new Sheet { Name = "spearwoman_idle_64px", Frames = 8, CellWidth = 64, PivotX = 0.5f },
            new Sheet { Name = "spearwoman_run_64px", Frames = 8, CellWidth = 64, PivotX = 0.5f },
            new Sheet { Name = "spearwoman_air_64px", Frames = 9, CellWidth = 64, PivotX = 0.5f },
            new Sheet { Name = "spearwoman_whip_64px", Frames = 6, CellWidth = 64, PivotX = 0.5f },
            new Sheet { Name = "spearwoman_hurt_64px", Frames = 4, CellWidth = 64, PivotX = 0.5f },
            // Wider cells: she falls backwards and lies down to the left of where she stood, so the pivot sits on
            // the body column (55 of 96), keeping her anchored in place.
            new Sheet { Name = "spearwoman_death_96x64", Frames = 9, CellWidth = 96, PivotX = 55f / 96f },
        };

        /// <summary>Animation state, the sheet it plays from, and the frames used (indices into that sheet).</summary>
        private static readonly (string state, string sheet, int[] frames)[] States =
        {
            ("idle", "spearwoman_idle_64px", new[] { 0, 1, 2, 3, 4, 5, 6, 7 }),
            ("run", "spearwoman_run_64px", new[] { 0, 1, 2, 3, 4, 5, 6, 7 }),
            ("jump", "spearwoman_air_64px", new[] { 0, 1, 2 }),     // PSD row 7: launching, leaning forward
            ("rise", "spearwoman_air_64px", new[] { 3, 4 }),        // PSD row 8, frames 1-2: the same lean, rising
            ("fall", "spearwoman_air_64px", new[] { 6, 7, 8 }),     // PSD row 9: upright, hair streaming up
            ("landing", "spearwoman_air_64px", new[] { 5 }),        // PSD row 8, frame 3: upright, feet planting
            // Whip throw: wind-up, throw start, throw, full extension (held while the whip is out), pull back,
            // recovery. The first four frames play while the whip extends and the last two while it retracts.
            ("whip", "spearwoman_whip_64px", new[] { 0, 1, 2, 3, 4, 5 }),
            // Hit: a white flash, then the recoil (PSD row 24). Death: the same flash, then the fall to the
            // floor (PSD row 25); the last frame is held while she is dead.
            ("hurt", "spearwoman_hurt_64px", new[] { 0, 1, 2, 3 }),
            ("death", "spearwoman_death_96x64", new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }),
        };

        /// <summary>
        /// Where the fist is in each whip frame, in pixels from the top left of the 64x64 cell (measured from the
        /// art). The whip starts here, so the Hand follows the fist through the throw.
        /// </summary>
        private static readonly Vector2[] WhipFistPixels =
        {
            new Vector2(40f, 22f), new Vector2(42f, 30f), new Vector2(49f, 25f),
            new Vector2(54f, 28.5f), new Vector2(48f, 31.5f), new Vector2(41f, 38f),
        };

        /// <summary>
        /// The fist positions as offsets from the player root (the collider's centre, 1 unit above the feet),
        /// facing right. The sprite's pivot is on the feet, 3 px above the bottom of its cell and centred.
        /// </summary>
        public static Vector2[] WhipHandOffsets()
        {
            var offsets = new Vector2[WhipFistPixels.Length];
            for (int i = 0; i < offsets.Length; i++)
            {
                float x = (WhipFistPixels[i].x - CellSize / 2f) / PixelsPerUnit;
                float yAboveFeet = (CellSize - FeetFromCellBottom - WhipFistPixels[i].y) / PixelsPerUnit;
                offsets[i] = new Vector2(x, yAboveFeet - 1f);
            }
            return offsets;
        }

        private static string PathOf(string sheet) => $"Assets/Art/Player/{sheet}.png";

        /// <summary>
        /// Frames of one animation state in order, or an empty array if its sheet is missing or not sliced.
        /// </summary>
        public static Sprite[] Load(string state)
        {
            foreach (var entry in States)
            {
                if (entry.state != state) continue;

                var byName = new System.Collections.Generic.Dictionary<string, Sprite>();
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(PathOf(entry.sheet)))
                {
                    if (asset is Sprite sprite) byName[sprite.name] = sprite;
                }

                var frames = new Sprite[entry.frames.Length];
                for (int i = 0; i < frames.Length; i++)
                {
                    if (!byName.TryGetValue($"{entry.sheet}_{entry.frames[i]}", out frames[i])) return new Sprite[0];
                }
                return frames;
            }
            return new Sprite[0];
        }

        /// <summary>
        /// Slices every player sheet on the 64x64 grid with Point filtering (crisp pixels, no blur), no
        /// compression and no mipmaps. Keeps sprite names, so scene references survive. Safe to re-run.
        /// </summary>
        [MenuItem("Kinked Fury/Slice Player Sprite Sheets")]
        public static void SliceAll()
        {
            AssetDatabase.Refresh(); // pick up sheets just written by Tools/export_player_sheets.py
            foreach (Sheet sheet in Sheets)
            {
                var importer = AssetImporter.GetAtPath(PathOf(sheet.Name)) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogError("Player sheet not found at " + PathOf(sheet.Name));
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;

                var pivot = new Vector2(sheet.PivotX, FeetFromCellBottom / CellSize);
                var slices = new SpriteMetaData[sheet.Frames];
                for (int i = 0; i < slices.Length; i++)
                {
                    slices[i] = new SpriteMetaData
                    {
                        name = $"{sheet.Name}_{i}",
                        rect = new Rect(i * sheet.CellWidth, 0, sheet.CellWidth, CellSize),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = pivot,
                    };
                }
#pragma warning disable CS0618 // simplest route; the data provider API is the non-obsolete one
                importer.spritesheet = slices;
#pragma warning restore CS0618
                importer.SaveAndReimport();
            }
            Debug.Log("Sliced the player sprite sheets.");
        }
    }
}
