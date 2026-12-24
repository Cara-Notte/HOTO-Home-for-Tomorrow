using UnityEngine;

namespace Hoto
{
    // Short, original foley cues mixed to the points where the cover and clasp make contact.
    internal sealed class HotoDiarySounds
    {
        const int SampleRate = 24000;
        readonly AudioSource source;
        readonly AudioClip[] clips = new AudioClip[4];
        readonly System.Func<AudioClip>[] mixes;

        internal HotoDiarySounds(GameObject host, HotoSounds sounds, float closeTime, float coverContactProgress)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            sounds.RegisterDiary(source);

            mixes = new System.Func<AudioClip>[]
            {
                () => BuildOpen("Diary opening", .20f, .70f),
                () => BuildOpen("Diary opening (reduced motion)", .05f, .23f),
                () => BuildClose("Diary closing and locking", .10f,
                    closeTime * (1 - coverContactProgress), closeTime * .96f),
                () => BuildClose("Diary closing and locking (reduced motion)", 0, .065f, .19f)
            };
#if !UNITY_WEBGL || UNITY_EDITOR
            // The browser mixes each cue when it is first heard, so it does not delay the start.
            for (int i = 0; i < clips.Length; i++) Clip(i);
#endif
        }

        AudioClip Clip(int cue)
        {
            if (clips[cue] == null) clips[cue] = mixes[cue]();
            return clips[cue];
        }

        internal void Play(bool opening, bool reducedMotion)
        {
            source.Stop();
            source.clip = Clip((opening ? 0 : 2) + (reducedMotion ? 1 : 0));
            source.Play();
        }

        internal void Stop() => source.Stop();

        internal void Dispose()
        {
            foreach (var clip in clips) if (clip != null) Object.Destroy(clip);
        }

        static AudioClip BuildOpen(string name, float pageStart, float pageLength)
        {
            return Mix(name, pageStart + pageLength, (time, breeze, grit) =>
                .43f * Brass(time - .014f, 1.12f, grit) + .22f * Brass(time - .060f, 1.43f, grit) +
                .70f * Paper(time - pageStart, pageLength, breeze, grit));
        }

        static AudioClip BuildClose(string name, float pageStart, float contact, float lockTime)
        {
            return Mix(name, lockTime + .14f, (time, breeze, grit) =>
                .50f * Paper(time - pageStart, contact - pageStart + .015f, breeze, grit) +
                CoverThump(time - contact, breeze, grit) +
                .28f * Brass(time - lockTime + .023f, .68f, grit) + .55f * Brass(time - lockTime, .96f, grit));
        }

        static AudioClip Mix(string name, float length, System.Func<float, float, float, float> sample)
        {
            var samples = new float[Mathf.CeilToInt(length * SampleRate)];
            var random = new System.Random(47862);
            float low = 0, mid = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float noise = (float)(random.NextDouble() * 2 - 1);
                low += .06f * (noise - low);
                mid += .38f * (noise - mid);
                float value = sample(i / (float)SampleRate, mid - low, noise - mid);
                samples[i] = Mathf.Clamp(value, -.95f, .95f);
            }

            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static float Paper(float time, float length, float breeze, float grit)
        {
            if (time <= 0 || time >= length) return 0;
            float position = time / length;
            float sweep = Mathf.Sin(Mathf.PI * position);
            float flutter = .56f + .21f * Wave(time, 11) + .16f * Wave(time, 23);
            return sweep * flutter * (.66f * breeze + .24f * grit);
        }

        static float CoverThump(float time, float breeze, float grit)
        {
            if (time < 0 || time > .15f) return 0;
            float body = .46f * Wave(time, 94) + .29f * Wave(time, 153) + .42f * breeze;
            return Mathf.Min(1, time * 850) * (Mathf.Exp(-time * 40) * body + .38f * Mathf.Exp(-time * 110) * grit);
        }

        static float Brass(float time, float pitch, float grit)
        {
            if (time < 0 || time > .13f) return 0;
            float ring = .37f * Wave(time, 1325 * pitch) + .24f * Wave(time, 2219 * pitch) +
                .15f * Wave(time, 3480 * pitch);
            return Mathf.Min(1, time * 2000) * (Mathf.Exp(-time * 46) * ring + .68f * Mathf.Exp(-time * 135) * grit);
        }

        static float Wave(float time, float frequency) => Mathf.Sin(2 * Mathf.PI * frequency * time);
    }
}
