namespace Hoto
{
    /// <summary>World copy kept apart from procedural art for later localization.</summary>
    internal static class HotoWorldText
    {
        public const string Explore = "Explore with WASD / arrows";
        public const string InteractPrefix = "[E] ";
        public const string Beach = "THE BEACH";
        public const string Forest = "THE FOREST";
        public const string Town = "THE TOWN";
        public const string BeachHint = "A steady catch. Renewed each morning.";
        public const string ForestHint = "Use your axe. Leave time for home.";
        public const string HomeMotto = "One day at a time.";
        public const string RouteBeach = "BEACH  <     >  FOREST";
        public const string RouteForest = "FOREST  <     >  HOME";
        public const string RouteTown = "HOME  <     >  TOWN";
        public const string MerchantCaption = "SELL / SUPPLIES";
        public const string ClinicCaption = "MOM'S TREATMENT";
        public const string JobCaption = "DAILY PAID JOB";
        public static string Interaction(string kind)
        {
            switch (kind)
            {
                case "Fish": return "Fish";
                case "Wood": return "Chop";
                case "DoorEnter": return "Enter home";
                case "DoorExit": return "Go outside";
                case "BankEnter": return "Enter bank";
                case "BankExit": return "Leave bank";
                case "Banker": return "Talk to the bank teller";
                case "LoanShark": return "Talk to Loan Shark";
                case "Mom": return "Care for Mom";
                case "Rest": return "Rest";
                case "Sleep": return "Sleep";
                case "Cook": return "Cook a meal";
                case "Storage": return "Open Chest";
                case "House": return "Improve our home";
                case "Merchant": return "Market stall";
                case "Clinic": return "Clinic";
                case "Job": return "Workshop";
                default: return kind;
            }
        }
        public static string HomeCondition(int level, bool exterior)
        {
            string condition = level == 2 ? "ADEQUATE" : level == 1 ? "SUBSTANDARD" : "INADEQUATE";
            return (exterior ? "OUR HOME / " : "HOME / ") + condition;
        }
        public static string Remaining(int count) => count > 0 ? count + " actions left today" : "Renewed at midnight";
        public static string JobAvailability(int left) => left == 0 ? "Finished today / renews at midnight" : left == 1 ? "1 shift left today" : $"{left} shifts left today";
    }
}
