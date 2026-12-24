using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    // Original mono effects, rendered once at startup like the journal and area scores.
    internal static class HotoFoley
    {
        const int Rate = 24000;

        internal static Dictionary<Sound, AudioClip> Build()
        {
            var clips = new Dictionary<Sound, AudioClip>();
            var random = new System.Random(137);
            float[] pcm = new float[Rate * 2];
            int end = 0;

            // A damped resonator with an optional linear pitch sweep.
            void Tone(float start, float length, float hz, float gain, float bend = 0, float attack = .004f)
            {
                int offset = (int)(start * Rate), count = (int)(length * Rate);
                end = Mathf.Max(end, offset + count);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)Rate, u = t / length;
                    float env = Mathf.Min(1, t / attack) * Mathf.Exp(-5 * u) * Mathf.Clamp01((1 - u) * 12);
                    pcm[offset + i] += gain * env * Mathf.Sin(2 * Mathf.PI * t * (hz + .5f * bend * u));
                }
            }

            // Difference of two low-pass filters. A slow attack gives cloth, a fast one gives a tap.
            void Noise(float start, float length, float gain, float low, float high, float attack = .06f)
            {
                int offset = (int)(start * Rate), count = (int)(length * Rate);
                end = Mathf.Max(end, offset + count);
                float bass = 0, treble = 0;
                for (int i = 0; i < count; i++)
                {
                    float n = (float)(random.NextDouble() * 2 - 1);
                    bass += low * (n - bass);
                    treble += high * (n - treble);
                    float u = i / (float)count;
                    float env = u < attack ? u / attack : (1 - u) / (1 - attack);
                    pcm[offset + i] += (treble - bass) * gain * env * env;
                }
            }

            void Finish(Sound sound)
            {
                int fade = Rate / 200;
                for (int i = 0; i < fade; i++)
                {
                    pcm[i] *= i / (float)fade;
                    pcm[end - i - 1] *= i / (float)fade;
                }
                var clip = AudioClip.Create("HOTO " + sound, end, 1, Rate, false);
                clip.SetData(new System.ReadOnlySpan<float>(pcm, 0, end), 0);
                clips.Add(sound, clip);
                System.Array.Clear(pcm, 0, end);
                end = 0;
            }

            void Tap(float start, float hz, float gain)
            {
                Tone(start, .14f, hz, gain, -hz * .18f);
                Tone(start, .08f, hz * 2.63f, gain * .45f);
                Noise(start, .043f, gain * 1.2f, .09f, .76f);
            }

            void Clink(float start, float hz, float gain)
            {
                Tone(start, .33f, hz, gain);
                Tone(start, .19f, hz * 1.64f, gain * .43f);
                Tone(start, .13f, hz * 2.38f, gain * .21f);
                Noise(start, .028f, gain, .2f, .95f);
            }

            Tap(0, 620, .125f);
            Finish(Sound.Click);

            foreach (bool opening in new[] { true, false })
            {
                Noise(0, .18f, .24f, .06f, .46f, .42f);
                Tone(.01f, .16f, opening ? 360 : 580, .105f, opening ? 350 : -310, .015f);
                Tap(.095f, opening ? 790 : 335, .09f);
                Finish(opening ? Sound.Expand : Sound.Collapse);
            }

            Noise(0, .29f, .4f, .12f, .73f, .38f);
            Noise(.08f, .28f, .3f, .04f, .35f, .56f);
            Tap(.21f, 190, .07f);
            Finish(Sound.Page);

            Noise(0, .24f, .48f, .035f, .38f, .42f);
            for (int i = 0; i < 9; i++) Tap(.018f * i, 360 + 48 * i, .048f);
            Clink(.18f, 1210, .064f);
            Finish(Sound.Bag);

            Tap(0, 380, .16f);
            Tone(.042f, .36f, 285, .08f, -130, .046f);
            Noise(.04f, .29f, .26f, .02f, .19f, .45f);
            Tap(.26f, 114, .25f);
            Finish(Sound.Door);

            Tone(0, .125f, 710, .135f, 520);
            Tone(.069f, .23f, 1175, .085f);
            Finish(Sound.Pickup);

            // Two bites with a scattering of short, irregular crackles.
            foreach (float bite in new[] { 0f, .153f })
            {
                Noise(bite, .145f, .48f, .09f, .81f);
                Tap(bite, bite == 0 ? 245 : 201, .135f);
                for (int i = 0; i < 14; i++)
                    Noise(bite + .008f * i, .013f, .32f, .18f, .97f, .21f);
            }
            Finish(Sound.Eat);

            Clink(0, 970, .12f);
            Clink(.085f, 1460, .085f);
            Tap(.095f, 180, .105f);
            Finish(Sound.Dish);

            foreach (bool income in new[] { false, true })
            {
                Clink(0, income ? 1175 : 1760, .13f);
                Clink(.072f, income ? 1760 : 1175, .135f);
                if (income) Clink(.137f, 2349, .076f);
                else Tap(.125f, 205, .105f);
                Finish(income ? Sound.Sell : Sound.Buy);
            }

            foreach (bool sleep in new[] { false, true })
            {
                Noise(0, .48f, .41f, .03f, .36f, .32f);
                Noise(.17f, .81f, .31f, .025f, .21f, .35f);
                Tone(.04f, .91f, sleep ? 523 : 392, .18f, 0, .065f);
                Tone(.29f, .86f, sleep ? 392 : 494, .155f, 0, .055f);
                if (sleep) Tone(.49f, .75f, 262, .115f, 0, .06f);
                Finish(sleep ? Sound.Sleep : Sound.Rest);
            }

            Tone(0, .59f, 659, .115f, 0, .022f);
            Tone(.126f, .7f, 988, .095f, 0, .03f);
            Finish(Sound.Wake);

            Clink(0, 1930, .085f);
            Tone(.091f, .16f, 510, .112f, 550);
            Tone(.24f, .2f, 788, .095f, 650);
            Finish(Sound.Medicine);

            Tap(0, 226, .21f);
            Tap(.26f, 195, .18f);
            Tap(.65f, 248, .22f);
            Clink(.65f, 1280, .07f);
            Finish(Sound.Work);

            Tone(0, .76f, 523.25f, .156f);
            Tone(.12f, .76f, 659.25f, .143f);
            Tone(.24f, .93f, 784, .13f);
            Clink(.24f, 1568, .054f);
            Finish(Sound.Success);

            Tone(0, 1.08f, 392, .15f, 0, .04f);
            Tone(.23f, 1.21f, 293.66f, .16f, 0, .04f);
            Tone(.47f, 1.4f, 220, .16f, 0, .04f);
            Finish(Sound.Farewell);
            return clips;
        }
    }
}
