using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    internal enum WildlifeSpecies { Deer, Rabbit, Squirrel, Chicken, Crab, Cat, Pigeon, Owl, Firefly }
    internal enum WildlifePose { Idle, Moving, Sleeping, Alert }

    internal static class HotoWildlifeArt
    {
        public const int FrameCount = 4;
        private const float PixelsPerUnit = 48f;
        private static readonly Dictionary<WildlifeSpecies, Sprite[,]> Atlases = new Dictionary<WildlifeSpecies, Sprite[,]>();

        public static Sprite Frame(WildlifeSpecies species, WildlifePose pose, int frame)
        {
            if (!Atlases.TryGetValue(species, out Sprite[,] sprites) || sprites[0, 0] == null)
            {
                sprites = CreateAtlas(species);
                Atlases[species] = sprites;
            }
            return sprites[(int)pose, frame & (FrameCount - 1)];
        }

        private delegate void DrawFrame(Pixels pixels, WildlifePose pose, int frame);

        private static Sprite[,] CreateAtlas(WildlifeSpecies species)
        {
            switch (species)
            {
                case WildlifeSpecies.Deer: return CreateAtlas(species, 58, 57, 1, Deer);
                case WildlifeSpecies.Rabbit: return CreateAtlas(species, 30, 32, 1, Rabbit);
                case WildlifeSpecies.Squirrel: return CreateAtlas(species, 32, 32, 1, Squirrel);
                case WildlifeSpecies.Chicken: return CreateAtlas(species, 36, 39, 1, Chicken);
                case WildlifeSpecies.Crab: return CreateAtlas(species, 38, 25, 1, Crab);
                case WildlifeSpecies.Cat: return CreateAtlas(species, 42, 32, 1, Cat);
                case WildlifeSpecies.Pigeon: return CreateAtlas(species, 46, 40, 1, Pigeon);
                case WildlifeSpecies.Owl: return CreateAtlas(species, 56, 49, 1, Owl);
                default: return CreateAtlas(species, 17, 15, 7.5f, Firefly);
            }
        }

        private static Sprite[,] CreateAtlas(WildlifeSpecies species, int width, int height, float pivotY, DrawFrame draw)
        {
            const int poseCount = (int)WildlifePose.Alert + 1;
            int atlasWidth = width * FrameCount;
            int atlasHeight = height * poseCount;
            Color32[] colors = new Color32[atlasWidth * atlasHeight];
            Sprite[,] sprites = new Sprite[poseCount, FrameCount];
            var texture = new Texture2D(atlasWidth, atlasHeight, TextureFormat.RGBA32, false)
            {
                name = "Wildlife " + species,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int pose = 0; pose < poseCount; pose++)
            for (int frame = 0; frame < FrameCount; frame++)
                draw(new Pixels(colors, atlasWidth, width, height, frame, pose), (WildlifePose)pose, frame);

            texture.SetPixels32(colors);
            texture.Apply(false, true);
            for (int pose = 0; pose < poseCount; pose++)
            for (int frame = 0; frame < FrameCount; frame++)
            {
                var rect = new Rect(frame * width, pose * height, width, height);
                Sprite sprite = Sprite.Create(texture, rect, new Vector2(.5f, pivotY / height), PixelsPerUnit, 0, SpriteMeshType.FullRect);
                sprite.name = $"Wildlife {species} {(WildlifePose)pose} {frame + 1}";
                sprites[pose, frame] = sprite;
            }
            return sprites;
        }

        private static readonly int[] Stride = { -5, 0, 5, 0 };
        private static readonly int[] Lift = { 0, 1, 2, 1 };

        private static void Deer(Pixels p, WildlifePose pose, int frame)
        {
            const uint ink = 0x4b3b33, deep = 0x74513d, umber = 0x946144, russet = 0xb77c52;
            const uint warm = 0xcd925f, lit = 0xdca870, buff = 0xe1bc8d, ivory = 0xf0dbaf;
            bool resting = pose == WildlifePose.Sleeping;
            bool walking = pose == WildlifePose.Moving;
            int back = resting ? 13 + Lift[frame] / 2 : 30 + (walking ? frame % 2 : 0);
            int headX = resting ? 43 : 43 + (walking && frame % 2 == 0 ? 1 : 0);
            int headY = resting ? 12 : pose == WildlifePose.Alert ? 42 : 38 + (walking ? frame % 2 : -Lift[frame]);

            if (resting)
            {
                p.Poly(ink, 10, 8, 14, 4, 10, 1, 22, 1, 26, 4, 31, 3, 36, 1, 45, 1, 46, 4, 38, 7, 23, 10);
                p.Poly(umber, 13, 8, 15, 5, 13, 3, 21, 3, 26, 6, 32, 5, 37, 3, 44, 3, 37, 7, 23, 9);
                p.Line(deep, 24, 3, 32, 3);
            }
            else
            {
                int rear = walking ? Stride[frame] : 0;
                int front = walking ? Stride[(frame + 1) % FrameCount] : 0;
                DeerLeg(p, 19, back - 2, 15 + rear, 17, 16 - rear, walking && rear > 0 ? 5 : 3, deep, umber, ink);
                DeerLeg(p, 37, back - 2, 38 + front / 3, 15, 38 + front, walking && front < 0 ? 6 : 4, deep, umber, ink);
                DeerLeg(p, 13, back - 2, 11 - rear, 15, 16 + rear, walking && rear < 0 ? 4 : 1, umber, warm, ink);
                DeerLeg(p, 34, back, 33 - front / 3, 15, 34 - front, walking && front > 0 ? 5 : 1, umber, warm, ink);
            }

            p.Poly(ink, 12, back - 2, 5, back - 3, 2, back + 1, 4, back + 4, 9, back + 3, 13, back + 1);
            p.Poly(ivory, 10, back - 1, 5, back - 1, 4, back + 1, 5, back + 3, 10, back + 1);
            p.Line(deep, 6, back + 2, 11, back + 1);
            int chest = resting ? back - 8 : back - 11;
            p.Poly(ink, 7, back - 4, 8, back + 1, 13, back + 4, 18, back + 4,
                25, back + 2, 32, back + 4, headX - 6, headY + 4, headX + 1, headY + 3,
                headX + 2, headY - 3, 39, chest + 4, 34, chest, 28, chest + 1, 19, back - 6, 12, back - 7);
            p.Poly(russet, 9, back - 3, 10, back + 1, 14, back + 3, 18, back + 3,
                25, back + 1, 33, back + 3, headX - 5, headY + 3, headX + 1, headY + 1,
                headX, headY - 3, 38, chest + 4, 34, chest + 1, 29, chest + 2, 20, back - 5, 12, back - 6);
            p.Poly(umber, 9, back - 4, 15, back - 3, 22, back - 3, 31, chest + 4, 38, chest + 5,
                35, chest + 1, 29, chest + 2, 20, back - 5, 12, back - 6);
            p.Poly(warm, 10, back, 14, back + 3, 18, back + 3, 25, back + 1, 31, back + 3,
                33, back + 1, 27, back - 1, 18, back, 13, back - 2);
            p.Line(lit, 12, back + 2, 17, back + 2);
            p.Line(buff, 27, chest + 4, 33, chest + 3);
            p.Line(ivory, 33, chest + 3, 37, chest + 4);
            if (!resting) p.Poly(buff, 35, chest + 2, 40, headY - 6, headX, headY - 1, headX + 1, headY - 3,
                38, chest + 4, 36, chest + 2);
            p.Line(ivory, 15, back, 16, back);
            p.Dot(buff, 19, back + 1);
            p.Line(ivory, 23, back - 1, 24, back - 1);
            p.Dot(ivory, 27, back);
            p.Dot(buff, 13, back - 2);
            p.Dot(buff, 19, back - 3);
            p.Dot(ivory, 23, back - 3);
            p.Dot(buff, 29, back - 2);
            p.Line(warm, 34, back, 37, back + 4);

            int earTilt = resting ? 5 : frame == 1 ? 2 : 0;
            p.Poly(ink, headX - 1, headY + 2, headX - 3 - earTilt, headY + 9 - earTilt,
                headX - 1 - earTilt, headY + 12 - earTilt, headX + 4 - earTilt, headY + 8, headX + 4, headY + 3);
            p.Poly(umber, headX, headY + 3, headX - 1 - earTilt, headY + 10 - earTilt,
                headX + 3 - earTilt, headY + 7, headX + 3, headY + 4);
            p.Poly(ink, headX - 3, headY + 2, headX - 9 - earTilt, headY + 7 - earTilt,
                headX - 9 - earTilt, headY + 11 - earTilt, headX - 5 - earTilt, headY + 11 - earTilt,
                headX + 2, headY + 5, headX + 2, headY + 3);
            p.Poly(warm, headX - 3, headY + 4, headX - 8 - earTilt, headY + 8 - earTilt,
                headX - 8 - earTilt, headY + 10 - earTilt, headX - 5 - earTilt, headY + 10 - earTilt, headX, headY + 5);
            p.Line(0xb47b6b, headX - 6 - earTilt, headY + 8 - earTilt, headX - 1, headY + 5);
            p.Poly(ink, headX - 6, headY - 2, headX - 5, headY + 3, headX - 1, headY + 6,
                headX + 4, headY + 5, headX + 6, headY + 1, headX + 11, headY - 2, headX + 12, headY - 5,
                headX + 7, headY - 7, headX + 1, headY - 6, headX - 3, headY - 5);
            p.Poly(umber, headX - 4, headY - 2, headX - 4, headY + 2, headX - 1, headY + 5,
                headX + 3, headY + 4, headX + 6, headY, headX + 10, headY - 3,
                headX + 10, headY - 5, headX + 7, headY - 6, headX + 1, headY - 5);
            p.Poly(warm, headX - 1, headY + 4, headX + 3, headY + 3, headX + 5, headY,
                headX + 8, headY - 2, headX + 6, headY - 3, headX + 1, headY - 1, headX - 1, headY);
            p.Poly(ivory, headX + 1, headY - 2, headX + 6, headY - 3, headX + 10, headY - 3,
                headX + 10, headY - 5, headX + 7, headY - 6, headX + 2, headY - 5);
            p.Line(ink, headX + 9, headY - 3, headX + 11, headY - 4);
            p.Dot(deep, headX + 7, headY - 5);
            bool shut = resting || (pose == WildlifePose.Idle && frame == 3);
            p.Line(ink, headX + 1, headY, headX + 3, headY + (shut ? 0 : 1));
            if (!shut) p.Dot(ivory, headX + 2, headY + 1);
        }

        private static void DeerLeg(Pixels p, int joint, int top, int knee, int kneeY, int hoof, int sole,
            uint shade, uint light, uint ink)
        {
            p.Poly(ink, joint - 4, top, joint + 4, top, knee + 2, kneeY + 2, knee + 1, kneeY - 1,
                hoof + 1, sole + 3, hoof + 3, sole + 2, hoof + 3, sole, hoof - 2, sole, knee - 2, kneeY - 2, knee - 3, kneeY + 1);
            p.Poly(shade, joint - 3, top, joint + 3, top, knee + 1, kneeY + 1, knee, kneeY - 1,
                hoof, sole + 2, hoof - 1, sole + 2, knee - 1, kneeY - 2, knee - 2, kneeY + 2);
            p.Line(light, joint + 1, top - 1, knee, kneeY + 2);
            p.Line(shade, knee - 1, kneeY, hoof, sole + 2);
            p.Line(ink, hoof - 1, sole, hoof + 2, sole);
            p.Dot(shade, hoof + 1, sole + 1);
        }

        private static void Rabbit(Pixels p, WildlifePose pose, int frame)
        {
            const uint ink = 0x534536, dark = 0x766048, earth = 0x987a57, warm = 0xb7996f;
            const uint fleck = 0xd1ad81, cream = 0xe8d3ac, nose = 0x72554f, ear = 0xaf8070;
            bool sleep = pose == WildlifePose.Sleeping;
            bool hopping = pose == WildlifePose.Moving;
            int hop = hopping ? Lift[frame] * 2 : 0;
            int back = 10 + hop - (sleep ? 2 - Lift[frame] / 2 : 0);
            int head = (sleep ? 9 : pose == WildlifePose.Alert ? 16 : 13) + hop;
            int muzzle = hopping && frame == 2 ? 26 : 25;
            int earLean = sleep ? -8 : hopping ? -3 - Lift[frame] : frame == 1 ? -1 : 0;

            p.Poly(ink, 8, back - 5, 4, back - 5, 1, back - 2, 2, back + 1, 6, back + 2, 9, back - 1);
            p.Poly(cream, 6, back - 4, 3, back - 3, 2, back - 1, 4, back + 1, 7, back - 1);
            p.Dot(fleck, 4, back - 3);
            if (hopping)
            {
                int heel = 8 + Stride[frame] / 2;
                int frontFoot = 21 + Stride[(frame + 1) % FrameCount] / 2;
                p.Line(dark, 11, back - 3, heel - 3, hop + 2, 1);
                p.Line(ink, heel - 4, hop + 1, heel + 1, hop + 1);
                p.Line(dark, 19, back - 3, frontFoot - 2, hop + 2);
                p.Line(ink, frontFoot - 3, hop + 1, frontFoot + 1, hop + 1);
            }
            p.Poly(ink, 4, back - 3, 5, back + 2, 8, back + 5, 12, back + 6, 17, back + 3, 19, head + 1,
                23, head - 2, 25, back - 3, 22, back - 6, 18, back - 7, 11, back - 8, 7, back - 7);
            p.Poly(earth, 5, back - 3, 6, back + 2, 9, back + 4, 12, back + 5, 17, back + 2, 19, head,
                23, head - 3, 24, back - 3, 21, back - 6, 11, back - 7, 7, back - 6);
            p.Poly(warm, 6, back, 7, back + 3, 10, back + 4, 13, back + 4, 18, back + 1, 16, back - 2,
                11, back - 1, 7, back - 2);
            p.Oval(dark, 11, back - 3, 5, 4);
            p.Oval(earth, 11, back - 2, 4, 3);
            p.Line(warm, 8, back - 3, 11, back);
            p.Line(fleck, 9, back + 3, 12, back + 3);
            p.Dot(fleck, 11, back + 1);
            p.Dot(warm, 15, back + 1);
            p.Poly(cream, 14, back - 5, 18, back - 4, 20, back - 1, 22, head - 3, 23, back - 3,
                21, back - 5, 18, back - 6);
            int foot = hopping ? 16 + Stride[frame] / 2 : 14;
            int footY = hopping ? hop + 1 : 1;
            p.Poly(ink, 10, back - 5, 14, back - 5, foot + 4, footY + 2, foot + 3, footY, foot - 3, footY);
            p.Line(warm, foot - 2, footY + 1, foot + 2, footY + 1);
            if (!sleep)
            {
                int fore = hopping ? 21 - Stride[frame] / 2 : 21;
                p.Line(dark, 21, back - 4, fore, footY + 1, 1);
                p.Line(cream, fore, footY, fore + 2, footY);
            }

            p.Poly(ink, 20, head + 1, 20 + earLean, head + 10, 22 + earLean, head + 12, 25 + earLean, head + 10,
                26 + earLean, head + 7, 23, head + 1);
            p.Poly(dark, 21, head + 2, 21 + earLean, head + 10, 23 + earLean, head + 10, 25 + earLean, head + 7, 22, head + 2);
            p.Poly(ink, 17, head - 1, 14 + earLean, head + 9, 15 + earLean, head + 13,
                18 + earLean, head + 13, 21 + earLean, head + 10, 22, head);
            p.Poly(earth, 18, head + 1, 15 + earLean, head + 9, 16 + earLean, head + 12,
                18 + earLean, head + 12, 20 + earLean, head + 10, 21, head + 1);
            p.Line(ear, 19, head + 1, 17 + earLean, head + 10, 1);
            p.Line(fleck, 16 + earLean, head + 8, 16 + earLean, head + 11);
            p.Poly(ink, 15, head - 3, 15, head + 1, 18, head + 4, 22, head + 4, 25, head + 1,
                muzzle + 3, head - 2, muzzle + 2, head - 5, 23, head - 7, 19, head - 6);
            p.Poly(warm, 16, head - 3, 16, head + 1, 19, head + 3, 22, head + 3, 24, head + 1,
                muzzle + 2, head - 2, muzzle + 1, head - 5, 23, head - 6, 19, head - 5);
            p.Poly(cream, 20, head - 4, 24, head - 3, muzzle + 2, head - 2, muzzle + 1, head - 5, 23, head - 6, 20, head - 5);
            p.Dot(nose, muzzle + 2, head - 2);
            p.Dot(nose, muzzle, head - 4);
            if (sleep || (!hopping && frame == 3)) p.Line(ink, 21, head - 1, 23, head - 1);
            else
            {
                p.Oval(ink, 22, head, 1, 1);
                p.Dot(cream, 22, head + 1);
            }
        }

        private static void Squirrel(Pixels p, WildlifePose pose, int frame)
        {
            const uint ink = 0x4f3c32, deep = 0x77503b, sienna = 0x9a5d3b, rust = 0xb87749;
            const uint warm = 0xcc9157, lit = 0xe0ab70, buff = 0xeac99c, cream = 0xf2dbb4;
            bool sleeping = pose == WildlifePose.Sleeping;
            bool bounding = pose == WildlifePose.Moving;
            int lift = bounding ? Lift[frame] : 0;
            int tip = sleeping ? 16 + Lift[frame] / 2 : (bounding ? 23 : 28) + (frame == 1 ? -1 : 0);
            int head = (sleeping ? 10 : bounding ? 12 : pose == WildlifePose.Alert ? 18 : 16) + lift;

            p.Poly(ink, 16, 3 + lift, 9, 5 + lift, 5, 10, 2, tip - 10, 1, tip - 5,
                3, tip - 3, 4, tip + 1, 8, tip + 2, 13, tip, 16, tip - 3, 16, tip - 7,
                13, tip - 10, 11, 11, 14, 8 + lift, 18, 8 + lift);
            p.Poly(sienna, 15, 4 + lift, 10, 6 + lift, 6, 11, 3, tip - 9, 2, tip - 5,
                4, tip - 4, 5, tip, 8, tip + 1, 12, tip - 1, 15, tip - 4, 15, tip - 6,
                12, tip - 10, 10, 10, 13, 7 + lift, 17, 7 + lift);
            p.Poly(rust, 7, 12, 4, tip - 8, 4, tip - 4, 5, tip - 1, 8, tip + 1,
                11, tip - 1, 13, tip - 4, 12, tip - 7, 8, tip - 8, 8, 13);
            p.Poly(warm, 5, tip - 5, 6, tip - 1, 8, tip, 11, tip - 2, 11, tip - 5,
                9, tip - 6, 7, tip - 5, 7, tip - 8);
            p.Line(lit, 6, tip - 2, 8, tip - 1);
            p.Line(warm, 9, tip - 3, 11, tip - 4);
            p.Line(deep, 11, tip - 7, 10, tip - 9);
            p.Line(deep, 8, tip - 10, 8, 11);
            p.Line(rust, 8, 10, 11, 7 + lift);

            if (bounding)
            {
                p.Line(ink, 14, 7 + lift, 8 + frame, 1 + lift, 1);
                p.Line(sienna, 14, 7 + lift, 8 + frame, 2 + lift);
                p.Line(deep, 24, 7 + lift, 29 - frame, 1 + lift, 1);
            }
            p.Poly(ink, 10, 5 + lift, 10, 9 + lift, 13, 13 + lift, 17, head - 3,
                21, head, 25, head - 4, 25, 7 + lift, 23, 3 + lift, 18, 1 + lift, 14, 2 + lift);
            p.Poly(rust, 11, 5 + lift, 11, 9 + lift, 14, 12 + lift, 17, head - 4,
                21, head - 1, 24, head - 4, 24, 7 + lift, 22, 4 + lift, 18, 2 + lift, 14, 3 + lift);
            p.Poly(buff, 17, 5 + lift, 20, 9 + lift, 20, head - 3, 22, head - 3, 24, head - 5,
                23, 6 + lift, 21, 4 + lift, 17, 3 + lift);
            p.Line(cream, 22, head - 4, 22, 6 + lift);
            p.Oval(sienna, 15, 7 + lift, 4, 4);
            p.Oval(warm, 15, 8 + lift, 3, 3);
            p.Line(lit, 13, 9 + lift, 16, 10 + lift);
            p.Line(ink, 15, 1 + lift, 21, 1 + lift);
            p.Line(rust, 16, 2 + lift, 21, 2 + lift);
            if (!sleeping)
            {
                int handY = bounding ? 3 + lift : 9 + (frame % 2);
                int handX = bounding ? 25 + Stride[frame] / 3 : 27;
                p.Line(deep, 21, 10 + lift, handX, handY, 1);
                p.Line(warm, 21, 10 + lift, handX - 1, handY + 1);
                p.Dot(ink, handX, handY);
                if (pose == WildlifePose.Idle) p.Oval(0x70543f, 27, handY + 1, 1, 1);
            }

            int earTilt = sleeping ? 4 : bounding ? 2 : 0;
            p.Poly(ink, 18, head + 1, 16 - earTilt, head + 7, 18 - earTilt, head + 11, 20 - earTilt, head + 10,
                22, head + 5, 25, head + 6, 28, head + 3, 31, head, 28, head - 4, 23, head - 5, 18, head - 3);
            p.Poly(rust, 19, head + 1, 17 - earTilt, head + 7, 18 - earTilt, head + 9, 20 - earTilt, head + 8,
                22, head + 4, 25, head + 5, 27, head + 2, 30, head, 27, head - 3, 23, head - 4, 19, head - 2);
            p.Line(0xb37965, 19 - earTilt, head + 7, 20, head + 2);
            p.Poly(warm, 21, head + 3, 25, head + 4, 28, head + 1, 25, head - 1, 21, head);
            p.Poly(cream, 23, head - 2, 27, head - 1, 29, head, 28, head - 2, 26, head - 3, 23, head - 3);
            p.Dot(ink, 30, head);
            if (sleeping || (pose == WildlifePose.Idle && frame == 3)) p.Line(ink, 24, head, 26, head);
            else
            {
                p.Oval(ink, 25, head + 1, 1, 1);
                p.Dot(buff, 25, head + 2);
            }
        }

        private static void Chicken(Pixels p, WildlifePose pose, int frame)
        {
            const uint ink = 0x624639, dark = 0x997150, buff = 0xc29a70, feather = 0xdec29a, lit = 0xf5e4bd;
            const uint red = 0xa74e41, scarlet = 0xcc6850, foot = 0xb37d48;
            bool sleep = pose == WildlifePose.Sleeping;
            bool walking = pose == WildlifePose.Moving;
            bool pecking = pose == WildlifePose.Idle && frame >= 2;
            int step = walking ? Stride[frame] / 2 : 0;
            int body = sleep ? 9 : 13 + (walking ? frame % 2 : 0);
            int headX = sleep ? 23 : pecking ? 28 : 27;
            int headY = sleep ? 11 : pecking ? (frame == 2 ? 8 : 13) : 23 + (walking ? Lift[frame] / 2 : 0);

            if (!sleep)
            {
                p.Line(dark, 15, body - 4, 14 + step, 3);
                p.Line(dark, 14 + step, 3, 18 + step, 2);
                p.Line(ink, 20, body - 4, 19 - step, 3, 1);
                p.Line(foot, 20, body - 4, 19 - step, 2);
                p.Line(foot, 17 - step, 1, 24 - step, 1);
                p.Line(0xe0aa65, 21 - step, 2, 23 - step, 2);
            }

            int tail = sleep ? 6 : 11;
            p.Poly(ink, 12, body - 3, 6, body, 2, body + 5, 1, body + tail, 5, body + tail - 2,
                6, body + tail, 10, body + tail - 2, 14, body + 4);
            p.Poly(dark, 11, body - 1, 6, body + 2, 3, body + 6, 2, body + tail - 1,
                7, body + tail - 3, 7, body + tail - 1, 11, body + tail - 3, 13, body + 4);
            p.Line(buff, 3, body + tail - 2, 10, body + 3);
            p.Line(feather, 7, body + tail - 2, 11, body + 5);

            int back = body + 7 + (sleep ? Lift[frame] / 2 : 0);
            p.Poly(ink, 5, body, 7, body + 4, 12, back, 19, back, 24, body + 6, 27, body + 2,
                28, body - 2, 24, body - 6, 17, body - 8, 11, body - 6, 7, body - 4);
            p.Poly(buff, 6, body, 9, body + 4, 13, back - 1, 19, back - 1, 23, body + 5,
                26, body + 1, 26, body - 3, 23, body - 5, 17, body - 7, 11, body - 5, 8, body - 3);
            p.Poly(feather, 8, body + 1, 12, back - 1, 17, back - 1, 22, body + 5,
                25, body + 2, 25, body - 1, 22, body - 4, 16, body - 2, 11, body - 2);
            p.Line(dark, 11, body - 5, 15, body - 6);
            p.Line(feather, 17, body - 5, 22, body - 4);

            p.Poly(dark, 8, body, 12, body + 4, 16, body + 5, 21, body + 3, 20, body - 1,
                16, body - 3, 11, body - 2);
            p.Poly(feather, 9, body, 13, body + 4, 17, body + 4, 20, body + 2, 18, body,
                15, body - 2, 11, body - 1);
            p.Line(lit, 13, body + 3, 17, body + 3);
            p.Line(buff, 10, body, 15, body + 1);
            p.Line(buff, 12, body - 1, 17, body);
            p.Line(dark, 15, body - 2, 19, body - 1);
            p.Dot(lit, 19, body + 1);

            p.Line(ink, 23, body + 1, headX - 1, headY, 4);
            p.Line(buff, 23, body + 1, headX - 1, headY, 3);
            p.Line(feather, 25, body + 1, headX, headY, 2);
            p.Line(dark, 23, body + 3, 24, body + 1);
            p.Oval(ink, headX, headY, 5, 5);
            p.Oval(feather, headX, headY, 4, 4);
            p.Oval(lit, headX + 1, headY + 1, 3, 3);
            int comb = headY + 4;
            p.Poly(red, headX - 4, comb - 1, headX - 4, comb + 3, headX - 2, comb + 2, headX - 1, comb + 5,
                headX + 1, comb + 3, headX + 2, comb + 4, headX + 3, comb + 2, headX + 4, comb);
            p.Line(scarlet, headX - 3, comb + 1, headX + 2, comb + 2);
            p.Oval(red, headX + 3, headY - 3, 2, 2);
            p.Dot(scarlet, headX + 3, headY - 3);
            p.Poly(ink, headX + 3, headY + 2, headX + 7, headY, headX + 5, headY - 2, headX + 2, headY - 1);
            p.Line(0xe2a55c, headX + 4, headY, headX + 6, headY);
            p.Line(ink, headX + 1, headY + 1, headX + 2, headY + (sleep ? 1 : 2));
            if (!sleep) p.Dot(lit, headX + 2, headY + 2);
        }

        private static void Crab(Pixels p, WildlifePose pose, int frame)
        {
            const uint ink = 0x683d36, dark = 0x8f4d43, shell = 0xba664f, light = 0xda8961, glint = 0xf3b888;
            bool sleep = pose == WildlifePose.Sleeping;
            bool moving = pose == WildlifePose.Moving;
            int body = sleep ? 6 : 8 + (moving ? frame % 2 : 0);
            for (int i = 0; i < 4; i++)
            {
                int beat = moving ? (frame + i) % 2 : 0;
                int jointX = 12 - i * 2;
                int jointY = body - 2 + i + beat;
                int footX = jointX - 1 - beat;
                int footY = 1 + i + beat;
                p.Line(ink, 15 - i, body - 2 + i, jointX, jointY, 1);
                p.Line(ink, jointX, jointY, footX, footY);
                p.Line(i % 2 == 0 ? light : shell, 14 - i, body - 2 + i, jointX, jointY);
                p.Line(shell, jointX, jointY - 1, footX, footY);
                beat = moving ? 1 - beat : 0;
                jointX = 25 + i * 2;
                jointY = body - 2 + i + beat;
                footX = jointX + 1 + beat;
                footY = 1 + i + beat;
                p.Line(ink, 22 + i, body - 2 + i, jointX, jointY, 1);
                p.Line(ink, jointX, jointY, footX, footY);
                p.Line(i % 2 == 0 ? light : shell, 23 + i, body - 2 + i, jointX, jointY);
                p.Line(shell, jointX, jointY - 1, footX, footY);
            }

            int left = body + 4 + (moving ? frame % 2 : 0);
            int right = body + 5 + (pose == WildlifePose.Alert ? 3 + Lift[frame] : (moving ? 1 - frame % 2 : 0));
            p.Line(ink, 13, body + 1, 6, left - 2, 2);
            p.Line(shell, 12, body + 1, 6, left - 2, 1);
            p.Line(ink, 24, body + 1, 31, right - 2, 2);
            p.Line(shell, 25, body + 1, 31, right - 2, 1);
            p.Poly(ink, 2, left, 2, left + 3, 4, left + 5, 7, left + 4, 8, left + 1,
                6, left + 2, 5, left, 8, left, 8, left - 2, 6, left - 3, 3, left - 2);
            p.Poly(shell, 3, left, 3, left + 3, 5, left + 4, 6, left + 3, 4, left, 7, left - 1,
                6, left - 2, 4, left - 2);
            p.Line(light, 4, left + 2, 5, left + 3);
            p.Dot(glint, 4, left + 2);
            p.Poly(ink, 28, right - 1, 28, right + 2, 30, right + 5, 34, right + 6, 36, right + 4,
                36, right + 2, 34, right + 3, 32, right + 1, 35, right + 1, 36, right - 1, 34, right - 3, 30, right - 3);
            p.Poly(shell, 29, right - 1, 29, right + 2, 31, right + 4, 34, right + 5, 35, right + 4,
                33, right + 3, 31, right + 1, 34, right, 35, right - 1, 33, right - 2, 30, right - 2);
            p.Line(light, 30, right + 1, 34, right + 4);
            p.Dot(glint, 33, right + 4);

            int eyeY = body + (sleep ? 5 : 7);
            p.Line(ink, 14, body + 3, 13, eyeY, 1);
            p.Line(ink, 22, body + 3, 24, eyeY, 1);
            if (!sleep)
            {
                p.Dot(glint, 13, eyeY);
                p.Dot(glint, 24, eyeY);
            }
            p.Poly(ink, 9, body, 10, body + 4, 14, body + 6, 22, body + 6, 27, body + 4,
                28, body + 1, 26, body - 3, 22, body - 5, 15, body - 5, 11, body - 3);
            p.Poly(shell, 10, body, 12, body + 4, 15, body + 5, 22, body + 5, 26, body + 3,
                27, body + 1, 25, body - 3, 21, body - 4, 16, body - 4, 12, body - 2);
            p.Poly(light, 11, body + 1, 13, body + 4, 16, body + 5, 22, body + 5,
                25, body + 3, 24, body + 1, 21, body, 16, body, 13, body - 1);
            p.Line(glint, 15, body + 3, 19, body + 4);
            p.Line(dark, 13, body - 3, 16, body - 4);
            p.Line(dark, 21, body - 3, 24, body - 2);
            p.Dot(dark, 16, body + 1);
            p.Dot(glint, 22, body + 2);
            p.Dot(light, 22, body - 1);
        }

        private static void Cat(Pixels p, WildlifePose pose, int frame)
        {
            const uint ink = 0x4e3d33, deep = 0x855139, ginger = 0xa9754b, coat = 0xc58b56;
            const uint honey = 0xd59f65, buff = 0xe1b484, cream = 0xf0d9b0, pink = 0xc28d80;
            bool sleeping = pose == WildlifePose.Sleeping;
            bool greeting = pose == WildlifePose.Alert;
            bool walking = pose == WildlifePose.Moving || greeting;
            int hip = sleeping ? 9 + Lift[frame] / 2 : 14 + (walking ? frame % 2 : 0);
            int shoulders = sleeping ? 8 : 14 + (walking ? (frame + 1) % 2 : 0);
            int head = sleeping ? 8 : greeting ? 21 : 18 + (walking ? (frame + 1) % 2 : 0);
            int face = sleeping ? 28 : 32;
            int tailTip = sleeping ? 8 : greeting ? 22 + Lift[frame] * 2 : 17 + Lift[frame];

            if (!sleeping)
            {
                p.Poly(ink, 15, hip + 2, 8, hip, 5, hip + 2, 2, tailTip - 2, 1, tailTip + 3,
                    3, tailTip + 5, 5, tailTip + 4, 5, tailTip + 2, 4, tailTip + 1, 5, tailTip - 2,
                    8, hip + 3, 13, hip + 5);
                p.Line(ginger, 13, hip + 3, 7, hip + 2, 1);
                p.Line(coat, 7, hip + 2, 3, tailTip + 1);
                p.Line(coat, 3, tailTip + 1, 4, tailTip + 4);
                p.Line(deep, 2, tailTip + 2, 4, tailTip + 2);
                p.Dot(deep, 6, hip + 3);

                int hind = walking ? Stride[frame] : 0;
                int fore = walking ? Stride[(frame + 1) % FrameCount] : 0;
                CatLeg(p, 13, hip, 12 - hind / 2, 6, 12 - hind, 3, deep, ginger, ink);
                CatLeg(p, 29, shoulders, 29 + fore / 3, 7, 30 + fore, 3, deep, ginger, ink);
                CatLeg(p, 13, hip, 10 + hind / 3, 6, 13 + hind, hind < 0 ? 4 : 1, ginger, cream, ink);
                CatLeg(p, 27, shoulders, 26 - fore / 3, 7, 27 - fore, fore > 0 ? 4 : 1, ginger, cream, ink);
            }

            p.Poly(ink, 7, hip - 2, 8, hip + 3, 12, hip + 6, 17, hip + 5,
                21, shoulders + 4, 27, shoulders + 6, 31, shoulders + 4, 34, shoulders + 1,
                32, shoulders - 5, 28, shoulders - 7, 23, shoulders - 3, 18, hip - 3, 13, hip - 6, 9, hip - 5);
            p.Poly(coat, 8, hip - 2, 9, hip + 3, 13, hip + 5, 17, hip + 4,
                22, shoulders + 3, 27, shoulders + 5, 31, shoulders + 3, 33, shoulders + 1,
                31, shoulders - 4, 28, shoulders - 6, 23, shoulders - 2, 18, hip - 2, 13, hip - 5, 9, hip - 4);
            p.Poly(ginger, 8, hip - 2, 13, hip - 1, 16, hip + 1, 18, hip - 1,
                23, shoulders, 28, shoulders - 1, 32, shoulders, 31, shoulders - 4, 28, shoulders - 6,
                23, shoulders - 2, 17, hip - 2, 13, hip - 5, 9, hip - 4);
            p.Poly(honey, 10, hip + 1, 12, hip + 4, 16, hip + 4, 21, shoulders + 3,
                27, shoulders + 5, 30, shoulders + 3, 25, shoulders + 2, 18, hip + 2, 12, hip);
            p.Poly(cream, 19, hip - 2, 24, shoulders - 1, 28, shoulders, 30, shoulders + 2,
                31, shoulders - 2, 29, shoulders - 5, 27, shoulders - 5, 23, shoulders - 2);
            p.Line(buff, 25, shoulders - 2, 29, shoulders - 4);
            p.Line(deep, 12, hip + 4, 13, hip + 2);
            p.Line(ginger, 15, hip + 4, 17, hip + 1, 1);
            p.Line(ginger, 20, shoulders + 4, 22, shoulders + 1);
            p.Line(ginger, 24, shoulders + 4, 25, shoulders + 3);
            p.Line(buff, 11, hip + 3, 13, hip + 3);
            p.Dot(honey, 14, hip + 1);
            p.Dot(honey, 17, hip);

            if (sleeping)
            {
                p.Line(ink, 10, tailTip + 1, 10, 4, 2);
                p.Line(ink, 10, 4, 17, 3, 2);
                p.Line(ink, 17, 3, 24, 3, 2);
                p.Line(coat, 10, tailTip + 1, 10, 4, 1);
                p.Line(coat, 10, 4, 17, 3, 1);
                p.Line(coat, 17, 3, 24, 3, 1);
                p.Line(ginger, 17, 2, 18, 4);
                p.Line(ginger, 21, 2, 22, 4);
                p.Poly(ink, 23, 6, 27, 5, 32, 5, 35, 4, 34, 2, 25, 2, 23, 4);
                p.Line(cream, 27, 3, 34, 3);
            }

            int earBack = sleeping ? 3 : frame == 1 ? 1 : 0;
            p.Poly(ink, face - 5, head + 1, face - 6 - earBack, head + 8 - earBack, face - 2, head + 7 - earBack,
                face + 1, head + 4, face + 4, head + 7 - earBack, face + 5, head + 2, face + 5, head,
                face + 7, head - 2, face + 7, head - 5, face + 3, head - 7, face - 2, head - 6,
                face - 4, head - 6, face - 7, head - 3);
            p.Poly(coat, face - 4, head + 1, face - 5 - earBack, head + 7 - earBack, face - 2, head + 6 - earBack,
                face + 1, head + 3, face + 4, head + 5 - earBack, face + 4, head + 1, face + 4, head,
                face + 6, head - 2, face + 6, head - 5, face + 3, head - 6, face - 2, head - 5,
                face - 4, head - 5, face - 6, head - 3);
            p.Poly(pink, face - 4, head + 2, face - 5 - earBack, head + 6 - earBack,
                face - 1, head + 4 - earBack, face - 1, head + 2);
            p.Dot(pink, face + 3, head + 4 - earBack);
            p.Poly(honey, face - 3, head + 2, face, head + 3, face + 3, head + 2, face + 4, head,
                face + 3, head - 2, face - 2, head - 1);
            p.Poly(cream, face - 4, head - 4, face - 1, head - 2, face + 3, head - 3, face + 5, head - 1,
                face + 7, head - 2, face + 6, head - 4, face + 3, head - 6, face, head - 5);
            p.Poly(ginger, face, head + 4, face + 2, head + 4, face + 1, head + 1, face, head);
            p.Line(ginger, face - 4, head - 1, face - 2, head - 2);
            p.Line(deep, face + 5, head - 2, face + 6, head - 2);
            p.Dot(pink, face + 5, head - 2);
            p.Line(deep, face + 4, head - 4, face + 5, head - 4);
            if (sleeping || (!walking && frame == 3))
                p.Line(ink, face + 2, head, face + 4, head);
            else
            {
                p.Line(ink, face + 2, head + 1, face + 4, head);
                p.Dot(0xbac279, face + 3, head);
                p.Dot(deep, face + 3, head + 1);
            }
            p.Line(0xcda982, face + 3, head - 3, face + 8, head - 3);
            p.Line(0xb79676, face + 4, head - 4, face + 8, head - 5);
        }

        private static void CatLeg(Pixels p, int joint, int top, int knee, int kneeY, int toe, int sole,
            uint coat, uint sock, uint ink)
        {
            p.Poly(ink, joint - 3, top, joint + 3, top, knee + 2, kneeY + 2, toe + 1, sole + 3,
                toe + 3, sole + 2, toe + 3, sole, toe - 2, sole, knee - 2, kneeY, knee - 2, kneeY + 2);
            p.Poly(coat, joint - 2, top, joint + 2, top, knee + 1, kneeY + 1, toe, sole + 2,
                toe - 1, sole + 2, knee - 1, kneeY);
            p.Line(sock, toe - 1, sole + 1, toe + 1, sole + 1);
            p.Line(ink, toe - 1, sole, toe + 2, sole);
        }

        private static readonly int[] PigeonWingTips = { 37, 24, 7, 19 };

        private static void Pigeon(Pixels p, WildlifePose pose, int frame)
        {
            const uint ink = 0x3d4c51, dark = 0x56666d, feather = 0x85979a, light = 0xb2bdb5;
            const uint teal = 0x628e84, lilac = 0x857987, foot = 0xaa7465;
            bool sleep = pose == WildlifePose.Sleeping;
            bool flying = pose == WildlifePose.Alert;
            bool walking = pose == WildlifePose.Moving;
            int body = sleep ? 8 : flying ? 14 : 9 + (walking ? frame % 2 : 0);
            int headX = flying ? 36 : 34 + (walking ? frame % 2 : 0);
            int head = sleep ? 10 : flying ? 17 : pose == WildlifePose.Idle && frame == 2 ? 8 : 17 + frame % 2;

            if (!flying && !sleep)
            {
                int step = walking ? Stride[frame] / 2 : 0;
                p.Line(dark, 20, body - 4, 20 + step, 2);
                p.Line(foot, 20 + step, 2, 22 + step, 2);
                p.Line(ink, 25, body - 3, 25 - step, 2);
                p.Line(foot, 24 - step, 1, 28 - step, 1);
                p.Dot(0xd8a185, 25 - step, 2);
            }

            if (flying)
            {
                int tip = PigeonWingTips[frame] - 3;
                p.Poly(ink, 27, body + 1, 29, body + 5, 32, tip - 3, 37, tip + 2, 44, tip + 3,
                    44, tip, 41, tip - 3, 37, Mathf.Max(1, tip - 4), 34, body - 1);
                p.Poly(dark, 30, body + 2, 31, body + 5, 34, tip - 2, 38, tip + 1,
                    43, tip + 2, 42, tip - 1, 38, tip - 2, 35, tip - 3, 33, body - 1);
                p.Line(feather, 35, tip, 40, tip);
            }

            p.Poly(ink, 18, body + 2, 8, body, 5, body + 1, 6, body - 3, 13, body - 5, 21, body - 3);
            p.Poly(dark, 17, body + 1, 9, body - 1, 6, body, 7, body - 2, 13, body - 4, 19, body - 2);
            p.Line(feather, 8, body - 1, 13, body - 3);
            p.Line(ink, 7, body - 2, 11, body - 3);
            p.Poly(ink, 13, body, 16, body + 5, 23, body + 7, 31, body + 6, 35, body + 2,
                34, body - 3, 30, body - 6, 24, body - 7, 19, body - 6, 15, body - 3);
            p.Poly(feather, 14, body, 17, body + 4, 24, body + 6, 31, body + 5, 34, body + 1,
                33, body - 3, 29, body - 5, 24, body - 6, 19, body - 5, 16, body - 3);
            p.Poly(light, 24, body - 4, 27, body + 2, 31, body + 4, 34, body + 1, 32, body - 3, 29, body - 5);
            p.Line(dark, 18, body - 4, 23, body - 5);

            p.Line(ink, 30, body + 2, headX - 1, head, 4);
            p.Line(dark, 30, body + 3, headX - 1, head, 3);
            p.Line(teal, 31, body + 2, headX - 1, head - 2, 2);
            p.Line(lilac, 31, body, headX + 1, head - 3);
            p.Dot(0xac9a91, 33, body + 2);
            p.Oval(ink, headX, head, 5, 5);
            p.Oval(dark, headX, head, 4, 4);
            p.Poly(feather, headX - 3, head + 1, headX - 1, head + 4, headX + 2, head + 4,
                headX + 4, head + 2, headX + 2, head, headX, head - 1);
            p.Line(ink, headX + 3, head, headX + 8, head - 1);
            p.Dot(light, headX + 4, head);
            p.Line(0xc99a68, headX + 1, head + 1, headX + 2, head + (sleep ? 1 : 2));
            if (!sleep) p.Dot(ink, headX + 2, head + 1);

            if (flying)
            {
                DrawPigeonWing(p, body, PigeonWingTips[frame], ink, dark, feather, light);
                return;
            }

            p.Poly(dark, 14, body - 1, 17, body + 3, 22, body + 4, 26, body + 2, 27, body - 1,
                23, body - 3, 18, body - 4);
            p.Poly(feather, 15, body - 1, 18, body + 3, 22, body + 3, 26, body + 2, 25, body,
                23, body - 2, 18, body - 3);
            p.Line(ink, 17, body + 1, 21, body - 2);
            p.Line(ink, 21, body + 2, 24, body);
            p.Line(light, 19, body + 3, 22, body + 3);
        }

        private static void DrawPigeonWing(Pixels p, int body, int tip, uint ink, uint dark, uint feather, uint light)
        {
            int elbow = (body + tip) / 2 + 3;
            p.Poly(ink, 27, body + 1, 22, elbow, 15, tip - 2, 9, tip, 3, tip - 1,
                5, tip - 3, 4, tip - 4, 9, tip - 5, 8, tip - 6, 14, tip - 5, 18, elbow - 5, 23, body - 3);
            p.Poly(feather, 25, body + 1, 21, elbow, 15, tip - 3, 9, tip - 1, 5, tip - 2,
                10, tip - 3, 7, tip - 4, 13, tip - 4, 16, tip - 5, 19, elbow - 4, 23, body - 2);
            p.Line(dark, 6, tip - 2, 16, tip - 4);
            p.Line(dark, 10, tip - 4, 18, elbow - 3);
            p.Line(ink, 15, tip - 3, 20, elbow - 4);
            p.Line(dark, 19, elbow - 1, 23, body - 1);
            p.Line(light, 11, tip - 1, 17, tip - 3);
            p.Line(light, 17, tip - 3, 21, elbow);
        }

        private static readonly int[] OwlWingTips = { 41, 24, 8, 27 };

        private static void Owl(Pixels p, WildlifePose pose, int frame)
        {
            const uint ink = 0x51453b, dark = 0x745642, earth = 0x96754f, amber = 0xb69768;
            const uint milk = 0xd9bc88, cream = 0xf0dbaf, tawny = 0xc4a279;
            bool sleep = pose == WildlifePose.Sleeping;
            bool flying = pose == WildlifePose.Moving || pose == WildlifePose.Alert;
            int body = sleep ? 16 : flying ? 17 : 19;
            int wingTip = OwlWingTips[frame];

            if (flying)
            {
                int tip = wingTip - 3;
                p.Poly(ink, 31, body + 1, 35, body + 8, 40, tip - 2, 47, tip + 2, 54, tip + 3,
                    54, tip, 51, tip - 3, 47, tip - 4, 44, Mathf.Max(1, tip - 7), 38, body - 3);
                p.Poly(dark, 33, body + 2, 36, body + 7, 42, tip - 2, 48, tip + 1, 53, tip + 1,
                    51, tip - 2, 47, tip - 3, 43, Mathf.Max(2, tip - 6), 38, body - 2);
                p.Line(earth, 44, tip, 52, tip + 1);
                p.Line(amber, 48, tip, 50, tip);
                p.Line(ink, 46, tip - 3, 51, tip - 1);
                p.Poly(ink, 23, body - 3, 13, body - 1, 8, body - 2, 10, body - 5, 17, body - 7, 27, body - 6);
                p.Line(earth, 10, body - 3, 19, body - 6);
            }
            else
            {
                p.Poly(ink, 16, 14, 24, 13, 26, 4, 22, 1, 17, 3, 14, 8);
                p.Poly(dark, 17, 13, 23, 12, 24, 5, 22, 2, 18, 4, 15, 8);
                p.Line(earth, 17, 6, 21, 3);
                p.Line(amber, 17, 9, 24, 7);
                OwlFoot(p, 25);
                OwlFoot(p, 32);
            }

            p.Poly(ink, 16, body + 2, 20, body + 9, 28, body + 10, 36, body + 9, 41, body + 2,
                39, body - 5, 35, body - 10, 29, body - 12, 24, body - 11, 20, body - 7);
            p.Poly(earth, 17, body + 2, 22, body + 9, 29, body + 9, 36, body + 7, 40, body + 2,
                38, body - 4, 34, body - 9, 29, body - 11, 24, body - 10, 20, body - 5);
            p.Poly(tawny, 24, body + 4, 29, body + 7, 36, body + 6, 39, body + 2,
                36, body - 6, 32, body - 9, 27, body - 10, 23, body - 6);
            p.Poly(milk, 30, body + 5, 35, body + 6, 38, body + 2, 36, body - 4, 32, body - 7, 29, body - 8, 27, body - 4);
            p.Line(amber, 28, body - 7, 33, body - 7);
            p.Line(earth, 29, body - 4, 30, body - 5);
            p.Line(earth, 34, body - 3, 35, body - 4);
            p.Line(amber, 30, body - 1, 31, body - 3);
            p.Line(amber, 35, body, 36, body - 2);
            p.Dot(cream, 34, body + 1);

            if (flying)
            {
                DrawOwlWing(p, body, wingTip, ink, dark, earth, amber, milk);
            }
            else
            {
                p.Poly(dark, 17, body + 2, 21, body + 6, 26, body + 3, 27, body - 4,
                    24, body - 9, 20, body - 7, 17, body - 3);
                p.Poly(amber, 18, body + 2, 21, body + 5, 24, body + 3, 25, body - 2,
                    22, body - 5, 19, body - 3);
                p.Line(earth, 18, body + 2, 21, body + 1);
                p.Line(dark, 18, body, 21, body - 2);
                p.Line(milk, 20, body + 3, 22, body + 4);
                p.Line(amber, 22, body - 7, 24, body - 7);
            }

            int head = body + (sleep ? 10 : 12);
            int headX = flying ? 34 : 31;
            bool blink = sleep || (pose == WildlifePose.Idle && frame == 3);
            p.Poly(ink, headX - 13, head - 1, headX - 12, head + 8, headX - 10, head + 12,
                headX - 6, head + 9, headX + 4, head + 9, headX + 9, head + 12, headX + 11, head + 7,
                headX + 11, head, headX + 8, head - 6, headX + 2, head - 9, headX - 6, head - 7, headX - 11, head - 4);
            p.Poly(earth, headX - 12, head, headX - 11, head + 7, headX - 10, head + 10, headX - 6, head + 8,
                headX + 4, head + 8, headX + 9, head + 10, headX + 10, head + 6,
                headX + 10, head, headX + 7, head - 5, headX + 2, head - 8, headX - 5, head - 6, headX - 10, head - 3);
            p.Line(amber, headX - 9, head + 7, headX - 5, head + 5);
            p.Line(amber, headX + 8, head + 8, headX + 6, head + 5);
            p.Oval(tawny, headX - 5, head, 6, 6);
            p.Oval(milk, headX - 4, head, 5, 5);
            p.Oval(milk, headX + 5, head, 5, 6);
            p.Oval(cream, headX + 5, head + 1, 4, 4);
            p.Line(cream, headX - 8, head + 2, headX - 4, head + 4);
            p.Line(amber, headX - 7, head - 4, headX - 3, head - 5);
            p.Line(dark, headX, head - 1, headX + 2, head - 4, 1);
            p.Dot(0xb2824e, headX + 1, head - 2);
            if (blink)
            {
                p.Line(ink, headX - 7, head, headX - 3, head);
                p.Line(ink, headX + 3, head, headX + 7, head);
            }
            else
            {
                p.Oval(ink, headX - 5, head, 3, 3);
                p.Oval(ink, headX + 5, head, 3, 3);
                p.Oval(0xcd9b49, headX - 5, head, 2, 2);
                p.Oval(0xdaaa54, headX + 5, head, 2, 2);
                p.Line(ink, headX - 5, head - 1, headX - 5, head + 1);
                p.Line(ink, headX + 6, head - 1, headX + 6, head + 1);
                p.Dot(cream, headX - 6, head + 1);
                p.Dot(cream, headX + 5, head + 1);
            }
        }

        private static void OwlFoot(Pixels p, int x)
        {
            p.Line(0x593f32, x, 10, x, 2, 1);
            p.Line(0xb3884e, x, 8, x, 3);
            p.Line(0xd6ad62, x - 1, 3, x + 3, 2);
            p.Line(0x947145, x - 2, 1, x + 3, 1);
            p.Dot(0x51453b, x + 3, 1);
        }

        private static void DrawOwlWing(Pixels p, int body, int tip, uint ink, uint dark, uint earth, uint amber, uint milk)
        {
            int elbow = (body + tip) / 2 + 2;
            p.Poly(ink, 29, body + 3, 23, elbow + 1, 16, tip - 1, 10, tip + 1, 3, tip,
                6, tip - 3, 3, tip - 4, 8, tip - 5, 7, tip - 6, 13, tip - 6,
                13, tip - 7, 18, tip - 6, 21, elbow - 5, 26, body - 4);
            p.Poly(earth, 28, body + 2, 22, elbow, 16, tip - 2, 10, tip, 5, tip - 1,
                8, tip - 3, 5, tip - 4, 11, tip - 5, 15, tip - 5, 15, tip - 6,
                18, tip - 5, 22, elbow - 4, 25, body - 2);
            p.Line(dark, 6, tip - 1, 16, tip - 3);
            p.Line(dark, 8, tip - 4, 18, tip - 4);
            p.Line(ink, 12, tip - 5, 20, elbow - 3);
            p.Line(milk, 10, tip, 15, tip - 1);
            p.Line(amber, 15, tip - 1, 21, elbow + 1);
            p.Line(amber, 19, tip - 3, 24, body);
            p.Line(ink, 20, elbow - 2, 23, elbow - 3);
            p.Dot(milk, 21, elbow);
        }

        private static void Firefly(Pixels p, WildlifePose pose, int frame)
        {
            const uint halo = 0xb7c961, gold = 0xf5d96d, cream = 0xffefb0;
            int pulse = Lift[frame];
            p.Oval(halo, 8, 7, 5 + pulse, 4 + pulse, (byte)(16 + pulse * 15));
            p.Oval(gold, 7, 7, 4 + pulse / 2, 3 + pulse / 2, (byte)(42 + pulse * 23));
            p.Oval(gold, 7, 7, 3, 2, (byte)(129 + pulse * 31));
            int wing = 8 + pulse;
            p.Oval(0xd0ddaf, 7, wing, 3, 1 + pulse / 2, 158);
            p.Line(0xeff2cd, 6, wing, 8, wing);
            p.Line(0x737a46, 8, 6, 11, 7, 1);
            p.Line(0xa29d51, 8, 7, 10, 7);
            p.Line(cream, 5, 7, 7, 7, 1);
            p.Dot(0xffffda, 6, 7);
            p.Dot(0x61633b, 11, 8);
            p.Dot(0xbac077, 12, 9);
        }
        private sealed class Pixels
        {
            private readonly Color32[] colors;
            private readonly int pitch, width, height, offset;

            public Pixels(Color32[] colors, int pitch, int width, int height, int frame, int pose)
            {
                this.colors = colors;
                this.pitch = pitch;
                this.width = width;
                this.height = height;
                offset = pose * height * pitch + frame * width;
            }

            private static Color32 Color(uint rgb, byte alpha = 255) =>
                new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);

            private void Set(Color32 color, int x, int y)
            {
                if ((uint)x < width && (uint)y < height) colors[offset + y * pitch + x] = color;
            }

            public void Dot(uint rgb, int x, int y) => Set(Color(rgb), x, y);

            public void Oval(uint rgb, int x, int y, int rx, int ry, byte alpha = 255)
            {
                Color32 color = Color(rgb, alpha);
                for (int cy = -ry; cy <= ry; cy++)
                for (int cx = -rx; cx <= rx; cx++)
                    if (cx * cx * ry * ry + cy * cy * rx * rx <= rx * rx * ry * ry)
                        Set(color, x + cx, y + cy);
            }

            public void Line(uint rgb, int x, int y, int endX, int endY, int radius = 0)
            {
                int steps = Mathf.Max(Mathf.Abs(endX - x), Mathf.Abs(endY - y));
                if (steps == 0) { Dot(rgb, x, y); return; }
                for (int step = 0; step <= steps; step++)
                {
                    float t = (float)step / steps;
                    int cx = Mathf.RoundToInt(Mathf.Lerp(x, endX, t));
                    int cy = Mathf.RoundToInt(Mathf.Lerp(y, endY, t));
                    if (radius > 0) Oval(rgb, cx, cy, radius, radius);
                    else Dot(rgb, cx, cy);
                }
            }

            public void Poly(uint rgb, params int[] corners)
            {
                int minX = corners[0], maxX = minX, minY = corners[1], maxY = minY;
                for (int i = 2; i < corners.Length; i += 2)
                {
                    minX = Mathf.Min(minX, corners[i]);
                    maxX = Mathf.Max(maxX, corners[i]);
                    minY = Mathf.Min(minY, corners[i + 1]);
                    maxY = Mathf.Max(maxY, corners[i + 1]);
                }
                Color32 color = Color(rgb);
                for (int y = minY; y < maxY; y++)
                for (int x = minX; x < maxX; x++)
                {
                    bool inside = false;
                    for (int i = 0, j = corners.Length - 2; i < corners.Length; j = i, i += 2)
                    {
                        int fromY = corners[j + 1], toY = corners[i + 1];
                        if ((fromY > y) == (toY > y)) continue;
                        float crossX = corners[j] + (y + .5f - fromY) * (corners[i] - corners[j]) / (toY - fromY);
                        if (x + .5f < crossX) inside = !inside;
                    }
                    if (inside) Set(color, x, y);
                }
            }
        }
    }
}
