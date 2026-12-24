using System.Collections.Generic;
using UnityEngine;

namespace EchoMaze.Gameplay
{
    /// <summary>What a generated object is made of, for the visual layer only.</summary>
    public enum SurfaceStyle
    {
        StoneWall,
        StonePillar,
        WoodCrate,
        WoodDoor,
        MetalPlate,
        MetalWheel,
        Sanctuary,
        Glass,
        ExitGate
    }

    /// <summary>
    /// The room's material library, loaded from the selected design theme with a procedural
    /// fallback for tests and stripped builds.
    ///
    /// The level is generated from a grid, so every wall, pillar, crate and door is born as a
    /// collider with no art reference. Loading the theme tiles from <c>Resources/Surfaces</c>
    /// keeps the level pipeline unchanged and needs no scene wiring; the tiles are the
    /// <c>theme-03-soft-monolith</c> set from <c>DesignVariants</c>.
    ///
    /// The textures are deliberately authored for the shader in <c>RevealedSurface.shader</c>.
    /// The shader supplies the reveal, the cyan wave and the warm lamp light; these textures
    /// supply the thing you recognise once the wave has painted it.
    /// </summary>
    public static class SurfaceArt
    {
        const int Tile = 256;
        const float PixelsPerUnit = 128f;

        /// <summary>Theme tiles are 512 px on the same 2 m canvas as the 256 px procedural tiles.</summary>
        const float ThemePixelsPerUnit = 256f;
        const string ThemeFolder = "Surfaces/";

        static readonly Dictionary<SurfaceStyle, Sprite> sprites = new Dictionary<SurfaceStyle, Sprite>();
        static Material material;

        static readonly Color32 StoneDark = C(0x20, 0x27, 0x30);
        static readonly Color32 StoneMid = C(0x3c, 0x49, 0x57);
        static readonly Color32 StoneLight = C(0x6f, 0x85, 0x97);
        static readonly Color32 StoneWarm = C(0x7b, 0x76, 0x69);
        static readonly Color32 Mortar = C(0x13, 0x19, 0x1f);
        static readonly Color32 Moss = C(0x22, 0x3d, 0x38);

        static readonly Color32 WoodDark = C(0x3b, 0x23, 0x14);
        static readonly Color32 WoodMid = C(0x78, 0x48, 0x26);
        static readonly Color32 WoodLight = C(0xa9, 0x73, 0x3e);
        static readonly Color32 IronDark = C(0x1b, 0x20, 0x24);
        static readonly Color32 IronMid = C(0x3e, 0x49, 0x50);
        static readonly Color32 IronLight = C(0x78, 0x8a, 0x92);
        static readonly Color32 Brass = C(0xc9, 0x94, 0x46);

        static readonly Color32 GlassDark = C(0x0c, 0x2a, 0x33, 0xd0);
        static readonly Color32 GlassMid = C(0x1c, 0x60, 0x6e, 0xb8);
        static readonly Color32 GlassLight = C(0x86, 0xd9, 0xe2, 0xc8);

        static readonly Color32 Rune = C(0x9f, 0xdf, 0xea);
        static readonly Color32 ExitLight = C(0xff, 0xc7, 0x73);

        /// <summary>The shared material. Loaded from Resources when present, so a player build
        /// cannot strip the shader; the runtime constructor is only the editor/test fallback.</summary>
        public static Material Material
        {
            get
            {
                if (material == null)
                {
                    material = Resources.Load<Material>("RevealedSurface");
                    if (material == null)
                    {
                        Shader shader = Shader.Find("EchoMaze/RevealedSurface");
                        if (shader == null)
                        {
                            shader = Shader.Find("Sprites/Default");
                        }

                        material = new Material(shader) { name = "RevealedSurface (runtime)" };
                    }
                }

                return material;
            }
        }

        /// <summary>One shared sprite per style. Loaded from the active theme on first use and never
        /// destroyed by an individual object: a room may have eighty walls and all of them read the same
        /// stone.</summary>
        public static Sprite SpriteOf(SurfaceStyle style)
        {
            if (sprites.TryGetValue(style, out Sprite sprite) && sprite != null)
            {
                return sprite;
            }

            Texture2D theme = Resources.Load<Texture2D>(ThemeFolder + ThemeTileName(style));
            if (theme != null)
            {
                sprite = MakeSprite(theme);
                sprites[style] = sprite;
                return sprite;
            }

            Color32[] pixels;
            int width = Tile;
            int height = Tile;
            TextureWrapMode wrap = TextureWrapMode.Repeat;

            switch (style)
            {
                case SurfaceStyle.StonePillar:
                    pixels = PillarTexture(Tile);
                    wrap = TextureWrapMode.Clamp;
                    break;
                case SurfaceStyle.WoodCrate:
                    pixels = CrateTexture(Tile);
                    wrap = TextureWrapMode.Clamp;
                    break;
                case SurfaceStyle.WoodDoor:
                    width = 256;
                    height = 64;
                    pixels = DoorTexture(width, height);
                    wrap = TextureWrapMode.Clamp;
                    break;
                case SurfaceStyle.MetalPlate:
                    pixels = PlateTexture(Tile);
                    wrap = TextureWrapMode.Clamp;
                    break;
                case SurfaceStyle.MetalWheel:
                    pixels = WheelTexture(Tile);
                    wrap = TextureWrapMode.Clamp;
                    break;
                case SurfaceStyle.Sanctuary:
                    pixels = SanctuaryTexture(Tile);
                    wrap = TextureWrapMode.Clamp;
                    break;
                case SurfaceStyle.Glass:
                    pixels = GlassTexture(Tile);
                    break;
                case SurfaceStyle.ExitGate:
                    pixels = ExitTexture(Tile);
                    wrap = TextureWrapMode.Clamp;
                    break;
                default:
                    pixels = WallTexture(Tile);
                    break;
            }

            sprite = MakeSprite(pixels, width, height, wrap);
            sprites[style] = sprite;
            return sprite;
        }

        // ------------------------------------------------------------------ sprite plumbing

        /// <summary>The file name of a style's tile under <c>Resources/Surfaces</c>.</summary>
        static string ThemeTileName(SurfaceStyle style)
        {
            switch (style)
            {
                case SurfaceStyle.StonePillar: return "pillar";
                case SurfaceStyle.WoodCrate: return "crate";
                case SurfaceStyle.WoodDoor: return "door";
                case SurfaceStyle.MetalPlate: return "plate";
                case SurfaceStyle.MetalWheel: return "wheel";
                case SurfaceStyle.Sanctuary: return "sanctuary";
                case SurfaceStyle.Glass: return "glass";
                case SurfaceStyle.ExitGate: return "exit";
                default: return "wall";
            }
        }

        static Sprite MakeSprite(Texture2D texture)
        {
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                                 new Vector2(0.5f, 0.5f), ThemePixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakeSprite(Color32[] pixels, int width, int height, TextureWrapMode wrap)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = "SurfaceArt",
                filterMode = FilterMode.Trilinear,
                wrapMode = wrap,
                anisoLevel = 2
            };

            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f),
                                 PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        // ------------------------------------------------------------------ stone wall

        /// <summary>
        /// A running-bond stone wall. Every row is offset by half a block, the texture wraps at
        /// the edges, and each block gets its own tone, a chipped edge and a top highlight. The
        /// mortar lines are the only thing that needs to meet at the seam, which is what makes a
        /// long generated wall tile without a visible repeat.
        /// </summary>
        static Color32[] WallTexture(int size)
        {
            var pixels = new Color32[size * size];
            const int brickW = 128;
            const int brickH = 64;
            const int gap = 6;
            int bricksPerRow = size / brickW;

            for (int y = 0; y < size; y++)
            {
                int row = y / brickH;
                int localY = y % brickH;
                int offset = (row & 1) * (brickW / 2);
                int rowIndex = row % (size / brickH);

                for (int x = 0; x < size; x++)
                {
                    int across = x + offset;
                    int brickX = across / brickW;
                    int localX = across % brickW;
                    int brickIndex = ((brickX % bricksPerRow) + bricksPerRow) % bricksPerRow;

                    bool mortar = localX < gap || localY < gap;
                    Color32 c;

                    if (mortar)
                    {
                        float grit = Hash(x, y, 17) * 0.16f;
                        c = Mix(Mortar, StoneDark, grit);
                    }
                    else
                    {
                        float tone = Hash(brickIndex, rowIndex, 31);
                        float blotch = Fbm(x * 0.035f, y * 0.035f, 7);
                        Color32 baseColor = Mix(StoneDark, StoneMid, 0.45f + tone * 0.40f);
                        baseColor = Mix(baseColor, StoneLight, Mathf.Clamp01(blotch * 0.22f - 0.03f));

                        // Damp patches read as a cellar, not a clean castle.
                        float damp = Fbm(x * 0.012f + 11f, y * 0.018f + 3f, 27);
                        if (damp > 0.58f)
                        {
                            baseColor = Mix(baseColor, Moss, Mathf.Clamp01((damp - 0.58f) * 1.6f));
                        }

                        // Top of each brick catches light; bottom falls into its own shadow.
                        float top = Mathf.InverseLerp(brickH - gap - 10, brickH - gap, localY);
                        float bottom = Mathf.InverseLerp(gap + 10, gap, localY);
                        baseColor = Mix(baseColor, StoneLight, top * 0.26f);
                        baseColor = Mix(baseColor, StoneDark, bottom * 0.34f);

                        // Chipped corners: a few dark pixels just inside the mortar.
                        float chip = Hash(brickIndex * 17 + localX, rowIndex * 31 + localY, 43);
                        if ((localX < gap + 4 || localX > brickW - gap - 4 ||
                             localY < gap + 4 || localY > brickH - gap - 4) && chip < 0.22f)
                        {
                            baseColor = Mix(baseColor, StoneDark, 0.55f);
                        }

                        // Ridged noise makes hairline cracks without a second texture pass.
                        float crack = Mathf.Abs(Fbm(x * 0.028f + 5f, y * 0.022f + 9f, 71) - 0.5f);
                        if (crack < 0.012f)
                        {
                            baseColor = Mix(baseColor, StoneDark, 0.62f);
                        }

                        float grain = (Hash(x, y, 53) - 0.5f) * 0.08f;
                        c = Shift(baseColor, grain);
                    }

                    pixels[y * size + x] = c;
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ stone pillar

        /// <summary>
        /// A round column seen from above: a carved ring near the rim, a shallow dome, flutes
        /// around the side and a rosette at the centre. Alpha outside the circle.
        /// </summary>
        static Color32[] PillarTexture(int size)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            float radius = size * 0.47f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - centre) / radius;
                    float dy = (y - centre) / radius;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1.04f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.97f, 1.04f, r));
                    float light = Mathf.Clamp01(0.55f + dy * 0.38f - dx * 0.22f);
                    Color32 c = Mix(StoneDark, StoneMid, light);
                    c = Mix(c, StoneLight, Mathf.Clamp01((dy * 0.5f + 0.5f) * 0.30f));

                    // Dome shading: the centre is a little brighter than the rim.
                    c = Mix(c, StoneLight, Mathf.Clamp01((1f - r) * 0.22f));

                    // Carved rings.
                    float ring = Mathf.Abs(r - 0.78f);
                    if (ring < 0.035f)
                    {
                        float carve = 1f - ring / 0.035f;
                        c = Mix(c, StoneDark, carve * 0.55f);
                        c = Mix(c, StoneLight, Mathf.Clamp01(dy) * carve * 0.22f);
                    }

                    float inner = Mathf.Abs(r - 0.30f);
                    if (inner < 0.022f)
                    {
                        c = Mix(c, StoneDark, 0.45f);
                    }

                    // Flutes: twelve shallow grooves around the rim.
                    float angle = Mathf.Atan2(dy, dx);
                    float flute = Mathf.Sin(angle * 12f);
                    if (r > 0.48f)
                    {
                        c = Shift(c, flute * 0.025f * Mathf.InverseLerp(0.48f, 0.9f, r));
                    }

                    // Stone grain and a few chips.
                    c = Shift(c, (Hash(x, y, 83) - 0.5f) * 0.06f);
                    if (r > 0.88f && Hash(x, y, 97) < 0.10f)
                    {
                        c = Mix(c, StoneDark, 0.45f);
                    }

                    // Rosette at the centre.
                    if (r < 0.15f)
                    {
                        float petal = 0.5f + 0.5f * Mathf.Sin(angle * 6f);
                        c = Mix(c, StoneDark, 0.35f * petal);
                    }

                    pixels[y * size + x] = new Color32(c.r, c.g, c.b, (byte)(alpha * 255f));
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ crate

        /// <summary>A banded wooden crate: vertical planks, an iron frame, a diagonal brace and nails.</summary>
        static Color32[] CrateTexture(int size)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            const int border = 16;
            const int plankW = 48;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    float alpha = Mathf.Clamp01(edge / 3f);
                    if (edge < 1f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    bool frame = x < border || x >= size - border || y < border || y >= size - border;
                    bool brace = Mathf.Abs(Mathf.Abs(x - centre) - Mathf.Abs(y - centre)) < 13f;
                    Color32 c;

                    if (frame || brace)
                    {
                        // The diagonal brace is wood, the outer frame is iron.
                        if (frame)
                        {
                            c = Mix(IronDark, IronMid, Hash(x, y, 13) * 0.45f);
                            if (x < 2 || y < 2 || x > size - 3 || y > size - 3)
                            {
                                c = IronLight;
                            }
                        }
                        else
                        {
                            c = Mix(WoodDark, WoodMid, 0.55f + Hash(x / 3, y / 3, 5) * 0.3f);
                        }
                    }
                    else
                    {
                        int plank = x / plankW;
                        float tone = Hash(plank, 0, 21);
                        c = Mix(WoodDark, WoodMid, 0.45f + tone * 0.35f);
                        c = Mix(c, WoodLight, Mathf.Clamp01((y / (float)size - 0.25f) * 0.35f));

                        // Grain runs along the plank.
                        float grain = Fbm(x * 0.02f, y * 0.11f, 33);
                        c = Shift(c, (grain - 0.5f) * 0.18f);

                        // Dark seam between planks.
                        if (x % plankW < 2)
                        {
                            c = Mix(c, WoodDark, 0.8f);
                        }
                    }

                    // Nails at the corners and at the ends of the brace.
                    if (Nail(x, y, border + 10, border + 10, 4f) ||
                        Nail(x, y, size - border - 11, border + 10, 4f) ||
                        Nail(x, y, border + 10, size - border - 11, 4f) ||
                        Nail(x, y, size - border - 11, size - border - 11, 4f))
                    {
                        c = Mix(IronLight, Brass, 0.25f);
                    }

                    pixels[y * size + x] = new Color32(c.r, c.g, c.b, (byte)(alpha * 255f));
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ door leaf

        /// <summary>
        /// A door leaf seen from above: long wood bars, three iron straps with rivets and a
        /// brass handle. The texture is wide and short because the leaf itself is wide and thin.
        /// </summary>
        static Color32[] DoorTexture(int width, int height)
        {
            var pixels = new Color32[width * height];
            float mid = (height - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float edge = Mathf.Min(y, height - 1 - y);
                    Color32 c = Mix(WoodDark, WoodMid, 0.5f + Hash(x / 7, 0, 61) * 0.28f);

                    // Long grain, knots and a warm top edge.
                    float grain = Fbm(x * 0.06f, y * 0.22f, 19);
                    c = Shift(c, (grain - 0.5f) * 0.22f);
                    c = Mix(c, WoodLight, Mathf.Clamp01((y / (float)height - 0.4f) * 0.35f));

                    // Rounded wood edge.
                    if (edge < 3f)
                    {
                        c = Mix(c, WoodDark, 1f - edge / 3f);
                    }

                    // Three iron straps.
                    if (Mathf.Abs(x - 30) < 9f || Mathf.Abs(x - width / 2) < 9f ||
                        Mathf.Abs(x - (width - 31)) < 9f)
                    {
                        float across = Mathf.Abs(y - mid) / mid;
                        c = Mix(IronDark, IronMid, 0.35f + (1f - across) * 0.35f);
                        if (edge < 2f || edge > height - 3f)
                        {
                            c = IronLight;
                        }
                    }

                    // Rivets along every strap.
                    if ((Mathf.Abs(x - 30) < 9f || Mathf.Abs(x - width / 2) < 9f ||
                         Mathf.Abs(x - (width - 31)) < 9f) &&
                        (Mathf.Abs(y - 14) < 2.5f || Mathf.Abs(y - height + 15) < 2.5f))
                    {
                        c = Mix(IronLight, Brass, 0.18f);
                    }

                    // A brass ring handle in the middle of the leaf.
                    float hx = x - width * 0.5f;
                    float hy = y - mid;
                    float hr = Mathf.Sqrt(hx * hx + hy * hy);
                    if (hr > 10f && hr < 15f)
                    {
                        c = Mix(Brass, IronLight, Mathf.Clamp01((mid - y) / mid) * 0.25f);
                    }

                    pixels[y * width + x] = new Color32(c.r, c.g, c.b, 255);
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ metal plate

        /// <summary>A bolted metal plate with concentric grooves; the resonance plate's face.</summary>
        static Color32[] PlateTexture(int size)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            float radius = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - centre) / radius;
                    float dy = (y - centre) / radius;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1.02f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.97f, 1.02f, r));
                    float light = Mathf.Clamp01(0.48f + dy * 0.38f - dx * 0.20f);
                    Color32 c = Mix(IronDark, IronMid, light);
                    c = Mix(c, IronLight, Mathf.Clamp01((1f - r) * 0.25f + dy * 0.15f));

                    // Grooves.
                    float groove = Mathf.Abs(Mathf.Sin(r * Mathf.PI * 7f));
                    c = Shift(c, (groove - 0.5f) * 0.10f);

                    if (Mathf.Abs(r - 0.82f) < 0.025f)
                    {
                        c = Mix(c, IronLight, 0.55f);
                    }

                    // Six bolts.
                    float angle = Mathf.Atan2(dy, dx);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI * 2f / 6f;
                        float bx = Mathf.Cos(a) * 0.64f;
                        float by = Mathf.Sin(a) * 0.64f;
                        float d = Mathf.Sqrt((dx - bx) * (dx - bx) + (dy - by) * (dy - by));
                        if (d < 0.055f)
                        {
                            c = Mix(c, IronLight, 0.75f);
                        }
                    }

                    // Central glyph: a ring and three spokes.
                    if (r < 0.20f)
                    {
                        c = Mix(c, IronDark, 0.32f);
                        if (Mathf.Abs(r - 0.14f) < 0.018f ||
                            Mathf.Abs(Mathf.Sin(angle * 3f)) < 0.18f)
                        {
                            c = Mix(c, Brass, 0.55f);
                        }
                    }

                    pixels[y * size + x] = new Color32(c.r, c.g, c.b, (byte)(alpha * 255f));
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ valve wheel

        /// <summary>A six-spoked iron handwheel, transparent between the spokes.</summary>
        static Color32[] WheelTexture(int size)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            float radius = size * 0.47f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - centre) / radius;
                    float dy = (y - centre) / radius;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    bool rim = r > 0.83f && r < 1.0f;
                    bool hub = r < 0.24f;
                    bool spoke = false;

                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI * 2f / 6f;
                        float along = dx * Mathf.Cos(a) + dy * Mathf.Sin(a);
                        float across = -dx * Mathf.Sin(a) + dy * Mathf.Cos(a);
                        if (along > 0f && along < 0.88f && Mathf.Abs(across) < 0.075f)
                        {
                            spoke = true;
                        }
                    }

                    if (!rim && !hub && !spoke)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float light = Mathf.Clamp01(0.52f + dy * 0.34f - dx * 0.22f);
                    Color32 c = Mix(IronDark, IronMid, light);
                    c = Mix(c, IronLight, Mathf.Clamp01((1f - r) * 0.18f));

                    if (rim && r > 0.94f)
                    {
                        c = Mix(c, IronLight, Mathf.Clamp01(dy + 0.25f) * 0.45f);
                    }

                    if (hub)
                    {
                        c = Mix(c, Brass, 0.22f);
                    }

                    c = Shift(c, (Mathf.Sin(angle * 9f) * 0.02f));

                    pixels[y * size + x] = new Color32(c.r, c.g, c.b, 255);
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ sanctuary

        /// <summary>A carved stone dais: concentric rings, eight runes and a central glyph.</summary>
        static Color32[] SanctuaryTexture(int size)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            float radius = size * 0.47f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - centre) / radius;
                    float dy = (y - centre) / radius;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1.02f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.96f, 1.02f, r));
                    float light = Mathf.Clamp01(0.42f + dy * 0.30f - dx * 0.18f);
                    Color32 c = Mix(StoneDark, StoneMid, light);
                    c = Mix(c, StoneLight, Mathf.Clamp01((1f - r) * 0.16f));

                    // Three carved rings.
                    if (Mathf.Abs(r - 0.86f) < 0.025f || Mathf.Abs(r - 0.62f) < 0.018f ||
                        Mathf.Abs(r - 0.34f) < 0.014f)
                    {
                        c = Mix(c, StoneDark, 0.55f);
                        c = Mix(c, Rune, 0.16f);
                    }

                    // Eight ticks, like the marks around a compass.
                    float angle = Mathf.Atan2(dy, dx);
                    float tick = Mathf.Abs(Mathf.Sin(angle * 4f));
                    if (r > 0.68f && r < 0.80f && tick < 0.10f)
                    {
                        c = Mix(c, Rune, 0.42f);
                    }

                    // Central glyph: a small ring and a cross.
                    if (r < 0.16f)
                    {
                        c = Mix(c, StoneDark, 0.30f);
                        if (Mathf.Abs(r - 0.10f) < 0.013f ||
                            Mathf.Abs(Mathf.Sin(angle * 2f)) < 0.13f)
                        {
                            c = Mix(c, Rune, 0.50f);
                        }
                    }

                    c = Shift(c, (Hash(x, y, 123) - 0.5f) * 0.05f);
                    pixels[y * size + x] = new Color32(c.r, c.g, c.b, (byte)(alpha * 255f));
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ glass floor

        /// <summary>Cracked blue-green glass. The alpha is real: this surface is a floor, not a wall.</summary>
        static Color32[] GlassTexture(int size)
        {
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float tint = Fbm(x * 0.03f, y * 0.03f, 141);
                    Color32 c = Mix(GlassDark, GlassMid, 0.35f + tint * 0.35f);

                    // A fan of cracks radiating from a few seeded points.
                    for (int k = 0; k < 4; k++)
                    {
                        float px = Hash(k, 0, 151) * size;
                        float py = Hash(0, k, 157) * size;
                        float dx = x - px;
                        float dy = y - py;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Atan2(dy, dx);
                        float crack = Mathf.Abs(Mathf.Sin(a * (2.5f + k)));
                        if (d > 8f && d < size * 0.55f && crack < 0.08f)
                        {
                            c = Mix(c, GlassLight, 0.62f);
                        }
                    }

                    // Small faceted shards: bright along one diagonal edge.
                    float facet = Mathf.Sin((x + y * 0.7f) * 0.12f + tint * 4f);
                    if (facet > 0.92f)
                    {
                        c = Mix(c, GlassLight, (facet - 0.92f) * 2.4f);
                    }

                    c = Shift(c, (Hash(x, y, 163) - 0.5f) * 0.10f);
                    pixels[y * size + x] = c;
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ exit

        /// <summary>
        /// The one free light in the game. A dark iron socket set in a carved stone frame, with a
        /// warm well of light sunk into the middle. The light is radial; a straight band read as a
        /// picture frame at tile size, while a glowing oculus reads as a place from any direction.
        /// </summary>
        static Color32[] ExitTexture(int size)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            const int frame = 26;
            const int lip = 34;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x < frame || x >= size - frame || y < frame || y >= size - frame;
                    float dx = (x - centre) / centre;
                    float dy = (y - centre) / centre;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 c;

                    if (border)
                    {
                        // Carved stone frame with a cut inner lip, so the socket looks recessed.
                        c = Mix(StoneDark, StoneMid, 0.55f + Hash(x / 8, y / 8, 171) * 0.25f);
                        bool innerEdge = x == frame || x == size - frame - 1 ||
                                         y == frame || y == size - frame - 1;
                        if (innerEdge)
                        {
                            c = Mix(c, StoneDark, 0.55f);
                        }

                        if (x < 2 || y < 2 || x > size - 3 || y > size - 3)
                        {
                            c = Mix(c, StoneLight, 0.30f);
                        }
                    }
                    else
                    {
                        // Iron socket: nearly black at the rim, then a warm well of light.
                        c = Mix(IronDark, IronMid, 0.18f + Hash(x / 11, y / 11, 181) * 0.18f);

                        float fromEdge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                        float lipShade = 1f - Mathf.InverseLerp(frame, frame + lip * 0.7f, fromEdge);
                        c = Mix(c, StoneDark, lipShade * 0.65f);

                        float glow = Mathf.Clamp01(1f - r / 0.62f);
                        glow *= glow;
                        c = Mix(c, ExitLight, glow * 0.92f);

                        // A thin rune ring around the well catches the light from inside.
                        float ring = Mathf.Abs(r - 0.60f);
                        if (ring < 0.035f)
                        {
                            c = Mix(c, ExitLight, (1f - ring / 0.035f) * 0.55f);
                        }
                    }

                    c = Shift(c, (Hash(x, y, 191) - 0.5f) * 0.05f);
                    pixels[y * size + x] = c;
                }
            }

            return pixels;
        }

        // ------------------------------------------------------------------ math and noise

        static Color32 C(int r, int g, int b, int a = 255) =>
            new Color32((byte)r, (byte)g, (byte)b, (byte)a);

        static Color32 Mix(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32(
                (byte)(a.r + (b.r - a.r) * t),
                (byte)(a.g + (b.g - a.g) * t),
                (byte)(a.b + (b.b - a.b) * t),
                (byte)(a.a + (b.a - a.a) * t));
        }

        static Color32 Shift(Color32 c, float amount)
        {
            int k = Mathf.RoundToInt(amount * 255f);
            return new Color32(
                (byte)Mathf.Clamp(c.r + k, 0, 255),
                (byte)Mathf.Clamp(c.g + k, 0, 255),
                (byte)Mathf.Clamp(c.b + k, 0, 255),
                c.a);
        }

        static bool Nail(int x, int y, int cx, int cy, float radius)
        {
            float dx = x - cx;
            float dy = y - cy;
            return dx * dx + dy * dy < radius * radius;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        static float Fbm(float x, float y, int seed)
        {
            float sum = 0f;
            float amplitude = 0.55f;
            float frequency = 1f;
            for (int i = 0; i < 3; i++)
            {
                sum += Mathf.PerlinNoise(x * frequency + seed * 0.37f, y * frequency + seed * 0.71f) *
                       amplitude;
                frequency *= 2.07f;
                amplitude *= 0.48f;
            }

            return Mathf.Clamp01(sum);
        }
    }
}
