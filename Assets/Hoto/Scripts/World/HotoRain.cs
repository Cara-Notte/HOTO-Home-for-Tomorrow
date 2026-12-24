using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    internal sealed class HotoRain
    {
        readonly Transform root;
        readonly Drop[] drops = new Drop[96];
        readonly System.Random random = new System.Random(49579);
        Vector2 lastCenter, lastSize;

        public HotoRain(Transform outdoor)
        {
            root = A.Root("Rain shower", outdoor, Vector2.zero);
            for (int i = 0; i < drops.Length; i++) drops[i] = new Drop(root, i);
            root.gameObject.SetActive(false);
        }

        public void Render(Vector2 center, Vector2 size, float delta, float strength)
        {
            bool reset = !root.gameObject.activeSelf || lastSize != size || Mathf.Abs(center.x - lastCenter.x) > size.x * .5f;
            root.gameObject.SetActive(strength > 0);
            if (strength <= 0) return;
            foreach (var drop in drops) drop.Tick(random, center, size, delta, strength, reset);
            lastCenter = center;
            lastSize = size;
        }

        sealed class Drop
        {
            readonly SpriteRenderer streak, impact, spray;
            readonly Sprite ring = A.Get("Ring"), bead = A.Get("RainBead");
            readonly float speed, opacity, length;
            Vector2 landing;
            float elapsed, fallTime, impactTime, spread;
            bool water;

            public Drop(Transform root, int index)
            {
                float depth = (index % 5) / 4f;
                length = .17f + .19f * depth;
                speed = 5.6f + 3.28f * depth;
                opacity = .48f + .34f * depth;
                streak = A.Shape("Rain streak", root, Vector2.zero, new Vector2(.018f + .015f * depth, length),
                    0xd4e8ed, index % 4 == 0 ? -872 : 410, "Diamond", angle: -15);
                impact = A.Shape("Rain contact", root, Vector2.zero, Vector2.one, 0xd3e8df, 0, "Ring");
                spray = A.Shape("Rain spray", root, Vector2.zero, Vector2.one, 0xd3e8df, 0, "RainBead");
            }

            void Spawn(System.Random rng, Vector2 center, Vector2 size)
            {
                float bottom = center.y - size.y * .5f;
                float across = (float)rng.NextDouble() - .5f;
                landing = new Vector2(center.x + across * (size.x + 3.2f), Mathf.Lerp(bottom, 2.9f, (float)rng.NextDouble()));
                water = HotoShore.IsRainWater(landing);
                if (!water && landing.y > .75f && !HotoShore.OnPierDeck(landing))
                    landing.y = Mathf.Lerp(bottom, .72f, (float)rng.NextDouble());
                spread = Mathf.Lerp(.71f, 1.23f, (float)rng.NextDouble());
                fallTime = (center.y + size.y * .5f + .35f - landing.y) / speed;
                impactTime = (water ? .52f : .25f) * spread;
                impact.sprite = water ? ring : bead;
                impact.sortingOrder = water ? -908 : HotoWorld.DepthOrder(landing.y) - 1;
                spray.sortingOrder = impact.sortingOrder;
            }

            public void Tick(System.Random rng, Vector2 center, Vector2 size, float delta, float strength, bool reset)
            {
                if (reset || Mathf.Abs(landing.x - center.x) > size.x * .5f + 2.4f)
                {
                    Spawn(rng, center, size);
                    elapsed = (float)rng.NextDouble() * (fallTime + impactTime);
                }
                elapsed += delta;
                while (elapsed >= fallTime + impactTime)
                {
                    elapsed -= fallTime + impactTime;
                    Spawn(rng, center, size);
                }
                bool falling = elapsed < fallTime;
                streak.enabled = falling;
                impact.enabled = !falling;
                spray.enabled = !falling && !water;
                streak.color = A.Hex(0xd4e8ed, opacity * strength);
                if (falling)
                {
                    Vector2 up = new Vector2(.268f, 1);
                    streak.transform.position = landing + up * ((fallTime - elapsed) * speed) + up.normalized * (length * .5f);
                    return;
                }
                float t = (elapsed - fallTime) / impactTime;
                if (water)
                {
                    float perspective = Mathf.Lerp(1, .52f, Mathf.InverseLerp(.8f, 2.9f, landing.y));
                    float diameter = (.065f + .49f * (1 - (1 - t) * (1 - t))) * spread * perspective;
                    impact.transform.position = landing;
                    impact.transform.localScale = new Vector3(diameter, diameter * .29f, 1);
                    impact.transform.localRotation = Quaternion.identity;
                    impact.color = A.Hex(0xe0f2e8, .84f * strength * (1 - t));
                }
                else
                {
                    float arc = 4 * t * (1 - t) * spread;
                    impact.transform.position = landing + new Vector2(-.18f * t * spread, .14f * arc);
                    spray.transform.position = landing + new Vector2(.13f * t * spread, .20f * arc);
                    impact.transform.localScale = new Vector3(.042f, .074f * (1 - t * .54f), 1);
                    spray.transform.localScale = new Vector3(.044f, .092f * (1 - t * .65f), 1);
                    impact.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(38, -35, t));
                    spray.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-28, 36, t));
                    impact.color = spray.color = A.Hex(0xe1ebe0, strength * (1 - t * t));
                }
            }
        }
    }
}
