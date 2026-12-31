using UnityEngine;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>Controls top left, time and best time top right, a plain dot in the middle.</summary>
    public class Hud : MonoBehaviour
    {
        const float CalloutTime = 0.5f;
        const float HeadshotTime = 0.75f;
        const float CalloutPopTime = 0.1f;

        public RunManager run;
        public PlayerController player;

        [Tooltip("Hidden once the run is finished.")]
        public GameObject playing;
        public GameObject mouseControls, gamepadControls;
        public ClockText clock;
        public Text bestTime;
        [Tooltip("Shown while racing someone from the leaderboard.")]
        public Text rivalTime;
        [Tooltip("How to play, shown until the first shot.")]
        public GameObject hint;

        [Header("Shot grade")]
        public Text callout;
        [Tooltip("Only for headshots.")]
        public Outline calloutOutline;
        [Tooltip("In the same order as ShotGrade.")]
        public Color[] gradeColors;
        public Color headshotColor = Color.white, crackedColor = Color.gray;

        float shownBest = -1f;
        RunRecord shownRival;
        float calloutTime = CalloutTime, calloutLeft, calloutTilt;
        bool isHeadshot;

        void OnEnable()
        {
            run.ShotLanded += OnShot;
            run.TargetCracked += OnCracked;
        }

        void OnDisable()
        {
            run.ShotLanded -= OnShot;
            run.TargetCracked -= OnCracked;
        }

        void OnCracked() => ShowCallout("CRACKED", crackedColor, false);

        void OnShot(Hitbox box, ShotGrade grade)
        {
            if (box == null) return;
            string text = box.kind switch
            {
                HitKind.Head => "HEADSHOT!",
                HitKind.Body => "HIT!",
                _ => grade switch
                {
                    ShotGrade.Perfect => "PERFECT!",
                    ShotGrade.Clean => "CLEAN!",
                    _ => "HIT!"
                }
            };
            bool head = box.kind == HitKind.Head;
            ShowCallout(text, head ? headshotColor : gradeColors[(int)grade], head);
        }

        void ShowCallout(string text, Color color, bool headshot)
        {
            isHeadshot = headshot;
            callout.text = text;
            callout.color = color;
            calloutOutline.enabled = isHeadshot;
            calloutTime = calloutLeft = isHeadshot ? HeadshotTime : CalloutTime;
            calloutTilt = isHeadshot ? Random.Range(-7f, 7f) : 0f;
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

            if (run.Rival != shownRival)
            {
                shownRival = run.Rival;
                rivalTime.text = shownRival == null ? "" : $"RACING {shownRival.name}  {TimeFormat.Format(shownRival.time)}";
            }

            SetActive(playing, run.State is RunManager.RunState.Ready or RunManager.RunState.Running && !run.IsMenuOpen);
            SetActive(hint, run.State == RunManager.RunState.Ready);
            SetActive(mouseControls, !player.UsingGamepad);
            SetActive(gamepadControls, player.UsingGamepad);

            calloutLeft -= Time.deltaTime;
            Color color = callout.color;
            color.a = Mathf.Clamp01(calloutLeft / calloutTime * 2f);
            callout.color = color;
            // Lands large and snaps down to size. A headshot lands harder, tilted and rattling.
            float age = calloutTime - calloutLeft, pop = Mathf.Clamp01(age / CalloutPopTime);
            callout.transform.localScale = Vector3.one * (isHeadshot ? Mathf.Lerp(2.6f, 1.3f, pop) : Mathf.Lerp(1.5f, 1f, pop));
            float rattle = isHeadshot ? 5f * Mathf.Exp(-9f * age) * Mathf.Sin(age * 95f) : 0f;
            callout.transform.localRotation = Quaternion.Euler(0f, 0f, calloutTilt + rattle);
        }

        static void SetActive(GameObject item, bool active)
        {
            if (item.activeSelf != active) item.SetActive(active);
        }
    }
}
