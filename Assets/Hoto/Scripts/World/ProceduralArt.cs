using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    /// <summary>Cached neutral sprites. Replace an entity's Visual child without changing its identity or collision.</summary>
    internal static class ProceduralArt
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static Material material;

        // Original authored pixel illustrations; physics and interaction roots stay separate.
        public static Sprite Art(string key)
        {
            string cacheKey = "Coastal/" + key;
            if (Sprites.TryGetValue(cacheKey, out Sprite cached) && cached != null) return cached;
#if UNITY_WEBGL && !UNITY_EDITOR
            Texture2D texture = HotoWebArt.Texture(cacheKey);
#else
            Texture2D texture = Resources.Load<Texture2D>(cacheKey);
#endif
            if (texture == null) { Debug.LogError("Missing HOTO coastal artwork: " + key); return Get("Square"); }
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), texture.width,
                0, SpriteMeshType.FullRect);
            sprite.name = "HOTO_Coastal_" + key;
            Sprites[cacheKey] = sprite;
            return sprite;
        }

        // The clock keeps its original mip chain and filtering.
        internal static Sprite Dial(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Sprites.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Texture2D texture = HotoWebArt.Texture(key);
            return Sprites[key] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect);
#else
            return Resources.Load<Sprite>(key);
#endif
        }

        public static SpriteRenderer Illustration(string name, Transform parent, Vector2 position, Vector2 size, string key, int order = 0)
        {
            SpriteRenderer renderer = Shape(name, parent, position, size, 0xffffff, order);
            Paint(renderer, key, size);
            return renderer;
        }

        public static void Paint(SpriteRenderer renderer, string key, Vector2 size)
        {
            renderer.sprite = Art(key);
            Vector3 bounds = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1);
            renderer.color = Color.white;
        }

        public static Color Hex(uint rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        }

        // Legacy TextMesh's font shader does not apply the SpriteRenderer vertex-color conversion.
        // Supply linear vertex colors in a linear project so the authored ink stays dark and readable.
        public static Color TextColor(uint rgb)
        {
            Color color = Hex(rgb);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }

        public static Sprite Get(string shape)
        {
            if (Sprites.TryGetValue(shape, out Sprite found) && found != null) return found;
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "HOTO_Procedural_" + shape;
            texture.filterMode = shape is "RainBead" or "WoodChip" ? FilterMode.Point : FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = ((x + .5f) / size - .5f) * 2f;
                float py = ((y + .5f) / size - .5f) * 2f;
                if (shape == "WoodChip")
                {
                    // Eight coarse pixels across, with a cut tip, pale grain and dark bark.
                    int u = x / 8, v = y / 16;
                    bool cut = (u < 2 && v == 3) || (u > 5 && v == 0) || (u == 7 && v == 1);
                    pixels[y * size + x] = cut ? Color.clear : v == 0 || u == 0 ? Hex(0x864c28) :
                        v == 3 || (v == 2 && u > 3) ? Color.white : Hex(0xe6ad68);
                    continue;
                }
                float alpha = 1f;
                if (shape == "Circle") alpha = Mathf.Clamp01((1f - Mathf.Sqrt(px * px + py * py)) * size / 2f);
                else if (shape == "ContactShadow")
                    alpha = 1f - Mathf.SmoothStep(0, 1, Mathf.Sqrt(px * px + py * py));
                else if (shape == "Ring")
                {
                    float radius = Mathf.Sqrt(px * px + py * py);
                    alpha = Mathf.Clamp01((1f - radius) * size / 2f) * Mathf.Clamp01((radius - .78f) * size / 2f);
                }
                else if (shape == "Triangle") alpha = (py <= 1f && py >= -1f && Mathf.Abs(px) <= (1f - py) / 2f) ? 1f : 0f;
                else if (shape == "Diamond") alpha = Mathf.Clamp01((1f - Mathf.Abs(px) - Mathf.Abs(py)) * size / 2f);
                else if (shape == "RainBead")
                    alpha = Mathf.Clamp01((1.14f - Mathf.Abs(px) - Mathf.Abs(py)) * 2.5f);
                else if (shape == "WindowRay" || shape == "CottageRay")
                {
                    float travel = (1 - py) * .5f;
                    float width = Mathf.Lerp(.51f, .99f, travel);
                    float across = px / width;
                    float panes = Mathf.Lerp(.50f, 1, Mathf.SmoothStep(0, 1, Mathf.Abs(across) * 7));
                    // Ease in from the cottage glass and out again at the floor.
                    float intensity = shape == "CottageRay"
                        ? .74f * Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(py))
                        : Mathf.SmoothStep(0, 1, travel * 9) * (1 - Mathf.SmoothStep(0, 1, travel));
                    alpha = panes * Mathf.SmoothStep(0, 1, (1 - Mathf.Abs(across)) * 2.6f) * intensity;
                }
                else if (shape == "Round")
                {
                    Vector2 q = new Vector2(Mathf.Abs(px), Mathf.Abs(py)) - new Vector2(.72f, .72f);
                    float signed = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - .28f;
                    alpha = Mathf.Clamp01(-signed * size / 2f);
                }
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
            sprite.name = texture.name;
            Sprites[shape] = sprite;
            return sprite;
        }

        public static SpriteRenderer Shape(string name, Transform parent, Vector2 position, Vector2 scale, uint color,
            int order = 0, string shape = "Square", float alpha = 1f, float angle = 0f)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.transform.localRotation = Quaternion.Euler(0, 0, angle);
            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = Get(shape);
            renderer.color = Hex(color, alpha);
            renderer.sortingOrder = order;
            if (material == null)
            {
#if UNITY_EDITOR
                // The legacy sprite shader can draw runtime sprites as white in the URP Game view.
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Sprites/Default");
#else
                Shader shader = Shader.Find("Sprites/Default");
#endif
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader != null) material = new Material(shader) { name = "HOTO_UnlitSprites" };
            }
            if (material != null) renderer.sharedMaterial = material;
            return renderer;
        }

        public static Transform Root(string name, Transform parent, Vector2 position)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            return obj.transform;
        }

        public static TextMesh Label(string text, Transform parent, Vector2 position, float size = .17f,
            uint color = 0x2d454a, int order = 250)
        {
            Transform obj = Root("Label_" + text.Replace('\n', '_'), parent, position);
            TextMesh label = obj.gameObject.AddComponent<TextMesh>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 40;
            // At the 5.4-unit camera this gives ~19px ordinary labels and <=34px headings at 720p.
            label.characterSize = Mathf.Clamp(size * .5f, .055f, .135f);
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = TextColor(color);
            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = label.font.material;
            renderer.sortingOrder = order;
            return label;
        }
    }
}
