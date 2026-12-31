using UnityEngine;
using UnityEngine.UI;

namespace Flickstep
{
    public class LeaderboardRow : MonoBehaviour
    {
        public Image background;
        public Text rank, playerName, time, shots;
        public Color normalColor, highlightColor;

        public void Show(int index, LeaderboardEntry entry, bool highlighted)
        {
            background.color = highlighted ? highlightColor : normalColor;
            rank.text = (index + 1).ToString();
            playerName.text = entry?.name ?? "--";
            time.text = entry == null ? "" : TimeFormat.Format(entry.time);
            shots.text = entry == null ? "" : entry.shots.ToString();
        }
    }
}
