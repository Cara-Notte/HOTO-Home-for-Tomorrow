using UnityEngine;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        const float TitleClockSpeed = 20;
        static readonly Vector2 TitleSize = new Vector2(960, 540);
        Sprite chimneyPuff;
        TitleScene titleBackdrop;
        Sprite[] titleIdleFrames;
        float titleIdleTime;
        internal float TitleHour { get; private set; } = 11;

        sealed class TitleScene
        {
            public RectTransform Root;
            public UnityEngine.UI.Image Sky, Sun, Moon, Clouds, Foreground, Boy;
            public CanvasGroup Stars;
            public UnityEngine.UI.Image[] Smoke;
        }

        TitleScene BuildTitleScene(string name, RectTransform parent)
        {
            if (titleIdleFrames == null)
            {
                titleIdleFrames = new Sprite[HotoCharacterFrames.FrameCount("idle")];
                for (int i = 0; i < titleIdleFrames.Length; i++)
                    titleIdleFrames[i] = HotoCharacterFrames.Frame("boy", "idle", i);
            }

            var art = Rect(name, parent);
            Stretch(art);
            var aspect = art.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            aspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = TitleSize.x / TitleSize.y;
            var scene = new TitleScene { Root = art, Sky = TitleLayer("TitleSky", art, "menu_title_sky") };
            var stars = Rect("TitleStars", art);
            Stretch(stars);
            scene.Stars = stars.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < 26; i++)
            {
                var star = Box("Star" + i, stars, new Color(.94f, .95f, .88f, i % 3 == 0 ? .85f : .62f));
                star.GetComponent<UnityEngine.UI.Image>().sprite = ProceduralArt.Get("Diamond");
                float size = i % 3 == 0 ? 3.5f : 2f;
                PlaceTitleElement(star, new Vector2(22 + (i * 131 % 920), 18 + (i * 29 % 121)), Vector2.one * size);
            }
            scene.Sun = TitleLayer("TitleSun", art, "sky_sun");
            scene.Moon = TitleLayer("TitleMoon", art, "sky_moon");
            scene.Clouds = TitleLayer("TitleClouds", art, "menu_title_clouds");
            scene.Foreground = TitleLayer("TitleForeground", art, "menu_title_foreground");
            if (chimneyPuff == null)
                chimneyPuff = CreateTitlePixelSprite(new[]
                {
                    "    ####    ",
                    "   ######   ",
                    " ########## ",
                    "############",
                    " ########## ",
                    "  #######   ",
                    "    ###     "
                });
            scene.Smoke = new UnityEngine.UI.Image[3];
            for (int i = 0; i < scene.Smoke.Length; i++)
            {
                var puff = Box("ChimneySmoke" + i, art, Color.clear);
                scene.Smoke[i] = puff.GetComponent<UnityEngine.UI.Image>();
                scene.Smoke[i].sprite = chimneyPuff;
            }
            var boy = Rect("TitleBoy", art);
            scene.Boy = boy.gameObject.AddComponent<UnityEngine.UI.Image>();
            scene.Boy.raycastTarget = false;
            if (titleIdleFrames[0] is Sprite first)
            {
                scene.Boy.sprite = first;
                Vector2 foot = new Vector2(717, TitleSize.y - 460);
                // Use the atlas's shoe pivot so every idle frame stays on the same ground pixel.
                Vector2 lower = (foot - first.pivot * .88f) / TitleSize;
                Vector2 upper = (foot + (first.rect.size - first.pivot) * .88f) / TitleSize;
                SetRect(boy, lower, upper, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            }
            PaintTitleScene(scene);
            return scene;
        }

        UnityEngine.UI.Image TitleLayer(string name, RectTransform parent, string key)
        {
            var image = Picture(name, parent, key, 0, 0, TitleSize.x, TitleSize.y);
            Stretch(image.rectTransform);
            image.preserveAspect = false;
            return image;
        }

        static void PlaceTitleElement(RectTransform rect, Vector2 center, Vector2 size)
        {
            center.y = TitleSize.y - center.y;
            SetRect(rect, (center - size * .5f) / TitleSize, (center + size * .5f) / TitleSize,
                Vector2.one * .5f, Vector2.zero, Vector2.zero);
        }

        void AnimateTitleScene()
        {
            if (!mainMenu.gameObject.activeSelf || !titleBackdrop.Root.gameObject.activeSelf || reduceTitleMotion) return;
            float delta = Mathf.Min(Time.unscaledDeltaTime, .2f);
            TitleHour = Mathf.Repeat(TitleHour + delta * game.Config.explorationMinutesPerSecond * TitleClockSpeed / 60, 24);
            titleIdleTime = Mathf.Repeat(titleIdleTime + delta, titleIdleFrames.Length * HotoCharacterFrames.IdleFrameSeconds);
            PaintTitleScene(titleBackdrop);
        }

        void PaintTitleScene(TitleScene scene)
        {
            float hour = TitleHour;
            float night = 1 - Fade(5, 7.8f, hour) + Fade(17.8f, 20.4f, hour);
            float sunset = Mathf.Exp(-Mathf.Pow((hour - 18) / 1.45f, 2));
            Color light = Color.Lerp(Color.white, ProceduralArt.Hex(0xffcd9c), sunset * .75f);
            scene.Sky.color = Color.Lerp(light, ProceduralArt.Hex(0x455378), night);
            scene.Clouds.color = Color.Lerp(light, ProceduralArt.Hex(0x68799f), night);
            scene.Foreground.color = Color.Lerp(light, ProceduralArt.Hex(0x6a7b9d), night);
            scene.Stars.alpha = Fade(.5f, 1, night);

            for (int i = 0; i < scene.Smoke.Length; i++)
            {
                float age = Mathf.Repeat(Time.unscaledTime * .18f + (float)i / scene.Smoke.Length, 1);
                Vector2 position = new Vector2(810 + Mathf.Round(age * age * 34), 164 - Mathf.Round(age * 51));
                float size = 13 + Mathf.Round(age * 19);
                PlaceTitleElement(scene.Smoke[i].rectTransform, position, new Vector2(size, size * .65f));
                var smoke = Color.Lerp(new Color(.90f, .86f, .73f), new Color(.58f, .65f, .72f), night);
                smoke.a = Fade(0, .13f, age) * (1 - Fade(.28f, 1, age)) * .63f;
                scene.Smoke[i].color = smoke;
            }

            bool daylight = hour >= 6 && hour < 19;
            float sunPhase = Mathf.InverseLerp(6, 19, hour);
            float moonPhase = Mathf.Clamp01(Mathf.Repeat(hour - 19, 24) / 11);
            PaintTitleDisc(scene.Sun, sunPhase, 54, daylight ? Fade(6, 7, hour) * (1 - Fade(18, 19, hour)) : 0);
            PaintTitleDisc(scene.Moon, moonPhase, 44, daylight ? 0 : Fade(0, .10f, moonPhase) * (1 - Fade(.86f, 1, moonPhase)));
            int frame = Mathf.FloorToInt(titleIdleTime / HotoCharacterFrames.IdleFrameSeconds) % titleIdleFrames.Length;
            scene.Boy.sprite = titleIdleFrames[frame];
            scene.Boy.color = scene.Foreground.color;
        }

        static Sprite CreateTitlePixelSprite(string[] rows)
        {
            int width = rows[0].Length;
            var texture = new Texture2D(width, rows.Length, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[width * rows.Length];
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < width; x++)
                if (rows[y][x] == '#') pixels[x + (rows.Length - 1 - y) * width] = Color.white;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, rows.Length), Vector2.one * .5f);
        }

        static float Fade(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        static void PaintTitleDisc(UnityEngine.UI.Image disc, float phase, float size, float alpha)
        {
            disc.enabled = alpha > 0;
            if (!disc.enabled) return;
            PlaceTitleElement(disc.rectTransform, new Vector2(Mathf.Lerp(502, 920, phase), 99 - Mathf.Sin(Mathf.PI * phase) * 51), Vector2.one * size);
            disc.color = new Color(1, 1, 1, alpha);
        }
    }
}
