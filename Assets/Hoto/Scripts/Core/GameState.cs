using System;

namespace Hoto
{
    public enum CreditCard { None, Blue, Gold, Black }
    public enum InventoryItem { Wood, Fish, Meal, Medicine }

    [Serializable]
    public sealed class GameState
    {
        public const int BagSlots = 8;
        public const int ItemsPerSlot = 5;
        public Difficulty difficulty;
        public int mortgageBalance, sharkBalance;
        public int version = 1;
        public string campaignId, character = "Boy", location = "Interior";
        public float playerX = 0, playerY = -1.7f;
        public float totalMinutes, childHealth = 100, hunger = 100, energy = 100, momHealth = 100;
        public Weather weather;
        public DailyEvent dailyEvent;
        public int eventUses, eventWakeCoins;
        public bool benchRestUsed; // New campaigns and older saves start with one rest available.
        // Keep the normal forecast running under temporary weather overrides.
        public Weather CurrentWeather => dailyEvent switch
        {
            DailyEvent.Downpour => Weather.Rainy,
            DailyEvent.OvernightHurricane => Weather.Windy,
            _ => weather
        };
        public int weatherStreak;
        public uint weatherRandomState;
        public float mealCoverage = 1440, medicineCoverage = 1440;
        public int wood, fish, meals, medicine, money, score, houseLevel, woodActions, fishActions;
        public int chestWood, chestFish, chestMeals, chestMedicine;
        public int shiftsOnJobDay;
        public int jobDay = -1, moneyEarned, moneySpent, tutorialStep;
        public int stoveLevel, fishingRodLevel, axeLevel, workshopStreak;
        public int tutorialTasks; // Optional v1 save field; completed tutorial actions persist independently.
        public bool savingsOpen;
        public bool adultConfirmed;
        public CreditCard creditCard;
        public int savings, savingsInterestRemainder, loanBalance, loanDueDay;
        public int loanPrincipal, loanCreditLimit, loanDueAtMinute;
        public bool cured, terminal, won;
        public string endReason = "";
        public int Day => (int)Math.Floor(totalMinutes / 1440f) + 1;
        // Loans from older saves retain their promised 19:00 deadline.
        public int LoanDueMinute => loanDueAtMinute > 0 ? loanDueAtMinute : 19 * 60;
        public bool LoanOverdue => loanBalance > 0 &&
            (Day > loanDueDay || (Day == loanDueDay && totalMinutes % 1440f >= LoanDueMinute));

        public static GameState Create(GameConfig config, string character, Difficulty difficulty = Difficulty.Easy)
        {
            var state = new GameState
            {
                difficulty = difficulty, mortgageBalance = config.MortgageFor(difficulty),
                sharkBalance = difficulty == Difficulty.Hard ? config.sharkPrincipal : 0,
                campaignId = Guid.NewGuid().ToString("N"), character = string.Equals(character, "Girl", StringComparison.OrdinalIgnoreCase) ? "Girl" : "Boy",
                totalMinutes = config.morningMinute, money = config.startingMoney,
                meals = config.startingMeals, medicine = config.startingMedicine,
                childHealth = config.maxStat, hunger = config.maxStat, energy = config.maxStat, momHealth = config.maxStat,
                mealCoverage = 12 * 60, medicineCoverage = 12 * 60
            };
            state.FitBagToCapacity();
            return state;
        }

        public static int SlotsFor(int count) => (int)((count + (long)ItemsPerSlot - 1) / ItemsPerSlot);
        public int BagSlotsUsed => SlotsFor(wood) + SlotsFor(fish) + SlotsFor(meals) + SlotsFor(medicine);

        public int ItemCount(InventoryItem item, bool chest = false) => ItemStock(item, chest);
        internal void ChangeBagStock(InventoryItem item, int delta) => ItemStock(item, false) += delta;

        public int BagRoomFor(InventoryItem item) =>
            (BagSlots - BagSlotsUsed + SlotsFor(ItemCount(item))) * ItemsPerSlot - ItemCount(item);

        ref int ItemStock(InventoryItem item, bool chest)
        {
            switch (item)
            {
                case InventoryItem.Wood: return ref (chest ? ref chestWood : ref wood);
                case InventoryItem.Fish: return ref (chest ? ref chestFish : ref fish);
                case InventoryItem.Meal: return ref (chest ? ref chestMeals : ref meals);
                case InventoryItem.Medicine: return ref (chest ? ref chestMedicine : ref medicine);
                default: throw new ArgumentOutOfRangeException(nameof(item));
            }
        }

        internal int TransferLimit(InventoryItem item, bool deposit)
        {
            int space = deposit ? int.MaxValue - ItemCount(item, true) : BagRoomFor(item);
            return Math.Min(ItemCount(item, !deposit), space);
        }

        internal void Transfer(InventoryItem item, bool deposit, int amount)
        {
            ItemStock(item, !deposit) -= amount;
            ItemStock(item, deposit) += amount;
        }

        internal bool FitBagToCapacity()
        {
            if (BagSlotsUsed <= BagSlots) return true;
            // Keep care supplies in the bag first when migrating older, uncapped inventories.
            foreach (InventoryItem item in new[] { InventoryItem.Wood, InventoryItem.Fish, InventoryItem.Meal, InventoryItem.Medicine })
            {
                int slots = SlotsFor(ItemCount(item));
                int keepSlots = Math.Max(0, slots - (BagSlotsUsed - BagSlots));
                int overflow = ItemCount(item) - keepSlots * ItemsPerSlot;
                if (overflow > int.MaxValue - ItemCount(item, true)) return false;
                if (overflow > 0) Transfer(item, true, overflow);
                if (BagSlotsUsed <= BagSlots) return true;
            }
            return false;
        }

        public bool Valid()
        {
            return (difficulty is Difficulty.Easy or Difficulty.Medium or Difficulty.Hard) &&
                mortgageBalance >= 0 && (difficulty != Difficulty.Easy || mortgageBalance == 0) &&
                sharkBalance >= 0 && (difficulty == Difficulty.Hard || sharkBalance == 0) &&
                version == 1 && !string.IsNullOrEmpty(campaignId) &&
                (character == "Boy" || character == "Girl") &&
                (location == "Interior" || location == "Exterior" || location == "Beach" || location == "Forest" ||
                    location == "Home" || location == "Town" || location == "Outdoor" || location == "BankInterior") &&
                Finite(totalMinutes) && totalMinutes >= 0 && Finite(playerX) && Finite(playerY) &&
                (weather is Weather.Sunny or Weather.Windy or Weather.Rainy) && weatherStreak >= 0 &&
                (uint)dailyEvent <= (uint)DailyEvent.SecondWind && eventUses >= 0 &&
                eventWakeCoins >= 0 && eventWakeCoins <= (dailyEvent switch
                {
                    DailyEvent.OvernightHurricane => 50,
                    DailyEvent.SavingsBonus => 100,
                    _ => 0
                }) &&
                eventUses <= (dailyEvent switch
                {
                    DailyEvent.TimberRush or DailyEvent.FallenBranches => 5,
                    DailyEvent.ClearanceDay or DailyEvent.FreeMedicine or DailyEvent.UpgradeDay or DailyEvent.SecondWind => 1,
                    _ => 0
                }) &&
                Math.Abs(playerX) < 100 && Math.Abs(playerY) < 20 &&
                Stat(childHealth) && Stat(hunger) && Stat(energy) && Stat(momHealth) &&
                Finite(mealCoverage) && Finite(medicineCoverage) && money >= 0 && score >= 0 &&
                creditCard is CreditCard.None or CreditCard.Blue or CreditCard.Gold or CreditCard.Black &&
                savings >= 0 && savingsInterestRemainder >= 0 && savingsInterestRemainder < 100 &&
                (savings > 0 || savingsInterestRemainder == 0) && loanBalance >= 0 &&
                (loanBalance == 0 ? loanDueDay == 0 : loanDueDay > 0) &&
                loanPrincipal >= 0 && loanPrincipal <= loanBalance && loanCreditLimit >= 0 &&
                loanDueAtMinute >= 0 && loanDueAtMinute < 1440 && (loanBalance > 0 || loanDueAtMinute == 0) &&
                wood >= 0 && fish >= 0 && meals >= 0 && medicine >= 0 &&
                chestWood >= 0 && chestFish >= 0 && chestMeals >= 0 && chestMedicine >= 0 &&
                houseLevel >= 0 && houseLevel <= 2 && woodActions >= 0 && fishActions >= 0 &&
                ValidToolLevel(stoveLevel) && ValidToolLevel(fishingRodLevel) && ValidToolLevel(axeLevel) &&
                shiftsOnJobDay >= 0 && shiftsOnJobDay <= GameConfig.DailyShifts(difficulty) &&
                workshopStreak >= 0 && workshopStreak <= GameConfig.DiscountShifts(difficulty) &&
                moneyEarned >= 0 && moneySpent >= 0 && tutorialTasks >= 0 && tutorialTasks <= HotoTaskList.All;
        }

        static bool ValidToolLevel(int level) => level >= 0 && level <= GameSimulation.MaxToolLevel;
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        static bool Stat(float value) => Finite(value) && value >= 0 && value <= 1000;
    }
}
