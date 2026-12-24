using System;

namespace Hoto
{
    /// <summary>English source strings used by the display catalog.</summary>
    public static class HotoText
    {
        public const string Title = "HOTO";
        public const string Subtitle = "HOME FOR TOMORROW";
        public const string NewGame = "New Game";
        public const string Continue = "Continue";
        public const string HowToPlay = "How to Play";
        public const string Quit = "Quit Game";
        public const string Back = "Back";
        public const string Close = "Close";
        public const string MainMenu = "Main Menu";
        public const string Resume = "Resume";
        public const string SaveAndMenu = "Save and Main Menu";
        public const string Bag = "Bag";
        public const string Pause = "Pause";
        public const string Settings = "Settings";
        public const string MusicVolume = "Music Volume";
        public const string SfxVolume = "SFX Volume";
        public const string Language = "Language";
        public const string Confirm = "Confirm";
        public const string Choose = "Who will you be?";
        public const string ChooseBody = "A small pair of hands can make a big difference.";
        public const string Boy = "Play as Boy";
        public const string Girl = "Play as Girl";
        public const string Controls = "WASD / Arrows  Move     E  Interact     I / Tab  Bag     Esc  Pause / Back";
        public const string Child = "YOU";
        public const string Mom = "MOM";
        public const string Health = "Health";
        public const string Hunger = "Hunger";
        public const string Energy = "Energy";
        public const string Score = "Score";
        public const string Coins = "Coins";
        public const string Meal = "Meal";
        public const string Medicine = "Medicine";
        public const string Cured = "Healthy - no meals or medicine needed";
        public const string Paused = "A moment to plan";
        public const string PausedBody = "Time and the world are paused.\nSave your living campaign before leaving. Continue restores your household, supplies and position.";
        public const string WoodBody = "";
        public const string FishBody = "";
        public const string VictoryTitle = "A home for tomorrow";
        public const string VictoryBody = "Congrats, you reached all your goals!";
        public const string DefeatTitle = "Game Over";
        public const string HowToBody = "Explore the coast. Care for each other. Make a home for tomorrow.";

        public static string ActionName(string action)
        {
            switch (action)
            {
                case "Wood": return "Chop Wood";
                case "Fish": return "Go Fishing";
                case "Job": return "Help at the Stall";
                case "Cook": return "Cook a Meal";
                case "Eat": return "Eat a Meal";
                case "Feed": return "Give Mom a Meal";
                case "Medicine": return "Give Mom Medicine";
                case "Sleep": return "Sleep";
                case "Rest": return "Rest";
                case "Upgrade": return "Upgrade House";
                case GameSimulation.UpgradeStove: case GameSimulation.UpgradeFishingRod: case GameSimulation.UpgradeAxe:
                    return $"Upgrade {ToolName(action)}";
                case "Cure": return "Treat Mom";
                case "BuyMeal": return "Buy Meals";
                case "BuyWood": return "Buy Wood";
                case "BuyFish": return "Buy Fish";
                case "BuyMedicine": return "Buy Medicine";
                case "SellWood": return "Sell Wood";
                case "SellFish": return "Sell Fish";
                case "SellMeal": return "Sell Meals";
                case "Deposit": return "Deposit into savings";
                case "Withdraw": return "Withdraw from savings";
                case "Borrow": return "Take out a loan";
                case "Repay": return "Repay your loan";
                default: return action;
            }
        }

        public static string PanelTitle(string panel)
        {
            switch (panel)
            {
                case "Inventory": return Bag;
                case "Chest": return "Chest";
                case "Eat": return "Eat a meal?";
                case "Merchant": return "The Town Merchant";
                case "Mom": return "Care for Mom";
                case "Clinic": return "Town Clinic";
                case "Banker": return "Bank";
                case "LoanShark": case "LoanSharkReply": return "Loan Shark";
                case "Job": return "An Honest Day's Work";
                case GameSimulation.WorkshopUpgrades: return "Tool Upgrades";
                case "Cook": return "The Kitchen";
                case "Sleep": return "Sleep until morning?";
                case "House": return "Our Home";
                case "Wood": return "The Forest";
                case "Fish": return "The Beach";
                case "HowToPlay": return HowToPlay;
                default: return panel;
            }
        }

        public static string PanelBody(string panel)
        {
            switch (panel)
            {
                case "Inventory": case "Chest": case "Eat": case "Mom": case "Cook": case "Sleep": case "House": return "";
                case "Merchant": return $"Open daily {GameSimulation.HoursFor(panel).HoursText}.";
                case "Clinic": return $"Medicine and treatment. Open daily {GameSimulation.HoursFor(panel).HoursText}.\nTreatment helps Mom recover and take care of herself.";
                case "Job": return $"The workshop could use another pair of hands.\nOpen daily {GameSimulation.HoursFor(panel).HoursText}.";
                case "LoanShark": return "What do you want, kid?";
                case "LoanSharkReply": return "Get lost then!";
                case "Wood": return WoodBody;
                case "Fish": return FishBody;
                case "HowToPlay": return HowToBody;
                default: return "Review the costs below before confirming.";
            }
        }

        internal static string ToolName(string upgrade) => upgrade switch
        {
            GameSimulation.UpgradeStove => "Stove",
            GameSimulation.UpgradeFishingRod => "Fishing Rod",
            GameSimulation.UpgradeAxe => "Axe",
            _ => throw new ArgumentOutOfRangeException(nameof(upgrade))
        };

        public static string HouseCondition(int level) => level >= 2 ? "Adequate" : level == 1 ? "Substandard" : "Inadequate";
        public static string CoinAmount(long amount) => $"{amount:N0} {(amount == 1 ? "coin" : "coins")}";
        public static string LoanRepayment(GameState state) =>
            $"{CoinAmount(state.loanBalance)} {(state.LoanOverdue ? "overdue" : "due")} · Day {state.loanDueDay}, {GameSimulation.ClockLabel(state.LoanDueMinute)}";
        public static string Care(float hours) => hours > 0 ? hours.ToString("0.0") + "h care left" : "Care needed now";
        public static string TimeLabel(float minutes)
        {
            int whole = Math.Max(0, (int)minutes);
            return $"DAY {whole / 1440 + 1} - {GameSimulation.ClockLabel(whole % 1440)}";
        }
    }
}
