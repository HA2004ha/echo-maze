using EchoMaze.Levels;
using UnityEngine;

namespace EchoMaze.Levels
{
    /// <summary>
    /// Chapter I, the maze: a <see cref="GridLevel"/> whose grid comes from an ASCII text file.
    ///
    /// This exists instead of hundreds of scene objects for three reasons. The designer edits one readable
    /// file rather than clicking through an invisible maze. The same file is the input to the EditMode
    /// reachability tests, so the route the test proves and the route the player walks cannot drift apart.
    /// And a scene whose geometry is generated on first Awake stays a few kilobytes of YAML, which is the
    /// only reason two people can both touch the level without a merge conflict in <c>.unity</c> text.
    ///
    /// Chapters II–X are <see cref="RoomLevel"/>: the same build, a room-graph source instead of a file of
    /// cells. Everything that is the same about the two lives in <see cref="GridLevel"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-20)]
    public sealed class MazeLevel : GridLevel
    {
        [Tooltip("The ASCII map, legend and all. Referenced, not copied: the file is the level.")]
        [SerializeField] TextAsset levelFile;

        void Awake()
        {
            if (levelFile == null)
            {
                Debug.LogError(name + " is missing its level file: the room would be empty. Rebuild the " +
                               "scene with Tools/Echo Maze.", this);
                return;
            }

            BuildAll(MazeGrid.Parse(levelFile.text, cellSize));
        }
    }
}
