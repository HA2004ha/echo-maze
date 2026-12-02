using System.Collections.Generic;
using System.IO;
using EchoMaze.Gameplay;
using EchoMaze.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoMaze.EditorTools
{
    /// <summary>
    /// The admin's one window into a room: what kind of level it is, what it asks, the map itself, and the
    /// four actions that turn a text edit into a playable scene. It is deliberately small; the source of
    /// truth remains the catalogue and the ASCII file, not a second inspector.
    /// </summary>
    public sealed class LevelStudio : EditorWindow
    {
        sealed class Entry
        {
            public ChapterStory Story;
            public bool Trial;

            public string Label =>
                (Trial ? "trial " : "chapter ") + Story.Numeral.ToLowerInvariant() + "  ·  " + Story.Title;
        }

        readonly List<Entry> entries = new List<Entry>();
        int index;
        Vector2 scroll;

        [MenuItem("Tools/Echo Maze/Level Studio")]
        public static void Open()
        {
            GetWindow<LevelStudio>("Level Studio").minSize = new Vector2(620f, 560f);
        }

        void OnEnable()
        {
            entries.Clear();
            foreach (ChapterStory chapter in ChapterCatalog.All)
            {
                entries.Add(new Entry { Story = chapter, Trial = false });
            }

            foreach (ChapterStory trial in TrialCatalog.All)
            {
                entries.Add(new Entry { Story = trial, Trial = true });
            }
        }

        void OnGUI()
        {
            if (entries.Count == 0)
            {
                OnEnable();
            }

            EditorGUILayout.LabelField("Echo Maze / Level Studio", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "The map is the level. This window rebuilds one generated scene and opens the admin page " +
                "for the selected room. A trial is a room outside the story ladder.",
                MessageType.Info);

            string[] labels = new string[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                labels[i] = entries[i].Label;
            }

            index = EditorGUILayout.Popup("Room", index, labels);
            Entry entry = entries[Mathf.Clamp(index, 0, entries.Count - 1)];
            ChapterStory story = entry.Story;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Scene", story.Scene);
            EditorGUILayout.LabelField("Kind", story.IsTrial ? "trial" : "story chapter");
            EditorGUILayout.LabelField("Archetype", story.Archetype.ToString());
            EditorGUILayout.LabelField("Grade", story.Grade);
            EditorGUILayout.LabelField("Goal seconds", story.GoalSeconds.ToString("0.#"));
            string source = story.HasRooms ? story.RoomPath : story.GridPath;
            EditorGUILayout.LabelField("Source", string.IsNullOrEmpty(source) ? "hand-built scene" : source);
            EditorGUILayout.LabelField("Doc", string.IsNullOrEmpty(story.DocPath) ? "—" : story.DocPath);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open scene"))
                {
                    string path = "Assets/Scenes/" + story.Scene + ".unity";
                    if (File.Exists(path))
                    {
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    }
                    else
                    {
                        Debug.LogError(path + " does not exist: run Build Everything first.");
                    }
                }

                if (GUILayout.Button("Build this scene"))
                {
                    ChapterSceneSetup.BuildOne(story);
                }

                if (GUILayout.Button("Open admin doc"))
                {
                    if (!string.IsNullOrEmpty(story.DocPath) && File.Exists(story.DocPath))
                    {
                        EditorUtility.OpenWithDefaultApp(story.DocPath);
                    }
                    else
                    {
                        Debug.LogWarning("No admin document is wired for " + story.Scene);
                    }
                }

                if (GUILayout.Button("Validate map"))
                {
                    Validate(story);
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Map preview", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (string.IsNullOrEmpty(story.GridPath) && string.IsNullOrEmpty(story.RoomPath))
            {
                EditorGUILayout.LabelField("Hand-built scene: open the scene setup for geometry.");
            }
            else
            {
                try
                {
                    MazeGrid grid = LoadGrid(story);
                    var map = new System.Text.StringBuilder();
                    for (int y = grid.Height - 1; y >= 0; y--)
                    {
                        for (int x = 0; x < grid.Width; x++)
                        {
                            map.Append(grid.CharAt(x, y));
                        }

                        map.Append('\n');
                    }

                    EditorGUILayout.TextArea(map.ToString());
                }
                catch (System.FormatException error)
                {
                    EditorGUILayout.LabelField("Does not parse: " + error.Message);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// The grid a chapter builds from, whichever source it has: a room-graph JSON is rasterized with the
        /// same code the scene builder uses, so the preview and the played room cannot disagree.
        /// </summary>
        static MazeGrid LoadGrid(ChapterStory story)
        {
            string path = story.HasRooms ? story.RoomPath : story.GridPath;
            TextAsset file = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (file == null)
            {
                throw new System.FormatException(path + " is not imported");
            }

            return story.HasRooms
                ? RoomRasterizer.Rasterize(RoomLevelData.Parse(file.text)).Grid
                : MazeGrid.Parse(file.text, story.CellSize);
        }

        static void Validate(ChapterStory story)
        {
            if (string.IsNullOrEmpty(story.GridPath) && string.IsNullOrEmpty(story.RoomPath))
            {
                Debug.Log(story.Scene + " is hand-built; open its scene setup and run the PlayMode checks.");
                return;
            }

            string path = story.HasRooms ? story.RoomPath : story.GridPath;
            TextAsset file = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (file == null)
            {
                Debug.LogError(path + " is not imported.");
                return;
            }

            try
            {
                MazeGrid grid = LoadGrid(story);
                bool hasSpawn = grid.FindFirst(MazeGrid.Spawn, out Vector2Int spawn);
                bool hasExit = grid.FindFirst(MazeGrid.Exit, out Vector2Int exit);
                if (!hasSpawn || !hasExit)
                {
                    Debug.LogError(story.Scene + ": needs exactly one P and one E.");
                    return;
                }

                bool open = grid.Reachable(spawn, doorsOpen: true).Contains(exit);
                bool closed = grid.Reachable(spawn, doorsOpen: false).Contains(exit);
                string graph = "";
                if (story.HasRooms)
                {
                    RoomLevelData data = RoomLevelData.Parse(file.text);
                    int loops = data.corridors.Length - (data.rooms.Length - 1);
                    graph = ", rooms=" + data.rooms.Length + ", loops=" + loops +
                            ", branch=" + data.BranchFactor().ToString("0.00");
                }

                Debug.Log(story.Scene + ": parses, " + grid.Width + "x" + grid.Height + graph +
                          ", exit reachable open=" + open + " closed=" + closed +
                          ". A gated room should read open=True closed=False.");
            }
            catch (System.FormatException error)
            {
                Debug.LogError(story.Scene + " does not parse: " + error.Message);
            }
        }
    }
}
