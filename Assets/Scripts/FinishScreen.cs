using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>
    /// After a run: a celebration if it made the top ten, the result and name entry, then the leaderboard.
    /// The leaderboard can also be opened before a run, to study how the others did it.
    /// </summary>
    public class FinishScreen : MonoBehaviour
    {
        public const int MaxNameLength = 10;
        /// <summary>Lets the finish target break before the page covers it.</summary>
        const float ResultDelay = 0.7f;
        const string GamepadLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        public enum Page { Hidden, Celebration, Result, Leaderboard }

        public RunManager run;
        public PlayerController player;
        public InputSystemUIInputModule inputModule;

        public Celebration celebration;

        [Header("Result")]
        public GameObject resultPage;
        public Text title, resultTime, gap;
        public Text shots, headshots, bodyHits, perfect, clean, hit;
        public Text nameField, entryHelp;
        public Button save, skip;
        public RunChart resultChart;
        public Color aheadColor = Color.cyan, behindColor = Color.gray;

        [Header("Leaderboard")]
        public GameObject leaderboardPage;
        public Text yourRun;
        [Tooltip("A window on the list, which is longer than the page.")]
        public LeaderboardRow[] rows;
        public Scrollbar scrollbar;
        public Text runAgainLabel;
        public Button runAgain;
        [Tooltip("Races the ghost of the selected run.")]
        public Button race;
        public Text raceLabel;
        public RunChart compareChart;
        public Text compareTitle, compareHelp;

        string typed = "";
        float finishedFor;
        bool justOpened;
        Leaderboard board = new();
        int ownRank, selected, firstRow;
        float scrollWait;
        RunRecord selectedRun;
        InputAction openLeaderboard;

        public Page Current { get; private set; }

        void Awake()
        {
            inputModule.AssignDefaultActions();
            save.onClick.AddListener(SaveScore);
            skip.onClick.AddListener(SkipSaving);
            runAgain.onClick.AddListener(run.Restart);
            race.onClick.AddListener(RaceSelected);
            run.Restarted += () => Show(Page.Hidden);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].button.onClick.AddListener(() => Select(firstRow + index));
            }
            scrollbar.onValueChanged.AddListener(value => ScrollTo(Mathf.RoundToInt(value * MaxFirstRow)));
            openLeaderboard = new InputAction("Leaderboard", InputActionType.Button, "<Keyboard>/tab");
            openLeaderboard.AddBinding("<Gamepad>/select");
            Show(Page.Hidden);
        }

        void OnDestroy() => openLeaderboard.Dispose();

        void OnEnable()
        {
            openLeaderboard.Enable();
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnTextInput;
        }

        void OnDisable()
        {
            openLeaderboard.Disable();
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnTextInput;
        }

        void Update()
        {
            bool finished = run.State == RunManager.RunState.Finished;
            finishedFor = finished ? finishedFor + Time.deltaTime : 0f;
            if (finished && Current == Page.Hidden && finishedFor >= ResultDelay) Celebrate();
            else if (finished && Current == Page.Celebration && !celebration.IsPlaying) ShowResult();
            else if (!finished && Current is Page.Result or Page.Celebration) Show(Page.Hidden);

            if (run.State == RunManager.RunState.Ready && openLeaderboard.WasPressedThisFrame())
            {
                if (Current == Page.Hidden) OpenBeforeRun();
                else Close();
                return;
            }
            // The Enter that saved the score must not start a race as well.
            if (Current == Page.Leaderboard && !justOpened)
            {
                ReadSelection();
                ReadScroll();
            }
            justOpened = false;

            if (Current == Page.Result)
            {
                ReadKeys();
                if (Current != Page.Result) return;
                bool cursorOn = Time.unscaledTime % 1f < 0.6f;
                nameField.text = typed + (typed.Length < MaxNameLength && cursorOn ? "_" : " ");
                save.interactable = typed.Trim().Length > 0;
            }
        }

        public void OnTextInput(char character)
        {
            if (Current != Page.Result || typed.Length >= MaxNameLength) return;
            character = char.ToUpperInvariant(character);
            if (GamepadLetters.IndexOf(character) >= 0 || (character is ' ' or '-' or '_' && typed.Length > 0)) typed += character;
        }

        public void SaveScore()
        {
            string playerName = typed.Trim();
            if (Current != Page.Result || playerName.Length == 0) return;
            board = Leaderboard.Load();
            ShotCounts counts = run.Counts;
            var entry = new LeaderboardEntry
            {
                name = playerName, id = System.Guid.NewGuid().ToString("N"), time = run.RunTime,
                shots = counts.all, headshots = counts.headshots, bodyHits = counts.bodyHits, route = run.Route
            };
            run.Last.name = playerName;
            int rank = board.Add(entry);
            if (rank >= 0)
            {
                board.Save();
                run.Last.SaveFor(entry);
            }
            if (run.IsNewBest) run.Last.SaveBest();
            ShowLeaderboard(rank);
        }

        public void SkipSaving()
        {
            if (Current != Page.Result) return;
            board = Leaderboard.Load();
            ShowLeaderboard(-1);
        }

        public void OpenBeforeRun()
        {
            board = Leaderboard.Load();
            ShowLeaderboard(-1);
        }

        /// <summary>Leaves the pages without changing the run.</summary>
        public void Close()
        {
            Show(Page.Hidden);
            PlayerController.SetCursorCaptured(true);
        }

        public void RaceSelected()
        {
            if (Current == Page.Leaderboard && selectedRun != null) run.Race(selectedRun);
        }

        ChartRun OwnRun => new("YOU", run.Route, run.Counts, run.Last?.shots);

        /// <summary>Shows a saved run in the chart, next to the one just played.</summary>
        public void Select(int index)
        {
            if (index < 0 || index >= board.entries.Count) return;
            selected = index;
            ScrollTo(Mathf.Clamp(firstRow, selected - rows.Length + 1, selected));

            LeaderboardEntry entry = board.entries[index];
            selectedRun = RunRecord.LoadFor(entry);
            if (selectedRun != null) entry.CountFrom(selectedRun);
            race.interactable = selectedRun != null;
            raceLabel.text = $"RACE {entry.name}  {(player.UsingGamepad ? "[A]" : "[ENTER]")}";
            var theirs = new ChartRun(entry.name, entry.route, entry.Counts, selectedRun?.shots);
            bool hasOwn = run.State == RunManager.RunState.Finished;
            if (!hasOwn || index == ownRank)
            {
                compareTitle.text = entry.name;
                compareChart.Show(theirs);
                return;
            }
            compareTitle.text = $"YOU VS {entry.name}";
            compareChart.Show(OwnRun, theirs);
        }

        void ReadSelection()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            if (keyboard?.upArrowKey.wasPressedThisFrame == true || gamepad?.dpad.up.wasPressedThisFrame == true) Select(selected - 1);
            if (keyboard?.downArrowKey.wasPressedThisFrame == true || gamepad?.dpad.down.wasPressedThisFrame == true) Select(selected + 1);
            if (keyboard?.enterKey.wasPressedThisFrame == true || gamepad?.buttonSouth.wasPressedThisFrame == true) RaceSelected();
        }

        int MaxFirstRow => Mathf.Max(0, board.entries.Count - rows.Length);

        void ScrollTo(int first)
        {
            firstRow = Mathf.Clamp(first, 0, MaxFirstRow);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = firstRow + i;
                bool taken = index < board.entries.Count;
                rows[i].Show(index, taken ? board.entries[index] : null, taken && index == ownRank, taken && index == selected);
            }
            scrollbar.gameObject.SetActive(MaxFirstRow > 0);
            if (MaxFirstRow == 0) return;
            scrollbar.size = rows.Length / (float)board.entries.Count;
            scrollbar.SetValueWithoutNotify(firstRow / (float)MaxFirstRow);
        }

        void ReadScroll()
        {
            scrollWait -= Time.unscaledDeltaTime;
            // Wheels and trackpads report very different amounts, so only the direction counts.
            float wheel = Mouse.current?.scroll.ReadValue().y ?? 0f;
            if (wheel != 0f && scrollWait <= 0f)
            {
                scrollWait = 0.03f;
                ScrollTo(firstRow - (int)Mathf.Sign(wheel));
            }
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            if (keyboard?.pageUpKey.wasPressedThisFrame == true || gamepad?.leftShoulder.wasPressedThisFrame == true) ScrollTo(firstRow - rows.Length);
            if (keyboard?.pageDownKey.wasPressedThisFrame == true || gamepad?.rightShoulder.wasPressedThisFrame == true) ScrollTo(firstRow + rows.Length);
        }

        void ReadKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.backspaceKey.wasPressedThisFrame && typed.Length > 0) typed = typed[..^1];
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) SaveScore();
                else if (keyboard.escapeKey.wasPressedThisFrame) SkipSaving();
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad == null || Current != Page.Result) return;
            if (gamepad.dpad.up.wasPressedThisFrame) StepLetter(1);
            if (gamepad.dpad.down.wasPressedThisFrame) StepLetter(-1);
            if (gamepad.dpad.right.wasPressedThisFrame && typed.Length < MaxNameLength) typed += 'A';
            if (gamepad.dpad.left.wasPressedThisFrame && typed.Length > 0) typed = typed[..^1];
            if (gamepad.buttonSouth.wasPressedThisFrame) SaveScore();
            else if (gamepad.buttonEast.wasPressedThisFrame) SkipSaving();
        }

        /// <summary>Changes the last letter, arcade style.</summary>
        void StepLetter(int step)
        {
            if (typed.Length == 0)
            {
                typed = "A";
                return;
            }
            int count = GamepadLetters.Length;
            int index = Mathf.Max(0, GamepadLetters.IndexOf(typed[^1]));
            typed = typed[..^1] + GamepadLetters[(index + step + count) % count];
        }

        void Celebrate()
        {
            int rank = Leaderboard.Load().RankFor(run.RunTime);
            if (Celebration.GetTier(rank) == Celebration.Tier.None)
            {
                ShowResult();
                return;
            }
            Show(Page.Celebration);
            celebration.Play(rank, run.RunTime);
        }

        void ShowResult()
        {
            typed = "";
            bool isAhead = run.GapToGhost is null or < 0f;
            string opponent = string.IsNullOrEmpty(run.Rival?.name) ? "GHOST" : run.Rival.name;
            title.text = run.IsNewBest ? "NEW BEST" : isAhead ? $"YOU BEAT {opponent}" : "RUN COMPLETE";
            resultTime.text = TimeFormat.Format(run.RunTime);
            gap.text = run.GapToGhost is { } seconds
                ? $"{(seconds < 0f ? "-" : "+")}{Mathf.Abs(seconds):0.00} VS {opponent}"
                : "YOUR GHOST IS NOW THE ONE TO BEAT";
            gap.color = isAhead ? aheadColor : behindColor;
            ShotCounts counts = run.Counts;
            shots.text = counts.all.ToString();
            headshots.text = counts.headshots.ToString();
            bodyHits.text = counts.bodyHits.ToString();
            perfect.text = counts.perfect.ToString();
            clean.text = counts.clean.ToString();
            hit.text = counts.hit.ToString();
            resultChart.Show(OwnRun);
            entryHelp.text = player.UsingGamepad
                ? "D-PAD  PICK LETTERS      A  SAVE      B  SKIP"
                : "ENTER  SAVE      ESC  SKIP";
            Show(Page.Result);
            PlayerController.SetCursorCaptured(false);
        }

        void ShowLeaderboard(int rank)
        {
            ownRank = rank;
            bool hasOwn = run.State == RunManager.RunState.Finished;
            yourRun.text = hasOwn ? $"{(rank >= 0 ? $"YOU ARE #{rank + 1}      " : "")}{TimeFormat.Format(run.RunTime)}      {run.Shots} SHOTS" : "HOW THE FASTEST RUNS WERE DONE";
            runAgainLabel.text = (hasOwn ? "RUN AGAIN  " : "PLAY  ") + (player.UsingGamepad ? "[MENU]" : "[R]");
            compareHelp.text = player.UsingGamepad ? "D-PAD  PICK      LB / RB  SCROLL" : "CLICK A RUN TO COMPARE";
            justOpened = true;
            Show(Page.Leaderboard);
            PlayerController.SetCursorCaptured(false);

            compareTitle.text = hasOwn ? "YOUR RUN" : "NO RUNS YET";
            compareChart.Show(OwnRun);
            // The most useful run to look at first is the fastest one that is not your own.
            // Further down, it is the next one to beat.
            selectedRun = null;
            race.interactable = false;
            raceLabel.text = "RACE";
            selected = rank >= rows.Length ? rank - 1 : rank == 0 && board.entries.Count > 1 ? 1 : 0;
            // Your own run in the middle of the page.
            ScrollTo(rank - rows.Length / 2);
            Select(selected);
        }

        void Show(Page page)
        {
            Current = page;
            run.IsEnteringName = page is Page.Result or Page.Celebration;
            run.IsMenuOpen = page != Page.Hidden;
            if (page != Page.Celebration) celebration.Stop();
            resultPage.SetActive(page == Page.Result);
            leaderboardPage.SetActive(page == Page.Leaderboard);
            // Otherwise a button clicked last time would still react to Enter.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
