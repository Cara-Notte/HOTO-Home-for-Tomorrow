using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    internal sealed class HotoOwl
    {
        internal const float PerchSeconds = 15f, FlightSeconds = 2.5f;
        private readonly Transform[] perches;
        private readonly SpriteRenderer art;
        private GameState campaign;
        private int perchIndex;
        private float elapsed;
        private bool awake;

        public HotoOwl(Transform forest, Transform[] perches)
        {
            this.perches = perches;
            Transform owl = A.Root("Woodland Owl", forest, Vector2.zero);
            art = A.Shape("Animal Sprite", owl, Vector2.zero, Vector2.one, 0xffffff);
            art.enabled = false;
        }

        public void ApplyState(GameState state, float hour)
        {
            bool reset = campaign != state;
            campaign = state;
            ApplySchedule(hour, reset);
        }

        public void Animate(float hour, float delta, HotoWildlifeAudio audio)
        {
            ApplySchedule(hour, false);
            if (!awake) return;

            elapsed += delta;
            int next = (perchIndex + 1) % perches.Length;
            if (elapsed >= PerchSeconds + FlightSeconds)
            {
                elapsed = 0;
                perchIndex = next;
                PlaceOnPerch();
            }

            if (elapsed < PerchSeconds)
            {
                audio.Play(AnimalSound.Owl, art.transform, 8f, idle: true);
                // Feet stay locked to the branch; the idle cels only change head and feathers.
                art.sprite = HotoWildlifeArt.Frame(WildlifeSpecies.Owl, WildlifePose.Idle, Mathf.FloorToInt(elapsed * 1.2f));
                return;
            }

            float progress = (elapsed - PerchSeconds) / FlightSeconds;
            Vector3 takeoff = perches[perchIndex].position;
            Vector3 landing = perches[next].position;
            art.transform.position = Vector3.Lerp(takeoff, landing, Mathf.SmoothStep(0, 1, progress)) +
                Vector3.up * (Mathf.Sin(progress * Mathf.PI) * .98f);
            art.flipX = landing.x < takeoff.x;
            art.sortingOrder = HotoWorld.DepthOrder(-.2f);
            art.sprite = HotoWildlifeArt.Frame(WildlifeSpecies.Owl, WildlifePose.Moving, Mathf.FloorToInt(elapsed * 9f));
        }

        private void ApplySchedule(float hour, bool reset)
        {
            bool scheduled = hour >= 19f || hour < 5.25f;
            if (!reset && scheduled == awake) return;
            awake = scheduled;
            art.enabled = awake;
            if (!awake) return;

            elapsed = 0;
            perchIndex = 0;
            PlaceOnPerch();
            art.sprite = HotoWildlifeArt.Frame(WildlifeSpecies.Owl, WildlifePose.Idle, 0);
        }

        private void PlaceOnPerch()
        {
            Transform perch = perches[perchIndex];
            art.transform.position = perch.position;
            art.sortingOrder = perch.GetComponentInParent<UnityEngine.Rendering.SortingGroup>(true).sortingOrder + 1;
            art.flipX = perchIndex % 2 == 0;
        }
    }
}
