using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// The player art imports at the size the balance was tuned at.
    ///
    /// A sprite's world footprint is set by its *source* resolution divided by its PPU, and nothing in the
    /// project says so out loud: <c>maxTextureSize</c> rescales the uploaded texture without resizing the
    /// sprite, so an importer can look right in the inspector and be four times too big in the room. When
    /// the art team re-delivers at a different canvas size that becomes a silent change to how much of the
    /// screen the character covers — which is a readability and a collision question, not an art question.
    /// So the footprint is asserted here, against the asset as it is actually imported.
    /// </summary>
    public class PlayerPoseImportTests
    {
        // 1.6 world units of canvas, which is what 4096 source pixels at PPU 2560 gives, and what the 0.25 m
        // hitbox and the 0.447 m silhouette reach in Docs/ISSUES.md are all measured against.
        const float CanvasWorldSize = 1.6f;

        // All five files the scene builder wires: three cardinals and the two 3/4 stills that carry the four
        // diagonals (Docs/ISSUES.md #2). The three leftward poses are mirrors, so eight poses ship as five
        // assets, and every one of them is load-bearing.
        static readonly string[] Poses =
        {
            "Assets/Art/Sprites/Player/Player_front.png",
            "Assets/Art/Sprites/Player/Player_back.png",
            "Assets/Art/Sprites/Player/Player_side.png",
            "Assets/Art/Sprites/Player/Player_34_front.png",
            "Assets/Art/Sprites/Player/Player_34_back.png"
        };

        [TestCaseSource(nameof(WiredPoses))]
        public void AWiredPose_LandsAtTheFootprintTheRoomWasTunedFor(string path)
        {
            var pose = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.AreNotEqual(null, pose,
                path + " is not imported as a Single sprite, so the scene that references it is " +
                "referencing a texture");

            Assert.AreEqual(CanvasWorldSize, pose.bounds.size.x, 0.02f,
                            path + " draws " + pose.bounds.size.x + " units wide on a " + pose.rect.width +
                            " pixel canvas at PPU " + pose.pixelsPerUnit + ": the character no longer has " +
                            "the silhouette the hitbox and the touch-mark clearance were measured against");
            Assert.AreEqual(CanvasWorldSize, pose.bounds.size.y, 0.02f, path + " is not square");
        }

        static string[] WiredPoses() => Poses;

        // The walk cycle is a different delivery: a 1024 canvas with the figure drawn almost edge to edge,
        // against the stills' 4096 canvas with a lot of air around the body. 1024 at PPU 984 is 1.041 world
        // units of canvas, and the drawn figure inside it is about 1003 px tall — 1.019 units, which is the
        // height Player_side.png actually draws. So the character does not grow when it starts walking.
        const float WalkCanvasWorldSize = 1.041f;

        static readonly string[] WalkFrames =
        {
            "Assets/Art/Sprites/Player/Walk/Frame_0.png",
            "Assets/Art/Sprites/Player/Walk/Frame_1.png",
            "Assets/Art/Sprites/Player/Walk/Frame_2.png",
            "Assets/Art/Sprites/Player/Walk/Frame_3.png",
            "Assets/Art/Sprites/Player/Walk/Frame_4.png",
            "Assets/Art/Sprites/Player/Walk/Frame_5.png",
            "Assets/Art/Sprites/Player/Walk/Frame_6.png",
            "Assets/Art/Sprites/Player/Walk/Frame_7.png",
            "Assets/Art/Sprites/Player/Walk/Frame_8.png"
        };

        [TestCaseSource(nameof(WiredWalkFrames))]
        public void AWalkFrame_LandsAtTheSizeOfTheBodyItAnimates(string path)
        {
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.AreNotEqual(null, frame,
                path + " is not imported as a Single sprite, so the PlayerVisual array would hold a texture");

            Assert.AreEqual(WalkCanvasWorldSize, frame.bounds.size.x, 0.02f,
                            path + " draws " + frame.bounds.size.x + " units wide on a " + frame.rect.width +
                            " pixel canvas at PPU " + frame.pixelsPerUnit + ": re-derive WalkPixelsPerUnit " +
                            "in SceneKit when the walk art is redelivered at another canvas size");
            Assert.AreEqual(WalkCanvasWorldSize, frame.bounds.size.y, 0.02f, path + " is not square");
        }

        static string[] WiredWalkFrames() => WalkFrames;

        // The front, back and 3/4 diagonal walk sheets were re-cut onto a 256 px canvas with the figure
        // centred, at PPU 230, so the drawn silhouette stays the stills' ~0.99 world units tall. The canvas
        // is therefore 1.113 world units, not the stills' 1.6 and not the side cycle's 1.041.
        const float VerticalWalkCanvasWorldSize = 256f / 230f;

        static readonly string[] VerticalWalkFrames =
        {
            "Assets/Art/Sprites/Player/WalkFront/Frame_0.png",
            "Assets/Art/Sprites/Player/WalkFront/Frame_1.png",
            "Assets/Art/Sprites/Player/WalkFront/Frame_2.png",
            "Assets/Art/Sprites/Player/WalkFront/Frame_3.png",
            "Assets/Art/Sprites/Player/WalkFront/Frame_4.png",
            "Assets/Art/Sprites/Player/WalkFront/Frame_5.png",
            "Assets/Art/Sprites/Player/WalkBack/Frame_0.png",
            "Assets/Art/Sprites/Player/WalkBack/Frame_1.png",
            "Assets/Art/Sprites/Player/WalkBack/Frame_2.png",
            "Assets/Art/Sprites/Player/WalkBack/Frame_3.png",
            "Assets/Art/Sprites/Player/WalkBack/Frame_4.png",
            "Assets/Art/Sprites/Player/WalkBack/Frame_5.png",
            "Assets/Art/Sprites/Player/WalkDiagonalDown/Frame_0.png",
            "Assets/Art/Sprites/Player/WalkDiagonalDown/Frame_1.png",
            "Assets/Art/Sprites/Player/WalkDiagonalDown/Frame_2.png",
            "Assets/Art/Sprites/Player/WalkDiagonalDown/Frame_3.png",
            "Assets/Art/Sprites/Player/WalkDiagonalDown/Frame_4.png",
            "Assets/Art/Sprites/Player/WalkDiagonalDown/Frame_5.png",
            "Assets/Art/Sprites/Player/WalkDiagonalUp/Frame_0.png",
            "Assets/Art/Sprites/Player/WalkDiagonalUp/Frame_1.png",
            "Assets/Art/Sprites/Player/WalkDiagonalUp/Frame_2.png",
            "Assets/Art/Sprites/Player/WalkDiagonalUp/Frame_3.png",
            "Assets/Art/Sprites/Player/WalkDiagonalUp/Frame_4.png",
            "Assets/Art/Sprites/Player/WalkDiagonalUp/Frame_5.png"
        };

        [TestCaseSource(nameof(WiredVerticalWalkFrames))]
        public void AVerticalWalkFrame_LandsAtTheSizeOfTheBodyItAnimates(string path)
        {
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.AreNotEqual(null, frame,
                path + " is not imported as a Single sprite, so the PlayerVisual array would hold a texture");

            Assert.AreEqual(VerticalWalkCanvasWorldSize, frame.bounds.size.x, 0.02f,
                            path + " draws " + frame.bounds.size.x + " units wide on a " + frame.rect.width +
                            " pixel canvas at PPU " + frame.pixelsPerUnit + ": re-derive " +
                            "VerticalWalkPixelsPerUnit in SceneKit when the re-cut frames change canvas");
            Assert.AreEqual(VerticalWalkCanvasWorldSize, frame.bounds.size.y, 0.02f, path + " is not square");
        }

        static string[] WiredVerticalWalkFrames() => VerticalWalkFrames;

        // The up/down walk is generated, not delivered: the front and back stills are cut into a body and
        // two feet on a 512 canvas at PPU 320, which is the same 1.6 world units as the 4096 stills. The
        // generated files are checked here because a wrong PPU would silently resize the character the
        // moment it started walking vertically, while standing still looked correct.
        static readonly string[] UpDownWalkLayers =
        {
            "Assets/Art/Sprites/Player/WalkUpDown/Front_body.png",
            "Assets/Art/Sprites/Player/WalkUpDown/Front_left.png",
            "Assets/Art/Sprites/Player/WalkUpDown/Front_right.png",
            "Assets/Art/Sprites/Player/WalkUpDown/Back_body.png",
            "Assets/Art/Sprites/Player/WalkUpDown/Back_left.png",
            "Assets/Art/Sprites/Player/WalkUpDown/Back_right.png"
        };

        [TestCaseSource(nameof(WiredUpDownWalkLayers))]
        public void AGeneratedVerticalWalkLayer_KeepsTheStillFootprint(string path)
        {
            var layer = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.AreNotEqual(null, layer,
                path + " is not imported as a Single sprite. Run Tools/Echo Maze/Regenerate Player Up/Down " +
                "Walk Art, or re-run the scene bootstrap, which generates it.");

            Assert.AreEqual(CanvasWorldSize, layer.bounds.size.x, 0.02f,
                            path + " draws " + layer.bounds.size.x + " units wide on a " + layer.rect.width +
                            " pixel canvas at PPU " + layer.pixelsPerUnit + ": the body would change " +
                            "footprint when it started walking up or down");
            Assert.AreEqual(CanvasWorldSize, layer.bounds.size.y, 0.02f, path + " is not square");
        }

        static string[] WiredUpDownWalkLayers() => UpDownWalkLayers;

        [TestCase("Assets/Art/Sprites/Player/WalkUpDown/Front_left.png", false)]
        [TestCase("Assets/Art/Sprites/Player/WalkUpDown/Front_right.png", true)]
        [TestCase("Assets/Art/Sprites/Player/WalkUpDown/Back_left.png", false)]
        [TestCase("Assets/Art/Sprites/Player/WalkUpDown/Back_right.png", true)]
        public void AFootLayer_PivotsOnTheFootNotTheCanvas(string path, bool right)
        {
            var foot = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.AreNotEqual(null, foot, path + " is missing or not imported as a Single sprite");

            Vector2 normalized = new Vector2(foot.pivot.x / foot.rect.width,
                                             foot.pivot.y / foot.rect.height);

            Assert.Less(normalized.y, 0.4f,
                "a default centre pivot would scale the foot about the middle of the canvas, which is " +
                "inside the cloak rather than on the foot. The cut list re-applies the measured pivot; " +
                "seeing 0.5 here means the importer lost it");
            Assert.AreEqual(right, normalized.x > 0.5f,
                path + " pivots at x=" + normalized.x + ", which is on the other foot");
        }

        [Test]
        public void PlaceholderDot_StillFitsTheSameFootprint()
        {
            var dot = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Player_dot.png");
            Assert.AreNotEqual(null, dot, "the fallback sprite the bootstrap draws when the art is missing");

            // 16 source pixels at PPU 16: one unit, the size the character had before any art landed.
            Assert.AreEqual(1f, dot.bounds.size.x, 0.02f);
            Assert.AreEqual(1f, dot.bounds.size.y, 0.02f);
        }
    }
}
