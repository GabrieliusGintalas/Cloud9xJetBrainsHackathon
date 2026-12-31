using UnityEngine;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>Shows a time with one label per character, so the digits never shift sideways.</summary>
    public class ClockText : MonoBehaviour
    {
        [Tooltip("Eight cells, for 00:00.00.")]
        public Text[] cells;

        int shown = -1;

        public void Show(float seconds)
        {
            int centiseconds = TimeFormat.ToCentiseconds(seconds);
            if (centiseconds == shown) return;
            shown = centiseconds;

            string text = TimeFormat.Format(seconds).PadLeft(cells.Length);
            for (int i = 0; i < cells.Length; i++)
            {
                string character = text[i].ToString();
                if (cells[i].text != character) cells[i].text = character;
            }
        }
    }
}
