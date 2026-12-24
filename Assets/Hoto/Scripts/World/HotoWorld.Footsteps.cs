using UnityEngine;

namespace Hoto
{
    public sealed partial class HotoWorld
    {
        Vector2 lastFootPosition;
        float distanceToStep, lastTravelTime, lastStepTime;

        void ResetFootsteps(Vector2 position)
        {
            lastFootPosition = position;
            distanceToStep = .21f;
            lastTravelTime = lastStepTime = -1;
        }

        void UpdateFootsteps()
        {
            // Measure resolved movement, including click paths and sliding along an obstacle.
            // Holding a key against a wall must not advance the step rhythm.
            Vector2 feet = playerBody.position;
            float distance = Vector2.Distance(feet, lastFootPosition);
            lastFootPosition = feet;
            if (distance < .001f || move.sqrMagnitude < .0025f) return;
            float now = Time.unscaledTime;
            if (now - lastTravelTime > .14f) distanceToStep = .21f;
            lastTravelTime = now;
            distanceToStep -= distance;
            if (distanceToStep > 0 || now - lastStepTime < .245f) return;

            game.Sounds.Play(StepSurface(game.State.location, feet));
            lastStepTime = now;
            // Two contacts per five-frame walk cycle at ordinary speed. Carry small frame overshoots.
            float halfCycle = HotoCharacterFrames.WalkFrameSeconds(game.State.character) *
                              HotoCharacterFrames.FrameCount("walk") * .5f;
            distanceToStep = game.Config.movementSpeed * halfCycle + Mathf.Max(-.12f, distanceToStep);
        }

        internal static Sound StepSurface(string location, Vector2 feet)
        {
            float x = feet.x, y = feet.y;
            // Both room backdrops are 50 pixels/unit. Match their tapered rugs, including fringe.
            if (location == "Interior")
            {
                bool mat = Mathf.Abs(x) <= .825f && Mathf.Abs(y + 2.55f) <= .275f;
                bool rug = y <= -.44f && y >= -1.52f && Mathf.Abs(x + .135f) <= 1.57f + (-.44f - y) * .375f;
                return rug || mat ? Sound.StepRug : Sound.StepHome;
            }
            if (location == "BankInterior")
            {
                bool runner = y <= .08f && y >= -1.78f && Mathf.Abs(x) <= 1.3f + (.08f - y) * .236f;
                return runner ? Sound.StepRug : Sound.StepBank;
            }

            // The pier narrows between the rails. The beach artwork is at 50 pixels/unit.
            if (y >= -1.07f && Mathf.Abs(x + 27.5f) < 1.86f - (y + 1) * .38f) return Sound.StepPier;
            if (x < -20.2f)
            {
                float row = (.9f - y) * 50;
                float sandEdge = 562 + 14 * Mathf.Sin(row / 39) + 5 * Mathf.Sin(row / 13) - row * .13f;
                if ((x + 33) * 50 < sandEdge) return Sound.StepSand;
            }

            // Match Tools/Ground-Art.py's road_edges at 48 pixels/unit, reflected past the bank.
            float u = (x > 31 ? 62 - x : x) * 48 + 1584;
            float v = (.75f - y) * 48;
            float center = 104 + 5 * Mathf.Sin(u / 91) + 2 * Mathf.Sin(u / 38);
            float halfWidth = 35 + 4 * Mathf.Sin(u / 119);
            if (v >= center - halfWidth + 1.6f * Mathf.Sin(u / 13) &&
                v <= center + halfWidth + 1.8f * Mathf.Sin(u / 16)) return Sound.StepDirt;
            return x < -7 ? Sound.StepLeaves : Sound.StepGrass;
        }
    }
}
