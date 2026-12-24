#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Hoto
{
    public sealed partial class HotoRuntimeVerification
    {
        IEnumerator MusicPlayback()
        {
            game.Sounds.Music = 1;
            var audio = game.UI.GetComponents<AudioSource>();
            Assert(audio.Length == 7 && audio[0].clip.name == "Diary", "Title and six area scores are loaded.");
            yield return BeginCampaign("Boy");
            foreach (var (track, location, x) in new[] {
                ("Cottage", "Interior", 0), ("Garden", "Exterior", 0), ("Woodland", "Exterior", -14),
                ("Shore", "Exterior", -27), ("Market", "Exterior", 19), ("Bank", "BankInterior", 0) })
            {
                game.SetLocation(location, x, -1.5f);
                var source = Array.Find(audio, a => a.clip.name == track);
                yield return new WaitForSecondsRealtime(.45f);
                Assert(source.isPlaying && source.volume > 0 && Array.Exists(audio, a => a != source && a.volume > 0),
                    track + " overlaps the previous score during the transition.");
                yield return new WaitForSecondsRealtime(1.6f);
                Assert(source.isPlaying && source.loop && source.volume > .3f &&
                    Array.TrueForAll(audio, a => a == source || (a.volume == 0 && !a.isPlaying)),
                    track + " plays alone at exploration volume.");
            }
            foreach (var source in audio)
            {
                var clip = source.clip;
                var samples = new float[clip.samples * clip.channels];
                Assert(clip.channels == 2 && clip.length > 40 && clip.GetData(samples, 0), clip.name + " stereo PCM is readable.");
                float peak = 0;
                foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
                Assert(peak > .1f && peak < 1, clip.name + " has audible, unclipped samples.");
                for (int j = 0; j < clip.channels; j++)
                    Assert(Mathf.Abs(samples[j] - samples[samples.Length - clip.channels + j]) < .02f,
                        clip.name + " loop joins smoothly on channel " + j);
            }
            game.PauseGame();
            yield return new WaitForSecondsRealtime(1);
            Assert(Array.Exists(audio, a => a.clip.name == "Bank" && Mathf.Abs(a.volume - .18f) < .01f),
                "Pause softens the active score.");
        }

        IEnumerator WildlifePlayback()
        {
            game.Sounds.Sfx = 1;
            yield return BeginCampaign("Boy");
            var voices = FindTransform("Outdoor").GetComponents<AudioSource>();
            AudioSource Playing(string name) => Array.Find(voices, a =>
                a.isPlaying && a.volume > 0 && a.clip.name.StartsWith(name + "_", StringComparison.Ordinal));
            bool Silent() => Array.TrueForAll(voices, a => !a.isPlaying);
            IEnumerator AwaitCue(string name, float timeout)
            {
                float deadline = Time.realtimeSinceStartup + timeout;
                while (Playing(name) == null && Time.realtimeSinceStartup < deadline) yield return null;
            }
            Assert(voices.Length == 2 && Silent(), "Wildlife has two quiet voices indoors.");
            foreach (AnimalSound cue in Enum.GetValues(typeof(AnimalSound)))
                for (int i = 0; i < 3; i++)
                {
                    var clip = Resources.Load<AudioClip>($"HotoCalls/{cue}_{i}");
                    float peak = DiarySoundPeak(clip, 0, clip.length);
                    Assert(peak > .03f && peak < .99f, clip.name + " is audible and unclipped.");
                }

            game.State.totalMinutes = 720;
            var hen = FindTransform("West Garden Chicken");
            game.SetLocation("Exterior", hen.position.x + 1.5f, -1.75f);
            yield return AwaitCue("Chicken", .5f);
            Assert(Playing("Chicken") != null && Playing("Chicken").panStereo < 0, "A nearby hen clucks on the left.");
            game.PauseGame();
            yield return Frames(2);
            Assert(Silent(), "Pause stops animal calls.");
            game.ResumeGame();
            foreach (var (name, sound) in new[] { ("Market Cat", "Cat"), ("Workshop Pigeon", "Wings"),
                ("Woodland Deer", "Deer"), ("Woodland Rabbit", "Rabbit"), ("Woodland Squirrel", "Squirrel"),
                ("West Strand Crab", "Crab") })
            {
                var animal = FindTransform(name);
                game.SetLocation("Exterior", animal.position.x, animal.position.y - .3f);
                yield return AwaitCue(sound, .5f);
                Observe(Playing(sound) != null, $"{name} makes a sound when approached. Animal {animal.position}, player {game.World.PlayerTransform.position}");
                if (sound == "Wings")
                {
                    yield return new WaitForSecondsRealtime(.35f);
                    Observe(animal.Find("Animal Sprite").localPosition.y > 0 && Playing(sound) != null,
                        "Wingbeats accompany the pigeon's ascent.");
                }
                game.SetLocation("Interior", 0, -2);
                yield return null;
                Assert(Silent(), "Entering home stops " + sound);
            }
            game.State.totalMinutes = 21 * 60;
            game.SetLocation("Exterior", -16, -1.4f);
            yield return AwaitCue("Owl", 5);
            Assert(Playing("Owl") != null, "The perched owl hoots after dark.");
            game.Sounds.Sfx = 0;
            yield return Frames(2);
            Assert(Silent(), "Muting effects stops the owl.");
            game.SetLocation("Exterior", -28, -.6f);
            yield return Frames(3);
            Assert(Silent(), "Muted coastal wildlife stays silent.");
            game.Sounds.Sfx = 1;
            yield return AwaitCue("Gull", 6);
            Assert(Playing("Gull") != null, "A gull calls over the pier.");
            yield return AwaitCue("Dolphin", 17);
            Assert(Playing("Dolphin") != null && FindTransform("Takeoff Splash").GetComponent<SpriteRenderer>().enabled,
                "A whistle coincides with a dolphin breach.");
            yield return AwaitCue("Splash", 1.3f);
            Assert(Playing("Splash") != null && FindTransform("Landing Splash").GetComponent<SpriteRenderer>().enabled,
                "The water impact coincides with re-entry.");
        }

        IEnumerator SoundEffects()
        {
            var voices = game.GetComponents<AudioSource>();
            var scores = game.UI.GetComponents<AudioSource>();
            var diary = game.UI.transform.Find("HotoCanvas/MainMenu/DiarySounds").GetComponent<AudioSource>();
            AudioSource Active(Sound sound) => Array.Find(voices, v =>
                v.isPlaying && v.volume > 0 && v.clip != null &&
                (v.clip.name == "HOTO " + sound || v.clip.name.StartsWith(sound + "_", StringComparison.Ordinal)));
            bool Playing(Sound sound) => Active(sound) != null;

            yield return Resolution(new Vector2Int(1280, 720));
            game.UI.OpenDiary(false, true);
            Click("TitleSettingsButton");
            var music = GameObject.Find("MusicVolumeSlider").GetComponent<Slider>();
            var sfx = GameObject.Find("SFXVolumeSlider").GetComponent<Slider>();
            Assert(music.navigation.selectOnDown == sfx && sfx.navigation.selectOnUp == music &&
                sfx.navigation.selectOnDown.name == "LanguageDropdown", "Both sliders and the language picker are keyboard accessible.");

            float oldMusic = PlayerPrefs.GetFloat(HotoSounds.MusicKey, -1);
            float oldSfx = PlayerPrefs.GetFloat(HotoSounds.SfxKey, -1);
            void Restore(string key, float level)
            {
                if (level < 0) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetFloat(key, level);
            }
            try
            {
                music.value = 0;
                sfx.value = 0;
                sfx.value = 65;
                Assert(Playing(Sound.Click), "SFX slider previews a click.");
                yield return Frames(3);
                Assert(scores[0].volume == 0 && scores[0].isPlaying && Mathf.Approximately(diary.volume, .84f * .65f),
                    "Music mute leaves diary and effects independently adjustable.");
                music.value = 40;
                yield return Capture("settings-audio");
                Assert(PlayerPrefs.GetFloat(HotoSounds.MusicKey) == .4f && PlayerPrefs.GetFloat(HotoSounds.SfxKey) == .65f,
                    "Separate preferences store both slider values.");
                sfx.value = 0;
                yield return Frames(3);
                Assert(scores[0].volume > 0 && diary.volume == 0 && Array.TrueForAll(voices, v => v.volume == 0),
                    "Effects mute silences all voices and diary without muting menu music.");
                sfx.value = 100;
                music.value = 100;
            }
            finally
            {
                Restore(HotoSounds.MusicKey, oldMusic);
                Restore(HotoSounds.SfxKey, oldSfx);
            }

            FindButton("SettingsBackButton", true).OnSubmit(new BaseEventData(EventSystem.current));
            Assert(Playing(Sound.Click), "Button submit starts click feedback.");
            yield return new WaitForSecondsRealtime(.2f);
            Assert(!game.UI.SettingsOpen, "Back closes settings.");
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
            {
                game.Sounds.Play(sound);
                Assert(Playing(sound), sound + " plays.");
                var clip = Active(sound).clip;
                float peak = DiarySoundPeak(clip, 0, clip.length);
                Assert(peak > .03f && peak < .99f, sound + " has audible, unclipped samples.");
            }
            foreach (var voice in voices) voice.Stop();
            yield return BeginCampaign("Boy");
            yield return new WaitForSecondsRealtime(.55f);
            var room = Array.Find(scores, score => score.clip.name == "Cottage");
            Assert(room.isPlaying && room.volume > 0, "The cottage score plays indoors.");
            game.PauseGame();
            Click("PausedSettingsButton");
            Assert(game.UI.SettingsOpen && music.value == 100 && sfx.value == 100, "Pause uses the same settings.");
            try
            {
                sfx.value = 0;
                yield return Frames(3);
                Assert(room.volume > 0 && Array.TrueForAll(voices, v => v.volume == 0), "SFX mute leaves the cottage score playing.");
                sfx.value = 100;
            }
            finally { Restore(HotoSounds.SfxKey, oldSfx); }
            Click("SettingsBackButton");
            game.ResumeGame();

            foreach (string toggle in new[] { "ToggleStatsButton", "ToggleToDoButton" })
            {
                Click(toggle);
                bool expanded = Playing(Sound.Expand);
                Assert(expanded || Playing(Sound.Collapse), toggle + " has feedback.");
                yield return new WaitForSecondsRealtime(.35f);
                Click(toggle);
                Assert(Playing(expanded ? Sound.Collapse : Sound.Expand), toggle + " reverses feedback.");
                yield return new WaitForSecondsRealtime(.35f);
            }

            yield return VerifySteps(voices);

            IEnumerator CheckAction(string action, Sound cue, Sound? finish = null)
            {
                if (action is "Wood" or "Fish" or "Rest") game.Interact(action);
                else game.Perform(action);
                Assert(game.Mode == GameMode.Action, action + " starts.");
                bool heard = false, landed = false;
                AudioClip lastHit = null;
                int hits = 0;
                float lastProgress = -1;
                while (game.Mode == GameMode.Action)
                {
                    var source = Active(cue);
                    heard |= source != null;
                    if (action == "Wood" && source != null && source.clip != lastHit)
                    {
                        Assert(game.ActionProgress - lastProgress > .24f &&
                            Mathf.Abs(game.ActionProgress - (hits + .5f) / 3) < .09f,
                            "Chop " + (hits + 1) + " matches the strike frame with a distinct take.");
                        hits++;
                        lastProgress = game.ActionProgress;
                        lastHit = source.clip;
                    }
                    if (action == "Fish" && Playing(Sound.Bobber) && game.ActionProgress >= .71f) landed = true;
                    yield return null;
                }
                Assert(heard, action + " plays " + cue + " during animation.");
                if (action == "Wood") Assert(hits == 3 && game.State.woodActions == 1,
                    "Three spaced strikes consume one action.");
                if (action == "Fish") Assert(landed, "The float splashes between cast and catch.");
                if (finish.HasValue) Assert(Playing(finish.Value), action + " ends with " + finish.Value + ".");
            }

            game.Interact("DoorExit");
            Assert(Playing(Sound.Door), "Door transition has feedback.");
            yield return CheckAction("Wood", Sound.Chop, Sound.Pickup);
            yield return CheckAction("Fish", Sound.Cast, Sound.Splash);
            game.State.dailyEvent = DailyEvent.Downpour;
            yield return CheckAction("Fish", Sound.Cast, Sound.Splash);
            game.State.dailyEvent = DailyEvent.None;
            game.State.energy = 25;
            yield return CheckAction("Rest", Sound.Rest);
            game.Interact("Cook");
            yield return CheckAction("Cook", Sound.Cook, Sound.Dish);
            game.CloseModal();
            game.State.hunger = 40;
            game.OpenInventory();
            game.OpenMealConfirmation();
            yield return CheckAction("Eat", Sound.Eat);
            game.CloseModal();
            game.State.totalMinutes = 720;
            game.State.money = 0;
            game.Interact("Merchant");
            game.Perform("BuyMeal");
            Assert(game.Mode == GameMode.Modal && !Playing(Sound.Buy), "Unaffordable trade plays no payment.");
            game.State.money = 200;
            foreach (string action in new[] { "BuyMeal", "SellMeal" })
            {
                game.Perform(action);
                Assert(game.Mode == GameMode.Action, action + " starts.");
                while (game.Mode == GameMode.Action) yield return null;
                Assert(Playing(action == "BuyMeal" ? Sound.Buy : Sound.Sell), action + " confirms payment.");
            }
            game.CloseModal();
            game.Interact("Sleep");
            yield return CheckAction("Sleep", Sound.Sleep, Sound.Wake);
        }

        IEnumerator VerifySteps(AudioSource[] voices)
        {
            bool IsStep(AudioSource v) => v.isPlaying && v.clip != null && v.clip.name.StartsWith("Step");
            foreach (var (location, x, y, surface) in new[]
            {
                ("Interior", 2.4f, -2f, Sound.StepHome), ("Interior", -.5f, -1f, Sound.StepRug),
                ("Interior", -.6f, -2.55f, Sound.StepRug), ("BankInterior", 2.5f, -2f, Sound.StepBank),
                ("BankInterior", -.7f, -1.3f, Sound.StepRug), ("Exterior", -28f, -.62f, Sound.StepPier),
                ("Exterior", -29f, -2f, Sound.StepSand), ("Exterior", -14f, -2.6f, Sound.StepLeaves),
                ("Exterior", 2f, -2.6f, Sound.StepGrass), ("Exterior", 2f, -1.4f, Sound.StepDirt),
                ("Exterior", 33f, -1.4f, Sound.StepDirt)
            })
            {
                game.SetLocation(location, x, y);
                yield return Frames(3);
                Assert(!Array.Exists(voices, IsStep), "No step on arrival at " + location + " " + x + ", " + y);
                Queue(Key.D);
                float until = Time.unscaledTime + .55f;
                while (!Array.Exists(voices, IsStep) && Time.unscaledTime < until) yield return null;
                Queue();
                var step = Array.Find(voices, IsStep);
                Assert(step != null && step.clip.name.StartsWith(surface + "_") && step.volume > 0,
                    location + " plays " + surface + " underfoot.");
                yield return new WaitForSecondsRealtime(.45f);
            }
            // A single destination must switch material on the way, without a second click.
            game.SetLocation("Interior", -.65f, -1.24f);
            yield return Frames(3);
            var mouse = InputSystem.AddDevice<Mouse>("FootstepTestMouse");
            try
            {
                Vector2 target = game.World.WorldCamera.WorldToScreenPoint(new Vector3(4.15f, -1.24f, 0));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = target }.WithButton(MouseButton.Left));
                yield return Frames(2);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = target });
                bool rug = false, boards = false;
                float deadline = Time.unscaledTime + 2.2f;
                while (Time.unscaledTime < deadline && !boards)
                {
                    foreach (var v in voices)
                    {
                        if (!IsStep(v)) continue;
                        if (v.clip.name.StartsWith("StepRug_")) rug = true;
                        if (rug && v.clip.name.StartsWith("StepHome_")) boards = true;
                    }
                    yield return null;
                }
                Assert(boards, "A single click walks from the cottage rug onto audible wooden boards.");
                game.PauseGame();
                yield return new WaitForSecondsRealtime(.48f);
                Assert(!Array.Exists(voices, IsStep), "Paused travel starts no further steps.");
                game.ResumeGame();
            }
            finally { InputSystem.RemoveDevice(mouse); }

            game.SetLocation("Exterior", HotoWorld.OutdoorMaxX - .45f, -1.5f);
            yield return Hold(1, Key.D);
            Assert(!Array.Exists(voices, IsStep), "Walking into a boundary falls silent.");
            game.Sounds.Sfx = 0;
            yield return Hold(.5f, Key.A);
            Assert(!Array.Exists(voices, IsStep), "Muted movement starts no clips.");
            game.Sounds.Sfx = 1;
            game.SetLocation("Interior", 0, -2f);
        }
    }
}
#endif
