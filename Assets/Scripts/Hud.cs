using UnityEngine;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>Controls top left, time and best time top right, crosshair in the middle.</summary>
    public class Hud : MonoBehaviour
    {
        const string MouseControls = "Mouse  Look\nLeft click  Shoot\nR  Restart";
        const string GamepadControls = "Right stick  Look\nRight trigger  Shoot\nMenu  Restart";

        public RunManager run;
        public PlayerController player;
        public Text controls;
        public Text time;
        public Text bestTime;
        public Graphic crosshair;
        [Tooltip("One line on how to play, shown until the first shot.")]
        public GameObject hint;
        public GameObject finishPanel;
        public Text finishText;
        public Color crosshairReady = Color.black;
        public Color crosshairDelayed = Color.gray;

        int shownTime = -1, shownBest = -1;
        bool? shownGamepad;
        RunManager.RunState? shownState;

        void LateUpdate()
        {
            // Text is only rebuilt when what it shows changes.
            int centiseconds = ToCentiseconds(run.RunTime);
            if (centiseconds != shownTime)
            {
                shownTime = centiseconds;
                time.text = Format(centiseconds);
            }

            int best = ToCentiseconds(run.Best?.time ?? 0f);
            if (best != shownBest)
            {
                shownBest = best;
                bestTime.text = best > 0 ? "Best " + Format(best) : "Best --";
            }

            if (player.UsingGamepad != shownGamepad)
            {
                shownGamepad = player.UsingGamepad;
                controls.text = player.UsingGamepad ? GamepadControls : MouseControls;
            }

            if (run.State != shownState)
            {
                shownState = run.State;
                bool finished = run.State == RunManager.RunState.Finished;
                hint.SetActive(run.State == RunManager.RunState.Ready);
                crosshair.transform.parent.gameObject.SetActive(!finished);
                finishPanel.SetActive(finished);
                if (finished) finishText.text = Summary();
            }

            crosshair.color = player.IsMissDelayed ? crosshairDelayed : crosshairReady;
        }

        string Summary()
        {
            string title = run.GapToGhost is null or < 0f ? "NEW BEST" : "FINISH";
            string gap = run.GapToGhost is { } seconds
                ? $"{(seconds < 0f ? "-" : "+")}{Mathf.Abs(seconds):0.00} s to the ghost"
                : "Your ghost is now the one to beat";
            string again = player.UsingGamepad ? "Menu" : "R";
            return $"<size=44>{title}</size>\n<size=130>{Format(ToCentiseconds(run.RunTime))}</size>\n" +
                   $"Headshots {run.HeadshotRate * 100f:0}%\n{gap}\n\n<size=30>{again} to run again</size>";
        }

        static int ToCentiseconds(float seconds) => Mathf.FloorToInt(seconds * 100f);

        static string Format(int centiseconds) =>
            $"{centiseconds / 6000}:{centiseconds / 100 % 60:00}.{centiseconds % 100:00}";
    }
}
