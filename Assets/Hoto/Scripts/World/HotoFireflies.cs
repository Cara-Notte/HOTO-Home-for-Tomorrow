using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    // Small moving points behind the larger garden insects. Each patch wakes on its own schedule.
    internal sealed class HotoFireflies
    {
        readonly struct Fly
        {
            public readonly Vector2 Home;
            public readonly float Phase, Speed, Wake;
            public readonly SpriteRenderer Core, Halo;

            public Fly(Transform parent, Vector2 position, float seed, float wake)
            {
                Home = position;
                Phase = seed;
                Speed = .5f + .22f * Mathf.Cos(seed);
                Wake = wake;
                float size = .05f + .028f * Mathf.Abs(Mathf.Sin(seed));
                Core = A.Shape("Lantern", parent, position, Vector2.one * size, 0xfff3a0, 798, "Circle");
                Halo = A.Shape("Glow", Core.transform, Vector2.zero, Vector2.one * 7, 0xcbe96b, 797, "ContactShadow");
            }
        }

        readonly Transform root;
        readonly Fly[] flies = new Fly[68];

        public HotoFireflies(Transform outdoor)
        {
            root = A.Root("Evening fireflies", outdoor, Vector2.zero);
            var random = new System.Random(1904);
            float Unit() => (float)random.NextDouble();
            for (int i = 0; i < flies.Length; i++)
            {
                float x = -31.8f + (i + Unit()) * 69.4f / flies.Length;
                float y = Mathf.Lerp(-1.45f, x < -22 ? .54f : 2.38f, Unit());
                flies[i] = new Fly(root, new Vector2(x, y), Unit() * 35, Unit() * .72f);
            }
            root.gameObject.SetActive(false);
        }

        public void Render(float hour, float clock, float rain)
        {
            float night = hour >= 12 ? Mathf.InverseLerp(18.6f, 21.2f, hour) : Mathf.InverseLerp(5.85f, 4.35f, hour);
            if (root.gameObject.activeSelf != (night > 0)) root.gameObject.SetActive(night > 0);
            if (night <= 0) return;
            foreach (var fly in flies)
            {
                float t = clock * fly.Speed + fly.Phase;
                float glow = Mathf.SmoothStep(0, 1, (.51f + .49f * Mathf.Sin(t * 4.6f)));
                float alpha = Mathf.SmoothStep(0, 1, (night - fly.Wake) * 4) * (.17f + .83f * glow) * (1 - .66f * rain);
                fly.Core.transform.localPosition = fly.Home + new Vector2(.62f * Mathf.Sin(t) + .23f * Mathf.Cos(2.7f*t),
                    .39f * Mathf.Sin(1.7f * t) + .14f * Mathf.Cos(3*t));
                fly.Core.color = A.Hex(0xfff59d, alpha);
                fly.Halo.color = A.Hex(0xd8f45d, .48f * alpha);
            }
        }
    }
}
