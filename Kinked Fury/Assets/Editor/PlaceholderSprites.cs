using System.IO;
using UnityEditor;
using UnityEngine;

namespace KinkedFury.EditorTools
{
    /// <summary>
    /// Plain geometric placeholder sprites (square, triangle, circle) for test scenes. Each is a 64x64 white
    /// PNG imported at 64 pixels per unit, so it is exactly 1x1 world unit at scale 1: scale a square to get
    /// any rectangle, and tint it with SpriteRenderer.color. Created on first use under Assets/Art/Placeholders.
    /// These replace Unity's built-in UI sprite, whose rounded corners made boxes look like buttons.
    /// </summary>
    public static class PlaceholderSprites
    {
        private const string Folder = "Assets/Art/Placeholders";
        private const int Size = 64;

        /// <summary>Creates any missing placeholder sprite so the full set is always available in the project.</summary>
        public static void EnsureAll()
        {
            _ = Square;
            _ = Triangle;
            _ = Circle;
            _ = FadeRight;
        }

        public static Sprite Square => LoadOrCreate("Square", (x, y) => 1f);

        /// <summary>White that is solid along the left edge and fades to clear along the right: tint it black and
        /// stretch or rotate it to make soft shadows along the edges of solid pieces.</summary>
        public static Sprite FadeRight => LoadOrCreate("FadeRight", (x, y) => 1f - x);

        /// <summary>Isoceles triangle, apex at the top centre, base along the bottom edge.</summary>
        public static Sprite Triangle => LoadOrCreate("Triangle", (x, y) =>
        {
            // y is measured from the top: half-width grows linearly from 0 at the apex to 0.5 at the base.
            float halfWidth = y * 0.5f;
            return Mathf.Abs(x - 0.5f) <= halfWidth ? 1f : 0f;
        });

        public static Sprite Circle => LoadOrCreate("Circle", (x, y) =>
            (x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f) <= 0.25f ? 1f : 0f);

        // alpha(x, y) takes coordinates normalised to 0..1 with y = 0 at the TOP of the image, and returns 0..1.
        private static Sprite LoadOrCreate(string name, System.Func<float, float, float> alpha)
        {
            string path = $"{Folder}/{name}.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            Directory.CreateDirectory(Folder);
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[Size * Size];
            for (int row = 0; row < Size; row++)
            {
                for (int col = 0; col < Size; col++)
                {
                    float x = (col + 0.5f) / Size;
                    float yFromTop = (row + 0.5f) / Size;
                    // Texture rows run bottom-up, so flip.
                    pixels[(Size - 1 - row) * Size + col] =
                        new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(alpha(x, yFromTop))));
                }
            }
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Size;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
