using EchoMaze.Core;
using NUnit.Framework;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// The fixed-capacity buffers used to draw memory and footprints now upload only the used prefix. The
    /// old full-capacity upload was a per-frame cost that grew with the budget, not with the drawing.
    /// </summary>
    public class QuadMeshBufferTests
    {
        [Test]
        public void OneSegment_UploadsOneQuad_NotTheWholeCapacity()
        {
            var buffer = new QuadMeshBuffer(100, "TestQuads");
            buffer.Begin();
            buffer.AddSegment(Vector2.zero, Vector2.right, 0.1f, Color.white);
            buffer.End();

            Assert.AreEqual(1, buffer.Count);
            Assert.AreEqual(4, buffer.LastUploadedVertexCount);
            Object.DestroyImmediate(buffer.Mesh);
        }

        [Test]
        public void AnEmptyBuffer_DoesNotUploadAnythingOnTheSecondFrame()
        {
            var buffer = new QuadMeshBuffer(100, "TestQuads");
            buffer.Begin();
            buffer.End();
            Assert.AreEqual(0, buffer.LastUploadedVertexCount);
            Object.DestroyImmediate(buffer.Mesh);
        }
    }
}
