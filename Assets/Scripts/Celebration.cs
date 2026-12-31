using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>
    /// Shown between the finish and the name entry when a run makes the top ten. The rank rolls down from 100
    /// and slams into place. The top five and the best time get a bigger show each.
    /// </summary>
    public class Celebration : MonoBehaviour
    {
        public enum Tier { None, TopTen, TopFive, Best }

        const float BandTime = 0.18f, RollTime = 0.75f, SlamTime = 0.14f, FadeTime = 0.25f;
        /// <summary>The click that ended the run must not skip it.</summary>
        const float SkipAfter = 0.9f;

        public Image dim, flash;
        public RectTransform band;
        public Image[] edges;
        public Text rank, headline, time;
        public Confetti confetti;
        public CanvasGroup group;
        public GameAudio sounds;
        [Tooltip("One for each tier: none, top ten, top five, best.")]
        public Color[] colors;

        Tier tier;
        int finalRank, shownRank;
        float age;
        bool landed;

        public bool IsPlaying { get; private set; }
        public Tier Current => tier;

        float Length => RollTime + tier switch { Tier.Best => 3.4f, Tier.TopFive => 2.4f, _ => 1.8f };

        /// <param name="index">Zero-based place on the leaderboard, or -1.</param>
        public static Tier GetTier(int index) => index switch
        {
            < 0 => Tier.None,
            0 => Tier.Best,
            < 5 => Tier.TopFive,
            < 10 => Tier.TopTen,
            _ => Tier.None
        };

        public void Play(int index, float runTime)
        {
            tier = GetTier(index);
            finalRank = index + 1;
            shownRank = 0;
            age = 0f;
            landed = false;
            IsPlaying = true;
            headline.text = tier switch { Tier.Best => "NEW HIGH SCORE", Tier.TopFive => "TOP 5", _ => "TOP 10" };
            time.text = TimeFormat.Format(runTime);
            Color color = colors[(int)tier];
            headline.color = color;
            foreach (Image edge in edges) edge.color = color;
            confetti.Clear();
            gameObject.SetActive(true);
            Draw();
        }

        public void Stop()
        {
            IsPlaying = false;
            gameObject.SetActive(false);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (!landed && age >= RollTime) Land();
            if (age >= Length || (age >= SkipAfter && IsSkipPressed())) Stop();
            else Draw();
        }

        void Land()
        {
            landed = true;
            sounds.Celebrate((int)tier);
            Color color = colors[(int)tier];
            if (tier == Tier.Best) confetti.Fire(260, 1.25f, color, Color.white);
            else if (tier == Tier.TopFive) confetti.Fire(140, 1.05f, color, Color.white, colors[(int)Tier.TopTen]);
            else confetti.Fire(60, 0.85f, color, Color.white);
        }

        void Draw()
        {
            float sinceLanding = age - RollTime;
            group.alpha = Mathf.Clamp01((Length - age) / FadeTime);
            dim.color = new Color(0.01f, 0.02f, 0.05f, 0.6f * Mathf.Clamp01(age / BandTime));
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / BandTime), 3f);
            band.localScale = new Vector3(1f, open, 1f);

            // Fast at first, then slower and slower toward the final place.
            float roll = Mathf.Clamp01(age / RollTime);
            int next = Mathf.RoundToInt(Mathf.Lerp(Leaderboard.Size, finalRank, 1f - Mathf.Pow(1f - roll, 3f)));
            if (next != shownRank)
            {
                shownRank = next;
                rank.text = $"#{shownRank}";
                if (!landed) sounds.Tick(roll);
            }

            float size = tier switch { Tier.Best => 1.25f, Tier.TopFive => 1.1f, _ => 1f };
            float slam = Mathf.Clamp01(sinceLanding / SlamTime);
            float shake = landed ? 7f * size * Mathf.Exp(-8f * sinceLanding) * Mathf.Sin(sinceLanding * 80f) : 0f;
            float pulse = tier == Tier.Best && slam >= 1f ? 0.025f * Mathf.Sin((sinceLanding - SlamTime) * 6f) : 0f;
            rank.color = landed ? colors[(int)tier] : Color.white;
            rank.transform.localScale = Vector3.one * (landed ? Mathf.Lerp(1.9f, size, slam) + pulse : 0.8f);
            rank.transform.localRotation = Quaternion.Euler(0f, 0f, shake * 0.4f);
            band.anchoredPosition = new Vector2(0f, shake);

            Slide(headline, sinceLanding - 0.08f, -1f);
            Slide(time, sinceLanding - 0.18f, 1f);
            Color light = colors[(int)tier];
            light.a = landed ? (tier == Tier.Best ? 0.3f : 0.18f) * Mathf.Exp(-7f * sinceLanding) : 0f;
            flash.color = light;
        }

        /// <summary>Flies in from one side and stops hard.</summary>
        static void Slide(Text text, float t, float side)
        {
            float left = Mathf.Pow(1f - Mathf.Clamp01(t / 0.22f), 3f);
            Vector2 position = text.rectTransform.anchoredPosition;
            text.rectTransform.anchoredPosition = new Vector2(side * 1500f * left, position.y);
            text.enabled = t > 0f;
        }

        static bool IsSkipPressed() =>
            Mouse.current?.leftButton.wasPressedThisFrame == true
            || Keyboard.current?.enterKey.wasPressedThisFrame == true
            || Keyboard.current?.spaceKey.wasPressedThisFrame == true
            || Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
    }
}
