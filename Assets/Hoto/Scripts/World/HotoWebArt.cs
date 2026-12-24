#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Hoto
{
    // Owns background work. Starting or resuming a campaign stops the controller's own
    // coroutines, which must not interrupt sounds or scenery that are still arriving.
    internal sealed class HotoWebStream : MonoBehaviour { }

    // The page downloads and decodes the original pictures off the main thread. Unity
    // receives real textures at their final size straight away, and the page fills them.
    internal static class HotoWebArt
    {
        static readonly Dictionary<string,(int width,int height,bool mips)> sizes = new();
        static readonly Dictionary<string,Sprite[]> sheets = new();
        static readonly Dictionary<string,Texture2D> loaded = new();
        static readonly Dictionary<string,AssetBundle> parts = new();

        static HotoWebArt()
        {
            var index = Resources.Load<TextAsset>("SaverArtwork");
            if (index == null) throw new InvalidDataException("Artwork index");
            using var input = new BinaryReader(new MemoryStream(index.bytes, false));
            for (int i = input.ReadInt32(); i > 0; i--)
                sizes.Add(input.ReadString(), (input.ReadInt32(), input.ReadInt32(), input.ReadBoolean()));
            for (int i = input.ReadInt32(); i > 0; i--)
            {
                string key = input.ReadString();
                var texture = Texture(key);
                var sprites = new Sprite[input.ReadInt32()];
                for (int s = 0; s < sprites.Length; s++)
                {
                    string name = input.ReadString();
                    var rect = new Rect(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    var pivot = new Vector2(input.ReadSingle(),input.ReadSingle());
                    sprites[s] = Sprite.Create(texture,rect,pivot,input.ReadSingle(),0,SpriteMeshType.FullRect);
                    sprites[s].name = name;
                }
                sheets.Add(key, sprites);
            }
            Resources.UnloadAsset(index);
        }

        public static Texture2D Texture(string key)
        {
            if (loaded.TryGetValue(key,out var texture)) return texture;
            if (!sizes.TryGetValue(key,out var size)) return Resources.Load<Texture2D>(key);
            int id = SaverBridge.HotoTexture(key, size.width, size.height, size.mips ? 1 : 0);
            texture = Texture2D.CreateExternalTexture(size.width, size.height, TextureFormat.RGBA32, size.mips, false, (IntPtr)id);
            texture.name = key;
            texture.filterMode = size.mips ? FilterMode.Trilinear : FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            return loaded[key] = texture;
        }
        public static Sprite[] Sheet(string key) => sheets[key];

        internal static AssetBundle Part(string name) => parts[name];
        internal static IEnumerator LoadPart(string name)
        {
            int length;
            while ((length = SaverBridge.HotoPartSize(name)) <= 0) yield return null;
            var bytes = new byte[length];
            SaverBridge.HotoPartCopy(name, bytes);
            var request = AssetBundle.LoadFromMemoryAsync(bytes);
            yield return request;
            if (!request.assetBundle) throw new InvalidDataException(name);
            parts[name] = request.assetBundle;
        }
    }
}
#endif
