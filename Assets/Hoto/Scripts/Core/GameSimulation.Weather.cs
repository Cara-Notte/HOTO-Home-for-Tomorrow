using System;

namespace Hoto
{
    public enum Weather { Sunny, Windy, Rainy }

    public sealed partial class GameSimulation
    {
        const int FirstEvening = 3;

        public float MovementSpeed => Config.movementSpeed * (State.CurrentWeather switch
        {
            Weather.Sunny => 1.25f,
            Weather.Windy => 2f,
            Weather.Rainy => .75f,
            _ => 1f
        });

        // Night spans midnight. Only sunrise, noon, evening and moonrise start a new period.
        static int WeatherPeriod(float totalMinutes)
        {
            int day = (int)(totalMinutes / 1440);
            int period = (totalMinutes % 1440) switch
            {
                < 6 * 60 => 0,
                < 12 * 60 => 1,
                < 17 * 60 => 2,
                < 19 * 60 => FirstEvening,
                _ => 4
            };
            return day * 4 + period;
        }

        void InitializeWeather()
        {
            if (State.weatherRandomState != 0) return;
            // Old saves have no forecast. Start them in their current period.
            Guid.TryParse(State.campaignId, out var campaign);
            uint seed = unchecked((uint)campaign.GetHashCode());
            State.weatherRandomState = seed == 0 ? 1u : seed;
            BeginWeatherPeriod(WeatherPeriod(State.totalMinutes));
        }

        internal void SetClock(float minutes)
        {
            int previous = WeatherPeriod(State.totalMinutes);
            int current = WeatherPeriod(minutes);
            State.totalMinutes = minutes;
            if (current < previous)
            {
                // The debug clock can rewind. Start a fresh streak in the destination period.
                State.weatherStreak = 0;
                BeginWeatherPeriod(current);
                return;
            }
            for (int period = previous + 1; period <= current; period++) BeginWeatherPeriod(period);
        }

        void BeginWeatherPeriod(int period)
        {
            if (period < FirstEvening)
            {
                State.weather = Weather.Sunny;
                State.weatherStreak = 0;
                return;
            }

            // A streak of n gives the current weather weight 1/(n+1), and each other weather weight 1.
            double repeatWeight = 1.0 / (1.0 + State.weatherStreak);
            double sunny = State.weather == Weather.Sunny ? repeatWeight : 1;
            double windy = State.weather == Weather.Windy ? repeatWeight : 1;
            double roll = NextWeatherSample() * (2 + repeatWeight);
            Weather next = roll < sunny ? Weather.Sunny : roll < sunny + windy ? Weather.Windy : Weather.Rainy;
            State.weatherStreak = next == State.weather ? (int)Math.Min(int.MaxValue, (long)State.weatherStreak + 1) : 1;
            State.weather = next;
        }

        double NextWeatherSample()
        {
            // Persist the xorshift32 sequence so loading a save continues the same forecast.
            uint x = State.weatherRandomState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            State.weatherRandomState = x;
            return (x - 1.0) / uint.MaxValue;
        }

        internal void SetWeather(Weather weather)
        {
            if (State.weather == weather) return;
            State.weather = weather;
            State.weatherStreak = WeatherPeriod(State.totalMinutes) < FirstEvening ? 0 : 1;
        }
    }
}
