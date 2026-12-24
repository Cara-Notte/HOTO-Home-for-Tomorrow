using System;

namespace Hoto
{
    // Zero preserves the rules of saves made before difficulty selection.
    public enum Difficulty { Easy, Medium, Hard }

    // Loaded from StreamingAssets/hoto-config.json. Missing settings retain these defaults.
    [Serializable]
    public sealed class GameConfig
    {
        public float maxStat = 100;
        public int startingMoney = 40, startingMeals = 4, startingMedicine = 3;
        public float morningMinute = 360, explorationMinutesPerSecond = 4f;
        public float movementSpeed = 4, interactionRange = 1.6f;
        public int woodQuantity = 3, fishQuantity = 3, woodQuota = 5, fishQuota = 5;
        public float woodMinutes = 30, fishMinutes = 40, jobMinutes = 120, cookMinutes = 20;
        public float woodEnergy = 6, fishEnergy = 5, jobEnergy = 10, cookEnergy = 2;
        public int woodPrice = 4, fishPrice = 8, mealPrice = 16, medicinePrice = 25, jobPay = 20;
        public int woodBuyMarkup = 2, fishBuyMarkup = 4, mealSellPrice = 10;
        public int upgrade1Cost = 100, upgrade2Cost = 200, cureCost = 400;
        public int toolUpgrade1Cost = 35, toolUpgrade2Cost = 70;
        public int savingsInterestPercent = 6, mediumSavingsInterestPercent = 4, hardSavingsInterestPercent = 3;
        public int loanInterestPercent = 10, loanLimit = 200, loanTermDays = 3;
        public float mealCoverageHours = 24, medicineCoverageHours = 24;
        public float hungerDecayPerHour = 2.3f, mealHungerRestore = 65;
        public float starvationDamagePerHour = 9, uncoveredMealDamagePerHour = 3;
        public float uncoveredMedicineDamagePerHour = 4, careGraceHours = 3;
        public float caredHealingPerHour = 2, childHealingPerHour = 1;
        public float restMinutes = 120, restEnergy = 32, upgradedRestEnergy = 48;
        public float actionAnimationSeconds = 1.25f;
        public int earningsScoreMultiplier = 1, careScore = 5, upgradeScore = 100, cureScore = 250;

        public int mediumMortgage = 180, hardMortgage = 280, sharkPrincipal = 160, sharkInterestPercent = 10;
        public int mediumQuota = 4, hardQuota = 3, advancedYield = 2;
        public int mediumPricePercent = 112, hardPricePercent = 125;
        public float mediumTime = 1.1f, hardTime = 1.25f, mediumEffort = 1.2f, hardEffort = 1.4f;
        public float mediumRecovery = .9f, hardRecovery = .8f, mediumClock = 1.05f, hardClock = 1.1f;
        public float mediumHunger = 1.15f, hardHunger = 1.3f;
        public int mediumResalePercent = 90, hardResalePercent = 80, mediumPayPercent = 95, hardPayPercent = 90;
        public int blueThreshold = 50, blueLate = 10, blueGain = 50, blueLoss = 50;
        public int goldThreshold = 250, goldLimit = 500, goldRate = 5, goldDays = 5, goldLate = 4, goldGain = 75, goldLoss = 25;
        public int blackThreshold = 500, blackLimit = 1000, blackRate = 2, blackDays = 7, blackLate = 1, blackGain = 100, blackLoss = 10;
        public int MortgageFor(Difficulty level) => level switch
        {
            Difficulty.Easy => 0,
            Difficulty.Medium => mediumMortgage,
            Difficulty.Hard => hardMortgage,
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        };
        public int SharkCap => sharkPrincipal * 2;
        public static int DailyShifts(Difficulty difficulty) => difficulty == Difficulty.Hard ? 3 : difficulty == Difficulty.Medium ? 2 : 1;
        public static int DiscountShifts(Difficulty difficulty) => DailyShifts(difficulty) * 3;
        public float SleepEnergy => maxStat * recovery;
        [NonSerialized] float recovery = 1;
        [NonSerialized] GameConfig baseline;

        // Always scale from the original StreamingAssets values, including after Continue.
        public GameConfig ForDifficulty(Difficulty level)
        {
            var source = baseline ?? this;
            if (level == Difficulty.Easy) return source;
            if (level != Difficulty.Medium && level != Difficulty.Hard) throw new ArgumentOutOfRangeException(nameof(level));
            var c = (GameConfig)source.MemberwiseClone();
            c.baseline = source;
            bool hard = level == Difficulty.Hard;
            c.savingsInterestPercent = hard ? source.hardSavingsInterestPercent : source.mediumSavingsInterestPercent;
            c.woodQuota = c.fishQuota = hard ? hardQuota : mediumQuota;
            c.woodQuantity = c.fishQuantity = advancedYield;
            float time = hard ? hardTime : mediumTime;
            float effort = hard ? hardEffort : mediumEffort;
            c.recovery = hard ? hardRecovery : mediumRecovery;
            int Price(int value) => (int)Math.Min(int.MaxValue, (value * (long)(hard ? hardPricePercent : mediumPricePercent) + 99) / 100);
            int Income(int value, double factor) => Math.Max(1, (int)Math.Round(value * factor, MidpointRounding.AwayFromZero));

            c.woodMinutes *= time; c.fishMinutes *= time; c.jobMinutes *= time; c.cookMinutes *= time;
            c.restMinutes *= time; c.explorationMinutesPerSecond *= hard ? hardClock : mediumClock;
            c.woodEnergy *= effort; c.fishEnergy *= effort; c.jobEnergy *= effort; c.cookEnergy *= effort;
            c.hungerDecayPerHour *= hard ? hardHunger : mediumHunger;
            c.mealHungerRestore = (float)Math.Round(c.mealHungerRestore * c.recovery, MidpointRounding.AwayFromZero);
            c.restEnergy = (float)Math.Round(c.restEnergy * c.recovery);
            c.upgradedRestEnergy = (float)Math.Round(c.upgradedRestEnergy * c.recovery);
            c.childHealingPerHour *= c.recovery; c.caredHealingPerHour *= c.recovery;

            // Purchases become more expensive even as the merchant pays less.
            int woodBuy = Price(c.woodPrice + c.woodBuyMarkup), fishBuy = Price(c.fishPrice + c.fishBuyMarkup);
            double resale = (hard ? hardResalePercent : mediumResalePercent) / 100d;
            c.woodPrice = Income(c.woodPrice, resale); c.fishPrice = Income(c.fishPrice, resale);
            c.woodBuyMarkup = woodBuy - c.woodPrice; c.fishBuyMarkup = fishBuy - c.fishPrice;
            c.mealSellPrice = Income(c.mealSellPrice, resale); c.jobPay = Income(c.jobPay, (hard ? hardPayPercent : mediumPayPercent) / 100d);
            c.mealPrice = Price(c.mealPrice); c.medicinePrice = Price(c.medicinePrice);
            c.toolUpgrade1Cost = Price(c.toolUpgrade1Cost); c.toolUpgrade2Cost = Price(c.toolUpgrade2Cost);
            c.upgrade1Cost = Price(c.upgrade1Cost); c.upgrade2Cost = Price(c.upgrade2Cost); c.cureCost = Price(c.cureCost);
            return c;
        }

        public bool Valid()
        {
            return mediumMortgage > 0 && hardMortgage >= mediumMortgage && sharkPrincipal > 0 &&
                sharkPrincipal <= int.MaxValue / 2 && sharkInterestPercent > 0 && sharkInterestPercent <= 100 && maxStat > 0 && explorationMinutesPerSecond > 0 && movementSpeed > 0 &&
                woodQuota > 0 && fishQuota > 0 && woodQuantity > 0 && fishQuantity > 0 && woodPrice > 0 && fishPrice > 0 &&
                startingMeals >= 0 && startingMedicine >= 0 && morningMinute >= 0 && morningMinute < 1440 &&
                woodBuyMarkup > 0 && woodPrice <= int.MaxValue - woodBuyMarkup &&
                fishBuyMarkup > 0 && fishPrice <= int.MaxValue - fishBuyMarkup && mealSellPrice > 0 &&
                mealPrice > 0 && medicinePrice > 0 && cureCost > 0 && upgrade1Cost > 0 &&
                upgrade2Cost > 0 && toolUpgrade1Cost >= 2 && toolUpgrade2Cost >= 2 &&
                savingsInterestPercent > 0 && savingsInterestPercent <= 100 &&
                mediumSavingsInterestPercent > 0 && mediumSavingsInterestPercent <= 100 &&
                hardSavingsInterestPercent > 0 && hardSavingsInterestPercent <= 100 &&
                loanInterestPercent > 0 && loanInterestPercent <= 100 && loanLimit > 0 && loanLimit <= 999 &&
                loanTermDays > 0 && woodMinutes > 0 && fishMinutes > 0 && jobMinutes > 0 &&
                restMinutes > 0 && cookMinutes > 0 && mealCoverageHours > 0 && medicineCoverageHours > 0;
        }
    }
}
