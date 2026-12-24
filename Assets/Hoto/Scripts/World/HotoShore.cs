using System.Collections.Generic;
using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    /// <summary>Animates the shared swell and the gulls above the headland.</summary>
    internal sealed class HotoShore
    {
        private const int CelWidth = 640, CelHeight = 126, CelsPerRow = 4, CelCount = 16;
        private const float PixelsPerUnit = 48f;
        internal const float CycleSeconds = 3.75f;
        private const int GullGlideCel = 2;
        private static readonly Vector2 Mooring = new Vector2(-30.35f, 1.65f);
        private static readonly int[] GullWingbeat = { 2, 1, 0, 1, 2, 3, 4, 3 };
        private static readonly (Vector2 centre, Vector2 radius, float seconds, float phase, float size)[] GullFlights =
        {
            (new Vector2(-29.35f, 4.45f), new Vector2(2.2f, .30f), 11.8f, .02f, 1f),
            (new Vector2(-28.45f, 4.73f), new Vector2(2.45f, .25f), 12.4f, .10f, .88f),
            (new Vector2(-25.6f, 4.21f), new Vector2(1.95f, .22f), 13.7f, .38f, .78f)
        };
        private static Sprite[] waveCels, gullCels;
        private readonly Transform boat, wake;
        private readonly SpriteRenderer[] gulls = new SpriteRenderer[GullFlights.Length];
        public SpriteRenderer Surf { get; }
        public IReadOnlyList<SpriteRenderer> Gulls => gulls;

        // Project the same headland curve, sand edge and trapezoidal pier used by the coastal artwork.
        internal static bool IsRainWater(Vector2 p)
        {
            if (p.x < -33 || p.y < .75f || p.y > 2.91f) return false;
            float u = Mathf.Clamp01((3.04f - p.y) / 3.54f);
            if (p.x >= -25.75f + 5.25f * u * (1.64f - .64f * u)) return false;
            float sandPixel = (p.x + 33) * 50;
            float sandEdge = .90f - (3 + 2 * Mathf.Sin(sandPixel / 43) + 1.4f * Mathf.Sin(sandPixel / 12)) / 50;
            return p.y > sandEdge && !OnPierDeck(p);
        }

        internal static bool OnPierDeck(Vector2 p)
        {
            float t = (1.49f - p.y) / 2.58f;
            return t >= 0 && t <= 1 && Mathf.Abs(p.x + 27.51f) < Mathf.Lerp(.94f, 1.88f, t);
        }

        public HotoShore(Transform zone)
        {
            Vector2 centre = new Vector2(-33f + CelWidth / (2f * PixelsPerUnit),
                6.5f - (166f + CelHeight * .5f) / PixelsPerUnit);
            Surf = A.Shape("Rolling Shore Waves", zone, centre, Vector2.one, 0xffffff, -915);
            waveCels ??= ReadCels("shore_wave_atlas", CelWidth, CelHeight, CelsPerRow, CelCount, "Shore wave ");
            gullCels ??= ReadCels("gull_flight_atlas", 24, 16, 5, 5, "Distant gull wing ");
            for (int i = 0; i < gulls.Length; i++)
                gulls[i] = A.Shape("Distant Gull " + (i + 1), zone, Vector2.zero, Vector2.one, 0xffffff, -990);

            // The wake rides over the surf and disappears behind the beach and pier.
            wake = A.Illustration("Rowboat Water Contact", zone, Mooring, new Vector2(3.75f, .5625f), "rowboat_wake", -900).transform;
            boat = A.Illustration("Moored Timber Rowboat", zone, Mooring, new Vector2(3.2f, 1.64f), "rowboat", -810).transform;
            Animate(0);
        }

        public void Animate(float clock)
        {
            float cycle = Mathf.Repeat(clock / CycleSeconds, 1f);
            Surf.sprite = waveCels[Mathf.FloorToInt(cycle * CelCount)];
            float phase = cycle * Mathf.PI * 2;
            // Sample the same shoreward crest curve at the mooring.
            float localWave = 8f * Mathf.Log(1f + 91f / 20f) - phase;
            float lift = Mathf.Sin(localWave);
            float slope = Mathf.Cos(localWave);
            float drift = slope * .13f;
            boat.localPosition = Mooring + new Vector2(drift, lift * .092f);
            boat.localRotation = Quaternion.Euler(0, 0, slope * 2.65f);
            wake.localPosition = Mooring + new Vector2(drift * .82f, -.55f + lift * .061f);
            AnimateGulls(clock);
        }

        private void AnimateGulls(float clock)
        {
            for (int i = 0; i < gulls.Length; i++)
            {
                SpriteRenderer gull = gulls[i];
                var flight = GullFlights[i];
                float phase = Mathf.Repeat(clock / flight.seconds + flight.phase, 1f) * (2 * Mathf.PI);
                float horizontal = Mathf.Sin(phase);
                float heading = Mathf.Cos(phase);
                float altitude = heading + Mathf.Sin(phase * 3) * .16f;
                gull.transform.localPosition = flight.centre + Vector2.Scale(flight.radius, new Vector2(horizontal, altitude));
                // Foreshorten the wings as a gull banks into each turn.
                float width = Mathf.Lerp(.57f, 1f, Mathf.Abs(heading));
                gull.transform.localScale = new Vector3(flight.size * width, flight.size, 1f);
                gull.transform.localRotation = Quaternion.Euler(0, 0, -horizontal * heading * 15f);
                gull.flipX = heading < 0;

                float stroke = Mathf.Repeat(clock + .28f + i * .49f, 2.2f + i * .32f);
                int step = Mathf.FloorToInt(stroke / .10f);
                gull.sprite = gullCels[step < GullWingbeat.Length ? GullWingbeat[step] : GullGlideCel];
            }
        }

        private static Sprite[] ReadCels(string key, int width, int height, int columns, int count, string name)
        {
            Texture2D atlas = A.Art(key).texture;
            var cels = new Sprite[count];
            for (int i = 0; i < cels.Length; i++)
            {
                var rect = new Rect(i % columns * width, atlas.height - (i / columns + 1) * height, width, height);
                cels[i] = Sprite.Create(atlas, rect, Vector2.one * .5f, PixelsPerUnit, 0, SpriteMeshType.FullRect);
                cels[i].name = name + i;
            }
            return cels;
        }
    }
}
