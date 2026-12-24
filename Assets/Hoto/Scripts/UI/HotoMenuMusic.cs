using UnityEngine;

namespace Hoto
{
    /// <summary>Original looping scores. Each room resumes its own phrase on re-entry.</summary>
    public sealed class HotoMenuMusic : MonoBehaviour
    {
        enum Track { Diary, Shore, Woodland, Garden, Market, Cottage, Bank }
        const int Count = (int)Track.Bank + 1;
        readonly AudioSource[] sources = new AudioSource[Count];
        readonly float[] fades = new float[Count];
        GameController game;
        Track current;

        public void Initialize(GameController controller)
        {
            game = controller;
#if !UNITY_WEBGL || UNITY_EDITOR
            for (int i = 0; i < Count; i++)
            {
                var source = sources[i] = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0;
                source.volume = 0;
                source.clip = Resources.Load<AudioClip>("HotoMusic/" + (Track)i);
                if (!source.clip) Debug.LogError($"Missing music for {(Track)i}");
            }
#endif
        }

        void Update()
        {
            if (game == null) return;
            bool menu = game.Mode is GameMode.MainMenu or GameMode.DifficultyChoice or GameMode.CharacterChoice or GameMode.Opening or GameMode.TutorialChoice ||
                (game.Mode == GameMode.Modal && game.ActivePanel is "HowToPlay" or "CompareDifficulty");
            bool ended = game.Mode is GameMode.Victory or GameMode.Defeat;
            if (!ended) current = menu ? Track.Diary : ResolveArea(game.State.location, game.State.playerX, current);

            for (int i = 0; i < Count; i++)
            {
                bool audible = !ended && (Track)i == current;
#if UNITY_WEBGL && !UNITY_EDITOR
                if (!audible && fades[i] == 0) continue;
#else
                var source = sources[i];
                if (!source.clip || (!audible && fades[i] == 0)) continue;
                if (audible && !source.isPlaying)
                {
                    source.UnPause();
                    if (!source.isPlaying) source.Play();
                }
#endif
                // Keep the fade independent of the slider so music stays in time during mute.
                float level = i == (int)Track.Diary ? .42f : game.Mode == GameMode.Paused ? .18f : .32f;
                fades[i] = Mathf.MoveTowards(fades[i], audible ? level : 0, Time.unscaledDeltaTime * .24f);
#if UNITY_WEBGL && !UNITY_EDITOR
                SaverBridge.HotoMusic(i, fades[i] * game.Sounds.Music, audible || fades[i] > 0 ? 1 : 0);
#else
                source.volume = fades[i] * game.Sounds.Music;
                if (!audible && fades[i] == 0) source.Pause();
#endif
            }
        }

        // A small dead band stops the music from switching back and forth at map boundaries.
        static Track ResolveArea(string location, float x, Track previous)
        {
            if (location == "Interior") return Track.Cottage;
            if (location == "BankInterior") return Track.Bank;
            if (previous == Track.Shore && x < -21.7f) return previous;
            if (previous == Track.Woodland && x >= -22.3f && x < -6.7f) return previous;
            if (previous == Track.Garden && x >= -7.3f && x < 9.3f) return previous;
            if (previous == Track.Market && x >= 8.7f) return previous;
            return x < -22 ? Track.Shore : x < -7 ? Track.Woodland : x <= 9 ? Track.Garden : Track.Market;
        }
    }
}
