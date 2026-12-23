using System;
using System.Collections.Generic;
using EchoMaze.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoMaze.EditorTools
{
    /// <summary>
    /// The up/down walk rig: the two stills the game already draws facing the camera and facing away,
    /// cut into a body and two feet so <c>PlayerVisual</c> can step them.
    ///
    /// The character was delivered as one still per pose, and the two vertical poses have a clean band at
    /// the bottom: two rounded feet under the cloak, separated by a notch. That band is the only part of
    /// the drawing that has to move for a walk, so it is cut out here and put back together in code —
    /// no new character art, no Animator, no frame sheet. The cut row is measured from the alpha
    /// silhouette (the highest row where the two feet are still two separate spans), and every pixel is
    /// copied from the source, so the neutral composite is the original still.
    ///
    /// The feet textures keep the full 512 canvas, exactly like the still's 1024 canvas keeps its air,
    /// and carry a custom pivot at the centre of the visible foot. The body keeps a centre pivot. That
    /// makes registration arithmetic-free: a foot's pivot lands at
    /// <c>(pivot − 0.5) × canvas</c> in the body's local space, and the runtime can derive that from the
    /// sprite itself rather than from a serialised offset that goes stale when the art is re-delivered.
    ///
    /// Everything is generated from <c>Assets/Art/Sprites/Player/Player_front.png</c> and
    /// <c>Player_back.png</c>. A source newer than its outputs, a missing output, or a foot whose importer
    /// has lost its custom pivot all regenerate the set; otherwise the existing files and their .meta
    /// settings are left alone, because rewriting six textures on every bootstrap would churn the repo
    /// and reimport for no change.
    /// </summary>
    public static class PlayerWalkArt
    {
        public const string SourceFolder = "Assets/Art/Sprites/Player";
        public const string SpriteFolder = SourceFolder + "/WalkUpDown";

        /// <summary>
        /// The generated canvas is 512 and the stills are a 4096 canvas drawn at 2560 PPU. 512 at 320 PPU
        /// is the same 1.6 world units, so the cut layers do not change the body's footprint. It is half
        /// the still's 1024 upload on purpose: the character is drawn about 89 screen pixels tall, so 512
        /// is still over five samples per screen pixel, and two 1024 bodies plus four feet would cost
        /// more texture memory than the entire rest of the character.
        /// </summary>
        public const int Canvas = 512;
        public const float PixelsPerUnit = 320f;

        /// <summary>How far above the cut the feet keep pixels. They are hidden under the body at rest
        /// and cover the seam when a foot steps down toward the camera. 24 texels is about 4% of the
        /// body's height and comfortably more than the largest step below.</summary>
        const int OverlapPixels = 24;

        const byte AlphaThreshold = 40;
        const int MinSpanPixels = 8;

        public struct Direction
        {
            public Sprite Body;
            public Sprite Left;
            public Sprite Right;

            public bool Complete => Body != null && Left != null && Right != null;
        }

        public struct RigSet
        {
            public Direction Front;
            public Direction Back;

            public bool Complete => Front.Complete && Back.Complete;
        }

        public static RigSet EnsureAll()
        {
            return new RigSet
            {
                Front = EnsureDirection("Front", SourceFolder + "/Player_front.png"),
                Back = EnsureDirection("Back", SourceFolder + "/Player_back.png")
            };
        }

        static Direction EnsureDirection(string name, string source)
        {
            string bodyPath = PathOf(name + "_body");
            string leftPath = PathOf(name + "_left");
            string rightPath = PathOf(name + "_right");

            if (!System.IO.File.Exists(source))
            {
                // A missing source is a warning, not an error: the scene builder falls back to the stills
                // and the character keeps the walk it already had. The art team may be mid-rename.
                Debug.LogWarning("PlayerWalkArt: " + source + " is missing; the " + name.ToLowerInvariant() +
                                 " up/down walk will use the still pose.");
                return default;
            }

            if (NeedsGeneration(source, bodyPath, leftPath, rightPath) ||
                LostPivot(leftPath) || LostPivot(rightPath))
            {
                if (!Generate(name, source, bodyPath, leftPath, rightPath))
                {
                    return default;
                }
            }

            return new Direction
            {
                Body = Configure(bodyPath, new Vector2(0.5f, 0.5f)),
                Left = Configure(leftPath, null),
                Right = Configure(rightPath, null)
            };
        }

        /// <summary>
        /// The importer fixes a foot's pivot when it is generated. If someone deletes the .meta, or an
        /// older checkout has the generated PNG but not its settings, the pivot comes back as the default
        /// centre and the foot would scale about the wrong point. Asking for the pivot is cheaper than
        /// storing a sidecar, and it makes the failure self-healing.
        /// </summary>
        static bool LostPivot(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return true;
            }

            Vector2 pivot = importer.spritePivot;
            return Mathf.Abs(pivot.x - 0.5f) < 0.001f && Mathf.Abs(pivot.y - 0.5f) < 0.001f;
        }

        static string PathOf(string name) => SpriteFolder + "/" + name + ".png";

        static bool NeedsGeneration(string source, params string[] outputs)
        {
            DateTime sourceTime = System.IO.File.GetLastWriteTimeUtc(source);
            for (int i = 0; i < outputs.Length; i++)
            {
                if (!System.IO.File.Exists(outputs[i]))
                {
                    return true;
                }

                if (System.IO.File.GetLastWriteTimeUtc(outputs[i]) < sourceTime)
                {
                    return true;
                }
            }

            return false;
        }

        static bool Generate(string name, string source, string bodyPath, string leftPath, string rightPath)
        {
            Color32[] pixels = LoadDownscaled(source);
            if (pixels == null)
            {
                return false;
            }

            int cut = FindCutRow(pixels, out int centre);
            if (cut < 0)
            {
                Debug.LogWarning("PlayerWalkArt: could not find the two-foot band in " + source +
                                 "; the " + name.ToLowerInvariant() + " up/down walk stays on the still.");
                return false;
            }

            int width = Canvas;

            // The body keeps everything above the cut, and the feet keep the band plus an overlap above
            // it. At rest the body is drawn over the feet, so the overlap is invisible; it is what lets a
            // foot slide down toward the camera without opening a hole under the cloak.
            var body = new Color32[pixels.Length];
            var left = new Color32[pixels.Length];
            var right = new Color32[pixels.Length];

            int footTop = Mathf.Min(Canvas - 1, cut + OverlapPixels);
            for (int y = 0; y < Canvas; y++)
            {
                int row = y * width;
                bool inBody = y > cut;
                bool inFoot = y <= footTop;
                for (int x = 0; x < width; x++)
                {
                    Color32 pixel = pixels[row + x];
                    if (inBody)
                    {
                        body[row + x] = pixel;
                    }

                    if (!inFoot || pixel.a <= AlphaThreshold)
                    {
                        continue;
                    }

                    if (x < centre)
                    {
                        left[row + x] = pixel;
                    }
                    else
                    {
                        right[row + x] = pixel;
                    }
                }
            }

            Vector2 pivotLeft = FootPivot(left, width, cut, true, centre);
            Vector2 pivotRight = FootPivot(right, width, cut, false, centre);

            return Write(bodyPath, body, new Vector2(0.5f, 0.5f)) != null &&
                   Write(leftPath, left, pivotLeft) != null &&
                   Write(rightPath, right, pivotRight) != null;
        }

        /// <summary>
        /// The cut row is the highest row of the foot band, i.e. the last row walking upward where the
        /// silhouette is still two separate feet. Spans narrower than <see cref="MinSpanPixels"/> are
        /// ignored because the inner rim of the notch produces a thin extra span on a few rows, and the
        /// comparison takes the two widest spans so that reflection cannot make a leg look like three.
        /// The centre is the middle of the gap between those two spans at the cut, so neither foot steals
        /// a pixel that belongs to the other.
        /// </summary>
        static int FindCutRow(Color32[] pixels, out int centre)
        {
            const int limit = Canvas / 2;
            Span left = default;
            Span right = default;
            int cut = -1;
            centre = Canvas / 2;

            for (int y = 0; y < limit; y++)
            {
                if (!TwoWidestSpans(pixels, y, out Span a, out Span b))
                {
                    if (cut >= 0)
                    {
                        break;
                    }

                    continue;
                }

                cut = y;
                left = a;
                right = b;
            }

            if (cut < 0)
            {
                return -1;
            }

            centre = (left.End + right.Start) / 2;
            return cut;
        }

        static bool TwoWidestSpans(Color32[] pixels, int y, out Span first, out Span second)
        {
            var spans = new List<Span>();
            int row = y * Canvas;
            bool inside = false;
            int start = 0;

            for (int x = 0; x < Canvas; x++)
            {
                bool on = pixels[row + x].a > AlphaThreshold;
                if (on && !inside)
                {
                    start = x;
                    inside = true;
                }
                else if (!on && inside)
                {
                    AddSpan(spans, start, x - 1);
                    inside = false;
                }
            }

            if (inside)
            {
                AddSpan(spans, start, Canvas - 1);
            }

            if (spans.Count < 2)
            {
                first = default;
                second = default;
                return false;
            }

            spans.Sort((a, b) => (b.End - b.Start).CompareTo(a.End - a.Start));
            Span widest = spans[0];
            Span runnerUp = spans[1];

            // The two widest spans are only the two feet if one is left of the other. A single wide body
            // span plus one arm would also be two spans, and that is not the band.
            if (widest.Start < runnerUp.Start)
            {
                first = widest;
                second = runnerUp;
            }
            else
            {
                first = runnerUp;
                second = widest;
            }

            return first.Start < second.Start;
        }

        static void AddSpan(List<Span> spans, int start, int end)
        {
            if (end - start + 1 >= MinSpanPixels)
            {
                spans.Add(new Span(start, end));
            }
        }

        readonly struct Span
        {
            public readonly int Start;
            public readonly int End;

            public Span(int start, int end)
            {
                Start = start;
                End = end;
            }
        }

        /// <summary>
        /// The centre of the visible foot, not of the whole band: the overlap above the cut belongs to the
        /// body and must not pull the hinge up into the cloak. Scaling and rotating about the foot itself
        /// is the motion this rig wants, and it is also the pivot the neutral composite is registered
        /// against.
        /// </summary>
        static Vector2 FootPivot(Color32[] pixels, int width, int cut, bool left, int centre)
        {
            int minX = width;
            int maxX = -1;
            int minY = Canvas;
            int maxY = -1;

            for (int y = 0; y <= cut; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    bool onRequestedSide = x < centre;
                    if (onRequestedSide != left)
                    {
                        continue;
                    }

                    if (pixels[row + x].a <= AlphaThreshold)
                    {
                        continue;
                    }

                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < 0)
            {
                return new Vector2(0.5f, 0.1f);
            }

            return new Vector2((minX + maxX + 1) * 0.5f / width, (minY + maxY + 1) * 0.5f / Canvas);
        }

        static Color32[] LoadDownscaled(string path)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(System.IO.File.ReadAllBytes(path)))
            {
                Debug.LogError("PlayerWalkArt: " + path + " could not be decoded as an image.");
                UnityEngine.Object.DestroyImmediate(source);
                return null;
            }

            if (source.width % Canvas != 0 || source.height % Canvas != 0)
            {
                Debug.LogError("PlayerWalkArt: " + path + " is " + source.width + "x" + source.height +
                               ", which is not a multiple of the " + Canvas + " walk canvas.");
                UnityEngine.Object.DestroyImmediate(source);
                return null;
            }

            Color32[] src = source.GetPixels32();
            int srcWidth = source.width;
            int stepX = source.width / Canvas;
            int stepY = source.height / Canvas;
            UnityEngine.Object.DestroyImmediate(source);

            var dst = new Color32[Canvas * Canvas];
            float samples = stepX * stepY;

            for (int y = 0; y < Canvas; y++)
            {
                int srcY0 = y * stepY;
                for (int x = 0; x < Canvas; x++)
                {
                    int srcX0 = x * stepX;
                    float r = 0f;
                    float g = 0f;
                    float b = 0f;
                    float a = 0f;

                    for (int sy = 0; sy < stepY; sy++)
                    {
                        int row = (srcY0 + sy) * srcWidth + srcX0;
                        for (int sx = 0; sx < stepX; sx++)
                        {
                            Color32 pixel = src[row + sx];
                            float alpha = pixel.a;
                            r += pixel.r * alpha;
                            g += pixel.g * alpha;
                            b += pixel.b * alpha;
                            a += alpha;
                        }
                    }

                    int index = y * Canvas + x;
                    if (a <= 0f)
                    {
                        dst[index] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    dst[index] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r / a), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g / a), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b / a), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(a / samples), 0, 255));
                }
            }

            return dst;
        }

        static Sprite Write(string path, Color32[] pixels, Vector2 pivot)
        {
            SceneKit.EnsureFolder(SpriteFolder);

            var texture = new Texture2D(Canvas, Canvas, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            ApplySettings(importer, pivot);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite Configure(string path, Vector2? pivot)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return null;
            }

            Vector2 wanted = pivot ?? importer.spritePivot;
            if (ApplySettings(importer, wanted))
            {
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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

            if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
            {
                importer.spritePixelsPerUnit = PixelsPerUnit;
                changed = true;
            }

            if (importer.maxTextureSize != Canvas)
            {
                importer.maxTextureSize = Canvas;
                changed = true;
            }

            // Custom rather than Centre: a foot's pivot is a measured point inside the canvas, and the
            // importer ignores spritePivot unless the alignment says to use it. The body asks for the
            // centre, which Custom expresses just as exactly. Alignment only exists on the settings
            // object in this editor, so it is read back after the direct properties above and written
            // once; writing a settings object captured earlier would undo them.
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

        /// <summary>
        /// Re-wires just the player in every built scene. The full builders are the normal way to stamp the
        /// generated art into a scene, but they also rebuild the level around it; when only the feet rig has
        /// changed, opening each scene, running <see cref="SceneKit.EnsurePlayer"/> on the player that is
        /// already there and saving keeps an art change from carrying an unrelated level diff.
        /// </summary>
        [MenuItem("Tools/Echo Maze/Refresh Player Visual Rig")]
        static void RefreshPlayerRigMenu()
        {
            string[] scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
            int touched = 0;

            foreach (string guid in scenes)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Player[] players = UnityEngine.Object.FindObjectsByType<Player>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);

                if (players.Length == 0)
                {
                    continue;
                }

                foreach (Player player in players)
                {
                    SceneKit.EnsurePlayer(player.transform.position);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                touched++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Player visual rig refreshed in " + touched + " scene(s).");
        }

        [MenuItem("Tools/Echo Maze/Regenerate Player Up/Down Walk Art")]
        static void RegenerateMenu()
        {
            RigSet set = EnsureAll();
            if (set.Complete)
            {
                Debug.Log("Player up/down walk art regenerated under " + SpriteFolder + ".");
            }
            else
            {
                Debug.LogWarning("Player up/down walk art could not be regenerated; see the Console above.");
            }
        }
    }
}
