using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleRush
{
    public enum GameState { Intermission, Playing, Paused, Ended }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Shifts")]
        [SerializeField] private ShiftConfig[] shifts = ShiftPlan.CreateDefaults();

        [Header("Scene references")]
        [SerializeField] private Customer[] customers;

        private static readonly Color[] ShirtColors =
        {
            new Color(0.85f, 0.25f, 0.25f), new Color(0.25f, 0.5f, 0.85f), new Color(0.3f, 0.7f, 0.4f),
            new Color(0.9f, 0.7f, 0.2f), new Color(0.6f, 0.35f, 0.75f), new Color(0.95f, 0.5f, 0.3f)
        };

        public GameState State { get; private set; } = GameState.Intermission;

        private GameState stateBeforePause;
        private CookingLane[] lanes;
        private Canvas canvas;

        private TMP_Text progressText;
        private TMP_Text shiftText;
        private TMP_Text comboText;
        private TMP_Text bannerText;
        private GameObject bannerRoot;

        private GameObject pauseScreen;
        private GameObject resultsScreen;
        private TMP_Text resultsTitle;
        private TMP_Text resultsBody;
        private SettingsPanel settings;
        private ConfirmModal confirm;

        private int shiftIndex;
        private int shiftSucceeded;
        private int totalScore;
        private int combo;
        private int bestCombo;
        private int totalPerfect;
        private int totalClose;
        private int totalMiss;
        private int totalOrders;

        // ---------- setup ----------

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            if (shifts == null || shifts.Length == 0) shifts = ShiftPlan.CreateDefaults();

            Camera cam = Camera.main;
            if (customers == null || customers.Length == 0)
            {
                enabled = false;
                return;
            }

            canvas = UIFactory.CreateCanvas("HudCanvas", 0);
            UIFactory.EnsureEventSystem();

            BuildLanes(cam);
            BuildHud();
            BuildPauseMenu();
            BuildResults();
            settings = SettingsPanel.Create(canvas.transform, CloseSettings);
            confirm = new ConfirmModal(canvas.transform);
        }

        private void Start()
        {
            AudioManager.Instance.PlayMusic();
            AudioManager.Instance.PlayMusic();
            LogEstimatedDuration();
            StartCoroutine(RunGame());
        }

        [ContextMenu("Reset Shifts To Defaults")]
        private void ResetShifts()
        {
            shifts = ShiftPlan.CreateDefaults();
        }

        [ContextMenu("Log Estimated Duration")]
        private void LogEstimatedDuration()
        {
            float seconds = 0f;
            foreach (var cfg in shifts)
            {
                seconds += cfg.Orders / cfg.AverageBatch * cfg.SpawnInterval;
                seconds += 6f; // banner + wrap-up
            }
            Debug.Log("Noodle Rush: estimated playtime about " + (seconds / 60f).ToString("0.0") + " minutes (" + Mathf.RoundToInt(seconds) + " s).");
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        private void BuildLanes(Camera cam)
        {
            int count = Mathf.Min(customers.Length, KeyBindings.LaneCount);
            lanes = new CookingLane[count];
            for (int i = 0; i < count; i++)
            {
                lanes[i] = CookingLane.Create(canvas.transform, i, customers[i], cam);
                lanes[i].Resolved += OnLaneResolved;
                lanes[i].WrongPress += OnWrongPress;
            }
        }

        private void BuildHud()
        {
            progressText = MakeHudText("Progress", 46f, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1000f, 70f), Color.white);
            shiftText = MakeHudText("Shift", 36f, TextAlignmentOptions.BottomLeft, new Vector2(0f, 0f), new Vector2(40f, 24f), new Vector2(700f, 60f), Color.white);
            comboText = MakeHudText("Combo", 46f, TextAlignmentOptions.BottomRight, new Vector2(1f, 0f), new Vector2(-40f, 24f), new Vector2(600f, 70f), UIFactory.AccentColor);

            var strip = UIFactory.CreateImage("BannerStrip", canvas.transform, new Color(0f, 0f, 0f, 0.65f));
            strip.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            strip.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            strip.rectTransform.sizeDelta = new Vector2(0f, 300f);
            strip.rectTransform.anchoredPosition = new Vector2(0f, -40f);
            bannerRoot = strip.gameObject;
            bannerText = UIFactory.CreateText(strip.transform, "", 84f, TextAlignmentOptions.Center, UIFactory.AccentColor);
            UIFactory.Stretch(bannerText.rectTransform);
            bannerRoot.SetActive(false);

            UpdateHud();
        }

        private TMP_Text MakeHudText(string name, float size, TextAlignmentOptions align, Vector2 anchor, Vector2 position, Vector2 dimensions, Color color)
        {
            var text = UIFactory.CreateText(canvas.transform, "", size, align, color);
            text.name = name;
            var r = text.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.sizeDelta = dimensions;
            r.anchoredPosition = position;
            return text;
        }

        private void BuildPauseMenu()
        {
            var screen = UIFactory.CreateScreen(canvas.transform, "PauseScreen", new Color(0f, 0f, 0f, 0.65f));
            pauseScreen = screen.gameObject;
            var column = UIFactory.CreateColumn(screen, "PausePanel", new Vector2(700f, 700f), 22f);

            var title = UIFactory.CreateText(column, "PAUSED", 72f, TextAlignmentOptions.Center, UIFactory.AccentColor);
            UIFactory.Size(title, 600f, 100f);

            var size = new Vector2(520f, 84f);
            UIFactory.CreateButton(column, "Resume", size, Resume);
            UIFactory.CreateButton(column, "Settings", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                pauseScreen.SetActive(false);
                settings.Open();
            });
            UIFactory.CreateButton(column, "Main Menu", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                confirm.Show("Return to the main menu?\nYour progress will be lost.", GameFlow.LoadMainMenu);
            });
            UIFactory.CreateButton(column, "Quit Game", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                confirm.Show("Quit the game?\nYour progress will be lost.", GameFlow.QuitGame);
            });
            pauseScreen.SetActive(false);
        }

        private void BuildResults()
        {
            var screen = UIFactory.CreateScreen(canvas.transform, "ResultsScreen", new Color(0f, 0f, 0f, 0.8f));
            resultsScreen = screen.gameObject;
            var column = UIFactory.CreateColumn(screen, "ResultsPanel", new Vector2(1000f, 860f), 24f);

            resultsTitle = UIFactory.CreateText(column, "", 70f, TextAlignmentOptions.Center, UIFactory.AccentColor);
            UIFactory.Size(resultsTitle, 900f, 100f);
            resultsBody = UIFactory.CreateText(column, "", 38f);
            UIFactory.Size(resultsBody, 900f, 440f);

            var size = new Vector2(520f, 80f);
            UIFactory.CreateButton(column, "Play Again", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                GameFlow.LoadKitchen();
            });
            UIFactory.CreateButton(column, "Main Menu", size, () =>
            {
                AudioManager.Instance.PlaySfx(Sfx.Click);
                GameFlow.LoadMainMenu();
            });
            resultsScreen.SetActive(false);
        }

        // ---------- game flow ----------

        private IEnumerator RunGame()
        {
            for (shiftIndex = 0; shiftIndex < shifts.Length; shiftIndex++)
            {
                ShiftConfig config = shifts[shiftIndex];
                shiftSucceeded = 0;
                combo = 0;
                UpdateHud();

                State = GameState.Intermission;
                yield return ShowBanner("SHIFT " + (shiftIndex + 1) + "\n" + config.Orders + " orders - need " + config.RequiredCount + " perfect", 2.8f);

                State = GameState.Playing;
                int spawned = 0;
                float timer = 0.5f;
                while (spawned < config.Orders || AnyLaneBusy())
                {
                    if (spawned < config.Orders && State == GameState.Playing)
                    {
                        timer -= Time.deltaTime;
                        if (timer <= 0f)
                        {
                            // One arrival wave: several customers can walk in at the same time.
                            int min = Mathf.Max(1, config.BatchMin);
                            int max = Mathf.Max(min, config.BatchMax);
                            int batch = Mathf.Min(Random.Range(min, max + 1), config.Orders - spawned);

                            int made = 0;
                            for (int b = 0; b < batch; b++)
                            {
                                if (!TrySpawn(config)) break;
                                made++;
                            }
                            spawned += made;
                            timer = made > 0 ? config.SpawnInterval * Random.Range(0.8f, 1.2f) : 0.25f;
                        }
                    }
                    yield return null;
                }

                State = GameState.Intermission;
                yield return new WaitForSeconds(0.6f);

                if (shiftSucceeded < config.RequiredCount)
                {
                    EndGame(false);
                    yield break;
                }

                if (shiftIndex < shifts.Length - 1)
                {
                    AudioManager.Instance.PlaySfx(Sfx.ShiftClear);
                    yield return ShowBanner("SHIFT CLEARED!\n" + shiftSucceeded + "/" + config.Orders + " perfect", 3f);
                }
            }
            EndGame(true);
        }

        private IEnumerator ShowBanner(string text, float seconds)
        {
            bannerText.text = text;
            bannerRoot.SetActive(true);
            yield return new WaitForSeconds(seconds);
            bannerRoot.SetActive(false);
        }

        private bool AnyLaneBusy()
        {
            foreach (var lane in lanes)
                if (!lane.IsFree) return true;
            return false;
        }

        private bool TrySpawn(ShiftConfig config)
        {
            var free = new List<int>();
            for (int i = 0; i < lanes.Length; i++)
                if (lanes[i].IsFree) free.Add(i);
            if (free.Count == 0) return false;

            int laneIndex = free[Random.Range(0, free.Count)];
            NoodleType type = (config.Types != null && config.Types.Length > 0)
                ? config.Types[Random.Range(0, config.Types.Length)]
                : (NoodleType)Random.Range(0, NoodleTypeExtensions.Count);
            Color shirt = ShirtColors[Random.Range(0, ShirtColors.Length)];
            lanes[laneIndex].Assign(type, config.FillSeconds, config.Patience, GameSettings.ShowTargetHint, shirt);
            return true;
        }

        // ---------- scoring ----------

        private void OnLaneResolved(CookingLane lane, Judgement judgement)
        {
            totalOrders++;
            switch (judgement)
            {
                case Judgement.Perfect:
                    combo++;
                    bestCombo = Mathf.Max(bestCombo, combo);
                    float multiplier = 1f + Mathf.Min(combo - 1, 10) * 0.1f;
                    totalScore += Mathf.RoundToInt(100f * multiplier);
                    shiftSucceeded++;
                    totalPerfect++;
                    AudioManager.Instance.PlaySfx(Sfx.Success);
                    break;
                case Judgement.Close:
                    combo = 0;
                    totalScore += 25;
                    totalClose++;
                    AudioManager.Instance.PlaySfx(Sfx.Close);
                    break;
                default:
                    combo = 0;
                    totalMiss++;
                    AudioManager.Instance.PlaySfx(Sfx.Miss);
                    break;
            }
            UpdateHud();
        }

        private void OnWrongPress(CookingLane lane)
        {
            combo = 0;
            totalScore = Mathf.Max(0, totalScore - 10);
            AudioManager.Instance.PlaySfx(Sfx.Wrong);
            UpdateHud();
        }

        private void UpdateHud()
        {
            int index = Mathf.Min(shiftIndex, shifts.Length - 1);
            ShiftConfig config = shifts[index];
            progressText.text = "Succeeded " + shiftSucceeded + "/" + config.Orders + "   " + totalScore + " pts";
            shiftText.text = "Shift " + (index + 1) + "/" + shifts.Length + "   (Esc = Pause)";
            comboText.text = combo > 1 ? "Combo x" + combo : "";
        }

        private void EndGame(bool won)
        {
            State = GameState.Ended;
            AudioManager.Instance.PlaySfx(won ? Sfx.ShiftClear : Sfx.GameOver);

            float accuracy = totalOrders > 0 ? totalPerfect / (float)totalOrders : 0f;
            string grade = accuracy >= 0.9f ? "S" : accuracy >= 0.75f ? "A" : accuracy >= 0.6f ? "B" : accuracy >= 0.4f ? "C" : "D";

            resultsTitle.text = won ? "ALL SHIFTS CLEARED!" : "SHIFT FAILED";
            resultsBody.text =
                (won ? "" : "You needed " + shifts[shiftIndex].RequiredCount + " perfect bowls in shift " + (shiftIndex + 1) + ".\n\n") +
                "Score: " + totalScore + "\n" +
                "Perfect: " + totalPerfect + "    Close: " + totalClose + "    Missed: " + totalMiss + "\n" +
                "Best combo: x" + bestCombo + "\n" +
                "Accuracy: " + Mathf.RoundToInt(accuracy * 100f) + "%\n" +
                "Grade: " + grade;
            resultsScreen.SetActive(true);
        }

        // ---------- pause ----------

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (SettingsPanel.IsListening || SettingsPanel.CancelFrame == Time.frameCount) return;
            if (State == GameState.Ended) return;

            if (confirm.IsOpen) { confirm.Hide(); return; }
            if (State == GameState.Paused)
            {
                if (settings.IsOpen) CloseSettings();
                else Resume();
                return;
            }
            Pause();
        }

        private void Pause()
        {
            stateBeforePause = State;
            State = GameState.Paused;
            Time.timeScale = 0f;
            pauseScreen.SetActive(true);
            pauseScreen.transform.SetAsLastSibling();
        }

        private void Resume()
        {
            AudioManager.Instance.PlaySfx(Sfx.Click);
            pauseScreen.SetActive(false);
            settings.Close();
            confirm.Hide();
            State = stateBeforePause;
            Time.timeScale = 1f;
        }

        private void CloseSettings()
        {
            settings.Close();
            pauseScreen.SetActive(true);
            pauseScreen.transform.SetAsLastSibling();
        }
    }
}
