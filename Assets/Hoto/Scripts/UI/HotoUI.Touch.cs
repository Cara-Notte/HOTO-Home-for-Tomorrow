using System.Text.RegularExpressions;
using UnityEngine;

namespace Hoto
{
    // Differences for the Android app. Every other platform keeps its sizes and wording.
    public sealed partial class HotoUI
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // A phone packs two to four pixels into the space of one desktop pixel, so the smallest
        // readable size grows with the density. Android counts 160 dots per inch as one.
        static float PixelDensity => Mathf.Clamp(UnityEngine.Screen.dpi / 160f, 1, 4);
        const bool KeyHints = false;
        const float PromptInset = 10;
        // Tools/Mobile/Touch.txt translates these phrases.
        static string Hint(string text)
        {
            text = Regex.Replace(text, @"^Press E or tap ", "Tap ");
            return text switch
            {
                "Walk left to Mom's bed. Use WASD, the arrow keys or tap the floor." => "Walk left to Mom's bed. Tap the floor to move.",
                "Open your bag with I, Tab or the bag button." => "Tap the bag button to open your bag.",
                "Use WASD or the arrow keys, or click or tap the ground." => "Tap the ground where you want to go.",
                "Move close and press E or tap the prompt. Check time and energy first." => "Move close and tap the prompt. Check time and energy first.",
                "Press I or Tab to see your supplies and eat a meal." => "Tap the bag to see your supplies and eat a meal.",
                "Press Esc to pause or close a page." => "Tap pause or use your back button.",
                "Tap / Click" => "Tap",
                _ => text
            };
        }
#else
        const float PixelDensity = 1;
        const bool KeyHints = true;
        const float PromptInset = 45;
        static string Hint(string text) => text;
#endif
    }
}
