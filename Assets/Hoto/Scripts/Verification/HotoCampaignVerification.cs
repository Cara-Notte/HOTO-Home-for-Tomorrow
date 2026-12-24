#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hoto
{
    /// <summary>
    /// Opt-in, normal-clock campaign runner. Walks and interacts through the actual Input System;
    /// action confirmations call the same public controller method as the UI buttons.
    /// Never edits campaign state, teleports, calls simulation actions/skips, or changes clock speed.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class HotoCampaignVerification : MonoBehaviour
    {
        const float MaximumSeconds = 40 * 60;
        readonly StringBuilder journal = new StringBuilder();
        readonly List<string> runtimeErrors = new List<string>();
        GameController game;
        Keyboard keyboard;
        string reportDirectory, isolatedSaves;
        string phase = "Starting";
        float bootTime, campaignStart;
        float nextHeartbeat, largestFrameGap, observedPlaySeconds;
        bool finished, began;
        int productiveDays;
        float lowestChildHealth = 100, lowestMomHealth = 100, lowestHunger = 100;

#if !UNITY_WEBGL || UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
#endif
        static void LaunchIfRequested()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            if (Array.IndexOf(arguments, "-hoto-campaign-test") < 0) return;
            if (FindAnyObjectByType<HotoCampaignVerification>() != null) return;
            new GameObject("HOTO Normal Clock Campaign Verification").AddComponent<HotoCampaignVerification>();
        }

        void Start()
        {
            bootTime = Time.realtimeSinceStartup;
            reportDirectory = Argument("-hoto-report-dir") ?? Path.Combine(Application.persistentDataPath, "Verification");
            reportDirectory = Path.GetFullPath(reportDirectory);
            Directory.CreateDirectory(reportDirectory);
            isolatedSaves = Path.Combine(reportDirectory, "campaign-test-save-" + Guid.NewGuid().ToString("N"));
            SaveStore.DirectoryOverride = isolatedSaves;
            Application.logMessageReceived += OnLog;
            Log("HOTO AUTOMATED NORMAL-CLOCK CAMPAIGN");
            Log("UTC start: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
            Log("Movement and E use an Input System synthetic keyboard. Modal confirmations use GameController.Perform, the UI callback. This is automation, not a human or native-mouse playtest.");
            Log("No campaign-state edits, teleports, direct simulation calls, clock acceleration or free money. Normal 06:00–22:00 active days, ordinary sleep until morning; final victory ends immediately.");
            Log("Isolated save directory: " + isolatedSaves);
            StartCoroutine(GuardedCampaign());
        }

        static string Argument(string key)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        // Flatten nested iterators so failures from any navigation/action step reach the report.
        IEnumerator GuardedCampaign()
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(Campaign());
            while (stack.Count > 0 && !finished)
            {
                bool moved = false;
                object current = null;
                Exception error = null;
                try { moved = stack.Peek().MoveNext(); if (moved) current = stack.Peek().Current; }
                catch (Exception caught) { error = caught; }
                if (error != null) { Finish(false, error.Message + "\n" + error.StackTrace); break; }
                if (!moved) { stack.Pop(); continue; }
                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }
        }

        IEnumerator Campaign()
        {
            for (int frame = 0; frame < 120 && game == null; frame++)
            { game = FindAnyObjectByType<GameController>(); yield return null; }
            Require(game != null && game.World != null, "GameController/world did not initialize.");
            keyboard = InputSystem.AddDevice<Keyboard>("Hoto Campaign Verification Keyboard");
            // This opt-in automation owns only this process's input. Unrelated desktop typing
            // must not switch Keyboard.current or pause/steer the campaign being measured.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var otherDevices = new List<InputDevice>(InputSystem.devices);
            foreach (var device in otherDevices)
                if (device != keyboard && (device is Keyboard || device is Mouse || device is Gamepad)) InputSystem.DisableDevice(device);
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            game.NewGame();
            Require(game.Mode == GameMode.DifficultyChoice, "New Game did not open difficulty choice.");
            game.ChooseDifficulty(Difficulty.Easy);
            Require(game.Mode == GameMode.CharacterChoice, "New Game did not open character choice.");
            game.ChooseCharacter("Girl");
            for (int page = 0; page < 4; page++) game.NextPage();
            Require(game.Mode == GameMode.TutorialChoice, "Easy prologue did not offer practice.");
            game.BeginDayOne();
            Require(game.Mode == GameMode.Playing, "Skipping practice did not start Day 1.");
            // This fixed route depends on normal gathering, prices, recovery and shop hours.
            game.Sim.DrawDailyEvent = () => DailyEvent.BankFreeze;
            Log("Daily event fixture: Bank Freeze on each wake. This route never withdraws savings.");
            campaignStart = Time.realtimeSinceStartup;
            began = true;
            nextHeartbeat = Time.realtimeSinceStartup + 15;
            Log("Test input isolation: other keyboards, mice and gamepads are disabled within this player process; background focus changes do not disable the synthetic keyboard.");
            Log($"Configuration: exploration {game.Config.explorationMinutesPerSecond:0.000} game min/sec; movement {game.Config.movementSpeed:0.00}; action animation {game.Config.actionAnimationSeconds:0.00} sec.");
            Snapshot("New Game");

            // First-day tutorial: provide full care before the first outing.
            yield return OpenTarget("Mom");
            yield return Confirm("Feed");
            yield return Confirm("Medicine");
            yield return CloseModal();

            for (productiveDays = 1; productiveDays <= 16 && !game.State.terminal; productiveDays++)
            {
                SetPhase("Day " + game.State.Day + " morning preparation");
                if (game.State.hunger <= 60) yield return Eat();

                // Bedtime care normally leaves ~16 hours at 06:00, sufficient for the outing.
                // Refresh only genuinely short coverage; do not consume a second daily ration by habit.
                if (!game.State.cured && (game.State.mealCoverage < 8 * 60 || game.State.medicineCoverage < 8 * 60))
                {
                    yield return OpenTarget("Mom");
                    if (game.State.mealCoverage < 8 * 60) yield return Confirm("Feed");
                    if (!game.State.cured && game.State.medicineCoverage < 8 * 60)
                    {
                        Require(game.State.medicine > 0, "No medicine available before the outing.");
                        yield return Confirm("Medicine");
                    }
                    yield return CloseModal();
                }

                SetPhase("Day " + game.State.Day + " wood gathering");
                yield return OpenTarget("Wood");
                while (game.State.woodActions < game.Config.woodQuota) yield return Gather("Wood");
                yield return CloseModal();

                SetPhase("Day " + game.State.Day + " fishing");
                yield return OpenTarget("Fish");
                while (game.State.fishActions < game.Config.fishQuota) yield return Gather("Fish");
                yield return CloseModal();

                SetPhase("Day " + game.State.Day + " trading");
                yield return OpenTarget("Merchant");
                // Reserve the two complete recipes that fund this household's two daily meals.
                if (game.State.wood > 2) yield return Confirm("SellWood", game.State.wood - 2);
                if (game.State.fish > 2) yield return Confirm("SellFish", game.State.fish - 2);
                yield return CloseModal();

                if (!game.State.cured && game.State.medicine == 0)
                {
                    yield return OpenTarget("Clinic");
                    yield return Confirm("BuyMedicine");
                    yield return CloseModal();
                }

                SetPhase("Day " + game.State.Day + " paid job");
                if (game.State.jobDay != game.State.Day)
                { yield return OpenTarget("Job"); yield return Confirm("Job"); yield return CloseModal(); }

                if (!game.State.cured && game.State.money >= game.Config.cureCost + 24)
                {
                    SetPhase("Clinic treatment");
                    yield return OpenTarget("Clinic");
                    yield return Confirm("Cure");
                    if (game.State.terminal) break;
                    yield return CloseModal();
                }

                SetPhase("Day " + game.State.Day + " cooking");
                yield return OpenTarget("Cook");
                yield return Confirm("Cook");
                yield return Confirm("Cook");
                yield return CloseModal();
                if (game.State.hunger <= 60) yield return Eat();

                bool firstUpgrade = game.State.houseLevel == 0 && game.State.money >= game.Config.upgrade1Cost + 24;
                bool finalUpgrade = game.State.cured && game.State.houseLevel == 1 && game.State.money >= game.Config.upgrade2Cost + 24;
                if (firstUpgrade || finalUpgrade)
                {
                    SetPhase("House upgrade");
                    yield return OpenTarget("House");
                    yield return Confirm("Upgrade");
                    if (game.State.terminal) break;
                    yield return CloseModal();
                }

                // Use the brief's normal 06:00–22:00 active day. This is ordinary unpaused
                // game time at home, not a real-time delay added to meet the pacing target.
                SetPhase("Day " + game.State.Day + " evening at home until 22:00");
                int activeDay = game.State.Day;
                while (!game.State.terminal && game.State.Day == activeDay && game.State.totalMinutes % 1440 < 22 * 60)
                {
                    Require(game.Mode == GameMode.Playing,
                        "Evening clock was interrupted by " + game.Mode + "; panel " + game.ActivePanel + ".");
                    Require(game.State.location == "Interior", "Evening test route left home unexpectedly.");
                    if (game.State.hunger <= 30) yield return Eat();
                    yield return null;
                }
                Require(!game.State.terminal, "Campaign ended before bedtime: " + game.State.endReason);

                SetPhase("Day " + game.State.Day + " bedtime care");
                yield return OpenTarget("Mom");
                float untilMorning = game.Sim.SleepMinutes();
                if (!game.State.cured && game.State.mealCoverage < untilMorning + 8 * 60) yield return Confirm("Feed");
                if (!game.State.cured && game.State.medicineCoverage < untilMorning + 8 * 60)
                {
                    Require(game.State.medicine > 0, "No medicine for overnight care; clinic route did not reserve a dose.");
                    yield return Confirm("Medicine");
                }
                yield return CloseModal();
                if (game.State.hunger <= 60) yield return Eat();
                Snapshot("Before sleep, productive day " + productiveDays);

                SetPhase("Day " + game.State.Day + " sleep");
                yield return OpenTarget("Sleep");
                yield return Confirm("Sleep");
                Require(game.ActivePanel == GameSimulation.EventPanel, "Missing wake-up event.");
                yield return CloseModal();
                Snapshot("After sleep");
            }

            Require(game.State.terminal && game.State.won && game.Mode == GameMode.Victory,
                "No victory after route: " + game.State.endReason);
            Snapshot("VICTORY");
            Log("Productive days: " + productiveDays);
            SetPhase("Capturing victory evidence");
            ScreenCapture.CaptureScreenshot(Path.Combine(reportDirectory, "campaign-victory.png"));
            for (int frame = 0; frame < 8; frame++) yield return null;
            Finish(true, "Victory reached through normal-clock exploration, actual movement/interaction input and ordinary confirmed household actions.");
        }

        IEnumerator Eat()
        {
            yield return CloseModal();
            yield return Pulse(Key.I);
            Require(game.Mode == GameMode.Modal && game.ActivePanel == "Inventory", "I did not open the bag.");
            game.OpenMealConfirmation();
            Require(game.ActivePanel == "Eat", "The bag did not open the meal confirmation.");
            yield return Confirm("Eat");
            yield return CloseModal();
        }

        IEnumerator OpenTarget(string kind)
        {
            yield return CloseModal();
            bool insideTarget = (kind == "Mom" && (!game.State.cured || !game.Sim.MotherOutside)) || kind == "Cook" || kind == "Sleep" || kind == "House" || kind == "Storage" || kind == "DoorExit";
            if (insideTarget && game.State.location != "Interior")
            {
                yield return WalkTo("DoorEnter");
                yield return Pulse(Key.E);
                Require(game.State.location == "Interior", "E at front door did not enter home.");
            }
            else if (!insideTarget && game.State.location == "Interior")
            {
                yield return WalkTo("DoorExit");
                yield return Pulse(Key.E);
                Require(game.State.location != "Interior", "E at interior door did not exit home.");
            }
            yield return WalkTo(kind);
            yield return Pulse(Key.E);
            if (kind == "Wood" || kind == "Fish")
            {
                while (game.Mode == GameMode.Action) yield return null;
                Require(game.Mode == GameMode.Playing, "Direct gathering returns to exploration.");
                yield break;
            }
            Require(game.Mode == GameMode.Modal && game.ActivePanel == kind,
                $"E did not open {kind}; mode {game.Mode}; panel {game.ActivePanel}; nearest {game.World.NearestKind}.");
        }

        IEnumerator WalkTo(string kind)
        {
            Require(game.WorldRunning, "Cannot walk during " + game.Mode);
            HotoTarget target = null;
            foreach (var candidate in FindObjectsByType<HotoTarget>(FindObjectsInactive.Exclude))
                if (candidate.Kind == kind && candidate.enabled) { target = candidate; break; }
            Require(target != null, "Active interaction target missing: " + kind);
            Vector2 anchor = target.WorldAnchor;
            // The clear lower lane passes below town counters, trees and bedroom furniture.
            // Approach sleep slightly left so the cooking point cannot win nearest-target selection.
            yield return MoveAxis(false, -1.5f);
            yield return MoveAxis(true, anchor.x + (kind == "Sleep" ? -.2f : 0));
            for (int frame = 0; frame < 3; frame++) yield return null;
            Require(game.World.NearestKind == kind,
                $"Wrong nearest target for {kind}: {game.World.NearestKind}; player {game.World.PlayerTransform.position}; anchor {anchor}.");
        }

        IEnumerator MoveAxis(bool horizontal, float destination)
        {
            float start = Time.realtimeSinceStartup;
            while (true)
            {
                Require(game.WorldRunning, "Movement interrupted by " + game.Mode + ": " + game.State.endReason);
                Vector3 position = game.World.PlayerTransform.position;
                float difference = destination - (horizontal ? position.x : position.y);
                if (Mathf.Abs(difference) <= .1f) break;
                Require(Time.realtimeSinceStartup - start < 35,
                    $"Movement stuck on {(horizontal ? "x" : "y")} toward {destination:0.00}; at {position}.");
                Key key = horizontal ? (difference > 0 ? Key.D : Key.A) : (difference > 0 ? Key.W : Key.S);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        IEnumerator Pulse(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        IEnumerator CloseModal()
        {
            if (game.Mode == GameMode.Modal) yield return Pulse(Key.Escape);
            Require(game.Mode == GameMode.Playing || game.Mode == GameMode.Victory,
                "Cannot return to exploration from " + game.Mode);
        }

        IEnumerator Gather(string kind)
        {
            Require(game.Mode == GameMode.Playing, "Gathering requires exploration.");
            Require(game.CanPerform(kind), "Gathering is unavailable: " + kind);
            yield return Pulse(Key.E);
            float deadline = Time.realtimeSinceStartup + 20;
            while (game.Mode == GameMode.Action && Time.realtimeSinceStartup < deadline) yield return null;
            Require(game.Mode == GameMode.Playing, "Gathering did not return to exploration.");
        }

        IEnumerator Confirm(string action, int quantity = 1)
        {
            Require(game.Mode == GameMode.Modal, action + " confirmation has no open interaction panel.");
            Require(game.CanPerform(action, quantity), action + " unavailable: " + game.Describe(action, quantity));
            game.Perform(action, quantity);
            float start = Time.realtimeSinceStartup;
            while (game.Mode == GameMode.Action)
            {
                Require(Time.realtimeSinceStartup - start < 20, "Action never completed: " + action);
                yield return null;
            }
            Require(game.Mode == GameMode.Modal || game.Mode == GameMode.Victory || (action == "Sleep" && game.Mode == GameMode.Playing),
                action + " ended in " + game.Mode + ": " + game.State.endReason);
            Require(!game.State.terminal || game.State.won, "Campaign failed during " + action + ": " + game.State.endReason);
            Log($"Action {action} x{quantity} | day {game.State.Day} {Clock()} | coins {game.State.money} | meals {game.State.meals} | medicine {game.State.medicine}");
        }

        void Update()
        {
            if (finished) return;
            if (game != null && began)
            {
                largestFrameGap = Mathf.Max(largestFrameGap, Time.unscaledDeltaTime);
                if (game.WorldRunning) observedPlaySeconds += Mathf.Min(Time.unscaledDeltaTime, .2f);
                lowestChildHealth = Mathf.Min(lowestChildHealth, game.State.childHealth);
                lowestMomHealth = Mathf.Min(lowestMomHealth, game.State.momHealth);
                lowestHunger = Mathf.Min(lowestHunger, game.State.hunger);
                if (Time.realtimeSinceStartup >= nextHeartbeat)
                {
                    nextHeartbeat = Time.realtimeSinceStartup + 15;
                    Snapshot("Heartbeat; mode " + game.Mode + "; panel " + game.ActivePanel + "; phase " + phase);
                }
            }
            if (runtimeErrors.Count > 0) Finish(false, "Runtime error: " + runtimeErrors[0]);
            else if (Time.realtimeSinceStartup - bootTime > MaximumSeconds) Finish(false, "40-minute timeout during " + phase);
        }

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                runtimeErrors.Add(condition + "\n" + stackTrace);
        }

        void SetPhase(string value) { phase = value; Log("PHASE: " + value); }
        void Require(bool condition, string reason) { if (!condition) throw new InvalidOperationException(reason); }
        string Clock()
        {
            int minute = Mathf.FloorToInt(game.State.totalMinutes % 1440);
            return (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
        }
        void Snapshot(string label)
        {
            var state = game.State;
            Log($"SNAPSHOT {label} | elapsed {Time.realtimeSinceStartup - campaignStart:0.0}s | frame {Time.frameCount}; focus {Application.isFocused} | day {state.Day} {Clock()} | {state.location} ({state.playerX:0.00},{state.playerY:0.00}) | health child/Mom {state.childHealth:0.0}/{state.momHealth:0.0} | hunger {state.hunger:0.0} | energy {state.energy:0.0} | care meal/medicine {state.mealCoverage / 60:0.0}/{state.medicineCoverage / 60:0.0}h | wood/fish/meals/medicine {state.wood}/{state.fish}/{state.meals}/{state.medicine} | coins {state.money} | earned/spent {state.moneyEarned}/{state.moneySpent} | score {state.score} | house {state.houseLevel} | cured {state.cured}");
        }
        void Log(string line)
        {
            journal.AppendLine(line);
            if (!string.IsNullOrEmpty(reportDirectory)) File.WriteAllText(Path.Combine(reportDirectory, "campaign-progress.txt"), journal.ToString());
        }

        void Finish(bool success, string reason)
        {
            if (finished) return;
            finished = true;
            if (game != null && began) Snapshot("Final; mode " + game.Mode + "; panel " + game.ActivePanel);
            float seconds = began ? Time.realtimeSinceStartup - campaignStart : 0;
            if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Log("RESULT: " + (success ? "PASS" : "FAIL"));
            Log(reason);
            Log("Measured wall seconds from character selection: " + seconds.ToString("0.00", CultureInfo.InvariantCulture));
            Log("Measured wall minutes: " + (seconds / 60).ToString("0.00", CultureInfo.InvariantCulture));
            Log("Largest rendered-frame gap: " + largestFrameGap.ToString("0.00", CultureInfo.InvariantCulture) + "s; observed exploration update seconds: " + observedPlaySeconds.ToString("0.00", CultureInfo.InvariantCulture));
            Log("15–30-minute target: " + (success && seconds >= 900 && seconds <= 1800 ? "WITHIN TARGET" : "NOT ESTABLISHED / OUTSIDE TARGET"));
            Log($"Lowest observed child/Mom health: {lowestChildHealth:0.0}/{lowestMomHealth:0.0}; hunger {lowestHunger:0.0}.");
            Log("Runtime errors: " + runtimeErrors.Count);
            Log("Limitation: route is scripted and confirmations call controller UI callbacks. Human comprehension, native mouse input and subjective pacing remain unverified by this run.");
            File.WriteAllText(Path.Combine(reportDirectory, "campaign-results.txt"), journal.ToString());
            Application.logMessageReceived -= OnLog;
            // Keep the isolated save target until process quit so GameController.OnApplicationQuit
            // cannot overwrite a user's campaign after a failed verification.
            Application.Quit(success ? 0 : 1);
        }
    }
}
#endif
