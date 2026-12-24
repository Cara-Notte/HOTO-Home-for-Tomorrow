using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    internal sealed class HotoLightning
    {
        // Lower edges of the painted cloud banks in landscape_clouds (3072 x 432).
        static readonly Vector2[] BankPixels =
        {
            new(92,154), new(348,123), new(621,177), new(883,133), new(1162,170), new(1397,121),
            new(1710,161), new(1914,141), new(2175,174), new(2450,132), new(2758,164), new(3011,120)
        };
        const int MaxStrikes = 3;
        static readonly int StrikeLights = Shader.PropertyToID("_StrikeLights");
        readonly System.Random random = new System.Random(37091);
        readonly SpriteRenderer flash;
        readonly SpriteRenderer[] cloudLights;
        readonly Material cloudMaterial;
        readonly Vector2[] banks = new Vector2[BankPixels.Length * 2];
        readonly bool[] usedBanks = new bool[BankPixels.Length * 2];
        readonly StrikeChannel[] channels = new StrikeChannel[MaxStrikes];
        readonly Vector4[] glows = new Vector4[MaxStrikes];
        int strikeCount;
        float wait = 3.5f, age = 1;

        sealed class StrikeChannel
        {
            public readonly Vector3[] path = new Vector3[10], branch = new Vector3[5];
            public readonly LineRenderer bolt, fork;
            public float delay, intensity;

            public StrikeChannel(Transform outdoor, Material material)
            {
                bolt = BoltLine("Cloud lightning", outdoor, material, .046f, path.Length);
                fork = BoltLine("Cloud lightning fork", outdoor, material, .026f, branch.Length);
            }
        }

        public HotoLightning(Transform outdoor, (SpriteRenderer west, SpriteRenderer east) clouds, Material lineMaterial)
        {
            flash = A.Shape("Lightning screen flash", outdoor, Vector2.zero, Vector2.one, 0xd2dfff, 914);
            cloudMaterial = new Material(Resources.Load<Shader>("StormCloudLight"));
            cloudLights = new[] { CloudLight(clouds.west), CloudLight(clouds.east) };
            RegisterBanks(clouds.west, 0);
            RegisterBanks(clouds.east, BankPixels.Length);
            for (int i = 0; i < channels.Length; i++)
                channels[i] = new StrikeChannel(outdoor, lineMaterial);
            SetVisible(false);
        }

        void RegisterBanks(SpriteRenderer cloud, int start)
        {
            Bounds bounds = cloud.bounds;
            for (int i = 0; i < BankPixels.Length; i++)
            {
                float u = BankPixels[i].x / 3072;
                banks[start + i] = new Vector2(Mathf.Lerp(bounds.min.x, bounds.max.x, cloud.flipX ? 1 - u : u),
                    Mathf.Lerp(bounds.max.y, bounds.min.y, BankPixels[i].y / 432));
            }
        }

        SpriteRenderer CloudLight(SpriteRenderer cloud)
        {
            var glow = A.Root("Lightning inside clouds", cloud.transform, Vector2.zero).gameObject.AddComponent<SpriteRenderer>();
            glow.sprite = cloud.sprite;
            glow.sharedMaterial = cloudMaterial;
            glow.sortingOrder = cloud.sortingOrder + 1;
            if (cloud.flipX) glow.transform.localScale = new Vector3(-1, 1, 1);
            return glow;
        }

        static LineRenderer BoltLine(string name, Transform parent, Material material, float width, int count)
        {
            var line = A.Root(name, parent, Vector2.zero).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.sortingOrder = -1023; // In the sky, behind the hills, trees and buildings.
            line.widthCurve = AnimationCurve.Linear(0, 1, 1, .16f);
            line.widthMultiplier = width;
            line.positionCount = count;
            line.useWorldSpace = true;
            return line;
        }

        public void Dispose() => Object.Destroy(cloudMaterial);
        float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        int ChooseBank(float center, float width, float target)
        {
            int chosen = -1;
            float best = float.PositiveInfinity;
            for (int i = 0; i < banks.Length; i++)
            {
                if (usedBanks[i]) continue;
                float score = Mathf.Abs(banks[i].x - target);
                if (Mathf.Abs(banks[i].x - center) > width * .48f) score += width;
                if (score >= best) continue;
                best = score;
                chosen = i;
            }
            return chosen;
        }

        public int StrikeNumber { get; private set; }

        void Strike(float center, float width)
        {
            StrikeNumber++;
            strikeCount = random.Next(2, MaxStrikes + 1);
            System.Array.Clear(usedBanks, 0, usedBanks.Length);
            float side = random.Next(2) == 0 ? -1 : 1;
            for (int i = 0; i < strikeCount; i++)
            {
                // Put the primary channel near the middle, then reach to opposite sides of the view.
                float target = i == 0 ? Range(-.10f, .10f) : (i == 1 ? side : -side) * Range(.24f, .38f);
                var strike = channels[i];
                int bank = ChooseBank(center, width, center + width * target);
                usedBanks[bank] = true;
                Vector2 source = banks[bank];
                float inset = width * .36f;
                float inView = Mathf.Clamp(source.x, center - inset, center + inset);
                source.x += Mathf.Clamp(inView - source.x, -.55f, .55f) + Range(-.13f, .13f);
                source.y += .07f;
                strike.delay = i == 0 ? 0 : Range(.015f, .055f);
                strike.intensity = i == 0 ? 1 : Range(.76f, .96f);
                Trace(strike, source);
            }
            age = 0;
            wait = Range(8, 16);
        }

        void Trace(StrikeChannel strike, Vector2 source)
        {
            var channel = strike.path;
            var branch = strike.branch;
            channel[0] = source;
            float drift = Range(-.11f, .11f), step = Range(.20f, .33f);
            for (int i = 1; i < channel.Length; i++)
                channel[i] = channel[i - 1] + new Vector3(drift + Range(-.23f, .23f), -step * Range(.6f, 1.3f));
            branch[0] = channel[random.Next(2, 5)];
            float forkSide = random.Next(2) == 0 ? -1 : 1;
            for (int i = 1; i < branch.Length; i++)
                branch[i] = branch[i - 1] + new Vector3(forkSide * Range(.10f, .28f), -Range(.09f, .23f));
            strike.bolt.SetPositions(channel);
            strike.fork.SetPositions(branch);
        }

        static float Envelope(float time)
            => Mathf.SmoothStep(0, 1, time / .085f) * Mathf.Exp(-3.9f * Mathf.Max(0, time - .085f));

        public void Render(Vector2 center, Vector2 size, float delta, float rain, bool stormWeather)
        {
            if (rain <= 0 || HotoTween.Reduced)
            {
                age = 1;
                wait = 3.5f;
                SetVisible(false);
                return;
            }
            age += delta;
            if (stormWeather && rain > .45f)
            {
                wait -= delta;
                if (wait <= 0) Strike(center.x, size.x);
            }
            bool visible = age < .95f;
            SetVisible(visible);
            if (!visible) return;
            // All channels share one screen flash. Each cloud has its own local afterglow.
            flash.transform.position = center;
            flash.transform.localScale = new Vector3(size.x * 1.02f, size.y * 1.02f, 1);
            flash.color = A.Hex(0xd5e2ff, .22f * rain * Envelope(age));
            for (int i = 0; i < channels.Length; i++)
            {
                if (i >= strikeCount) { glows[i] = Vector4.zero; continue; }
                var strike = channels[i];
                float time = age - strike.delay;
                float glow = rain * strike.intensity * Envelope(time);
                Vector3 source = strike.path[0];
                glows[i] = new Vector4(source.x, source.y + .20f, glow, 0);
                float alpha = glow * (1 - Mathf.SmoothStep(0, 1, time / .42f));
                strike.bolt.startColor = strike.bolt.endColor = A.Hex(0xf5f6ff, alpha);
                strike.fork.startColor = strike.fork.endColor = A.Hex(0xd7e3ff, .74f * alpha);
            }
            cloudMaterial.SetVectorArray(StrikeLights, glows);
        }

        void SetVisible(bool visible)
        {
            flash.enabled = visible;
            for (int i = 0; i < channels.Length; i++)
                channels[i].bolt.enabled = channels[i].fork.enabled = visible && i < strikeCount;
            foreach (var glow in cloudLights) glow.enabled = visible;
        }
    }
}
