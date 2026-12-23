using System;
using UnityEditor;
using UnityEngine;

namespace EchoMaze.EditorTools
{
    /// <summary>
    /// Generated art for the objects the level places: walls and door leaves.
    ///
    /// The game's walls and doors start as invisible colliders with an EchoSurface signature;
    /// this generator writes the textures that let them actually be seen.
    ///
    /// Every texture is drawn here rather than imported: walls are a dark slate block with a
    /// subtle stone grain that tiles, door leaves are an amber wood leaf with recessed panels.
    /// Both are generated once and committed; regenerate only when the source numbers change.
    /// </summary>
    public static class LevelArt
    {
        public const string SpriteFolder = "Assets/Art/Sprites/Level";

        /// <summary>The wall canvas is 256 texels so a 2 m wall reads cleanly at PPU 128.</summary>
        const int WallCanvas = 256;

        /// <summary>The door leaf canvas is 256 texels tall and half as wide.</summary>
        const int DoorCanvas = 256;

        /// <summary>Dark slate, the colour the MazeBlock shader uses as its base.</summary>
        static readonly Color32 Slate = new Color32(0x2a, 0x2d, 0x33, 0xff);
        static readonly Color32 SlateDark = new Color32(0x1f, 0x21, 0x26, 0xff);
        static readonly Color32 SlateLight = new Color32(0x3a, 0x3f, 0x49, 0xff);
        static readonly Color32 SlateTop = new Color32(0x4a, 0x52, 0x5f, 0xff);

        /// <summary>Amber wood, matching the door leaf colour the map already uses.</summary>
        static readonly Color32 Amber = new Color32(0xcc, 0x8a, 0x46, 0xff);
        static readonly Color32 AmberDark = new Color32(0x9a, 0x6a, 0x2e, 0xff);
        static readonly Color32 AmberLight = new Color32(0xe6, 0xaa, 0x62, 0xff);

        [MenuItem("Tools/Echo Maze/Regenerate Level Art")]
        static void RegenerateMenu()
        {
            if (!GenerateAll())
            {
                Debug.LogWarning("Level art could not be regenerated; see the Console above.");
            }
        }

        static bool GenerateAll()
        {
            EnsureFolder(SpriteFolder);

            var wall = DrawWallTexture(WallCanvas, WallCanvas);
            var door = DrawDoorTexture(DoorCanvas, DoorCanvas);

            bool ok = Write("Wall_Block", wall, Vector2.zero, WallCanvas, WallCanvas) &&
                      Write("Door_Leaf", door, new Vector2(0.5f, 0.5f), DoorCanvas, DoorCanvas);

            if (ok)
            {
                Debug.Log("Level art regenerated under " + SpriteFolder + ".");
            }

            return ok;
        }

        /// <summary>
        /// A dark slate block: a uniform stone base with a soft grain overlay so a long run of
        /// walls reads as masonry rather than one flat slab. The top edge is a touch lighter so
        /// the block reads as a block standing on the floor rather than floating.
        /// </summary>
        static Color32[] DrawWallTexture(int width, int height)
        {
            var pixels = new Color32[width * height];
            int half = width / 2;

            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                // Faint top-edge rim so the block casts a subtle highlight where it meets the floor.
                float rim = Mathf.Clamp01((y - height * 0.88f) * 6f);
                Color32 baseTone = Color32.Lerp(SlateDark, Slate, rim);

                for (int x = 0; x < width; x++)
                {
                    int index = row + x;

                    // Soft stone grain: low-frequency noise so adjacent walls vary slightly.
                    float grain = Mathf.PerlinNoise(x * 0.03f + 100f, y * 0.03f + 200f) * 0.06f - 0.03f;
                    Color32 p = Blend(baseTone, SlateLight, grain);

                    // A thin darker mortar line along the bottom edge, so stacked blocks read as
                    // separate stones rather than one continuous wall.
                    if (y > height * 0.94f)
                    {
                        p = Blend(p, SlateDark, Mathf.Clamp01((y - height * 0.94f) * 30f));
                    }

                    pixels[index] = p;
                }
            }

            return pixels;
        }

        /// <summary>
        /// An amber wood door leaf seen from above: a vertical bar with recessed rectangular panels
        /// and darker grain along the edges. The leaf is one cell wide; drawn at half canvas width
        /// so the sprite's natural aspect matches the door's thin profile.
        /// </summary>
        static Color32[] DrawDoorTexture(int width, int height)
        {
            var pixels = new Color32[width * height];
            int halfH = height / 2;
            int halfW = width / 2;

            for (int y = 0; y < height; y++)
            {
                int row = y * width;

                for (int x = 0; x < width; x++)
                {
                    int index = row + x;

                    // Distance from centre in canvas space; outside the leaf bar is transparent.
                    float dx = (x - halfW) / (float)halfW;
                    float dy = (y - halfH) / (float)halfH;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > 1f)
                    {
                        pixels[index] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Base amber with soft wood grain variation.
                    float grain = Mathf.PerlinNoise(x * 0.05f, y * 0.05f + 300f) * 0.1f - 0.05f;
                    Color32 p = Blend(Amber, AmberLight, grain);

                    // Darker edge band: the leaf reads as wood, not plastic.
                    float edge = 1f - Mathf.Clamp01(dist * 3f - 1f);
                    if (edge > 0f)
                    {
                        p = Blend(p, AmberDark, edge * 0.4f);
                    }

                    // Recessed panels: four rounded rectangles inset from the edges.
                    float panelX = Mathf.Abs(dx) * 2f - 1f;
                    float panelY = Mathf.Abs(dy) * 2f - 1f;
                    if (Mathf.Abs(panelX) > 0.35f && Mathf.Abs(panelX) < 0.85f &&
                        Mathf.Abs(panelY) > 0.35f && Mathf.Abs(panelY) < 0.85f)
                    {
                        float panel = Mathf.Sin(Mathf.PI * (Mathf.Abs(panelX) - 0.35f) / 0.5f) *
                                      Mathf.Sin(Mathf.PI * (Mathf.Abs(panelY) - 0.35f) / 0.5f);
                        p = Blend(p, AmberDark, panel * 0.35f);
                    }

                    pixels[index] = p;
                }
            }

            return pixels;
        }

        static Color32 Blend(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32(
                (byte)(a.r + (b.r - a.r) * t),
                (byte)(a.g + (b.g - a.g) * t),
                (byte)(a.b + (b.b - a.b) * t),
                (byte)(a.a + (b.a - a.a) * t));
        }

        static bool Write(string name, Color32[] pixels, Vector2 pivot, int width, int height)
        {
            string path = SpriteFolder + "/" + name + ".png";
            EnsureFolder(SpriteFolder);

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            ApplySettings(importer, pivot);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) != null;
        }

        static bool ApplySettings(TextureImporter importer, Vector2 pivot)
        {
            bool changed = false;

            void Set(bool current, bool value, Action apply)
            {
                if (current != value)
                {
                    apply();
                    changed = true;
                }
            }

            Set(importer.textureType == TextureImporterType.Sprite, true,
                () => importer.textureType = TextureImporterType.Sprite);
            Set(importer.spriteImportMode == SpriteImportMode.Single, true,
                () => importer.spriteImportMode = SpriteImportMode.Single);
            Set(importer.sRGBTexture, true, () => importer.sRGBTexture = true);
            Set(importer.alphaSource == TextureImporterAlphaSource.FromInput, true,
                () => importer.alphaSource = TextureImporterAlphaSource.FromInput);
            Set(importer.alphaIsTransparency, true, () => importer.alphaIsTransparency = true);
            Set(importer.mipmapEnabled, true, () => importer.mipmapEnabled = true);
            Set(importer.filterMode == FilterMode.Trilinear, true,
                () => importer.filterMode = FilterMode.Trilinear);
            Set(importer.wrapMode == TextureWrapMode.Clamp, true,
                () => importer.wrapMode = TextureWrapMode.Clamp);

            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 128f))
            {
                importer.spritePixelsPerUnit = 128f;
                changed = true;
            }

            if (importer.maxTextureSize != 256)
            {
                importer.maxTextureSize = 256;
                changed = true;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                !Mathf.Approximately(settings.spritePivot.x, pivot.x) ||
                !Mathf.Approximately(settings.spritePivot.y, pivot.y))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                changed = true;
            }

            return changed;
        }

        static void EnsureFolder(string folder)
        {
            if (!System.IO.Directory.Exists(folder))
            {
                System.IO.Directory.CreateDirectory(folder);
            }

            AssetDatabase.Refresh();
        }
    }
}
