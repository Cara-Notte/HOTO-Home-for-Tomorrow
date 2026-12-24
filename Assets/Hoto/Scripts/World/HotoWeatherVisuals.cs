using UnityEngine;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    internal sealed class HotoWeatherVisuals
    {
        internal const float TransitionSeconds = 2.4f;
        internal static readonly Vector2 OutdoorLightSource = new Vector2(-108, 76);
        static readonly int LightColor = Shader.PropertyToID("_LightColor");
        static readonly int Strength = Shader.PropertyToID("_Strength");
        readonly SpriteRenderer light;
        readonly SpriteRenderer[] windowRays;
        readonly Material lightMaterial;
        readonly HotoWind wind;
        readonly HotoRain rain;
        readonly HotoLightning lightning;
        readonly HotoWeatherAudio audio;
        GameState campaign;
        Weather target;
        Vector3 weights, from, to;
        float elapsed, clock;

        public float RainStrength => weights.z;
        // Place the shaft above the indoor sorting groups but below the world tint.
        internal const float CottageRayAngle = 27;
        internal static readonly Vector2 CottageRaySize = new(1.9f, 4.65f);
        internal static readonly Vector2 CottageRayCenter = new Vector2(-1.08f, 3.10f) +
            (Vector2)(Quaternion.Euler(0, 0, CottageRayAngle) * Vector3.down) * (CottageRaySize.y * .5f);

        public HotoWeatherVisuals(Transform outdoor, Transform cottage, Transform bank, (SpriteRenderer west, SpriteRenderer east) clouds)
        {
            light = A.Shape("Clear sky light", outdoor, Vector2.zero, Vector2.one, 0xffffff, 910);
            wind = new HotoWind(outdoor, light.sharedMaterial);
            rain = new HotoRain(outdoor);
            audio = new HotoWeatherAudio(outdoor.parent);
            lightning = new HotoLightning(outdoor, clouds, light.sharedMaterial);
            lightMaterial = new Material(Resources.Load<Shader>("WeatherLight"));
            lightMaterial.SetVector("_OutdoorLightSource", (Vector4)OutdoorLightSource);
            light.sharedMaterial = lightMaterial;
            // Window centres in the two 768 x 448 room illustrations, registered at 50 pixels per unit.
            windowRays = new[]
            {
                A.Shape("Weather window ray", cottage, CottageRayCenter, CottageRaySize,
                    0xffffff, 895, "CottageRay", angle: CottageRayAngle),
                WindowRay(bank, new Vector2(-4.02f, 3.24f)),
                WindowRay(bank, new Vector2(4.04f, 3.24f))
            };
        }

        static SpriteRenderer WindowRay(Transform room, Vector2 pane)
        {
            Vector2 direction = Quaternion.Euler(0, 0, CottageRayAngle) * Vector3.down;
            return A.Shape("Weather window ray", room, pane + direction * (CottageRaySize.y * .5f),
                CottageRaySize, 0xffffff, 895, "CottageRay", angle: CottageRayAngle);
        }

        internal void LoadClips(System.Func<string, AudioClip> load) => audio.LoadClips(load);

        public void Dispose()
        {
            Object.Destroy(lightMaterial);
            lightning.Dispose();
        }

        public void Advance(GameState state, float delta)
        {
            if (campaign != state || target != state.CurrentWeather)
            {
                target = state.CurrentWeather;
                to = target == Weather.Sunny ? Vector3.right : target == Weather.Windy ? Vector3.up : Vector3.forward;
                // A new/loaded campaign opens on its saved weather. A retargeted fade starts at the visible mix.
                from = campaign == state ? weights : to;
                if (campaign != state) clock = 0;
                campaign = state;
                elapsed = 0;
            }
            clock += delta;
            elapsed = Mathf.Min(elapsed + delta, TransitionSeconds);
            weights = Vector3.LerpUnclamped(from, to, Mathf.SmoothStep(0, 1, elapsed / TransitionSeconds));
        }

        public void Render(GameController game, Camera camera, bool indoors, float daylight, float delta)
        {
            Vector2 center = camera.transform.position;
            Vector2 size = new Vector2(camera.aspect, 1) * (2 * camera.orthographicSize);
            Color tint = Color.Lerp(A.Hex(0xadceff), A.Hex(0xffdd99), daylight);
            light.enabled = !indoors && weights.x > 0;
            if (light.enabled)
            {
                light.transform.position = center;
                light.transform.localScale = new Vector3(size.x * 1.01f, size.y * 1.01f, 1);
                lightMaterial.SetFloat(Strength, weights.x * Mathf.Lerp(.34f, .48f, daylight));
                lightMaterial.SetColor(LightColor, tint);
            }
            tint.a = weights.x * Mathf.Lerp(.21f, .43f, daylight);
            foreach (var ray in windowRays)
            {
                ray.enabled = indoors && weights.x > 0;
                ray.color = tint;
            }
            float outdoorRain = indoors ? 0 : weights.z;
            rain.Render(center, size, delta, outdoorRain);
            lightning.Render(center, size, delta, outdoorRain, target == Weather.Rainy);
            audio.Render(game, weights, lightning.StrikeNumber, indoors, delta);
            if (!indoors) wind.Render(center, size, clock, weights.y);
        }

        internal static Vector2 WrapAroundView(Vector2 position, Vector2 center, Vector2 size)
        {
            Vector2 origin = center - size * .5f;
            return origin + new Vector2(Mathf.Repeat(position.x - origin.x, size.x), Mathf.Repeat(position.y - origin.y, size.y));
        }
    }
}
