using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    internal enum Sound
    {
        Click, Expand, Collapse, Page, Bag, Door, Pickup, Eat, Cook, Dish, Buy, Sell,
        Sleep, Rest, Wake, Medicine, Work, Success, Farewell, Swing, Chop, Cast, Bobber, Splash,
        StepDirt, StepGrass, StepLeaves, StepSand, StepPier, StepHome, StepBank, StepRug
    }

    // Shared by the UI and controller so sounds can ring out after a button or screen disappears.
    internal sealed class HotoSounds
    {
        internal const string MusicKey = "Hoto.MusicVolume", SfxKey = "Hoto.SFXVolume";
#if UNITY_WEBGL && !UNITY_EDITOR
        readonly Dictionary<Sound, AudioClip> clips = new();
        // The synthesized tones take a moment to render, so make them after the first frame.
        internal void RenderTones() { foreach (var tone in HotoFoley.Build()) clips.Add(tone.Key, tone.Value); }
#else
        readonly Dictionary<Sound, AudioClip> clips = HotoFoley.Build();
#endif
        readonly Dictionary<Sound, AudioClip[]> takes = new();
        readonly AudioSource[] voices = new AudioSource[5];
        readonly System.Random variation = new System.Random(5934);
        AudioSource diary;
        float sfx;
        int nextVoice;

        internal float Music { get; set; }
        internal float Sfx
        {
            get => sfx;
            set
            {
                sfx = Mathf.Clamp01(value);
                foreach (var voice in voices) voice.volume = sfx;
                if (diary != null) diary.volume = .84f * sfx;
            }
        }

        internal static AudioClip Clip(string path) => Resources.Load<AudioClip>(path);
#if UNITY_WEBGL && !UNITY_EDITOR
        // The recorded takes arrive just after the player gains control. Decode a few per
        // frame. Material and voice selection are the same as in the desktop game.
        internal System.Collections.IEnumerator LoadTakesAsync()
        {
            foreach (Sound sound in System.Enum.GetValues(typeof(Sound)))
            {
                if (clips.ContainsKey(sound)) continue;
                int count = sound.ToString().StartsWith("Step", System.StringComparison.Ordinal) ? 4 : 3;
                var group = new AudioClip[count];
                for (int i = 0; i < group.Length; i++)
                {
                    var request = HotoWebArt.Part("foley").LoadAssetAsync<AudioClip>($"HotoFoley/{sound}_{i}");
                    if (i == 0) yield return request;
                    group[i] = (AudioClip)request.asset;
                    if (group[i] == null) Debug.LogError($"Missing HOTO audio {sound}_{i}");
                }
                takes[sound] = group;
            }
        }
#endif
        internal void LoadTakes()
        {
            // Preload the offline renders so crossing a material boundary never reads a file mid-step.
            foreach (Sound sound in System.Enum.GetValues(typeof(Sound)))
            {
                if (clips.ContainsKey(sound)) continue;
                int count = sound.ToString().StartsWith("Step", System.StringComparison.Ordinal) ? 4 : 3;
                var group = takes[sound] = new AudioClip[count];
                for (int i = 0; i < group.Length; i++)
                {
                    group[i] = Clip($"HotoFoley/{sound}_{i}");
                    if (group[i] == null) Debug.LogError($"Missing HOTO audio {sound}_{i}");
                }
            }
        }
        internal HotoSounds(GameObject host)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            LoadTakes();
#endif
            for (int i = 0; i < voices.Length; i++)
            {
                var voice = voices[i] = host.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0;
            }

            // Each channel independently inherits old saves, including a previous mute.
            float legacy = PlayerPrefs.GetFloat("Hoto.MasterVolume", 1);
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, legacy));
            Sfx = PlayerPrefs.GetFloat(SfxKey, legacy);
        }

        internal void RegisterDiary(AudioSource source)
        {
            diary = source;
            diary.volume = .84f * sfx;
        }

        AudioClip SelectClip(Sound sound)
        {
            if (clips.TryGetValue(sound, out var generated)) return generated;
            // Keep the last take at index zero, excluded from the next draw.
            if (!takes.TryGetValue(sound,out var group)) return null;
            int next = variation.Next(1, group.Length);
            (group[0], group[next]) = (group[next], group[0]);
            return group[0];
        }

        internal void Play(Sound sound)
        {
            if (sfx <= 0) return;
            // Prefer a free voice. At capacity replace the oldest instead of stacking unlimited clicks.
            int index = nextVoice;
            for (int i = 0; i < voices.Length; i++)
            {
                int candidate = (nextVoice + i) % voices.Length;
                if (!voices[candidate].isPlaying) { index = candidate; break; }
            }
            nextVoice = (index + 1) % voices.Length;
            var voice = voices[index];
            var clip = SelectClip(sound);
            if (clip == null) return;
            voice.clip = clip;
            voice.pitch = sound is Sound.Success or Sound.Wake or Sound.Farewell ? 1f :
                .96f + .08f * (float)variation.NextDouble();
            voice.Play();
        }

        internal void BeginAction(string action)
        {
            switch (action)
            {
                case "Eat": Play(Sound.Eat); break;
                case "Cook": Play(Sound.Cook); break;
                case "Sleep": Play(Sound.Sleep); break;
                case "Rest": Play(Sound.Rest); break;
                case "Upgrade": case "Job": Play(Sound.Work); break;
            }
        }

        // Compare progress crossings rather than exact frame numbers. Fast Bites scales both cues.
        internal void ActionProgress(string action, float previous, float current)
        {
            if (action == "Wood")
            {
                // Frame four is contact on both characters. Avoid a burst of stale hits after a stall.
                int cycle = Mathf.Min(HotoCharacterFrames.ChopsPerAction - 1, (int)(current * HotoCharacterFrames.ChopsPerAction));
                float hit = (cycle + .5f) / HotoCharacterFrames.ChopsPerAction;
                float swing = (cycle + .25f) / HotoCharacterFrames.ChopsPerAction;
                if (previous < hit && current >= hit) Play(Sound.Chop);
                else if (previous < swing && current >= swing) Play(Sound.Swing);
            }
            else if (action == "Fish")
            {
                if (previous < .42f && current >= .42f) Play(Sound.Cast);
                if (previous < .71f && current >= .71f) Play(Sound.Bobber);
            }
            else if (previous < .5f && current >= .5f)
            {
                if (action == "Feed") Play(Sound.Dish);
                if (action == "Medicine") Play(Sound.Medicine);
            }
        }

        internal void FinishAction(string action)
        {
            if (action.StartsWith("Buy") || action is "Deposit" or "Repay" or "PayMortgage" or "PayShark")
                Play(Sound.Buy);
            else if (action.StartsWith("Sell") || action is "Withdraw" or "Borrow" or "Job")
                Play(Sound.Sell);
            else if (action is "Cure" or "Upgrade" || GameSimulation.IsToolUpgrade(action))
                Play(Sound.Success);
            else if (action == "Cook") Play(Sound.Dish);
            else if (action == "Fish") Play(Sound.Splash);
            else if (action == "Wood") Play(Sound.Pickup);
            else if (action == "Sleep") Play(Sound.Wake);
        }

        internal void Dispose()
        {
            foreach (var clip in clips.Values) Object.Destroy(clip);
        }
    }
}
