using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hoto
{
    public enum GameMode { MainMenu, DifficultyChoice, CharacterChoice, Playing, Modal, Paused, Action, Victory, Defeat, Opening, TutorialChoice, TutorialComplete }

    [DefaultExecutionOrder(-100)]
    public sealed partial class GameController : MonoBehaviour
    {
        internal const string DebugPanelKey = "Debug";
        GameConfig baseConfig;
        public GameConfig Config => Sim?.Config ?? baseConfig;
        public Difficulty SelectedDifficulty { get; private set; }
        internal GameConfig Preview(Difficulty difficulty) => baseConfig.ForDifficulty(difficulty);
        public GameState State { get; private set; }
        public GameSimulation Sim { get; private set; }
        public GameMode Mode { get; private set; } = GameMode.MainMenu;
        internal HotoLanguage Language { get; private set; }
        public string ActivePanel { get; private set; } = "";
        public string Message { get; private set; } = "Welcome home. A better tomorrow begins with small, steady choices.";
        public string ActionLabel { get; private set; } = "";
        public string ActionKind { get; private set; } = "";
        public float ActionProgress { get; private set; }
        public bool HasContinue { get; private set; }
        public string ContinueDetail { get; private set; }
        public bool WorldRunning => Mode == GameMode.Playing && !Streaming;
        // Only the browser player streams scenery. Desktop art is always resident.
        internal bool Streaming { get; private set; }
        public bool AnimationRunning => Mode == GameMode.Playing || Mode == GameMode.Action;
        internal bool DebugPanelOpen => Mode == GameMode.Modal && ActivePanel == DebugPanelKey;
        internal bool DebugTimeFrozen { get; private set; }
        internal int MinuteOfDay => (int)(State.totalMinutes % 1440f);
        public string InteractionPrompt => world != null ? world.Prompt : "";
        public HotoWorld World => world;
        public HotoUI UI => ui;
        internal HotoSounds Sounds { get; private set; }
        HotoWorld world;
        HotoUI ui;
        GameMode beforeHelp;
        string panelBeforeHelp;
        GameMode beforeDebug;
        string panelBeforeDebug;
        float lastAutosaveMinute;
        bool terminalHandled;
        bool hasActiveCampaign;
        static GameController instance;
        public string Objective
        {
            get
            {
                if (State == null) return "Care today. Build tomorrow.";
                if (State.hunger < 25) return "You are hungry. Eat a cooked meal from your bag.";
                if (State.cured && State.sharkBalance > 0)
                    return $"Pay the loan shark by the garden fence. {HotoText.CoinAmount(State.sharkBalance)} left.";
                if (State.cured && State.houseLevel >= 2 && State.mortgageBalance > 0)
                    return $"Pay the mortgage at the home board. {HotoText.CoinAmount(State.mortgageBalance)} left.";
                if (State.cured && State.houseLevel >= 2 && State.loanBalance > 0)
                    return $"Repay the remaining {HotoText.CoinAmount(State.loanBalance)} at the town bank.";
                if (State.cured) return $"Mom is healthy and independent. Improve the family home: {State.houseLevel}/2.";
                if (State.mealCoverage <= 0) return "Mom needs a meal. Return to her bed before her health declines.";
                if (!State.cured && State.medicineCoverage <= 0) return "Mom needs medicine. Buy it at the clinic and bring it to her bed.";
                if (State.tutorialStep < 1) return "First day: approach Mom's bed and prepare a meal and medicine [E].";
                if (State.tutorialStep < 2) return "Walk outside. Head left to gather wood in the forest or fish at the beach.";
                if (State.tutorialStep < 3) return "Take your resources to the merchant in town, to the right of home.";
                if (State.tutorialStep < 4) return "Return home, cook with fish + wood, care for Mom, then sleep.";
                return $"Tomorrow's home: {(State.cured ? "Mom cured" : "Save " + Config.cureCost + " coins for the clinic")} | House {State.houseLevel}/2";
            }
        }
        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.runInBackground = false;
            Application.targetFrameRate = -1;
            WebGLInput.captureAllKeyboardInput = false;
            gameObject.name = "HOTO Campaign";
#else
            Application.runInBackground = !Application.isMobilePlatform;
#if UNITY_ANDROID
            // 60 does not divide evenly into a 90 Hz phone screen, which would drop it to 45.
            Application.targetFrameRate = Mathf.Max(60, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));
#else
            Application.targetFrameRate = 60;
#endif
#endif
            Language = new HotoLanguage();
            Sounds = new HotoSounds(gameObject);
            baseConfig = LoadConfig();
            State = GameState.Create(Config, "Boy");
            Sim = new GameSimulation(Config, State);
            ReadContinueSlot();
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.HotoStage("awake");
            stream = gameObject.AddComponent<HotoWebStream>();
            stream.StartCoroutine(StreamVillage());
#else
            CreateScene();
#endif
        }
        void CreateScene()
        {
            CreateWorld();
            CreateInterface();
        }
        void CreateInterface()
        {
            ui = new GameObject("Interface").AddComponent<HotoUI>();
            ui.transform.SetParent(transform);
            ui.Initialize(this);
            Refresh();
        }
        void CreateWorld()
        {
            world = new GameObject("World").AddComponent<HotoWorld>();
            world.transform.SetParent(transform);
            world.Initialize(this);
            world.TranslateSigns();
            world.ApplyState();
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        HotoWebStream stream;
        Action afterStream;
        // The streamed Web journal can receive choices while WebAssembly is
        // still downloading. Only the game controller starts or resumes a run.
        [UnityEngine.Scripting.Preserve]
        public void BrowserJournal(string request)
        {
            if (Mode != GameMode.MainMenu || world == null || ui.SettingsOpen || string.IsNullOrEmpty(request)) return;
            ShowUnity(true);
            ui.OpenDiary(false, true);
            switch (request)
            {
                case "menu": return;
                case "continue": ContinueGame(); return;
                case "help": OpenHowToPlay(); return;
                case "settings": ui.OpenSettings(); return;
                case "quit": QuitGame(); return;
                case "compare": NewGame(); OpenGuide("CompareDifficulty"); return;
            }
            var parts = request.Split('|');
            if (parts.Length != 2 || (parts[0] != "Easy" && parts[0] != "Medium" && parts[0] != "Hard") ||
                (parts[1] != "Boy" && parts[1] != "Girl")) return;
            // The journal already showed these pages. Pass through them without drawing.
            handingOver = true;
            NewGame();
            ChooseDifficulty(parts[0] == "Easy" ? Difficulty.Easy :
                parts[0] == "Medium" ? Difficulty.Medium : Difficulty.Hard);
            ChooseCharacter(parts[1]);
            // Only sent on the final tap of the illustrated opening, including
            // the extra debt page on Hard. Keep the native tutorial and saves.
            StoryIndex = StoryLength - 1;
            handingOver = false;
            NextPage();
        }
        bool handingOver;
        internal bool Defer(Action action)
        {
            if (world!=null) return false;
            afterStream=action;
            SaverBridge.HotoStage("waiting");
            return true;
        }
        IEnumerator StreamVillage()
        {
            // Signs outside English use the multilingual face from the first frame.
            if (Language.Index != 0)
            {
                yield return HotoWebArt.LoadPart("fonts");
                AttachLanguages();
            }
            // The complete original world and interface. Pictures keep their real size and
            // are filled in place, nearest scenery first, so no stand-in scene is needed.
            // Someone who is still turning journal pages gets a frame between the long steps,
            // and the next step waits while a page is turning (JournalInUse 3).
            for (int reader = SaverBridge.HotoJournalInUse(); reader > 1; reader = SaverBridge.HotoJournalInUse() == 3 ? 3 : 0) yield return null;
            CreateWorld();
            SaverBridge.HotoStage("world");
            if (SaverBridge.HotoJournalInUse() != 0) world.WorldCamera.enabled = false;
            for (int reader = SaverBridge.HotoJournalInUse(); reader > 1; reader = SaverBridge.HotoJournalInUse() == 3 ? 3 : 0) yield return null;
            CreateInterface();
            if (SaverBridge.HotoJournalInUse() != 0) ShowUnity(false);
            Debug.Log("HOTO village active, language " + HotoLanguage.Codes[Language.Index]);
            SaverBridge.HotoStage("built");
            while (SaverBridge.HotoArtReady("") == 0) yield return null;
            yield return new WaitForEndOfFrame();
            SaverBridge.HotoStage("village");
            var action=afterStream;
            afterStream=null;
            action?.Invoke();
            stream.StartCoroutine(WarmArt());
            if (Language.Index == 0) stream.StartCoroutine(StreamLanguages());
            // Synthesize the interface tones after the first playable frames instead of before them.
            // A menu that stays open gets them after the same short wait.
            for (int i = 0; i < 6; i++) yield return null;
            Sounds.RenderTones();

            yield return HotoWebArt.LoadPart("foley");
            yield return Sounds.LoadTakesAsync();
            yield return HotoWebArt.LoadPart("ambience");
            yield return world.LoadAmbience();
            SaverBridge.HotoStage("sounds");
        }
        IEnumerator StreamLanguages()
        {
            yield return HotoWebArt.LoadPart("fonts");
            AttachLanguages();
            ui.AttachLanguages();
            SaverBridge.HotoStage("languages");
        }
        void AttachLanguages()
        {
            Language.AddLanguages(HotoWebArt.Part("fonts").LoadAsset<TextAsset>("phrases").text);
            Language.AttachGlyphs(HotoWebArt.Part("fonts").LoadAsset<Font>("unicode"));
        }
        // Give later scenery and expressions their textures before anyone walks up to them.
        IEnumerator WarmArt()
        {
            string key;
            while ((key = SaverBridge.HotoNextArt()) != "end")
            {
                if (key.Length > 0) HotoWebArt.Texture(key);
                yield return null;
            }
        }
        // The browser journal covers the canvas until it hands over a choice. Do not spend
        // the last moments of loading on drawing the menu behind it.
        void ShowUnity(bool visible)
        {
            world.WorldCamera.enabled = visible;
            foreach (var canvas in ui.GetComponentsInChildren<Canvas>(true)) if (canvas.isRootCanvas) canvas.enabled = visible;
        }
        void CheckScenery()
        {
            bool ready = true;
            if (Mode is GameMode.Playing or GameMode.Action or GameMode.Modal)
            {
                var (left, right) = world.ViewRange;
                ready = SaverBridge.HotoSceneReady(State.location, left, right,
                    (State.character == "Girl" ? 1 : 0) | (State.cured ? 2 : 0) | State.houseLevel << 2) != 0;
            }
            else if (Mode == GameMode.Opening) ready = SaverBridge.HotoArtReady("Coastal/Opening/" + StoryPage.Art) != 0;
            else if (EndingPage) ready = SaverBridge.HotoArtReady("Coastal/" + EndingArt) != 0;
            else if (Mode == GameMode.Paused) ready = SaverBridge.HotoArtReady("Coastal/menu_pause") != 0;
            if (ready == !Streaming) return;
            Streaming = !ready;
            SaverBridge.HotoStage(Streaming ? "hold" : "resume");
        }
#endif
        GameConfig LoadConfig()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var config = new GameConfig();
            JsonUtility.FromJsonOverwrite(SaverBridge.Config.settings, config);
            if (!config.Valid()) throw new InvalidOperationException("Invalid HOTO settings.");
            return config;
#else
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                // Android keeps StreamingAssets inside the app package, where File cannot read.
                // HotoMobileBuild copies the same settings into Resources.
                var packed = Resources.Load<TextAsset>("hoto-config");
                if (packed != null)
                {
                    var mobile = new GameConfig();
                    JsonUtility.FromJsonOverwrite(packed.text, mobile);
                    if (mobile.Valid()) return mobile;
                }
                Debug.LogWarning("HOTO using default configuration: no valid settings in the app.");
#endif
                string path = Path.Combine(Application.streamingAssetsPath, "hoto-config.json");
                if (File.Exists(path))
                {
                    var config = new GameConfig();
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(path), config);
                    if (config.Valid()) return config;
                }
            }
            catch (Exception e) { Debug.LogWarning("HOTO using default configuration: " + e.Message); }
            return new GameConfig();
#endif
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        Keyboard lastKeyboard;
        // Android sends Back through a virtual key device. Unity adds that device when Back is
        // first used and loses the press, so its arrival counts as one. Real devices have names.
        bool BackPressed(Keyboard keyboard)
        {
            if (keyboard == null) return false;
            bool arrived = keyboard != lastKeyboard && Time.frameCount > 2;
            lastKeyboard = keyboard;
            if (keyboard.escapeKey.wasPressedThisFrame) return true;
            string name = keyboard.description.product;
            if (arrived) Debug.Log("HOTO key device: " + keyboard.deviceId + " " + name);
            return arrived && (string.IsNullOrEmpty(name) || name == "Virtual");
        }
#else
        static bool BackPressed(Keyboard keyboard) => keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#endif
        void Update()
        {
            var keyboard = Keyboard.current;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (afterStream!=null || world==null || ui==null) return;
            CheckScenery();
            if (Streaming) return;
#endif
            if (ui != null && ui.SettingsOpen)
            {
                if (BackPressed(keyboard)) ui.CloseSettings();
                return;
            }
            if (keyboard != null)
            {
                if (keyboard.f8Key.wasPressedThisFrame) ToggleDebugPanel();
                else if (BackPressed(keyboard))
                {
                    if (Mode == GameMode.Playing) PauseGame();
                    else if (Mode == GameMode.Paused) ResumeGame();
                    else if (Mode == GameMode.Modal) CloseModal();
                    else if (Mode == GameMode.CharacterChoice) NewGame();
                    else if (Mode == GameMode.DifficultyChoice) MainMenu();
#if UNITY_ANDROID && !UNITY_EDITOR
                    // The phone's back button arrives as Escape and also has to leave the game.
                    else if (Mode == GameMode.Victory || Mode == GameMode.Defeat) MainMenu();
                    else if (Mode == GameMode.MainMenu && !ui.BackFromDiary()) QuitGame();
#endif
                }
                else if ((keyboard.iKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame) && Mode == GameMode.Playing) OpenInventory();
            }
            if (Mode != GameMode.Playing || InTutorial) return;
            if (!DebugTimeFrozen) Sim.Advance(Mathf.Min(Time.unscaledDeltaTime, .2f) * Config.explorationMinutesPerSecond);
            HandleTerminal();
            if (WorldRunning && State.totalMinutes - lastAutosaveMinute >= 60) SaveLiving();
        }
        public void NewGame()
        {
            if (Mode == GameMode.Action) return;
            Mode = GameMode.DifficultyChoice; ActivePanel = ""; Refresh();
        }
        public void ChooseDifficulty(Difficulty difficulty)
        {
            if (Mode != GameMode.DifficultyChoice || !Enum.IsDefined(typeof(Difficulty), difficulty)) return;
            SelectedDifficulty = difficulty;
            Mode = GameMode.CharacterChoice; ActivePanel = ""; Refresh();
        }
        public void ChooseCharacter(string character)
        {
            if (Mode != GameMode.CharacterChoice) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Defer(()=>ChooseCharacter(character))) return;
#endif
            StopAllCoroutines();
            State = GameState.Create(baseConfig, character, SelectedDifficulty); Sim = new GameSimulation(baseConfig, State);
            DebugTimeFrozen = false;
            terminalHandled = false; ActionProgress = 0;
            hasActiveCampaign = false;
            StoryIndex = 0;
            Mode = GameMode.Opening; ActivePanel = ""; Message = "";
            Refresh();
        }
        void ReadContinueSlot()
        {
            HasContinue = SaveStore.TryLoad(out var saved);
            ContinueDetail = HasContinue ? $"Day {saved.Day} · {saved.money} coins" : "";
        }

        public void ContinueGame()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Defer(ContinueGame)) return;
#endif
            if (!SaveStore.TryLoad(out var saved))
            { HasContinue = false; Message = "No living campaign could be loaded. Start a new game."; Refresh(); return; }
            StopAllCoroutines(); State = saved; SelectedDifficulty = saved.difficulty; Sim = new GameSimulation(baseConfig, State);
            DebugTimeFrozen = false;
            terminalHandled = false; Mode = GameMode.Playing; ActivePanel = "";
            hasActiveCampaign = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.Begin(State);
#endif
            lastAutosaveMinute = State.totalMinutes;
            Message = "Your household has been restored. The clock continues while you explore.";
            world.ApplyState(); Refresh();
        }
        public void Interact(string kind)
        {
            if (!WorldRunning || (InTutorial && kind != TutorialTarget)) return;
            if (kind == "Banker" && State.location != "BankInterior") return;
            if (GameSimulation.IsShop(kind) && !Sim.ShopOpen(kind))
            { Message = Sim.ClosureReason(kind); Refresh(); return; }
            if (kind is "DoorEnter" or "DoorExit" or "BankEnter" or "BankExit") Sounds.Play(Sound.Door);
            switch (kind)
            {
                case "DoorEnter":
                    if (InTutorial) Lesson = TutorialStep.Repair;
                    SetLocation("Interior", 0, -2.15f); return;
                case "DoorExit":
                    if (InTutorial) Lesson = TutorialStep.Wood;
                    SetLocation("Exterior", 0, -1.3f); return;
                case "BankEnter": SetLocation("BankInterior", 0, -2.15f); return;
                case "BankExit": SetLocation("Exterior", HotoWorld.BankDoorX, HotoWorld.BankDoorExitY); return;
                case "Storage":
                    if (State.location == "Interior") OpenPanel("Chest");
                    return;
                case "Wood": case "Fish": case "Rest":
                    if (!Sim.CanPerform(kind, 1, out string reason)) { Message = reason; Refresh(); return; }
                    StartCoroutine(ExecuteAction(kind, 1, true)); return;
                default:
                    OpenPanel(kind); return;
            }
        }
        public void SetLocation(string location, float x, float y)
        {
            if (State.terminal) return;
            State.location = location; State.playerX = x; State.playerY = y;
            if (location == "Interior" && State.tutorialStep == 3) State.tutorialStep = 4;
            world.ApplyState(); SaveLiving(); Refresh();
        }
        void OpenPanel(string panel)
        {
            if (panel is "Inventory" or "Chest") Sounds.Play(Sound.Bag);
            Message = ""; ActivePanel = panel; Mode = GameMode.Modal; Refresh();
        }
        public void OpenInventory() { if (WorldRunning && (!InTutorial || Lesson == TutorialStep.Bag)) OpenPanel("Inventory"); }
        internal void OpenMealConfirmation()
        {
            if (!InTutorial && Mode == GameMode.Modal && ActivePanel == "Inventory" && State.meals > 0) OpenPanel("Eat");
        }

        internal void AnswerLoanShark()
        {
            if (Mode == GameMode.Modal && ActivePanel == "LoanShark") OpenPanel("LoanSharkReply");
        }

        internal void NavigateWorkshopUpgrades()
        {
            if (Mode == GameMode.Modal && (ActivePanel is "Job" or GameSimulation.WorkshopUpgrades))
                OpenPanel(ActivePanel == "Job" ? GameSimulation.WorkshopUpgrades : "Job");
        }

        internal void TransferChestItem(InventoryItem item, bool deposit, int amount)
        {
            if (Mode != GameMode.Modal || ActivePanel != "Chest" || State.location != "Interior" || State.terminal ||
                amount < 1 || amount > State.TransferLimit(item, deposit)) return;
            State.Transfer(item, deposit, amount);
            Sounds.Play(Sound.Pickup);
            SaveLiving();
            Refresh();
        }
        public void PauseGame() { if (!WorldRunning || InTutorial) return; Mode = GameMode.Paused; ActivePanel = ""; Refresh(); }
        public void ResumeGame() { if (Mode != GameMode.Paused) return; Mode = GameMode.Playing; ActivePanel = ""; Refresh(); }
        internal bool GuideOpen => Mode == GameMode.Modal && ActivePanel is "HowToPlay" or "CompareDifficulty" or "BankGuide" or "CardAge" or "CardChoice";
        bool AtTeller => Mode == GameMode.Modal && State.location == "BankInterior" && Sim.ShopOpen("Banker");
        internal void OpenSavings()
        {
            if (!AtTeller || ActivePanel != "Banker" || !Sim.OpenSavings()) return;
            Sounds.Play(Sound.Success);
            Message = "Your savings account is open.";
            SaveLiving();
            Refresh();
        }

        internal void StartCardApplication()
        {
            if (!AtTeller || ActivePanel != "Banker") return;
            if (State.loanBalance > 0)
            {
                Message = "Pay off your balance before upgrading your card.";
                Refresh();
                return;
            }
            Message = "";
            OpenGuide(State.adultConfirmed ? "CardChoice" : "CardAge");
        }

        internal void AnswerCardAge(bool adult)
        {
            if (!AtTeller || ActivePanel != "CardAge") return;
            if (!adult)
            {
                Message = "Sorry, you must be 18 or older to get a credit card.";
                CloseModal();
                return;
            }
            State.adultConfirmed = true;
            SaveLiving();
            ActivePanel = "CardChoice";
            Refresh();
        }

        internal void ChooseCard(CreditCard card)
        {
            if (!AtTeller || ActivePanel != "CardChoice" || !Sim.IssueCard(card, State.adultConfirmed)) return;
            Sounds.Play(Sound.Success);
            Message = $"{card} card approved! Limit   {Sim.CreditLimit:N0} coins.";
            SaveLiving();
            CloseModal();
        }

        public void OpenHowToPlay() => OpenGuide("HowToPlay");
        internal void OpenGuide(string guide)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Defer(()=>OpenGuide(guide))) return;
#endif
            if (Mode == GameMode.Action || DebugPanelOpen || GuideOpen) return;
            if (guide is "CardAge" or "CardChoice" && (!AtTeller || ActivePanel != "Banker" ||
                State.loanBalance > 0 || (guide == "CardChoice") != State.adultConfirmed)) return;
            Sounds.Play(Sound.Page);
            beforeHelp = Mode; panelBeforeHelp = ActivePanel;
            Mode = GameMode.Modal; ActivePanel = guide; Refresh();
        }
        public void CloseModal()
        {
            if (Mode != GameMode.Modal) return;
            if (DebugPanelOpen)
            {
                Mode = beforeDebug;
                ActivePanel = panelBeforeDebug;
                if (Mode == GameMode.Modal && GameSimulation.IsShop(ActivePanel) && !Sim.ShopOpen(ActivePanel))
                {
                    Message = Sim.ClosureReason(ActivePanel);
                    Mode = GameMode.Playing;
                    ActivePanel = "";
                }
            }
            else if (GuideOpen) { Sounds.Play(Sound.Page); Mode = beforeHelp; ActivePanel = panelBeforeHelp; }
            else if (ActivePanel == "Eat") { OpenPanel("Inventory"); return; }
            else
            {
                if (InTutorial && ActivePanel == "Inventory") Lesson = TutorialStep.Market;
                Mode = GameMode.Playing; ActivePanel = "";
            }
            Refresh();
        }

        void ToggleDebugPanel()
        {
            if (DebugPanelOpen) { CloseModal(); return; }
            if (!hasActiveCampaign || State.terminal ||
                (Mode != GameMode.Playing && Mode != GameMode.Paused && Mode != GameMode.Modal)) return;
            beforeDebug = Mode;
            panelBeforeDebug = ActivePanel;
            Mode = GameMode.Modal;
            ActivePanel = DebugPanelKey;
            Refresh();
        }

        internal void GrantDebugGold(int amount)
        {
            if (!DebugPanelOpen || amount <= 0) return;
            State.money = (int)Math.Min(int.MaxValue, (long)State.money + amount);
            Refresh();
        }

        internal void SetDebugWeather(Weather weather)
        {
            if (!DebugPanelOpen) return;
            Sim.SetWeather(weather);
            Refresh();
        }

        internal void SetDebugTimeOfDay(int minute)
        {
            if (!DebugPanelOpen) return;
            const int minutesPerDay = 24 * 60;
            int wrapped = (minute % minutesPerDay + minutesPerDay) % minutesPerDay;
            float previous = State.totalMinutes;
            Sim.SetClock(previous - previous % minutesPerDay + wrapped);
            // A manual clock jump should not change the time remaining until the next autosave.
            lastAutosaveMinute += State.totalMinutes - previous;
            Refresh();
        }

        internal void ToggleDebugTimeFreeze()
        {
            if (!DebugPanelOpen) return;
            DebugTimeFrozen = !DebugTimeFrozen;
            Refresh();
        }

        public bool CanPerform(string action, int quantity = 1) => Sim != null && !State.terminal && TutorialAllows(action) && Sim.CanPerform(action, quantity, out _);
        internal void ClearNpcFeedback() => Message = "";
        public string Describe(string action, int quantity = 1) => Sim?.Describe(action, quantity) ?? "";
        public void Perform(string action, int quantity = 1)
        {
            if (Mode != GameMode.Modal || ActivePanel == GameSimulation.EventPanel || DebugPanelOpen || GuideOpen) return;
            if (!TutorialAllows(action)) return;
            if ((action == "PayMortgage" && ActivePanel != "House") || (action == "PayShark" && ActivePanel != "LoanShark")) return;
            if ((action == "Eat" && ActivePanel != "Eat") || (action == "Sleep" && ActivePanel != "Sleep") || action == "Rest") return;
            string shop = GameSimulation.ShopForAction(action);
            if (shop.Length > 0 && ActivePanel != shop) return;
            if (!Sim.CanPerform(action, quantity, out string reason)) { Message = reason; HandleTerminal(); Refresh(); return; }
            StartCoroutine(ExecuteAction(action, quantity, action == "Sleep"));
        }
        IEnumerator ExecuteAction(string action, int quantity, bool returnToWorld = false)
        {
            string returnPanel = action == "Eat" ? "Inventory" : ActivePanel;
            Mode = GameMode.Action; Message = ""; ActionKind = action; ActionLabel = ActionName(action); ActionProgress = 0;
            Refresh();
            bool resting = action is "Rest" or "Sleep";
            float duration = Config.actionAnimationSeconds;
            if (action == "Fish" && Sim.FastBites) duration *= .5f;
            if (action.StartsWith("Buy") || action.StartsWith("Sell") || action == "Eat" ||
                action is "PayMortgage" or "PayShark" || returnPanel is "Banker" or GameSimulation.WorkshopUpgrades) duration = .25f;
            Sounds.BeginAction(action);
            float previousProgress = 0;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                ActionProgress = Mathf.Clamp01(elapsed / Mathf.Max(.01f,duration));
                if (resting) world.RestFade = Mathf.SmoothStep(0, 1, ActionProgress / .72f);
                world.PlayAction(action, ActionProgress);
                Sounds.ActionProgress(action, previousProgress, ActionProgress);
                previousProgress = ActionProgress;
                yield return null;
            }
            // Exactly one commit. Mode blocks repeated clicks throughout the animation.
            Sounds.ActionProgress(action, previousProgress, 1);
            bool performed = Sim.Perform(action, quantity);
            if (performed && !State.terminal) Sounds.FinishAction(action);
            ActionProgress = 1; world.PlayAction(action, 1);
            if (resting)
            {
                // Reveal the new time of day after the simulation advances.
                for (float t = 0; !State.terminal && t < .48f; t += Time.unscaledDeltaTime)
                {
                    world.RestFade = Mathf.SmoothStep(1, 0, t / .48f);
                    yield return null;
                }
                world.RestFade = 0;
            }
            Message = performed && !State.terminal ? ActionFeedback(action) : Sim.LastMessage;
            HandleTerminal();
            if (!State.terminal)
            {
                bool shopClosed = GameSimulation.IsShop(returnPanel) && !Sim.ShopOpen(returnPanel);
                Mode = returnToWorld || shopClosed ? GameMode.Playing : GameMode.Modal;
                ActivePanel = returnToWorld || shopClosed ? "" : returnPanel;
                if (performed && action == "Sleep" && State.dailyEvent != DailyEvent.None)
                {
                    Mode = GameMode.Modal;
                    ActivePanel = GameSimulation.EventPanel;
                    Message = "";
                }
                if (InTutorial && performed) AdvanceLesson(action);
                world.ApplyState(); SaveLiving();
            }
            Refresh();
        }
        string ActionFeedback(string action)
        {
            switch (action)
            {
                case "Cook": return "+1 meal";
                case "Feed": return "Mom has eaten.";
                case "Medicine": return "Medicine given.";
                case "Eat": return "That feels better.";
                case "Job": return $"+{Config.jobPay} coins. Thank you for the help.";
                case "Sleep": return "A new morning.";
                case "Rest": return "Ready to carry on.";
                case "Upgrade": return "Home feels a little safer.";
                case "Cure": return "Mom is well again.";
                default: return Sim.LastMessage;
            }
        }

        static string ActionName(string action)
        {
            switch(action)
            {
                case "PayMortgage": return "Paying the mortgage";
                case "PayShark": return "Paying the loan shark";
                case "Wood": return "Chopping wood";
                case "Fish": return "Fishing the shallows";
                case "Rest": return "Resting";
                case "Sleep": return "Sleeping until morning";
                case "Cook": return "Cooking";
                case "Eat": return "Eating";
                case "Job": return "Helping at the stall";
                case "Feed": return "Preparing Mom's meals";
                case "Medicine": return "Preparing Mom's medicine";
                case "Upgrade": return "Improving your home";
                case "Cure": return "A hopeful visit to the clinic";
                default: return HotoText.ActionName(action);
            }
        }
        void HandleTerminal()
        {
            if (!hasActiveCampaign || !State.terminal || terminalHandled) return;
            terminalHandled = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.Finish(State);
#endif
            Sounds.Play(State.won ? Sound.Success : Sound.Farewell);
            bool invalidated = SaveStore.Invalidate(); HasContinue = false;
            if (!invalidated) State.endReason += " Save invalidation failed: " + SaveStore.LastError;
            scoreBookOpen = false;
            Mode = State.won ? GameMode.Victory : GameMode.Defeat; ActivePanel = "";
            Message = State.endReason;
            world.ApplyState(); Refresh();
        }
        bool SaveLiving()
        {
            if (!hasActiveCampaign || State.terminal) return false;
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.Update(State);
#endif
            bool saved = SaveStore.Save(State);
            if (saved) { lastAutosaveMinute = State.totalMinutes; HasContinue = true; }
            else Message = "Save failed: " + SaveStore.LastError + ". Your previous save was kept.";
            return saved;
        }
        public void SaveAndMenu()
        {
            if (Mode == GameMode.Action) return;
            if (!State.terminal && !SaveLiving()) { Refresh(); return; }
            MainMenu();
        }
        public void MainMenu()
        {
            if (Mode == GameMode.Action) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (hasActiveCampaign) SaverBridge.Exit();
#endif
            Mode = GameMode.MainMenu; ActivePanel = "";
            hasActiveCampaign = false;
            ReadContinueSlot(); Refresh();
        }
        public void QuitGame()
        {
            if (Mode == GameMode.Action) return;
            if (hasActiveCampaign && (Mode == GameMode.Playing || Mode == GameMode.Paused || Mode == GameMode.Modal) && !State.terminal && !SaveLiving()) { Refresh(); return; }
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.Exit();
            MainMenu();
#else
            Application.Quit();
#endif
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #endif
        }
        void OnApplicationQuit()
        {
            // An uncommitted action is cancelled when quitting; its displayed reward was never granted.
            if (hasActiveCampaign && State != null && !State.terminal && Mode != GameMode.MainMenu && Mode != GameMode.DifficultyChoice && Mode != GameMode.CharacterChoice) SaveLiving();
        }
        void OnDestroy()
        {
            Sounds?.Dispose();
            if (instance == this) instance = null;
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        // Android can close an app in the background without telling it, so save on the way out.
        void OnApplicationPause(bool paused)
        {
            if (!paused || ui == null || !hasActiveCampaign || State.terminal) return;
            SaveLiving();
            if (WorldRunning) PauseGame();
        }
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
        [UnityEngine.Scripting.Preserve]
        public void BrowserBackground()
        {
            if (hasActiveCampaign && !State.terminal && Mode != GameMode.Action)
            {
                SaveLiving();
                if (WorldRunning) PauseGame();
            }
        }
        void OnApplicationFocus(bool focused) { if (!focused && ui != null) BrowserBackground(); }
#endif
        void Refresh()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (handingOver) return;
#endif
            if (ui != null) ui.Refresh();
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.Screen(Mode);
#endif
        }
    }
}
