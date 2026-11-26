using System.IO;
using EchoMaze.Gameplay;
using NUnit.Framework;

namespace EchoMaze.Tests
{
    /// <summary>
    /// A room without a page is a room only its author can change. These checks keep the admin pack in
    /// step with the catalogues: every story chapter and trial is linked from the index, and every trial
    /// has its own file.
    /// </summary>
    public class LevelDocsTests
    {
        const string IndexPath = "Docs/LEVELS/README.md";

        [Test]
        public void TheIndex_LinksEveryStoryChapterAndTrial()
        {
            Assert.IsTrue(File.Exists(IndexPath), IndexPath + " is missing");
            string index = File.ReadAllText(IndexPath);
            foreach (ChapterStory chapter in ChapterCatalog.All)
            {
                StringAssert.Contains(chapter.Scene, index, chapter.Scene + " is not in the level index");
                Assert.IsTrue(File.Exists(chapter.DocPath), chapter.DocPath + " is missing");
            }

            foreach (ChapterStory trial in TrialCatalog.All)
            {
                StringAssert.Contains(trial.Scene, index, trial.Scene + " is not in the level index");
                Assert.IsTrue(File.Exists(trial.DocPath), trial.DocPath + " is missing");
            }
        }

        [Test]
        public void EveryStoryChapter_HasAPageInTheLevelsFolder()
        {
            int pages = Directory.GetFiles("Docs/LEVELS", "*.md").Length;
            Assert.GreaterOrEqual(pages, ChapterCatalog.Count + TrialCatalog.Count + 2,
                                  "Docs/LEVELS should hold one page per room plus the index and authoring guide");
        }

        [Test]
        public void TheTrials_HaveTheirOwnProgressPrefix()
        {
            const string scene = "Trial01_Quarters";
            ChapterProgress.Forget(scene, trial: true);
            ChapterProgress.Forget(scene, trial: false);
            ChapterProgress.MarkComplete(scene, 4, 1, 30f, trial: true);
            Assert.IsTrue(ChapterProgress.IsComplete(scene, trial: true));
            Assert.IsFalse(ChapterProgress.IsComplete(scene, trial: false),
                           "a trial record must not open the story page's row");
            ChapterProgress.Forget(scene, trial: true);
        }
    }
}
