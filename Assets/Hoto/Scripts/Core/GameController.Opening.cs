namespace Hoto
{
    internal enum TutorialStep { Feed, Medicine, Door, Wood, Bag, Market, Clinic, Collector, Home, Repair, Mortgage }

    public sealed partial class GameController
    {
        internal int StoryIndex { get; private set; }
        internal int StoryLength => SelectedDifficulty == Difficulty.Hard ? 5 : 4;
        internal (string Art, string Caption) StoryPage => StoryIndex switch
        {
            0 => ("forest", "Dad went into the woods one evening. He still hasn't come home."),
            1 => ("mom", "Now Mom is too sick to get out of bed."),
            2 => ("house", "Every time it rains, I have to move her bed away from the leaks."),
            3 when SelectedDifficulty == Difficulty.Hard =>
                ("debt", "We owe the loan shark a fortune. He's come to collect."),
            _ => (State.character == "Girl" ? "girl" : "boy", "I can fix this, Mom. One nail at a time.")
        };

        bool scoreBookOpen;
        internal bool ShowingEnding => Mode is GameMode.Victory or GameMode.Defeat;
        internal bool EndingPage => ShowingEnding && !scoreBookOpen;
        internal string EndingArt => "Ending/" + (State.won ? "victory_" : "defeat_") +
            (State.character == "Girl" ? "girl" : "boy");
        internal string EndingLine => State.won
            ? "It rained last night. For once, Mom and I slept right through it."
            : "I held on as long as I could. I wish we'd had one more day.";

        internal void NextPage()
        {
            if (EndingPage)
            {
                scoreBookOpen = true;
                Sounds.Play(Sound.Page);
                Refresh();
                return;
            }
            if (Mode != GameMode.Opening) return;
            Sounds.Play(Sound.Page);
            if (StoryIndex + 1 == StoryLength) Mode = GameMode.TutorialChoice;
            else StoryIndex++;
            Refresh();
        }

        internal bool InTutorial => Sim != null && Sim.Practice;
        internal TutorialStep Lesson { get; private set; }
        internal string TutorialTarget => Lesson switch
        {
            TutorialStep.Feed or TutorialStep.Medicine => "Mom",
            TutorialStep.Door => "DoorExit",
            TutorialStep.Wood => "Wood",
            TutorialStep.Market => "Merchant",
            TutorialStep.Clinic => "Clinic",
            TutorialStep.Collector => "LoanShark",
            TutorialStep.Home => "DoorEnter",
            TutorialStep.Repair or TutorialStep.Mortgage => "House",
            _ => ""
        };

        internal void StartTutorial()
        {
            if (Mode != GameMode.TutorialChoice) return;
            // This disposable run never owns the save slot, even on application quit.
            Sim.Practice = true;
            Lesson = TutorialStep.Feed;
            Mode = GameMode.Playing;
            world.ApplyState();
            Refresh();
        }

        internal void BeginDayOne()
        {
            if (Mode != GameMode.TutorialChoice && (!InTutorial || Mode == GameMode.Action)) return;
            if (InTutorial)
            {
                State = GameState.Create(baseConfig, State.character, SelectedDifficulty);
                Sim = new GameSimulation(baseConfig, State);
            }
            hasActiveCampaign = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.Begin(State);
#endif
            Mode = GameMode.Playing;
            ActivePanel = "";
            Message = "Day 1: prepare Mom's care, gather a resource, sell it in town, and come home. [Esc] for help.";
            world.ApplyState();
            SaveLiving();
            Refresh();
        }

        bool TutorialAllows(string action) => !InTutorial || (Lesson, ActivePanel, action) switch
        {
            (TutorialStep.Feed, "Mom", "Feed") => true,
            (TutorialStep.Medicine, "Mom", "Medicine") => true,
            (TutorialStep.Market, "Merchant", "SellWood") => true,
            (TutorialStep.Clinic, "Clinic", "Cure") => true,
            (TutorialStep.Collector, "LoanShark", "PayShark") => true,
            (TutorialStep.Repair, "House", "Upgrade") => true,
            (TutorialStep.Mortgage, "House", "PayMortgage") => true,
            _ => false
        };

        void AdvanceLesson(string action)
        {
            Message = "";
            switch (action)
            {
                case "Feed": Lesson = TutorialStep.Medicine; return;
                case "Medicine": Lesson = TutorialStep.Door; break;
                case "Wood": Lesson = TutorialStep.Bag; break;
                case "SellWood":
                    // Fund the remaining objectives only in the disposable lesson.
                    State.money += Config.cureCost + Config.upgrade1Cost + Config.upgrade2Cost +
                        State.mortgageBalance + State.sharkBalance;
                    Lesson = TutorialStep.Clinic;
                    break;
                case "Cure": Lesson = State.sharkBalance > 0 ? TutorialStep.Collector : TutorialStep.Home; break;
                case "PayShark":
                    if (State.sharkBalance > 0) return;
                    Lesson = TutorialStep.Home;
                    break;
                case "Upgrade":
                case "PayMortgage":
                    if (State.houseLevel < 2) return;
                    if (State.mortgageBalance > 0) { Lesson = TutorialStep.Mortgage; return; }
                    ActivePanel = "";
                    Mode = GameMode.TutorialComplete;
                    return;
            }
            ActivePanel = "";
            Mode = GameMode.Playing;
        }
    }
}
