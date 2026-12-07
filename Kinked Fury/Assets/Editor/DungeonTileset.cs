using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Cuts Assets/Art/Environment/dungeon_tileset.png into the named pieces the level uses, with Point
    /// filtering and the same 23 pixels per unit as the player (so the art shares one pixel size).
    /// The sheet is a loose collection of pieces on a 32 px grid, not a uniform tile grid, so the pieces are
    /// listed here with their pixel rectangles (measured from the art; y counts from the TOP of the image).
    /// </summary>
    public static class DungeonTileset
    {
        public const string Path = "Assets/Art/Environment/dungeon_tileset.png";
        public const int TorchFrames = 7;
        private const int SheetHeight = 704;

        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomCentre = new Vector2(0.5f, 0f);
        private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);

        private struct Piece
        {
            public string Name;
            public int X, Y, W, H;
            public Vector2 Pivot;
        }

        private static Piece P(string name, int x, int y, int w, int h, Vector2 pivot)
        {
            return new Piece { Name = name, X = x, Y = y, W = w, H = h, Pivot = pivot };
        }

        private static readonly Piece[] Pieces = BuildPieces();

        private static Piece[] BuildPieces()
        {
            var list = new List<Piece>
            {
                // Ground slab: cobbled top, fading to black underneath. Tiles sideways.
                P("slab", 384, 160, 192, 64, TopCentre),
                // Floating ledges: mossy and plain, short and long.
                P("ledge_moss_short", 416, 256, 54, 32, TopCentre),
                P("ledge_moss_long", 416, 288, 118, 32, TopCentre),
                P("ledge_plain_short", 416, 320, 54, 32, TopCentre),
                P("ledge_plain_long", 416, 352, 118, 32, TopCentre),
                // Ceiling beam, cut into a left end, a right end and a middle that tiles sideways (dark above,
                // cobbled underside). Pivots are the bottom left so each can be placed by its left edge.
                P("ceiling_L", 32, 32, 32, 32, BottomLeft),
                P("ceiling_mid", 64, 32, 192, 32, BottomLeft),
                P("ceiling_R", 256, 32, 32, 32, BottomLeft),
                // Seamless brick wall tile: the clean interior of the brick block (its outer rows and columns are a
                // darker frame that showed as seams). Repeats in both directions; bottom centre pivot.
                P("brick_tile", 848, 467, 64, 32, BottomCentre),
                // Doorways (the first has a gold edge).
                P("door_gold", 64, 416, 64, 96, BottomCentre),
                P("door_plain", 160, 416, 64, 96, BottomCentre),
                // Hanging vine garlands (top edge attaches to the ceiling), cut apart from one strip.
                P("vine_a", 608, 480, 64, 35, TopCentre),
                P("vine_b", 673, 480, 62, 26, TopCentre),
                P("vine_c", 736, 480, 77, 32, TopCentre),
                // Back-wall panels with pillars.
                P("pillars_a", 352, 416, 96, 160, BottomCentre),
                P("pillars_b", 480, 448, 96, 128, BottomCentre),
            };
            for (int i = 0; i < TorchFrames; i++) list.Add(P($"torch_{i}", 192 + 64 * i, 608, 32, 64, BottomCentre));
            return list.ToArray();
        }

        [MenuItem("Kinked Fury/Slice Dungeon Tileset")]
        public static void Slice()
        {
            var importer = AssetImporter.GetAtPath(Path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Dungeon tileset not found at " + Path);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PlayerSpriteSheets.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;

            // Full-rect meshes are needed for sprites drawn in tiled mode (ground, walls).
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            var slices = new SpriteMetaData[Pieces.Length];
            for (int i = 0; i < slices.Length; i++)
            {
                slices[i] = new SpriteMetaData
                {
                    name = Pieces[i].Name,
                    rect = new Rect(Pieces[i].X, SheetHeight - Pieces[i].Y - Pieces[i].H, Pieces[i].W, Pieces[i].H),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = Pieces[i].Pivot,
                };
            }
#pragma warning disable CS0618 // simplest route; the data provider API is the non-obsolete one
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();
            Debug.Log($"Sliced {slices.Length} dungeon tileset pieces.");
        }

        /// <summary>A piece by name, slicing the sheet first if it has not been sliced yet. Null if missing.</summary>
        public static Sprite Get(string name)
        {
            Sprite sprite = Find(name);
            if (sprite != null) return sprite;
            Slice();
            return Find(name);
        }

        private static Sprite Find(string name)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(Path))
            {
                if (asset is Sprite sprite && sprite.name == name) return sprite;
            }
            return null;
        }
    }
}
