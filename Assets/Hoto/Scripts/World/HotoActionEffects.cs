using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    // Fixed pools in world space. Impacts follow action progress, debris follows the world clock.
    internal sealed class HotoActionEffects
    {
        enum Kind { Chip, Drop, Ring, Smoke }
        sealed class Piece
        {
            public SpriteRenderer Art;
            public Kind Type;
            public Vector2 Origin, Velocity, Size;
            public float Age, Life, Spin;
            public Color Tint;
        }

        readonly Piece[] pool = new Piece[32];
        readonly SpriteRenderer line, bobber;
        readonly System.Random random = new(3817);
        readonly Transform root;
        readonly Sprite chip = A.Get("WoodChip"), ring = A.Get("Ring"), drop = A.Get("Circle"), smoke = A.Get("ContactShadow");
        int cursor;
        float previous;

        public HotoActionEffects(Transform world)
        {
            root = A.Root("Action effects", world, Vector2.zero);
            for (int i = 0; i < pool.Length; i++)
            {
                var sprite = A.Shape("Fleck", root, Vector2.zero, Vector2.one, 0xffffff, 840);
                sprite.enabled = false;
                pool[i] = new Piece { Art = sprite };
            }
            line = A.Shape("Cast line", root, Vector2.zero, Vector2.one, 0xffefc9, 820, "Square", .78f);
            bobber = A.Shape("Fishing float", root, Vector2.zero, new Vector2(.105f, .154f), 0xc85533, 830, "Circle");
            A.Shape("Cork band", bobber.transform, Vector2.zero, new Vector2(1, .28f), 0xfff1be, 831);
            Clear();
        }

        public void Clear()
        {
            foreach (var piece in pool) piece.Art.enabled = false;
            HideLine();
        }

        void HideLine()
        {
            line.enabled = false;
            bobber.gameObject.SetActive(false);
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        void Emit(Kind type, Vector2 origin, Vector2 velocity, Vector2 size, float life, uint color, float alpha = 1)
        {
            var p = pool[cursor];
            cursor = (cursor + 1) % pool.Length;
            p.Type = type;
            p.Art.sprite = type switch { Kind.Chip => chip, Kind.Ring => ring, Kind.Smoke => smoke, _ => drop };
            p.Art.enabled = true;
            p.Age = 0;
            p.Life = life;
            p.Origin = origin;
            p.Velocity = velocity;
            p.Size = size;
            p.Spin = type == Kind.Chip ? Range(-710, 710) : 0;
            p.Tint = A.Hex(color, alpha);
            Paint(p);
        }

        public void Tick(float delta)
        {
            foreach (var p in pool)
            {
                if (!p.Art.enabled) continue;
                p.Age += delta;
                if (p.Age >= p.Life) p.Art.enabled = false;
                else Paint(p);
            }
        }

        static void Paint(Piece p)
        {
            float t = p.Age / p.Life;
            var point = p.Origin + p.Velocity * p.Age;
            float scale = 1, alpha = 1, angle = p.Spin * p.Age;
            if (p.Type == Kind.Smoke)
            {
                point.x += Mathf.Sin(t * 6 + p.Origin.x * 9) * .085f;
                scale = .35f + t;
                alpha = Mathf.Sin(t * Mathf.PI);
            }
            else if (p.Type == Kind.Ring)
            {
                scale = .18f + t;
                alpha = 1 - t;
            }
            else
            {
                point.y += p.Velocity.y * p.Age * (1 - 2 * t);
                if (p.Type == Kind.Drop) angle = -Mathf.Atan2(p.Velocity.x, p.Velocity.y * (2 - 4 * t)) * Mathf.Rad2Deg;
                scale = 1 - t * t;
                alpha = Mathf.Clamp01((1 - t) * 4);
            }
            var tr = p.Art.transform;
            tr.localPosition = point;
            tr.localRotation = Quaternion.Euler(0, 0, angle);
            tr.localScale = p.Size * scale;
            var color = p.Tint;
            color.a *= alpha;
            p.Art.color = color;
        }

        public void Pose(string action, float progress, Vector2 foot, float facing, bool girl, Vector2 tip)
        {
            if (progress == 0) previous = 0;
            bool Crossed(float moment) => previous < moment && progress >= moment;
            if (action == "Wood")
            {
                int count = HotoCharacterFrames.ChopsPerAction;
                int swing = Mathf.Min(count - 1, (int)(progress * count));
                if (Crossed((swing + .5f) / count))
                {
                    var hit = foot + new Vector2(facing * (girl ? .48f : .85f), girl ? .12f : .18f);
                    for (int i = 0; i < 10; i++)
                        Emit(Kind.Chip, hit, new Vector2((i % 3 == 0 ? Range(-2.7f, -1.3f) : Range(.5f, 3.7f)) * facing, Range(1.15f, 3.45f)),
                            new Vector2(Range(.115f, .205f), Range(.06f, .105f)), Range(.39f, .59f),
                            i % 3 == 0 ? 0xe9b376u : i % 3 == 1 ? 0xffecbdu : 0xffce85u);
                }
            }
            if (action == "Cook")
                for (int i = 0; i < 12; i++)
                    if (Crossed(.025f + i * .069f))
                        Emit(Kind.Smoke, new Vector2(4 + Range(-.22f, .22f), 1.91f),
                            new Vector2(Range(-.2f, .25f), Range(.9f, 1.35f)), new Vector2(.51f, .68f),
                            Range(.68f, .95f), 0xffefd3, .55f);
            if (action == "Fish" && progress >= .5f && progress < 1)
            {
                var water = new Vector2(-25.61f, 1.97f);
                float cast = Mathf.InverseLerp(.5f, .71f, progress);
                Vector2 end = Vector2.Lerp(tip, water, cast) + Vector2.up * (.45f * Mathf.Sin(cast * Mathf.PI));
                line.enabled = true;
                line.transform.localPosition = (tip + end) * .5f;
                line.transform.localScale = new Vector2(Vector2.Distance(tip, end), .021f);
                line.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(end.y-tip.y, end.x-tip.x) * Mathf.Rad2Deg);
                bobber.gameObject.SetActive(true);
                bobber.transform.localPosition = end;
                if (Crossed(.71f)) Splash(water, 1f);
            }
            if (progress == 1 && action == "Fish")
            {
                if (bobber.gameObject.activeSelf) Splash(bobber.transform.position, 1.15f);
                HideLine();
            }
            previous = progress;
        }

        void Splash(Vector2 point, float size)
        {
            Emit(Kind.Ring, point, Vector2.zero, new Vector2(1.48f, .36f) * size, .58f, 0xe2ffff, .93f);
            for (int i = 0; i < 12; i++)
                Emit(Kind.Drop, point, new Vector2(Range(-2.05f, 2.05f), Range(.82f, 2.87f)) * size,
                    new Vector2(.078f, Range(.095f, .2f)) * size, Range(.31f, .51f), i%3 == 0 ? 0x7cd2deu : 0xf2ffffu);
        }
    }
}
