using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    /// <summary>A dolphin briefly breaches in open water, with separate takeoff and re-entry splashes.</summary>
    internal sealed class HotoDolphins
    {
        internal const float CycleSeconds = 28f, FirstBreachSeconds = 4.5f, SecondBreachSeconds = 17.3f;
        internal const float BreachSeconds = 1.18f;
        private const float TakeoffSeconds = .69f, LandingSeconds = .84f, LandingDelay = .89f;
        private const float PixelsPerUnit = 48f;
        // The cel sizes and waterline registration match Tools/Dolphin-Art.py.
        private const int BodyWidth = 92, BodyHeight = 112, BodyFrames = 44, Columns = 8;
        private const int BodyWaterline = 36, BodyDepth = 32, BodyRise = 43, Travel = 190;
        private const int SprayWidth = 112, SprayHeight = 58, SprayFrames = 20, SprayWaterline = 12;
        private const float TakeoffContact = 22, LandingContact = 169;
        private static Sprite[] bodyCels, sprayCels;
        private readonly SpriteRenderer body, takeoff, landing;

        public HotoDolphins(Transform beach)
        {
            Transform root = A.Root("Dolphins", beach, Vector2.zero);
            body = A.Shape("Dolphin", root, Vector2.zero, Vector2.one, 0xffffff, -891);
            takeoff = A.Shape("Takeoff Splash", root, Vector2.zero, Vector2.one, 0xffffff, -890);
            landing = A.Shape("Landing Splash", root, Vector2.zero, Vector2.one, 0xffffff, -890);
            bodyCels ??= ReadCels("dolphin_breach_atlas", BodyWidth, BodyHeight, BodyFrames, BodyWaterline, true);
            sprayCels ??= ReadCels("dolphin_spray_atlas", SprayWidth, SprayHeight, SprayFrames * 2, SprayWaterline, false);
            Animate(0);
        }

        public void Animate(float clock, HotoWildlifeAudio audio = null)
        {
            float cycle = Mathf.Repeat(clock, CycleSeconds);
            bool east = cycle >= SecondBreachSeconds;
            float elapsed = cycle - (east ? SecondBreachSeconds : FirstBreachSeconds);
            if (elapsed < 0 || elapsed >= LandingDelay + LandingSeconds)
            {
                body.enabled = takeoff.enabled = landing.enabled = false;
                return;
            }

            Vector2 origin = east ? new Vector2(-26.65f, 2.71f) : new Vector2(-31.62f, 2.63f);
            float size = east ? .64f : .78f;
            float signedPixel = (east ? -size : size) / PixelsPerUnit;
            float progress = Mathf.Clamp01(elapsed / BreachSeconds);
            int frame = Mathf.RoundToInt(progress * (BodyFrames - 1));
            // The outermost cels are entirely below the waterline. Every other cel is clipped at it.
            body.enabled = frame > 0 && frame < BodyFrames - 1;
            if (body.enabled)
            {
                body.sprite = bodyCels[frame];
                body.flipX = east;
                body.transform.localScale = new Vector3(size, size, 1);
                body.transform.localPosition = origin + new Vector2(Travel * signedPixel * progress, BodyLift(frame) * size / PixelsPerUnit);
            }

            bool rising = takeoff.enabled, falling = landing.enabled;
            AnimateSplash(takeoff, origin + Vector2.right * (TakeoffContact * signedPixel), size, east, elapsed / TakeoffSeconds, 0);
            AnimateSplash(landing, origin + Vector2.right * (LandingContact * signedPixel), size, east,
                (elapsed - LandingDelay) / LandingSeconds, SprayFrames);
            if (!rising && takeoff.enabled) audio?.Play(AnimalSound.Dolphin, takeoff.transform, 8f);
            if (!falling && landing.enabled) audio?.Play(AnimalSound.Splash, landing.transform, 8f);
        }

        private static void AnimateSplash(SpriteRenderer renderer, Vector2 contact, float size, bool flip, float progress, int offset)
        {
            renderer.enabled = progress >= 0 && progress < 1;
            if (!renderer.enabled) return;
            renderer.sprite = sprayCels[offset + Mathf.FloorToInt(progress * SprayFrames)];
            renderer.flipX = flip;
            renderer.transform.localScale = new Vector3(size, size, 1);
            renderer.transform.localPosition = contact;
        }

        private static float BodyLift(int frame)
        {
            float t = frame / (float)(BodyFrames - 1);
            return -BodyDepth + (BodyDepth + BodyRise) * 4 * t * (1 - t);
        }

        private static Sprite[] ReadCels(string key, int width, int height, int count, int waterline, bool body)
        {
            Texture2D atlas = A.Art(key).texture;
            var cels = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                var rect = new Rect(i % Columns * width, atlas.height - (i / Columns + 1) * height, width, height);
                float pivotY = (waterline + (body ? BodyLift(i) : 0)) / height;
                cels[i] = Sprite.Create(atlas, rect, new Vector2(.5f, pivotY), PixelsPerUnit, 0, SpriteMeshType.FullRect);
                cels[i].name = (body ? "Dolphin breach " : "Dolphin spray ") + i;
            }
            return cels;
        }
    }
}
