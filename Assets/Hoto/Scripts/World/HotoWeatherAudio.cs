using UnityEngine;

namespace Hoto
{
    internal sealed class HotoWeatherAudio
    {
        readonly AudioSource rain, wind, accent;
        AudioClip clear, far, near;
        readonly AudioLowPassFilter filter;
        GameState campaign;
        Weather previous;
        float delay = -1, enclosure;
        int strike;

        public HotoWeatherAudio(Transform parent)
        {
            var host = ProceduralArt.Root("Weather sounds", parent, Vector2.zero).gameObject;
            AudioSource Voice(string name)
            {
                var source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.volume = 0;
                if (name != null)
                {
                    source.loop = true;
                }
                return source;
            }
            wind = Voice("Wind");
            rain = Voice("Rain");
            accent = Voice(null);
#if !UNITY_WEBGL || UNITY_EDITOR
            LoadClips(HotoSounds.Clip);
#endif
            filter = host.AddComponent<AudioLowPassFilter>();
            filter.lowpassResonanceQ = 1;
        }

        internal void LoadClips(System.Func<string, AudioClip> load)
        {
            wind.clip = load("HotoWeather/Wind");
            rain.clip = load("HotoWeather/Rain");
            clear = load("HotoWeather/Clear");
            near = load("HotoWeather/Thunder0");
            far = load("HotoWeather/Thunder1");
        }

        public void Render(GameController game, Vector3 weights, int lightning, bool inside, float delta)
        {
            bool changed = campaign != game.State;
            campaign = game.State;
            var weather = campaign.CurrentWeather;
            bool audible = game.Sounds.Sfx > 0 && (game.AnimationRunning || game.Mode == GameMode.Modal && !game.GuideOpen);
            if (changed || !audible)
            {
                previous = weather;
                strike = lightning;
                delay = -1;
                if (rain.isPlaying) rain.Stop();
                if (wind.isPlaying) wind.Stop();
                if (accent.isPlaying) accent.Stop();
                if (changed) enclosure = inside ? 1 : 0;
                if (!audible) return;
            }
            enclosure = Mathf.MoveTowards(enclosure, inside ? 1 : 0, delta * 3);
            filter.cutoffFrequency = Mathf.Lerp(18000, 1420, enclosure);
            float volume = game.Sounds.Sfx * Mathf.Lerp(1, .52f, enclosure);
            Loop(wind, weights.y * volume * .31f);
            Loop(rain, weights.z * volume * .32f);
            if (previous != weather)
            {
                if (weather == Weather.Sunny) Play(clear);
                previous = weather;
            }
            if (lightning != strike)
            {
                strike = lightning;
                delay = strike % 2 == 0 ? .39f : .72f;
            }
            if (weather != Weather.Rainy) delay = -1;
            if (delay >= 0)
            {
                delay -= delta;
                if (delay < 0) Play(strike % 2 == 0 ? near : far);
            }
            accent.volume = volume * (accent.clip == clear ? .32f : .44f * weights.z);
        }

        void Play(AudioClip clip)
        {
            if (!clip) return;
            accent.clip = clip;
            accent.Play();
        }

        static void Loop(AudioSource source, float volume)
        {
            source.volume = volume;
            if (volume > 0 && source.clip && !source.isPlaying) source.Play();
            else if (volume == 0 && source.isPlaying) source.Stop();
        }
    }
}
