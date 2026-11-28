using EchoMaze.Core;
using NUnit.Framework;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// The fixed-capacity buffers used to draw memory and footprints. They used to upload only the used prefix
    /// and shrink the mesh with it; that shrank the mesh into an empty frame and never came back, so the first
    /// thing drawn after it was invisible. The size is now fixed and the index count alone decides what draws.
    /// </summary>
    public class QuadMeshBufferTests
    {
        [Test]
        public void OneSegment_DrawsExactlyOneQuad()
        {
            var buffer = new QuadMeshBuffer(100, "TestQuads");
            buffer.Begin();
            buffer.AddSegment(Vector2.zero, Vector2.right, 0.1f, Color.white);
            buffer.End();

            Assert.AreEqual(1, buffer.Count);
            Assert.AreEqual(6, (int)buffer.Mesh.GetIndexCount(0), "one quad is two triangles");
            Assert.AreEqual(400, buffer.Mesh.vertexCount, "the vertex buffer keeps its capacity");
            Object.DestroyImmediate(buffer.Mesh);
        }

        /// <summary>
        /// Same failure as the wave: the buffer used to shrink itself into an empty frame, and the next
        /// segment drawn did not appear. The vertex buffer now keeps its high-water mark and only the index
        /// count moves, and it always moves in whole triangles.
        /// </summary>
        [Test]
        public void SegmentsDrawnAfterAnEmptyFrame_KeepAFullTriangleList()
        {
            var buffer = new QuadMeshBuffer(100, "TestQuads");

            buffer.Begin();
            buffer.AddSegment(Vector2.zero, Vector2.right, 0.1f, Color.white);
            buffer.End();

            buffer.Begin();
            buffer.End();
            Assert.AreEqual(6, (int)buffer.Mesh.GetIndexCount(0), "an empty frame must not draw anything");

            buffer.Begin();
            buffer.AddSegment(Vector2.zero, Vector2.right, 0.1f, Color.white);
            buffer.AddSegment(Vector2.right, Vector2.up, 0.1f, Color.white);
            buffer.End();

            Assert.AreEqual(12, (int)buffer.Mesh.GetIndexCount(0),
                "the lines drawn after an empty frame have to reach the sub-mesh");
            Assert.AreEqual(0, (int)buffer.Mesh.GetIndexCount(0) % 3);
            Assert.GreaterOrEqual(buffer.Mesh.vertexCount, 8);
            Object.DestroyImmediate(buffer.Mesh);
        }

        [Test]
        public void AnEmptyFrame_DrawsNothingAndKeepsTheBuffer()
        {
            var buffer = new QuadMeshBuffer(100, "TestQuads");
            buffer.Begin();
            buffer.AddSegment(Vector2.zero, Vector2.right, 0.1f, Color.white);
            buffer.End();

            int vertices = buffer.Mesh.vertexCount;
            buffer.Begin();
            buffer.End();

            Assert.AreEqual(6, (int)buffer.Mesh.GetIndexCount(0), "an empty frame draws one collapsed quad");
            Assert.AreEqual(vertices, buffer.Mesh.vertexCount,
                "the vertex buffer must not shrink, or the next drawing never comes back");
            Object.DestroyImmediate(buffer.Mesh);
        }

        [Test]
        public void AnEmptyBuffer_HasNothingToDraw()
        {
            var buffer = new QuadMeshBuffer(100, "TestQuads");
            buffer.Begin();
            buffer.End();

            Assert.AreEqual(0, buffer.Count);
            Assert.AreEqual(6, (int)buffer.Mesh.GetIndexCount(0));
            Object.DestroyImmediate(buffer.Mesh);
        }
    }
}
