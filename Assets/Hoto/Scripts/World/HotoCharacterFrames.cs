using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    /// <summary>Foot-anchored authored poses, advanced only by the world's animation clock.</summary>
    public sealed class HotoCharacterFrames : MonoBehaviour
    {
        public static float WalkFrameSeconds(string who) => .16f;
        // Source-frame indices are zero-based; the player's requested numbers are 1-based.
        private static readonly int[] BoyWalkFrames = { 0, 1, 3, 6, 7 };
        private static readonly int[] GirlWalkFrames = { 0, 2, 3, 6, 7 };
        // Centers of the rod ends in fish frames 03-05, measured from each sprite's bottom left.
        static readonly Vector2[] BoyTips = { new(185, 85), new(169, 57), new(174, 77) };
        static readonly Vector2[] GirlTips = { new(174, 89), new(159, 77), new(155, 81) };
        internal Vector2 RodTip { get; private set; }
        internal const int ChopsPerAction = 3;
        internal const float IdleFrameSeconds = .32f;
        private static readonly Dictionary<string, Sprite> frames = new Dictionary<string, Sprite>();
        private SpriteRenderer art;
        private string character = "boy";
        private string locomotion = "";
        private float clock;
        public bool Ready { get; private set; }

        public static int FrameCount(string animation)
        {
            return animation == "walk" ? 5 : animation == "chop" || animation == "fish" ? 6 : 4;
        }

        public static int SourceFrame(string who, string animation, int frame)
        {
            return animation == "walk" ? (who == "girl" ? GirlWalkFrames : BoyWalkFrames)[frame] : frame;
        }

        internal static Sprite Frame(string who, string animation, int frame)
        {
            if (frames.Count == 0)
#if UNITY_WEBGL && !UNITY_EDITOR
                foreach (var sprite in HotoWebArt.Sheet("Characters/characters-prepared"))
#else
                foreach (var sprite in Resources.LoadAll<Sprite>("Characters/characters-prepared"))
#endif
                    frames[sprite.name] = sprite;
            frames.TryGetValue(who + "_" + animation + "_" + SourceFrame(who, animation, frame).ToString("00"), out var spriteFrame);
            return spriteFrame;
        }

        public bool Initialize()
        {
            foreach (var who in new[] { "boy", "girl" })
            foreach (var animation in new[] { "idle", "walk", "chop", "fish", "interact" })
            for (int i = 0; i < FrameCount(animation); i++)
                if (Frame(who, animation, i) == null)
                    return false;
            art = gameObject.AddComponent<SpriteRenderer>();
            art.sortingOrder = 7;
            Ready = true;
            SelectCharacter(false);
            return true;
        }

        public void SelectCharacter(bool girl)
        {
            character = girl ? "girl" : "boy";
            clock = 0;
            locomotion = "";
            Show("idle", 0);
        }

        public void Tick(bool walking, float deltaTime)
        {
            string animation = walking ? "walk" : "idle";
            if (locomotion != animation) { locomotion = animation; clock = 0; }
            else clock += deltaTime;
            Show(animation, Mathf.FloorToInt(clock / (walking ? WalkFrameSeconds(character) : IdleFrameSeconds)) % FrameCount(animation));
        }

        public void Action(string kind, float progress)
        {
            string animation = kind == "Wood" ? "chop" : kind == "Fish" ? "fish" :
                kind == "Sleep" || kind == "Rest" ? "idle" : "interact";
            locomotion = "";
            if (kind == "Wood" && progress < 1) progress = Mathf.Repeat(progress * ChopsPerAction, 1);
            int count = FrameCount(animation);
            int frame = Mathf.Min(count - 1, Mathf.FloorToInt(Mathf.Clamp01(progress) * count));
            Show(animation, frame);
            if (animation == "fish" && frame >= 3)
            {
                Vector2 pixel = (character == "girl" ? GirlTips : BoyTips)[frame - 3];
                RodTip = art.transform.TransformPoint((pixel - art.sprite.pivot) / art.sprite.pixelsPerUnit);
            }
        }

        public void Reach() { locomotion = ""; Show("interact", 2); }

        private void Show(string animation, int frame)
        {
            if (Ready) art.sprite = Frame(character, animation, frame);
        }
    }
}
