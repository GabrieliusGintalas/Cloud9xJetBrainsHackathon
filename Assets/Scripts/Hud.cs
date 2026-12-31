using UnityEngine;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>Controls top left, time and best time top right, crosshair in the middle.</summary>
    public class Hud : MonoBehaviour
    {
        const float HitMarkTime = 0.16f;
        const float CalloutTime = 0.5f;
        const float CalloutPopTime = 0.1f;

        public RunManager run;
        public PlayerController player;

        [Tooltip("Hidden once the run is finished.")]
        public GameObject playing;
        public GameObject mouseControls, gamepadControls;
        public ClockText clock;
        public Text bestTime;
        [Tooltip("How to play, shown until the first shot.")]
        public GameObject hint;

        [Header("Crosshair")]
        public CanvasGroup crosshair;
        public CanvasGroup hitMark;
        public Graphic[] hitMarkBars;
        public Text callout;
        [Tooltip("In the same order as ShotGrade.")]
        public Color[] gradeColors;
        public Color headshotColor = Color.red, bodyColor = Color.white;

        float shownBest = -1f;
        float hitMarkLeft, calloutLeft;

        void OnEnable() => run.ShotLanded += OnShot;
        void OnDisable() => run.ShotLanded -= OnShot;

        void OnShot(Hitbox box, ShotGrade grade)
        {
            if (box == null) return;
            if (box.kind is HitKind.Head or HitKind.Body)
            {
                hitMarkLeft = HitMarkTime;
                foreach (Graphic bar in hitMarkBars) bar.color = box.kind == HitKind.Head ? headshotColor : bodyColor;
            }
            callout.text = grade switch
            {
                ShotGrade.Perfect => "PERFECT!",
                ShotGrade.Clean => "CLEAN!",
                _ => "HIT!"
            };
            callout.color = gradeColors[(int)grade];
            calloutLeft = CalloutTime;
        }

        void LateUpdate()
        {
            clock.Show(run.RunTime);
            float best = run.Best?.time ?? 0f;
            if (best != shownBest)
            {
                shownBest = best;
                bestTime.text = best > 0f ? "BEST " + TimeFormat.Format(best) : "BEST --";
            }

            SetActive(playing, run.State != RunManager.RunState.Finished);
            SetActive(hint, run.State == RunManager.RunState.Ready);
            SetActive(mouseControls, !player.UsingGamepad);
            SetActive(gamepadControls, player.UsingGamepad);

            crosshair.alpha = player.IsMissDelayed ? 0.35f : 1f;
            hitMarkLeft -= Time.deltaTime;
            float mark = Mathf.Clamp01(hitMarkLeft / HitMarkTime);
            hitMark.alpha = mark;
            hitMark.transform.localScale = Vector3.one * (1.5f - 0.5f * mark);

            calloutLeft -= Time.deltaTime;
            Color color = callout.color;
            color.a = Mathf.Clamp01(calloutLeft / CalloutTime * 2f);
            callout.color = color;
            // Lands large and snaps down to size.
            float pop = Mathf.Clamp01((CalloutTime - calloutLeft) / CalloutPopTime);
            callout.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, pop);
        }

        static void SetActive(GameObject item, bool active)
        {
            if (item.activeSelf != active) item.SetActive(active);
        }
    }
}
