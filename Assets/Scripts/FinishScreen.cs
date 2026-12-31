using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>After a run: the result and name entry first, then the leaderboard.</summary>
    public class FinishScreen : MonoBehaviour
    {
        public const int MaxNameLength = 10;
        /// <summary>Lets the finish target break before the page covers it.</summary>
        const float ResultDelay = 0.7f;
        const string GamepadLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        public enum Page { Hidden, Result, Leaderboard }

        public RunManager run;
        public PlayerController player;
        public InputSystemUIInputModule inputModule;

        [Header("Result")]
        public GameObject resultPage;
        public Text title, resultTime, gap, shots, headshots, bullseyes;
        public Text nameField, entryHelp;
        public Button save, skip;
        public Color aheadColor = Color.cyan, behindColor = Color.gray;

        [Header("Leaderboard")]
        public GameObject leaderboardPage;
        public Text yourRun;
        public LeaderboardRow[] rows;
        public Text runAgainLabel;
        public Button runAgain;

        string typed = "";
        float finishedFor;

        public Page Current { get; private set; }

        void Awake()
        {
            inputModule.AssignDefaultActions();
            save.onClick.AddListener(SaveScore);
            skip.onClick.AddListener(SkipSaving);
            runAgain.onClick.AddListener(run.Restart);
            Show(Page.Hidden);
        }

        void OnEnable()
        {
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnTextInput;
        }

        void OnDisable()
        {
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnTextInput;
        }

        void Update()
        {
            bool finished = run.State == RunManager.RunState.Finished;
            finishedFor = finished ? finishedFor + Time.deltaTime : 0f;
            if (finished && Current == Page.Hidden && finishedFor >= ResultDelay) ShowResult();
            else if (!finished && Current != Page.Hidden) Show(Page.Hidden);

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
            var board = Leaderboard.Load();
            int rank = board.Add(new LeaderboardEntry { name = playerName, time = run.RunTime, shots = run.Shots });
            if (rank >= 0) board.Save();
            ShowLeaderboard(board, rank);
        }

        void SkipSaving()
        {
            if (Current == Page.Result) ShowLeaderboard(Leaderboard.Load(), -1);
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

        void ShowResult()
        {
            typed = "";
            bool isBest = run.GapToGhost is null or < 0f;
            title.text = isBest ? "NEW BEST" : "RUN COMPLETE";
            resultTime.text = TimeFormat.Format(run.RunTime);
            gap.text = run.GapToGhost is { } seconds
                ? $"{(seconds < 0f ? "-" : "+")}{Mathf.Abs(seconds):0.00} VS GHOST"
                : "YOUR GHOST IS NOW THE ONE TO BEAT";
            gap.color = isBest ? aheadColor : behindColor;
            shots.text = run.Shots.ToString();
            headshots.text = $"{run.HeadshotRate * 100f:0}%";
            bullseyes.text = $"{run.BullseyeRate * 100f:0}%";
            entryHelp.text = player.UsingGamepad
                ? "D-PAD  PICK LETTERS      A  SAVE      B  SKIP"
                : "ENTER  SAVE      ESC  SKIP";
            Show(Page.Result);
            PlayerController.SetCursorCaptured(false);
        }

        void ShowLeaderboard(Leaderboard board, int rank)
        {
            yourRun.text = $"YOUR TIME  {TimeFormat.Format(run.RunTime)}      SHOTS  {run.Shots}";
            for (int i = 0; i < rows.Length; i++)
                rows[i].Show(i, i < board.entries.Count ? board.entries[i] : null, i == rank);
            runAgainLabel.text = player.UsingGamepad ? "RUN AGAIN  [MENU]" : "RUN AGAIN  [R]";
            Show(Page.Leaderboard);
        }

        void Show(Page page)
        {
            Current = page;
            run.IsEnteringName = page == Page.Result;
            resultPage.SetActive(page == Page.Result);
            leaderboardPage.SetActive(page == Page.Leaderboard);
            // Otherwise a button clicked last time would still react to Enter.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
