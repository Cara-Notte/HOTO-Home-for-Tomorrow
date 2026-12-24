using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    internal sealed class HotoWind
    {
        readonly Transform root;
        readonly Gust[] gusts = new Gust[13];
        readonly Leaf[] leaves = new Leaf[16];

        public HotoWind(Transform outdoor, Material material)
        {
            root = A.Root("Wind gusts", outdoor, Vector2.zero);
            var leafRoot = A.Root("Airborne leaves", root, Vector2.zero);
            var random = new System.Random(71131);
            var taper = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.26f, .67f),
                new Keyframe(.68f, 1), new Keyframe(1, 0));
            for (int i = 0; i < gusts.Length; i++)
                gusts[i] = new Gust(root, material, taper, random, i);
            for (int i = 0; i < leaves.Length; i++)
                leaves[i] = new Leaf(leafRoot, random);
        }

        public void Render(Vector2 center, Vector2 viewSize, float clock, float strength)
        {
            root.gameObject.SetActive(strength > 0);
            if (strength <= 0) return;
            Vector2 gustArea = viewSize + new Vector2(5.6f, 3);
            foreach (var gust in gusts) gust.Draw(center, gustArea, clock, strength);
            Vector2 leafArea = viewSize + Vector2.one;
            foreach (var leaf in leaves) leaf.Draw(center, leafArea, clock, strength);
        }

        static float Range(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        static Vector2 Offset(System.Random random) => new Vector2((float)random.NextDouble(), (float)random.NextDouble());

        sealed class Gust
        {
            const int Samples = 32;
            readonly Vector3[] points = new Vector3[Samples];
            readonly LineRenderer stroke, echo;
            readonly Vector2 offset;
            readonly float period, phase, length, bow, rise, curl, duration;

            public Gust(Transform parent, Material material, AnimationCurve taper, System.Random random, int index)
            {
                offset = Offset(random);
                period = Range(random, 2.1f, 3.7f);
                phase = Range(random, 0, 1);
                duration = Range(random, .52f, .76f);
                length = Range(random, 2.6f, 5.3f);
                bow = Range(random, -.46f, .54f);
                rise = Range(random, -.72f, .72f);
                curl = index % 3 == 0 ? Range(random, .44f, .70f) : Range(random, .06f, .23f);
                float width = Range(random, .028f, .055f);
                stroke = MakeStroke("Gust stroke", parent, material, taper, width);
                if (index % 2 == 0) echo = MakeStroke("Gust slipstream", parent, material, taper, width * .58f);
            }

            static LineRenderer MakeStroke(string name, Transform parent, Material material, AnimationCurve taper, float width)
            {
                var line = A.Root(name, parent, Vector2.zero).gameObject.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.sortingOrder = 408;
                line.useWorldSpace = false;
                line.widthCurve = taper;
                line.widthMultiplier = width;
                line.positionCount = Samples;
                line.alignment = LineAlignment.View;
                return line;
            }

            public void Draw(Vector2 center, Vector2 size, float clock, float strength)
            {
                float cycle = clock / period + phase;
                float turn = Mathf.Floor(cycle);
                float life = (cycle - turn) / duration;
                stroke.enabled = life < 1;
                if (echo != null) echo.enabled = life < 1;
                if (life >= 1) return;
                Vector2 start = Vector2.Scale(offset + new Vector2(.382f, .619f) * turn, size);
                Vector2 origin = HotoWeatherVisuals.WrapAroundView(start, center, size);
                float side = Mathf.Repeat(turn + phase * 2, 2) < 1 ? 1 : -1;
                float opacity = strength * Mathf.SmoothStep(0, 1, life * 6) * Mathf.SmoothStep(0, 1, (1 - life) * 4);
                // The leading edge traces the curve first, then the trailing edge catches up and erases it.
                float head = Mathf.SmoothStep(0, 1, life / .82f);
                float tail = Mathf.SmoothStep(0, 1, (life - .23f) / .77f);
                DrawStroke(stroke, origin, tail, head, side, opacity * .73f, 0);
                if (echo != null)
                    DrawStroke(echo, origin, Mathf.Lerp(tail, head, .16f), Mathf.Lerp(tail, head, .81f), side, opacity * .39f, .115f);
            }

            void DrawStroke(LineRenderer line, Vector2 origin, float tail, float head, float side, float opacity, float separation)
            {
                line.transform.position = origin;
                for (int i = 0; i < Samples; i++)
                {
                    float t = Mathf.Lerp(tail, head, i / (Samples - 1f));
                    float angle = Mathf.InverseLerp(.27f, .79f, t) * (2 * Mathf.PI);
                    float arch = 4 * t * (1 - t);
                    points[i] = new Vector3(length * (t - .5f) + curl * Mathf.Sin(angle),
                        rise * (t - .5f) + side * (bow * arch + curl * .83f * (1 - Mathf.Cos(angle)) + separation * arch), 0);
                }
                line.SetPositions(points);
                line.startColor = line.endColor = A.Hex(0xf4f1dc, opacity);
            }
        }

        sealed class Leaf
        {
            readonly SpriteRenderer sprite;
            readonly Vector2 offset;
            readonly float size, speed, fall, phase, drift, spin, flutter;
            readonly Color color;

            public Leaf(Transform parent, System.Random random)
            {
                offset = Offset(random);
                size = Range(random, .12f, .32f);
                speed = Range(random, 2.0f, 5.0f);
                fall = Range(random, .15f, .87f);
                phase = Range(random, 0, 2 * Mathf.PI);
                drift = Range(random, .75f, 2.1f);
                spin = Range(random, 55, 215) * (random.Next(2) == 0 ? 1 : -1);
                flutter = Range(random, 2.5f, 5.1f);
                color = Color.Lerp(A.Hex(0xffbb74), Color.white, Range(random, 0, 1));
                sprite = A.Illustration("Windblown leaf", parent, Vector2.zero, Vector2.one, "icon_leaf", 411);
            }

            public void Draw(Vector2 center, Vector2 area, float clock, float strength)
            {
                float sweep = drift * clock + phase;
                float roll = flutter * clock + phase;
                Vector2 travel = new Vector2(speed * clock + .46f * Mathf.Sin(sweep),
                    -fall * clock + .53f * Mathf.Sin(sweep * 1.3f) + .14f * Mathf.Sin(roll));
                Transform leaf = sprite.transform;
                leaf.position = HotoWeatherVisuals.WrapAroundView(Vector2.Scale(offset, area) + travel, center, area);
                leaf.localRotation = Quaternion.Euler(0, 0, phase * Mathf.Rad2Deg + clock * spin + 34 * Mathf.Sin(sweep));
                leaf.localScale = new Vector3(size * (.20f + .80f * Mathf.Abs(Mathf.Cos(roll))), size, 1);
                sprite.color = new Color(color.r, color.g, color.b, strength);
            }
        }
    }
}
