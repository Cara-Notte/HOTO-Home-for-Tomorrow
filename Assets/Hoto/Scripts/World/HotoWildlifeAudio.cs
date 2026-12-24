using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    internal enum AnimalSound { Chicken, Cat, Pigeon, Wings, Deer, Rabbit, Squirrel, Crab, Firefly, Owl, Gull, Dolphin, Splash }

    // Short one-shots anchored to live animals. Keep these voices separate from actions and footsteps.
    internal sealed class HotoWildlifeAudio
    {
        sealed class Call
        {
            public readonly AudioClip[] Takes = new AudioClip[3];
            public int Last;
            public float Ready;
        }

        readonly Dictionary<AnimalSound, Call> calls = new();
        readonly System.Random random = new System.Random(740);
        readonly AudioSource[] voices = new AudioSource[2];
        readonly Transform[] origins = new Transform[2];
        readonly float[] ranges = new float[2];
        readonly HotoSounds sounds;
        Vector2 listener;
        float nextIdle;
        bool enabled;

        public HotoWildlifeAudio(Transform outdoor, HotoSounds sounds)
        {
            this.sounds = sounds;
            foreach (AnimalSound cue in System.Enum.GetValues(typeof(AnimalSound))) calls[cue] = new Call();
#if !UNITY_WEBGL || UNITY_EDITOR
            foreach (var cue in calls.Keys) LoadClips(cue, HotoSounds.Clip);
#endif
            for (int i = 0; i < voices.Length; i++)
            {
                var voice = voices[i] = outdoor.gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0;
            }
        }

        internal void LoadClips(AnimalSound cue, System.Func<string, AudioClip> load)
        {
            var takes = calls[cue].Takes;
            for (int i = 0; i < takes.Length; i++)
            {
                takes[i] = load($"HotoCalls/{cue}_{i}");
                if (!takes[i]) Debug.LogError($"Missing wildlife cue {cue}_{i}");
            }
        }

        public void Update(Vector2 player, bool running)
        {
            listener = player;
            enabled = running && sounds.Sfx > 0;
            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i].isPlaying) continue;
                if (!enabled || !Mix(i)) voices[i].Stop();
            }
        }

        bool Mix(int i)
        {
            Vector2 offset = (Vector2)origins[i].position - listener;
            float level = 1 - offset.sqrMagnitude / (ranges[i] * ranges[i]);
            if (level <= 0) return false;
            voices[i].volume = .56f * sounds.Sfx * level;
            voices[i].panStereo = Mathf.Clamp(offset.x * .19f, -.8f, .8f);
            return true;
        }

        public void Play(AnimalSound cue, Transform origin, float range, bool idle = false)
        {
            if (!enabled) return;
            float now = Time.unscaledTime;
            var call = calls[cue];
            if (!call.Takes[0] || now < call.Ready || (idle && now < nextIdle)) return;
            // Let an approaching player get close enough to hear the first call.
            if (idle && ((Vector2)origin.position - listener).sqrMagnitude > .78f * range * range) return;
            int i = voices[0].isPlaying ? 1 : 0;
            if (voices[i].isPlaying) return;
            origins[i] = origin;
            ranges[i] = range;
            if (!Mix(i)) return;

            call.Last = (call.Last + random.Next(1, call.Takes.Length)) % call.Takes.Length;
            var voice = voices[i];
            voice.clip = call.Takes[call.Last];
            voice.pitch = .97f + .06f * (float)random.NextDouble();
            voice.Play();
            // Let greetings, escapes and water impacts interrupt the quiet between idle calls.
            nextIdle = now + 3.5f;
            call.Ready = now + (idle ? 9f + 6f * (float)random.NextDouble() : 2f);
        }
    }
}
