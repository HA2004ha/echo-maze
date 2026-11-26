using System.Collections;
using EchoMaze.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EchoMaze.UI
{
    /// <summary>
    /// The page for the three rooms that are not the story. It reads like the chapter page on purpose —
    /// a list of rooms with a dossier for the selected one — but it is a short list, so it can be rows
    /// rather than a rail, and a trial is a single sitting rather than a link in a chain.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrialsPanel : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] Text subtitleLabel;
        [SerializeField] Text statusLabel;
        [SerializeField] Button[] trialButtons = new Button[0];
        [SerializeField] Text[] trialLabels = new Text[0];
        [SerializeField] Image[] trialMarkers = new Image[0];

        [Header("Dossier")]
        [SerializeField] CanvasGroup dossierGroup;
        [SerializeField] Text dossierNumeral;
        [SerializeField] Text dossierTitle;
        [SerializeField] Text dossierBody;
        [SerializeField] Text dossierRecord;
        [SerializeField] Button playButton;
        [SerializeField] Text playLabel;
        [SerializeField] Button backButton;

        [SerializeField] float fadeSeconds = 0.22f;
        [SerializeField] float dossierFadeSeconds = 0.14f;

        static readonly Color OpenTint = new Color(0.85f, 0.97f, 1f, 1f);
        static readonly Color CompleteTint = new Color(0.50f, 0.91f, 0.94f, 1f);
        static readonly Color SealedTint = new Color(0.42f, 0.49f, 0.55f, 1f);

        Coroutine fadeRun;
        Coroutine dossierRun;
        bool closing;
        int selection;

        public int Selection => selection;

        void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(Close);
            }

            if (playButton != null)
            {
                playButton.onClick.AddListener(Play);
            }

            if (trialButtons != null)
            {
                for (int i = 0; i < trialButtons.Length; i++)
                {
                    if (trialButtons[i] == null)
                    {
                        continue;
                    }

                    int index = i;
                    trialButtons[i].onClick.AddListener(() => Select(index));
                }
            }
        }

        void OnEnable()
        {
            closing = false;
            selection = OpeningTrial();
            Render();

            if (group != null)
            {
                if (fadeRun != null)
                {
                    StopCoroutine(fadeRun);
                }

                group.alpha = 0f;
                group.interactable = true;
                group.blocksRaycasts = true;
                fadeRun = StartCoroutine(Fade(0f, 1f, false));
            }

            Focus();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            {
                Select(selection - 1);
            }
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            {
                Select(selection + 1);
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                Play();
            }
        }

        public void Open()
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                return;
            }

            selection = OpeningTrial();
            Render();
        }

        public void Close()
        {
            if (group == null || closing)
            {
                gameObject.SetActive(false);
                return;
            }

            closing = true;
            group.blocksRaycasts = false;
            group.interactable = false;
            fadeRun = StartCoroutine(Fade(group.alpha, 0f, true));
        }

        public void Select(int index)
        {
            int count = trialButtons != null ? trialButtons.Length : 0;
            if (count == 0)
            {
                return;
            }

            selection = ((index % count) + count) % count;
            Render();
            Focus();
            FadeDossier();
        }

        public void Play()
        {
            GameFlow flow = GameFlow.Active;
            if (flow == null || selection < 0 || selection >= flow.TrialCount || !flow.IsTrialUnlocked(selection))
            {
                return;
            }

            closing = true;
            flow.StartTrial(selection);
        }

        void Render()
        {
            GameFlow flow = GameFlow.Active;
            int count = trialButtons != null ? trialButtons.Length : 0;
            if (flow == null || count == 0)
            {
                return;
            }

            int walked = 0;
            for (int i = 0; i < count; i++)
            {
                if (trialButtons[i] == null)
                {
                    continue;
                }

                bool exists = i < flow.TrialCount;
                trialButtons[i].gameObject.SetActive(exists);
                if (!exists)
                {
                    continue;
                }

                ChapterStory story = TrialCatalog.At(i);
                bool complete = flow.IsTrialComplete(i);
                bool unlocked = flow.IsTrialUnlocked(i);
                if (complete)
                {
                    walked++;
                }

                Color tint = complete ? CompleteTint : unlocked ? OpenTint : SealedTint;
                if (trialLabels != null && i < trialLabels.Length && trialLabels[i] != null)
                {
                    trialLabels[i].text = "trial " + story.Numeral.ToLowerInvariant() + "  ·  " + story.Title +
                                          "  ·  " + GradeWord(story.Archetype) + "  ·  " +
                                          (unlocked ? story.Grade : "sealed");
                    trialLabels[i].color = i == selection ? Color.Lerp(tint, Color.white, 0.35f) : tint;
                }

                if (trialMarkers != null && i < trialMarkers.Length && trialMarkers[i] != null)
                {
                    trialMarkers[i].color = new Color(tint.r, tint.g, tint.b, i == selection ? 1f : 0.45f);
                }
            }

            int index = Mathf.Clamp(selection, 0, Mathf.Min(count, flow.TrialCount) - 1);
            ChapterStory selected = TrialCatalog.At(index);
            bool selectedComplete = flow.IsTrialComplete(index);
            bool selectedUnlocked = flow.IsTrialUnlocked(index);
            Color selectedTint = selectedComplete ? CompleteTint : selectedUnlocked ? OpenTint : SealedTint;

            if (dossierNumeral != null)
            {
                dossierNumeral.text = "trial " + selected.Numeral.ToLowerInvariant();
                dossierNumeral.color = new Color(selectedTint.r, selectedTint.g, selectedTint.b, 0.85f);
            }

            if (dossierTitle != null)
            {
                dossierTitle.text = selected.Title;
                dossierTitle.color = Color.Lerp(selectedTint, Color.white, selectedUnlocked ? 0.35f : 0.12f);
            }

            if (dossierBody != null)
            {
                dossierBody.text = selected.Subtitle + "\n\n" + selected.Thread;
                dossierBody.color = new Color(0.72f, 0.84f, 0.88f, 1f);
            }

            if (dossierRecord != null)
            {
                dossierRecord.text = RecordLine(selected, index, selectedComplete, selectedUnlocked);
                dossierRecord.color = new Color(selectedTint.r, selectedTint.g, selectedTint.b, 0.72f);
            }

            if (playButton != null)
            {
                playButton.interactable = selectedUnlocked;
                var feedback = playButton.GetComponent<UIButtonFeedback>();
                if (feedback != null)
                {
                    feedback.enabled = selectedUnlocked;
                }
            }

            if (playLabel != null)
            {
                playLabel.text = selectedUnlocked ? (selectedComplete ? "walk it again" : "walk this trial") : "sealed";
            }

            if (subtitleLabel != null)
            {
                subtitleLabel.text = "three rooms outside the descent, each a different way to listen";
            }

            if (statusLabel != null)
            {
                statusLabel.text = walked + " of " + flow.TrialCount +
                                   (flow.TrialCount == 1 ? " trial walked" : " trials walked");
            }
        }

        static string GradeWord(LevelArchetype archetype)
        {
            switch (archetype)
            {
                case LevelArchetype.Rooms: return "rooms";
                case LevelArchetype.Holdout: return "holdout";
                case LevelArchetype.Resonance: return "resonance";
                default: return "maze";
            }
        }

        static string RecordLine(ChapterStory story, int index, bool complete, bool unlocked)
        {
            if (complete)
            {
                ChapterProgress.Record record = ChapterProgress.Read(story.Scene, trial: true);
                return record.HasBest
                    ? "best  " + VictoryPanel.FormatTime(record.Seconds) + "   ·   " + record.Waves + " waves" +
                      "   ·   " + record.Retries + (record.Retries == 1 ? " retry" : " retries")
                    : "walked";
            }

            return unlocked ? "not yet walked" : TrialCatalog.UnlockHint(index);
        }

        int OpeningTrial()
        {
            GameFlow flow = GameFlow.Active;
            if (flow == null)
            {
                return 0;
            }

            for (int i = 0; i < flow.TrialCount; i++)
            {
                if (flow.IsTrialUnlocked(i) && !flow.IsTrialComplete(i))
                {
                    return i;
                }
            }

            return 0;
        }

        void Focus()
        {
            if (trialButtons == null || selection < 0 || selection >= trialButtons.Length ||
                trialButtons[selection] == null || !trialButtons[selection].gameObject.activeSelf ||
                EventSystem.current == null)
            {
                return;
            }

            EventSystem.current.SetSelectedGameObject(trialButtons[selection].gameObject);
        }

        void FadeDossier()
        {
            if (dossierGroup == null || !isActiveAndEnabled)
            {
                return;
            }

            if (dossierRun != null)
            {
                StopCoroutine(dossierRun);
            }

            dossierGroup.alpha = 0f;
            dossierRun = StartCoroutine(FadeDossierIn());
        }

        IEnumerator FadeDossierIn()
        {
            float seconds = Mathf.Max(0.02f, dossierFadeSeconds);
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / seconds);
                dossierGroup.alpha = 1f - (1f - t) * (1f - t);
                yield return null;
            }

            dossierGroup.alpha = 1f;
            dossierRun = null;
        }

        IEnumerator Fade(float from, float to, bool disableAtEnd)
        {
            float seconds = Mathf.Max(0.05f, fadeSeconds);
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / seconds;
                group.alpha = Mathf.Lerp(from, to, to > from ? 1f - (1f - t) * (1f - t) : t * t);
                yield return null;
            }

            group.alpha = to;
            if (disableAtEnd)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
