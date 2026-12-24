#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Hoto
{
    // The page resolves the kit before createUnityInstance. Only gameplay data crosses this boundary.
    internal static class SaverBridge
    {
        [Serializable] internal class Translation { public string source, value; }
        [Serializable] internal class Startup { public string language, settings; public Translation[] translations; }
        [DllImport("__Internal")] static extern string HotoReady();
        [DllImport("__Internal")] static extern void HotoSignal(string name, int value);
        [DllImport("__Internal")] internal static extern int HotoReducedMotion();
        [DllImport("__Internal")] internal static extern int HotoWrite(string json);
        [DllImport("__Internal")] internal static extern string HotoRead(int backup);
        [DllImport("__Internal")] internal static extern string HotoNumber(string value);
        [DllImport("__Internal", EntryPoint="HotoLanguageChanged")] internal static extern void Language(string code);
        [DllImport("__Internal")] internal static extern void HotoMusic(int track, float volume, int playing);
        // Streamed parts. Zero means the browser is still fetching that part.
        [DllImport("__Internal")] internal static extern int HotoPartSize(string part);
        [DllImport("__Internal")] internal static extern void HotoPartNeeded(string part);
        [DllImport("__Internal")] internal static extern void HotoPartCopy(string part, [Out] byte[] buffer);
        // Registers a full-size, zero-filled GL texture. The page fills it from the original pixels.
        [DllImport("__Internal")] internal static extern int HotoTexture(string key, int width, int height, int mips);
        [DllImport("__Internal")] internal static extern string HotoNextArt();
        [DllImport("__Internal")] internal static extern int HotoSceneReady(string location, float left, float right, int flags);
        [DllImport("__Internal")] internal static extern int HotoArtReady(string key);
        [DllImport("__Internal")] internal static extern int HotoJournalInUse();
        [DllImport("__Internal")] internal static extern void HotoStage(string phase);
        internal static readonly Startup Config = JsonUtility.FromJson<Startup>(HotoReady());
        static bool running;
        static int lastProgress, lastScore;
        static GameMode? previousMode;

        internal static void Begin(GameState state)
        {
            if (running) return;
            running = true;
            lastProgress = lastScore = -1;
            HotoSignal("start", 0);
            HotoSignal("levelStart", 1);
            Update(state);
        }

        internal static void Update(GameState state)
        {
            if (!running) return;
            // Only permanent goals count. An outstanding loan always blocks 100%.
            int progress = state.won ? 100 : Math.Min(95,
                (state.cured ? 40 : 0) + state.houseLevel * 20 +
                (state.difficulty != Difficulty.Easy && state.mortgageBalance == 0 ? 10 : 0) +
                (state.difficulty == Difficulty.Hard && state.sharkBalance == 0 ? 5 : 0));
            if (progress > lastProgress) HotoSignal("progress", lastProgress = progress);
            if (!state.terminal && state.score != lastScore) HotoSignal("score", lastScore = state.score);
        }

        internal static void Finish(GameState state)
        {
            if (!running) return;
            Update(state);
            HotoSignal("levelComplete", state.score);
            HotoSignal("score", state.score);
            HotoSignal("complete", state.score);
            running = false;
        }

        internal static void Screen(GameMode mode)
        {
            if (previousMode == mode) return;
            previousMode = mode;
            HotoSignal(mode.ToString(), 0);
        }
        internal static void Exit() { HotoSignal("exit", 0); running = false; }
    }
}
#endif
