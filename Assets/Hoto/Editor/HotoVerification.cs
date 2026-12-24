#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Hoto
{
    /// <summary>Deterministic rules and persistence checks; deliberately separate from a UI playthrough.</summary>
    public static partial class HotoVerification
    {
        static readonly StringBuilder Results = new StringBuilder();
        static int passed, failed;
        static string temporaryDirectory;
        static string routeEvidence;

        [MenuItem("HOTO/Verify Core Rules")]
        public static void RunMenu() { Debug.Log(RunAll()); }

        public static void RunOrThrow()
        {
            string report = RunAll();
            Debug.Log(report);
            if (failed > 0) throw new InvalidOperationException("HOTO core verification failed. See Verification/core-results.txt.");
        }

        public static string RunAll()
        {
            passed = failed = 0;
            Results.Clear();
            routeEvidence = "";
            Results.AppendLine("HOTO deterministic simulation and save regression report");
            Results.AppendLine("UTC: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
            Results.AppendLine("Editor: " + Application.unityVersion);
            Results.AppendLine("These are rule simulations, not observed controls, visual QA or a timed real-time campaign.");
            string previousOverride = SaveStore.DirectoryOverride;
            temporaryDirectory = Path.Combine(Path.GetTempPath(), "HotoVerification_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temporaryDirectory);
            SaveStore.DirectoryOverride = temporaryDirectory;
            try
            {
                Case("New campaign resets complete state, quotas and identity", NewCampaign);
                Case("Weather follows day parts, survives saves and advances through sleep", WeatherClock);
                Case("Repeated weather becomes less likely and leaves both alternatives equally likely", WeatherOdds);
                Case("Tutorial checklist tracks separate actions, persists and yields to urgent needs", TutorialChecklist);
                Case("Zero, negative, oversized and unaffordable transactions have no effect", InvalidTransactions);
                Case("Repeated sales cannot duplicate inventory, income or score", RepeatedTransactions);
                Case("Each town shop honors its own opening and closing times", ShopHours);
                Case("Clinic medicine costs 25 coins per unit with exact quantity accounting", ClinicMedicine);
                Case("Bank savings and fractional interest survive saves and credit once per midnight", BankSavings);
                Case("Bank credit carries across days, compounds when overdue and adjusts at full repayment", BankLoan);
                Case("Card signup, terms, upgrades and legacy balances", CardAccounts);
                Case("Daily shifts and scaled loyalty survive saves and missed days", ShiftLimits);
                Case("Finite wood/fish supply and daily shifts renew at midnight", DailyRenewal);
                Case("Workshop rewards consecutive shifts and tool tiers lower actual action costs", WorkshopInvestments);
                Case("Hard tool upgrades save enough for a third shift without rest", HardToolSavings);
                Case("Midnight time skip and action charge happen exactly once", SkipAcrossMidnight);
                Case("Cooking, eating and Mom care pay the declared costs", CookingAndCare);
                Case("Market buys and sells all three goods at different prices", MarketOffers);
                Case("Bag capacity preserves legacy stock and accounts for cooking inputs", BagCapacity);
                Case("Cured Mom remains healthy without meals or medicine, including after loading", CuredMotherIndependent);
                Case("Child starvation during an action grants no output or later reward", ChildDeathDuringAction);
                Case("Mom death during a job grants no pay", MomDeathDuringJob);
                Case("Sleep advances hunger and coverage; survival restores energy", SleepAdvancesNeeds);
                Case("Daily events roll only on waking and all 20 illustrations resolve", EventWakeRules);
                Case("Event weather, gathering, hunger and energy", EventActivity);
                Case("Event prices, shop access and limited offers", EventShops);
                Case("Wake-up amounts and event counters survive loading", EventPersistence);
                Case("Death during sleep cannot restore energy or resume time", DeathDuringSleep);
                Case("Zero-health state cannot be rescued by cure, food or advance", NoResurrection);
                Case("Free rest is available without money; first upgrade improves it", FreeAndUpgradedRest);
                Case("One bench rest per sleep survives midnight, morning and save reload", BenchRestCycle);
                Case("Treatment then upgrades wins once and freezes the campaign", () => Progression(true));
                Case("Upgrades then treatment wins once and freezes the campaign", () => Progression(false));
                Case("Versioned save round-trip restores the complete campaign", SaveRoundTrip);
                Case("Invalid replacement preserves valid save; corrupt primary falls back", SaveReplacementAndFallback);
                Case("Missing and fully corrupt saves fail safely", CorruptAndMissingSave);
                Case("Defeat tombstone rejects backup resurrection; New Game saves cleanly", PermanentDefeatSave);
                Case("Difficulty balances, interest, save compatibility and independent bank terms", DifficultyRules);
                Case("Medium productive route pays the mortgage and wins", () => DebtRoute(Difficulty.Medium));
                Case("Hard productive route clears both debts and wins", () => DebtRoute(Difficulty.Hard));
                Case("Hard can recover from missing a shift and buying an extra meal", () => DebtRoute(Difficulty.Hard, true));
                Case("Default productive daily route reaches victory with consistent care", EconomicRoute);
            }
            finally
            {
                SaveStore.DirectoryOverride = previousOverride;
                // This unique directory is created by this run and only contains our own top-level save files.
                // Nonrecursive cleanup cannot escape through an unexpected child directory.
                try
                {
                    foreach (string file in Directory.GetFiles(temporaryDirectory, "*", SearchOption.TopDirectoryOnly)) File.Delete(file);
                    Directory.Delete(temporaryDirectory, false);
                }
                catch (Exception e) { Results.AppendLine("NOTE: Temporary test-file cleanup: " + e.Message); }
            }
            Results.AppendLine();
            Results.AppendLine($"RESULT: {passed} passed; {failed} failed.");
            if (routeEvidence.Length > 0) Results.AppendLine(routeEvidence);
            Results.AppendLine("Unverified here: actual input, transitions, collision/depth rendering, animation, responsive layout, Windows build/player and 15–30-minute normal-speed pacing.");
            string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Verification");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "core-results.txt"), Results.ToString());
            return Results.ToString();
        }

        static void Case(string name, Action test)
        {
            try { test(); passed++; Results.AppendLine("PASS: " + name); }
            catch (Exception e) { failed++; Results.AppendLine("FAIL: " + name + " | " + e.Message); }
        }

        static GameSimulation Fresh(out GameState state)
        {
            var config = new GameConfig();
            state = GameState.Create(config, "Girl");
            // Keep unrelated baseline routes deterministic. They never withdraw savings.
            return new GameSimulation(config, state, () => DailyEvent.BankFreeze);
        }

        static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static void Equal(float actual, float expected, string label, float tolerance = .02f)
        { Assert(Math.Abs(actual - expected) <= tolerance, $"{label}: expected {expected}, got {actual}"); }
        static void Do(GameSimulation sim, string action, int quantity = 1)
        { Assert(sim.Perform(action, quantity), action + " rejected: " + sim.LastMessage); }
        static void No(GameSimulation sim, string action, int quantity = 1)
        { Assert(!sim.Perform(action, quantity), action + " unexpectedly succeeded"); }
        static string Snapshot(GameState state) => JsonUtility.ToJson(state);
        static void ResetTestSaves()
        { foreach (string file in Directory.GetFiles(temporaryDirectory, "*", SearchOption.TopDirectoryOnly)) File.Delete(file); }

        static void WeatherClock()
        {
            ResetTestSaves();
            var sim = Fresh(out var state);
            state.cured = true;
            Equal(sim.MovementSpeed, sim.Config.movementSpeed * 1.25f, "Sunny movement");
            uint startingSeed = state.weatherRandomState;
            sim.Advance(1019 - state.totalMinutes);
            Assert(state.weather == Weather.Sunny && state.weatherStreak == 0 && state.weatherRandomState == startingSeed,
                "First morning or afternoon consumed a forecast");
            sim.Advance(1);
            Assert(state.weatherStreak == 1 && state.weatherRandomState != startingSeed, "First evening missed its draw");
            Assert(SaveStore.Save(state), "Could not save the evening weather");
            Assert(SaveStore.TryLoad(out var restored), "Could not restore the evening weather");
            var sleeper = new GameSimulation(sim.Config, restored, () => DailyEvent.BankFreeze);
            Assert(restored.weather == state.weather && restored.weatherRandomState == state.weatherRandomState &&
                restored.weatherStreak == state.weatherStreak, "Loading rerolled the forecast");
            Do(sleeper, "Sleep");
            sim.Advance(120);
            uint nightSeed = state.weatherRandomState;
            Assert(nightSeed != restored.weatherRandomState, "Sleep skipped the morning draw");
            sim.Advance(659);
            Assert(state.weatherRandomState == nightSeed, "Midnight rerolled the overnight weather");
            sim.Advance(1);
            Assert(state.weatherRandomState == restored.weatherRandomState && state.weather == restored.weather &&
                state.weatherStreak == restored.weatherStreak, "Sleep and exploration reached different morning forecasts");
            foreach (float interval in new[] { 360f, 300f, 120f })
            {
                uint seed = state.weatherRandomState;
                sim.Advance(interval - 1);
                Assert(state.weatherRandomState == seed, "Forecast changed within a period");
                sim.Advance(1);
                Assert(state.weatherRandomState != seed, "Later day missed an afternoon, evening or night draw");
            }
            var legacy = GameState.Create(sim.Config, "Girl");
            legacy.totalMinutes = 2400;
            new GameSimulation(sim.Config, legacy);
            Assert(legacy.Valid() && legacy.weatherStreak == 1, "Pre-weather save did not initialize its current period");
        }

        static void WeatherOdds()
        {
            var sim = Fresh(out var state);
            sim.Config.hungerDecayPerHour = 0;
            state.cured = true;
            const int samples = 3000;
            foreach (Weather previous in Enum.GetValues(typeof(Weather)))
            for (int streak = 0; streak <= 3; streak++)
            {
                int[] counts = new int[3];
                for (uint sample = 1; sample <= samples; sample++)
                {
                    state.totalMinutes = streak == 0 ? 1019 : 1139;
                    state.weather = previous;
                    state.weatherStreak = streak;
                    state.weatherRandomState = unchecked(sample * 2654435761u);
                    sim.Advance(1);
                    counts[(int)state.weather]++;
                }
                double expectedRepeat = 1.0 / (3 + 2 * streak);
                foreach (Weather outcome in Enum.GetValues(typeof(Weather)))
                {
                    double expected = outcome == previous ? expectedRepeat : (1 - expectedRepeat) / 2;
                    Assert(Math.Abs(counts[(int)outcome] / (double)samples - expected) < .025,
                        $"Unexpected {outcome} odds after {streak} periods of {previous}");
                }
            }
        }

        static void BankSavings()
        {
            ResetTestSaves();
            var sim = Fresh(out var state);
            state.mealCoverage = state.medicineCoverage = 5 * 1440;
            sim.Config.hungerDecayPerHour = 0;
            state.location = "BankInterior";
            state.totalMinutes = GameSimulation.HoursFor("Banker").Opens;
            No(sim, "Deposit", 1);
            Assert(sim.OpenSavings() && !sim.OpenSavings(), "Savings signup should succeed only once");
            No(sim, "Deposit", state.money + 1);
            No(sim, "Withdraw", 1);
            Do(sim, "Deposit", 25);
            Assert(state.money == 15 && state.savings == 25 && state.score == 0, "Deposit did not move cash exactly once");
            sim.Advance(1440 - state.totalMinutes);
            Assert(state.Day == 2 && state.savings == 26 && state.savingsInterestRemainder == 50, "First interest credit lost fractional coins");
            No(sim, "Withdraw", 1);
            Assert(SaveStore.Save(state), "Bank interior save was rejected");
            Assert(SaveStore.TryLoad(out var loaded), "Bank interior save did not load");
            Assert(loaded.location == "BankInterior" && loaded.savings == 26 && loaded.savingsInterestRemainder == 50, "Bank savings and position changed on load");
            sim = new GameSimulation(sim.Config, loaded);
            sim.Advance(1440 + GameSimulation.HoursFor("Banker").Opens);
            Assert(loaded.Day == 3 && loaded.savings == 28 && loaded.savingsInterestRemainder == 6, "Second midnight did not complete the interest coin");
            Do(sim, "Withdraw", 28);
            Assert(loaded.money == 43 && loaded.savings == 0 && loaded.savingsInterestRemainder == 0 && loaded.moneyEarned == 0 && loaded.score == 0, "Withdrawal paid the wrong amount or counted transfers as earnings");

            string legacy = Snapshot(GameState.Create(sim.Config, "Boy"))
                .Replace(",\"savings\":0", "").Replace(",\"savingsInterestRemainder\":0", "")
                .Replace(",\"loanBalance\":0", "").Replace(",\"loanDueDay\":0", "")
                .Replace(",\"loanPrincipal\":0", "").Replace(",\"loanCreditLimit\":200", "").Replace(",\"loanDueAtMinute\":0", "");
            var oldState = JsonUtility.FromJson<GameState>(legacy);
            Assert(oldState.Valid() && oldState.savings == 0 && oldState.loanBalance == 0, "A pre-bank save did not default to empty bank accounts");
        }

        static void CardAccounts()
        {
            foreach (var (tier, cash, limit, fee, days, late, gain, loss) in new[] {
                (CreditCard.Blue, 50, 200, 10, 3, 10, 50, 50),
                (CreditCard.Gold, 250, 500, 5, 5, 4, 75, 25),
                (CreditCard.Black, 500, 1000, 2, 7, 1, 100, 10) })
            {
                ResetTestSaves();
                var sim = Fresh(out var s);
                s.totalMinutes = 600;
                s.cured = true;
                sim.Config.hungerDecayPerHour = 0;
                No(sim, "Borrow"); No(sim, "Deposit"); No(sim, "Repay"); No(sim, "Withdraw");
                s.money = cash - 1;
                Assert(!sim.IssueCard(tier, true), "Insufficient funds");
                s.money++;
                Assert(!sim.IssueCard(tier, false) && sim.IssueCard(tier, true), "Age retry");
                Assert(s.money == cash && sim.CreditLimit == limit && !sim.IssueCard(tier, true), "Free signup without resets");
                Do(sim, "Borrow", limit);
                Equal(s.loanBalance, limit + limit * fee / 100, "Draw charge");
                Equal(s.loanDueDay, days + 1, "Card term");
                Assert(!sim.IssueCard(CreditCard.Black, true), "Cannot swap active loans");
                Assert(SaveStore.Save(s) && SaveStore.TryLoad(out var check) && check.creditCard == tier && check.adultConfirmed, "Card and confirmation persist");
                s.money = 5000;
                Do(sim, "Repay", s.loanBalance);
                Equal(sim.CreditLimit, limit * (100 + gain) / 100, "On-time credit");
                int before = sim.CreditLimit;
                Do(sim, "Borrow", 100);
                sim.Advance(days * 1440 + 840);
                Equal(s.loanBalance, (float)Math.Ceiling((100 + fee) * (100 + late) / 100.0), "Overdue charge");
                sim.Advance(600);
                No(sim, "Borrow");
                Do(sim, "Repay", s.loanBalance);
                Equal(sim.CreditLimit, before * (100 - loss) / 100, "Late credit");
            }
            foreach (var difficulty in new[] { Difficulty.Medium, Difficulty.Hard })
            {
                var config = new GameConfig();
                var s = GameState.Create(config, "Boy", difficulty);
                var sim = new GameSimulation(config, s);
                s.money = 500 + s.mortgageBalance;
                s.totalMinutes = 600;
                Assert(!sim.IssueCard(CreditCard.Black, true), "Mortgage blocks Black");
                Assert(sim.IssueCard(CreditCard.Gold, true), "Gold only needs coins");
                Do(sim, "PayMortgage", s.mortgageBalance);
                Assert(sim.IssueCard(CreditCard.Black, true), "Paying the mortgage unlocks Black");
            }
            var old = GameState.Create(new GameConfig(), "Boy", Difficulty.Hard);
            old.jobDay = old.Day; old.workshopStreak = 3;
            old.loanBalance = 110; old.loanDueDay = 4; old.loanCreditLimit = 300; old.savings = 20;
            var migrated = new GameSimulation(new GameConfig(), old);
            Assert(old.workshopStreak == migrated.DiscountShifts && migrated.ShiftsLeft == 2 && old.savingsOpen &&
                old.creditCard == CreditCard.Blue && migrated.CreditLimit == 300, "Existing accounts and discount survive");
        }

        static void ShiftLimits()
        {
            foreach (var (difficulty, shifts) in new[] { (Difficulty.Easy, 1), (Difficulty.Medium, 2), (Difficulty.Hard, 3) })
            {
                ResetTestSaves();
                var config = new GameConfig();
                var s = GameState.Create(config, "Girl", difficulty);
                var sim = new GameSimulation(config, s);
                s.cured = true;
                s.totalMinutes = 480;
                Do(sim, "Job");
                s.totalMinutes = 2880 + 480;
                for (int day = 0; day < 3; day++)
                {
                    s.totalMinutes = (day + 2) * 1440 + 480;
                    s.energy = s.hunger = 100;
                    for (int i = 0; i < shifts; i++)
                    {
                        int coins = s.money;
                        Do(sim, "Job");
                        Equal(s.money, coins + sim.Config.jobPay, "Shift pay");
                        Equal(s.workshopStreak, day * shifts + i + 1, "Loyalty after a missed day");
                        int earned = s.money;
                        s.money = sim.Config.toolUpgrade1Cost / 2;
                        Assert(sim.CanPerform("UpgradeAxe", 1, out _) == (day == 2 && i == shifts - 1), "Discount unlocked too early or late");
                        s.money = earned;
                        Assert(SaveStore.Save(s) && SaveStore.TryLoad(out s), "Shift save");
                        sim = new GameSimulation(config, s);
                        Equal(sim.ShiftsLeft, shifts - i - 1, "Daily limit after Continue");
                    }
                    No(sim, "Job");
                }
                s.totalMinutes += 2880;
                int balance = s.money;
                Do(sim, "UpgradeAxe");
                Equal(balance - s.money, sim.Config.toolUpgrade1Cost / 2, "Earned discount remains permanent");
            }
        }

        static void BankLoan()
        {
            ResetTestSaves();
            var sim = Fresh(out var state);
            sim.Config.hungerDecayPerHour = 0;
            var bank = GameSimulation.HoursFor("Banker");
            state.totalMinutes = bank.Opens;
            state.mealCoverage = state.medicineCoverage = 10 * 1440;
            state.money = 400;
            Assert(sim.IssueCard(CreditCard.Blue, true), "Blue signup");
            Do(sim, "Borrow", 100);
            Assert(sim.AvailableCredit == 100 && state.loanBalance == 110 && state.loanDueDay == 4 && state.LoanDueMinute == 900,
                "First draw did not reserve principal and set the bank deadline");
            sim.Advance(1440);
            No(sim, "Borrow", 200);
            Do(sim, "Borrow", 100);
            No(sim, "Borrow", 1);
            Assert(state.loanBalance == 220 && state.loanPrincipal == 200 && state.loanDueDay == 4,
                "A second draw lost track of the combined debt or extended the deadline");
            Do(sim, "Repay", 21);
            Assert(state.loanBalance == 199 && sim.AvailableCredit == 1 && sim.CreditLimit == 200,
                "Partial repayment did not pay interest first or adjusted the limit early");
            Assert(SaveStore.Save(state), "Active loan save was rejected");
            Assert(SaveStore.TryLoad(out var loaded), "Active loan save did not load");
            sim = new GameSimulation(sim.Config, loaded);
            Assert(sim.AvailableCredit == 1 && loaded.loanDueDay == 4, "Credit and deadline changed on load");
            Do(sim, "Repay", 199);
            Assert(sim.CreditLimit == 300 && sim.AvailableCredit == 300, "On-time payoff failed to grant 50% more credit");
            Do(sim, "Borrow", 100);
            loaded.cured = true;
            loaded.houseLevel = 2;
            sim.CheckTerminal();
            Assert(!loaded.terminal, "Campaign ended before repayment");
            sim.Advance((loaded.loanDueDay - 1) * 1440 + bank.Closes - 1 - loaded.totalMinutes);
            Assert(!loaded.LoanOverdue, "Loan became overdue before closing time");
            sim.Advance(1);
            Assert(loaded.LoanOverdue && loaded.loanBalance == 110, "Deadline should flag the loan before the midnight charge");
            No(sim, "Repay", 110);
            sim.Advance(1440 - bank.Closes + bank.Opens);
            Assert(loaded.loanBalance == 121, "The first overdue midnight charged the wrong interest");
            No(sim, "Borrow", 1);
            Assert(SaveStore.Save(loaded) && SaveStore.TryLoad(out loaded), "Overdue loan did not round-trip");
            sim = new GameSimulation(sim.Config, loaded);
            sim.Advance(1440);
            Assert(loaded.loanBalance == 134, "The next overdue midnight did not compound exactly once after reloading");
            Do(sim, "Repay", 134);
            Assert(sim.CreditLimit == 150 && loaded.loanBalance == 0 && loaded.loanDueDay == 0 &&
                loaded.terminal && loaded.won, "Late payoff failed to halve the limit or complete the campaign");
        }

        static void TutorialChecklist()
        {
            var config = new GameConfig(); var state = GameState.Create(config, "Boy"); var sim = new GameSimulation(config, state);
            var tasks = new List<HotoTask>(); HotoTaskList.Build(state, tasks);
            Assert(tasks.Count == 7 && state.tutorialTasks == 0, "Fresh list must show five tutorial tasks and two main goals");
            Do(sim, "Feed"); Assert(state.tutorialTasks == HotoTaskList.Feed, "Feeding must not complete medicine");
            HotoTaskList.Build(state, tasks); Assert(tasks.Count == 6 && tasks[0].Title == "Give Mom medicine", "A completed task disappears independently while the rest remain");
            Do(sim, "Medicine"); Do(sim, "Wood"); Do(sim, "Fish"); Do(sim, "SellWood");
            Assert(state.tutorialTasks == HotoTaskList.All, "All five actions should complete the tutorial");
            Assert(SaveStore.Save(state) && SaveStore.TryLoad(out GameState loaded) && loaded.tutorialTasks == HotoTaskList.All, "Checklist must survive save/load");
            HotoTaskList.Build(state, tasks); Assert(tasks.Count == 2, "Only the two main goals remain when needs are healthy");
            state.hunger = 15; state.energy = 10; state.mealCoverage = 0; HotoTaskList.Build(state, tasks);
            Assert(tasks.Count == 5 && tasks[0].Urgent && tasks[1].Urgent && tasks[2].Urgent, "Urgent needs precede the two main goals");
            state.tutorialTasks &= ~HotoTaskList.Medicine; state.cured = true; state.hunger = state.energy = 100; state.mealCoverage = 720;
            HotoTaskList.Build(state, tasks); Assert(tasks.Count == 1 && tasks[0].Title == "Upgrade the family home", "Cured Mom and the unnecessary medicine task must both disappear");
            int flags = state.tutorialTasks; state.wood = 0; No(sim, "SellWood"); Assert(state.tutorialTasks == flags, "Rejected action cannot mutate tutorial progress");
            Assert(GameState.Create(config, "Girl").tutorialTasks == 0, "New game must reset checklist progress");
        }

        static void NewCampaign()
        {
            var config = new GameConfig();
            var old = GameState.Create(config, "Boy");
            old.woodActions = 4; old.fishActions = 4; old.jobDay = old.Day; old.houseLevel = 2;
            old.cured = old.terminal = true; old.money = 0; old.wood = 9;
            var state = GameState.Create(config, "Girl");
            Assert(state.Valid() && state.character == "Girl", "Fresh character/state invalid");
            Assert(state.campaignId != old.campaignId, "Campaign identity reused");
            Equal(state.totalMinutes, config.morningMinute, "Morning");
            Equal(state.money, config.startingMoney, "Starting coins");
            Equal(state.meals, config.startingMeals, "Starting meals");
            Equal(state.medicine, config.startingMedicine, "Starting medicine");
            Assert(state.wood == 0 && state.fish == 0 && state.woodActions == 0 && state.fishActions == 0 && state.jobDay == -1, "Resource/job usage carried over");
            Assert(!state.cured && !state.terminal && !state.won && state.houseLevel == 0 && state.score == 0 && state.moneyEarned == 0 && state.moneySpent == 0, "Progress/ending carried over");
        }

        static void InvalidTransactions()
        {
            var sim = Fresh(out var state);
            state.wood = state.fish = 10;
            foreach (string action in new[] { "BuyMeal", "BuyMedicine", "SellWood", "SellFish" })
            {
                foreach (int quantity in new[] { 0, -1, int.MinValue, 1000, int.MaxValue })
                {
                    string before = Snapshot(state);
                    No(sim, action, quantity);
                    Assert(Snapshot(state) == before, "Invalid quantity mutated state: " + action);
                }
            }
            state.money = 0; state.wood = state.fish = 0;
            foreach (string action in new[] { "BuyMeal", "BuyMedicine", "SellWood", "SellFish", "Upgrade", "Cure", "Cook" })
            {
                string before = Snapshot(state);
                No(sim, action);
                Assert(Snapshot(state) == before, "Unaffordable action mutated state: " + action);
            }
        }

        static void RepeatedTransactions()
        {
            var sim = Fresh(out var state);
            state.totalMinutes = GameSimulation.HoursFor("Clinic").Opens;
            state.wood = 1; state.fish = 1; state.meals = 0;
            Do(sim, "SellWood"); Do(sim, "SellFish");
            int coins = state.money, score = state.score, earnings = state.moneyEarned;
            for (int i = 0; i < 100; i++) { No(sim, "SellWood"); No(sim, "SellFish"); No(sim, "SellMeal"); No(sim, "SellMedicine"); }
            Equal(state.money, coins, "Repeated-sale coins"); Equal(state.score, score, "Repeated-sale score"); Equal(state.moneyEarned, earnings, "Repeated-sale earnings");
            int before = state.money; Do(sim, "BuyMeal"); Do(sim, "BuyMedicine");
            Equal(state.money, before - sim.Config.mealPrice - sim.Config.medicinePrice, "Supply purchase");
            Equal(state.score, score, "Spending must preserve earned score");
            Assert(state.wood == 0 && state.fish == 0 && state.money >= 0, "Inventory or balance underflow");
        }

        static void MarketOffers()
        {
            var sim = Fresh(out var state);
            state.money = 100; state.totalMinutes = 10 * 60;
            var c = sim.Config;
            var goods = new[]
            {
                (InventoryItem.Wood, "BuyWood", "SellWood", c.woodPrice + c.woodBuyMarkup, c.woodPrice),
                (InventoryItem.Fish, "BuyFish", "SellFish", c.fishPrice + c.fishBuyMarkup, c.fishPrice),
                (InventoryItem.Meal, "BuyMeal", "SellMeal", c.mealPrice, c.mealSellPrice)
            };
            foreach (var (item, buy, sell, buyPrice, sellPrice) in goods)
            {
                int money = state.money, stock = state.ItemCount(item);
                Assert(buyPrice > sellPrice, "Buying must cost more than selling " + item);
                Do(sim, buy, 2);
                Assert(state.money == money - buyPrice * 2 && state.ItemCount(item) == stock + 2, "Buy uses its quoted total.");
                Do(sim, sell, 2);
                Assert(state.money == money - (buyPrice - sellPrice) * 2 && state.ItemCount(item) == stock, "Sell uses its quoted total.");
            }
        }

        static void DailyRenewal()
        {
            foreach (var (level, uses, amount) in new[] { (Difficulty.Easy, 5, 3), (Difficulty.Medium, 4, 2), (Difficulty.Hard, 3, 2) })
                CheckGathering(level, uses, amount);
        }

        static void CheckGathering(Difficulty level, int uses, int amount)
        {
            var config = new GameConfig();
            var state = GameState.Create(config, "Girl", level);
            var sim = new GameSimulation(config, state);
            Equal(sim.Config.woodQuota, uses, "Daily chops");
            Equal(sim.Config.fishQuota, uses, "Daily catches");
            Equal(sim.Config.woodQuantity, amount, "Wood per chop");
            Equal(sim.Config.fishQuantity, amount, "Fish per catch");
            for (int i = 0; i < uses; i++) Do(sim, "Wood");
            No(sim, "Wood");
            Assert(sim.CanPerform("Fish", 1, out _), "Gathering limits must be independent");
            for (int i = 0; i < sim.Config.fishQuota; i++) Do(sim, "Fish");
            for (int i = 0; i < GameConfig.DailyShifts(level); i++) Do(sim, "Job");
            No(sim, "Wood"); No(sim, "Fish"); No(sim, "Job");
            Equal(state.wood, sim.Config.woodQuota * sim.Config.woodQuantity, "Wood supply");
            Equal(state.fish, sim.Config.fishQuota * sim.Config.fishQuantity, "Fish supply");
            int day = state.Day;
            sim.Advance(1440 - state.totalMinutes % 1440 + 1);
            Assert(state.Day == day + 1 && state.woodActions == 0 && state.fishActions == 0, "Daily reset missing");
            // Easy fills both resource stacks completely. Free bag space before checking renewal.
            state.wood = state.fish = 0;
            state.energy = config.maxStat;
            Assert(sim.CanPerform("Wood", 1, out _) && sim.CanPerform("Fish", 1, out _), "Next-day gathering still unavailable");
            No(sim, "Job"); // Renewed daily availability still respects the workshop's hours.
            sim.Advance(GameSimulation.HoursFor("Job").Opens - state.totalMinutes % 1440);
            Assert(sim.CanPerform("Job", 1, out _), "Next-day job unavailable when workshop reopens");
        }

        static void ShopHours()
        {
            var sim = Fresh(out var state);
            state.money = 1000; state.wood = state.fish = 10;
            state.savingsOpen = true;
            foreach (var (action, opens, closes) in new[] { ("BuyMeal", 6, 20), ("BuyMedicine", 9, 19), ("Job", 8, 20), ("Deposit", 9, 15) })
            foreach (int day in new[] { 0, 1440, 6 * 1440 })
            foreach (float minute in new[] { 0, opens * 60 - .01f, opens * 60f, closes * 60 - .01f, closes * 60f, 1439.99f })
            {
                state.totalMinutes = day + minute;
                bool open = minute >= opens * 60 && minute < closes * 60;
                Assert(sim.ShopOpen(GameSimulation.ShopForAction(action)) == open, "Incorrect shop boundary for " + action);
                if (!open)
                {
                    string before = Snapshot(state);
                    No(sim, action);
                    Assert(Snapshot(state) == before && sim.LastMessage.Contains($"{opens:00}:00"),
                        "Closed shop changed state or omitted reopening time: " + action);
                }
                else if (action != "Job") Assert(sim.CanPerform(action, 1, out _), "Open shop blocked " + action);
            }
            state.totalMinutes = 18 * 60;
            Assert(sim.CanPerform("Job", 1, out _), "Shift ending at closing should be possible");
            state.totalMinutes += .1f;
            No(sim, "Job");
            Assert(sim.CanPerform("Sleep", 1, out _), "Shop hours must not block home actions");
        }

        static void ClinicMedicine()
        {
            var sim = Fresh(out var state);
            state.totalMinutes = GameSimulation.HoursFor("Clinic").Opens;
            Equal(sim.Config.medicinePrice, 25, "Default medicine price");
            Assert(GameSimulation.ShopForAction("BuyMedicine") == "Clinic" && GameSimulation.ShopForAction("BuyMeal") == "Merchant", "Supply locations");
            state.money = 75;
            int stock = state.medicine;
            Do(sim, "BuyMedicine", 3);
            Assert(state.money == 0 && state.moneySpent == 75 && state.medicine == stock + 3, "Bulk medicine purchase accounting");
            state.money = 24; No(sim, "BuyMedicine");
            state.money = 25; Do(sim, "BuyMedicine");
            Assert(state.money == 0 && state.medicine == stock + 4, "Exact medicine balance");
            state.medicine = 0;
            sim.CanPerform("Medicine", 1, out string reason);
            Assert(reason.Contains("clinic"), "Missing medicine should direct the player to the clinic");
        }

        static void SkipAcrossMidnight()
        {
            var sim = Fresh(out var state);
            state.totalMinutes = 1430; state.mealCoverage = state.medicineCoverage = 1440;
            state.woodActions = 3; int day = state.Day;
            Do(sim, "Wood");
            Equal(state.totalMinutes, 1460, "Single time skip");
            Equal(state.wood, sim.Config.woodQuantity, "Single reward");
            Equal(state.energy, sim.Config.maxStat - sim.Config.woodEnergy, "Single energy charge");
            Assert(state.Day == day + 1 && state.woodActions == 0, "Midnight renewal did not occur during action");
        }

        static void WorkshopInvestments()
        {
            var sim = Fresh(out var state);
            var config = sim.Config;
            string legacy = Snapshot(state).Replace(",\"stoveLevel\":0", "").Replace(",\"fishingRodLevel\":0", "")
                .Replace(",\"axeLevel\":0", "").Replace(",\"workshopStreak\":0", "");
            var oldState = JsonUtility.FromJson<GameState>(legacy);
            Assert(oldState.Valid() && oldState.stoveLevel == 0 && oldState.fishingRodLevel == 0 &&
                oldState.axeLevel == 0 && oldState.workshopStreak == 0, "Older saves start without upgrades or loyalty");
            var tools = new[]
            {
                ("UpgradeStove", "Cook", config.cookMinutes, config.cookEnergy),
                ("UpgradeFishingRod", "Fish", config.fishMinutes, config.fishEnergy),
                ("UpgradeAxe", "Wood", config.woodMinutes, config.woodEnergy)
            };
            int opens = GameSimulation.HoursFor("Job").Opens;
            state.totalMinutes = opens - 1;
            No(sim, "UpgradeStove");
            state.totalMinutes = opens;
            state.money = config.toolUpgrade1Cost - 1;
            No(sim, "UpgradeStove");
            Assert(state.stoveLevel == 0 && state.moneySpent == 0, "Rejected purchase changed the campaign");
            state.money = config.toolUpgrade1Cost;
            No(sim, "UpgradeStove", 2);
            Do(sim, "UpgradeStove");
            Equal(state.moneySpent, config.toolUpgrade1Cost, "Full first-tier price");

            state.cured = true;
            Do(sim, "Job"); No(sim, "Job");
            Assert(state.workshopStreak == 1, "Repeated shift advanced the streak");
            state.totalMinutes = 2 * 1440 + opens;
            Do(sim, "Job");
            Assert(state.workshopStreak == 1, "A skipped day did not restart the streak");
            state.totalMinutes = 3 * 1440 + opens;
            Do(sim, "Job");
            Equal(state.workshopStreak, 2, "Consecutive second shift");
            state.totalMinutes = 4 * 1440 + opens;
            Do(sim, "Job");
            Equal(state.workshopStreak, 3, "Consecutive third shift");

            state.totalMinutes = 7 * 1440 + opens;
            state.money = 1000;
            foreach (var (upgrade, action, minutes, energy) in tools)
            {
                for (int level = 1; level <= 2; level++)
                {
                    int spent = state.moneySpent, wallet = state.money;
                    float now = state.totalMinutes;
                    if (upgrade != "UpgradeStove" || level != 1)
                    {
                        int price = (level == 1 ? config.toolUpgrade1Cost : config.toolUpgrade2Cost) / 2;
                        Do(sim, upgrade);
                        Equal(state.moneySpent - spent, price, upgrade + " recorded spending");
                        Equal(wallet - state.money, price, upgrade + " loyalty wallet debit");
                    }
                    Equal(state.totalMinutes, now, upgrade + " purchase time");
                    float multiplier = level == 1 ? .5f : .2f;
                    state.wood = state.fish = 1;
                    state.energy = energy * multiplier - .05f;
                    No(sim, action);
                    state.energy = energy * multiplier;
                    Do(sim, action);
                    Equal(state.totalMinutes - now, minutes * multiplier, action + " time at tier " + level);
                    Equal(state.energy, 0, action + " energy at tier " + level);
                }
                No(sim, upgrade);
            }
            Assert(state.stoveLevel == 2 && state.fishingRodLevel == 2 && state.axeLevel == 2,
                "Every tool caps at two upgrades");
        }

        static void HardToolSavings()
        {
            // Start with one night's recovery and compare identical gathering and cooking plans.
            foreach (int tier in new[] { 0, 1, 2 })
            {
                var config = new GameConfig();
                var s = GameState.Create(config, "Boy", Difficulty.Hard);
                var sim = new GameSimulation(config, s);
                s.axeLevel = s.fishingRodLevel = s.stoveLevel = tier;
                s.energy = sim.Config.SleepEnergy;
                s.totalMinutes = GameSimulation.HoursFor("Job").Opens;
                float start = s.totalMinutes;
                for (int i = 0; i < 3; i++) { Do(sim, "Wood"); Do(sim, "Fish"); }
                for (int i = 0; i < 2; i++) Do(sim, "Cook");
                Equal(s.totalMinutes - start, new[] { 312.5f, 156.4f, 62.5f }[tier], "Hard minutes at tier " + tier);
                Equal(80 - s.energy, new[] { 51.8f, 25.9f, 10.5f }[tier], "Hard energy at tier " + tier);
                Do(sim, "Job"); Do(sim, "Job");
                if (tier == 0) No(sim, "Job");
                else Do(sim, "Job");
            }
        }

        static void CookingAndCare()
        {
            var sim = Fresh(out var state);
            state.wood = state.fish = 1; state.hunger = 20;
            int meals = state.meals; float start = state.totalMinutes;
            Do(sim, "Cook");
            Assert(state.wood == 0 && state.fish == 0 && state.meals == meals + 1, "Recipe inventory mismatch");
            Equal(state.totalMinutes, start + sim.Config.cookMinutes, "Cook time");
            Equal(state.energy, sim.Config.maxStat - sim.Config.cookEnergy, "Cook energy");
            float hungerBefore = state.hunger;
            Do(sim, "Eat"); Equal(state.hunger, Math.Min(sim.Config.maxStat, hungerBefore + sim.Config.mealHungerRestore), "Meal hunger");
            Do(sim, "Feed"); Do(sim, "Medicine");
            Equal(state.mealCoverage, sim.Config.mealCoverageHours * 60, "Meal coverage");
            Equal(state.medicineCoverage, sim.Config.medicineCoverageHours * 60, "Medicine coverage");
            int score = state.score, food = state.meals, medicine = state.medicine;
            No(sim, "Feed"); No(sim, "Medicine");
            Assert(state.meals == food && state.medicine == medicine && state.score == score, "Repeated care charged or scored twice");
        }

        static void BagCapacity()
        {
            var state = GameState.Create(new GameConfig(), "Boy");
            int bagCapacityWood = (GameState.BagSlots - 4) * GameState.ItemsPerSlot;
            state.wood = bagCapacityWood + 1; state.fish = 6; state.meals = 5; state.medicine = 5;
            string path = Path.Combine(temporaryDirectory, "campaign-v1.json");
            File.WriteAllText(path, JsonUtility.ToJson(state));
            Assert(SaveStore.TryLoad(out var loaded), "Existing over-capacity save did not load.");
            Assert(loaded.BagSlotsUsed == GameState.BagSlots && loaded.wood == bagCapacityWood && loaded.chestWood == 1 &&
                loaded.fish == 6 && loaded.meals == 5 && loaded.medicine == 5, "Overflow migration lost stock or left the bag over capacity.");
            Assert(SaveStore.Save(loaded) && SaveStore.TryLoad(out var reloaded) && reloaded.chestWood == 1 && reloaded.wood == bagCapacityWood,
                "Bag and chest did not round-trip separately.");

            var sim = new GameSimulation(new GameConfig(), loaded);
            loaded.totalMinutes = 10 * 60;
            loaded.money = 100;
            No(sim, "Wood"); No(sim, "BuyMeal"); No(sim, "BuyMedicine");
            loaded.fish = 10;
            No(sim, "Fish"); No(sim, "Cook");
            loaded.fish = 6;
            Do(sim, "Cook");
            Assert(loaded.fish == 5 && loaded.wood == bagCapacityWood - 1 && loaded.meals == 6 && loaded.BagSlotsUsed == GameState.BagSlots,
                "Cooking should use a slot freed by its ingredients.");
            Do(sim, "BuyMeal");
            Assert(loaded.meals == 7 && loaded.BagSlotsUsed == GameState.BagSlots, "A purchase should top up a partial stack in a full bag.");
        }

        static void CuredMotherIndependent()
        {
            var sim = Fresh(out var state);
            state.totalMinutes = GameSimulation.HoursFor("Clinic").Opens;
            state.money = sim.Config.cureCost;
            state.mealCoverage = state.medicineCoverage = -5000;
            state.momHealth = 40;
            Do(sim, "Cure");
            Assert(state.cured && !state.terminal && state.momHealth == sim.Config.maxStat, "Treatment did not restore a living independent Mom");
            string before = Snapshot(state);
            No(sim, "Feed"); No(sim, "Medicine");
            Assert(Snapshot(state) == before, "Cured Mom consumed food, medicine, time or score");
            sim.Config.hungerDecayPerHour = 0; // Isolate Mom's survival from the child's food needs.
            sim.Advance(5 * 1440);
            Assert(!state.terminal && state.momHealth == sim.Config.maxStat, "Cured Mom lost health without care");
            Assert(state.mealCoverage == -5000 && state.medicineCoverage == -5000, "Irrelevant care timers continued after treatment");
            state.tutorialTasks = 0;
            var tasks = new List<HotoTask>();
            HotoTaskList.Build(state, tasks);
            Assert(!tasks.Exists(t => t.Title.Contains("Mom")), "Cured Mom still has tutorial or urgent care tasks");
            Assert(SaveStore.Save(state), "Independent Mom did not save");
            Assert(SaveStore.TryLoad(out var loaded), "Independent Mom did not load");
            var resumed = new GameSimulation(sim.Config, loaded);
            resumed.Advance(1440);
            Assert(loaded.cured && loaded.momHealth == sim.Config.maxStat && !resumed.CanPerform("Feed", 1, out _) && !resumed.CanPerform("Medicine", 1, out _), "Loading restored outdated care requirements");
        }

        static void ChildDeathDuringAction()
        {
            var sim = Fresh(out var state);
            state.hunger = 0; state.childHealth = .01f;
            int wood = state.wood, coins = state.money, score = state.score;
            No(sim, "Wood");
            Assert(state.terminal && !state.won && state.childHealth == 0, "Child did not die during skip");
            Assert(state.wood == wood && state.money == coins && state.score == score, "Action rewarded after death");
            string ended = Snapshot(state);
            No(sim, "Job"); No(sim, "Sleep"); sim.Advance(1440); sim.CheckTerminal();
            Assert(Snapshot(state) == ended, "Terminal state changed");
        }

        static void MomDeathDuringJob()
        {
            var sim = Fresh(out var state);
            state.totalMinutes = GameSimulation.HoursFor("Job").Opens;
            state.mealCoverage = state.medicineCoverage = -sim.Config.careGraceHours * 60;
            state.momHealth = .01f; int money = state.money;
            No(sim, "Job");
            Assert(state.terminal && !state.won && state.momHealth == 0, "Mom did not die during skip");
            Assert(state.money == money && state.moneyEarned == 0 && state.workshopStreak == 0, "Unfinished shift granted a reward");
        }

        static void SleepAdvancesNeeds()
        {
            var sim = Fresh(out var state);
            state.totalMinutes = 22 * 60; state.energy = 1;
            state.mealCoverage = state.medicineCoverage = 1440;
            float before = state.totalMinutes, hunger = state.hunger;
            float duration = sim.SleepMinutes(); Do(sim, "Sleep");
            Equal(state.totalMinutes, before + duration, "Sleep clock");
            Equal(state.hunger, hunger - sim.Config.hungerDecayPerHour * duration / 60, "Sleep hunger");
            Equal(state.mealCoverage, 1440 - duration, "Sleep meal coverage");
            Equal(state.medicineCoverage, 1440 - duration, "Sleep medicine coverage");
            Equal(state.energy, sim.Config.maxStat, "Sleep energy");
            Assert(!state.terminal && state.Day == 2, "Healthy sleep did not cross day safely");
            state.totalMinutes = 1440 + 3 * 60;
            Equal(state.totalMinutes + sim.SleepMinutes(), 1440 + sim.Config.morningMinute, "Pre-dawn sleep reaches the same morning");
        }

        static void DeathDuringSleep()
        {
            var sim = Fresh(out var state);
            state.hunger = 0; state.childHealth = .01f; state.energy = 1;
            No(sim, "Sleep");
            Assert(state.terminal && state.childHealth == 0 && state.energy == 1, "Sleep resurrected/restored a dead child");
            float time = state.totalMinutes; sim.Advance(5000); Equal(state.totalMinutes, time, "Post-death time");
        }

        static void NoResurrection()
        {
            var sim = Fresh(out var state);
            state.money = 1000; state.momHealth = 0;
            No(sim, "Cure"); Assert(state.terminal && !state.cured && state.momHealth == 0, "Cure revived Mom");
            sim = Fresh(out state); state.childHealth = 0; state.hunger = 20;
            No(sim, "Eat"); Assert(state.terminal && state.childHealth == 0, "Food revived child");
            sim = Fresh(out state); state.childHealth = 0; sim.Advance(60);
            Assert(state.terminal && state.childHealth == 0, "Time healing revived zero-health child");
        }

        static void FreeAndUpgradedRest()
        {
            var sim = Fresh(out var state);
            state.money = 0; state.energy = 0;
            Do(sim, "Rest"); Equal(state.energy, sim.Config.restEnergy, "Free rest");
            state.money = sim.Config.upgrade1Cost;
            Do(sim, "Upgrade");
            No(sim, "Rest");
            Do(sim, "Sleep");
            state.energy = 0;
            Do(sim, "Rest");
            Equal(state.energy, sim.Config.upgradedRestEnergy, "Improved rest");
            Assert(sim.Config.upgradedRestEnergy > sim.Config.restEnergy, "Upgrade has no rest benefit");
        }

        static void BenchRestCycle()
        {
            ResetTestSaves();
            var sim = Fresh(out var state);
            state.cured = true;
            No(sim, "Rest"); // Full energy does not consume day one's rest.
            state.energy = 0;
            Do(sim, "Rest");
            Assert(state.dailyEvent == DailyEvent.None && state.benchRestUsed, "Day one rest rolled an event or was not spent");
            Do(sim, "Sleep");
            Assert(!state.benchRestUsed, "Sleep failed to renew rest");

            state.dailyEvent = DailyEvent.TimberRush;
            state.eventUses = 2;
            state.energy = 0;
            state.hunger = sim.Config.maxStat;
            sim.Advance(17 * 60); // 23:00
            Do(sim, "Rest"); // Ends at 01:00.
            No(sim, "Rest");
            sim.Advance(6 * 60);
            Assert(state.dailyEvent == DailyEvent.TimberRush && state.eventUses == 2, "Bench or clock changed the active event");
            No(sim, "Rest");
            Assert(SaveStore.Save(state), "Could not save spent bench rest");
            Assert(SaveStore.TryLoad(out var loaded), "Could not load spent bench rest");
            sim = new GameSimulation(sim.Config, loaded, () => DailyEvent.TimberRush);
            string before = Snapshot(loaded);
            No(sim, "Rest");
            Assert(Snapshot(loaded) == before && sim.LastMessage.Contains("bench"), "Blocked rest changed the game or gave no explanation");
            loaded.hunger = sim.Config.maxStat;
            Do(sim, "Sleep");
            Assert(!loaded.benchRestUsed && loaded.eventUses == 0 && loaded.dailyEvent == DailyEvent.TimberRush,
                "Repeat event did not renew the bench and reset event uses");
            Do(sim, "Wood");
            Do(sim, "Rest");
            No(sim, "Rest");
        }

        static void Progression(bool cureFirst)
        {
            var sim = Fresh(out var state); state.money = 1000;
            state.totalMinutes = GameSimulation.HoursFor("Clinic").Opens;
            if (cureFirst) { Do(sim, "Cure"); No(sim, "Cure"); Assert(!state.terminal, "Treatment alone won"); }
            Do(sim, "Upgrade"); Assert(!state.terminal, "First upgrade won"); Do(sim, "Upgrade");
            if (!cureFirst) { Assert(!state.terminal, "House alone won"); Do(sim, "Cure"); }
            Assert(state.won && state.terminal && state.cured && state.houseLevel == 2 && state.childHealth > 0 && state.momHealth > 0, "Victory requirements mismatch");
            Equal(state.moneySpent, sim.Config.cureCost + sim.Config.upgrade1Cost + sim.Config.upgrade2Cost, "Progression charge");
            string victory = Snapshot(state); sim.CheckTerminal(); sim.Advance(3000); No(sim, "Upgrade"); No(sim, "Cure");
            Assert(Snapshot(state) == victory, "Victory changed or rewarded more than once");
        }

        static void SaveRoundTrip()
        {
            ResetTestSaves(); Fresh(out var state);
            state.location = "Town"; state.playerX = 23.5f; state.playerY = -2.2f; state.totalMinutes = 1910;
            state.childHealth = 73; state.hunger = 41; state.energy = 28; state.momHealth = 84;
            state.mealCoverage = 423; state.medicineCoverage = 221;
            state.wood = 7; state.fish = 3; state.meals = 8; state.medicine = 2; state.money = 159;
            state.score = 409; state.houseLevel = 1; state.woodActions = 3; state.fishActions = 2; state.jobDay = state.Day;
            state.moneyEarned = 240; state.moneySpent = 121; state.tutorialStep = 3; state.cured = true;
            state.stoveLevel = 2; state.fishingRodLevel = 1; state.axeLevel = 2; state.workshopStreak = 3;
            Assert(SaveStore.Save(state), "Save failed: " + SaveStore.LastError);
            Assert(SaveStore.TryLoad(out var loaded), "Saved state did not load");
            Assert(Snapshot(loaded) == Snapshot(state), "Save omitted or changed a field");
        }

        static void SaveReplacementAndFallback()
        {
            ResetTestSaves(); Fresh(out var state);
            Assert(SaveStore.Save(state), "Initial save failed"); int original = state.money;
            state.version = -1; Assert(!SaveStore.Save(state), "Invalid replacement accepted");
            Assert(SaveStore.TryLoad(out var restored) && restored.money == original, "Invalid replacement destroyed valid save");
            state.version = 1; state.money = 99; Assert(SaveStore.Save(state), "Replacement save failed: " + SaveStore.LastError);
            File.WriteAllText(Path.Combine(temporaryDirectory, "campaign-v1.json"), "{broken save");
            Assert(SaveStore.TryLoad(out restored) && restored.money == original, "Backup did not recover prior valid save");
        }

        static void CorruptAndMissingSave()
        {
            ResetTestSaves(); Assert(!SaveStore.TryLoad(out _), "Missing save loaded");
            File.WriteAllText(Path.Combine(temporaryDirectory, "campaign-v1.json"), "not json");
            File.WriteAllText(Path.Combine(temporaryDirectory, "campaign-v1.json.bak"), "{\"version\":99}");
            Assert(!SaveStore.TryLoad(out _), "Fully corrupt save loaded");
        }

        static void PermanentDefeatSave()
        {
            ResetTestSaves(); var config = new GameConfig(); var state = GameState.Create(config, "Boy");
            Assert(SaveStore.Save(state), "Living save failed"); string old = Snapshot(state);
            state.childHealth = 0; state.terminal = true;
            Assert(!SaveStore.Save(state), "Dead campaign was saved as playable");
            Assert(SaveStore.Invalidate(), "Invalidation failed: " + SaveStore.LastError);
            File.WriteAllText(Path.Combine(temporaryDirectory, "campaign-v1.json.bak"), old);
            Assert(!SaveStore.TryLoad(out _), "Defeated campaign resurrected from backup");
            var fresh = GameState.Create(config, "Girl"); Assert(SaveStore.Save(fresh), "New campaign save failed");
            Assert(SaveStore.TryLoad(out var loaded) && loaded.campaignId == fresh.campaignId && loaded.woodActions == 0 && loaded.fishActions == 0 && loaded.jobDay == -1, "New campaign inherited old state or tombstone");
            state = GameState.Create(config, "Boy"); Assert(SaveStore.Save(state), "Second living save failed");
            state.momHealth = 0; state.terminal = true; Assert(!SaveStore.Save(state), "Mom-dead campaign was saved");
            Assert(SaveStore.Invalidate() && !SaveStore.TryLoad(out _), "Mom defeat left Continue available");
        }

        static void DifficultyRules()
        {
            var original = new GameConfig();
            string legacy = Snapshot(GameState.Create(original, "Boy"))
                .Replace("\"difficulty\":0,", "").Replace("\"mortgageBalance\":0,", "").Replace("\"sharkBalance\":0,", "");
            var old = JsonUtility.FromJson<GameState>(legacy);
            Assert(old.Valid() && old.difficulty == Difficulty.Easy && old.mortgageBalance == 0 && old.sharkBalance == 0, "Legacy Easy");
            foreach (Difficulty level in Enum.GetValues(typeof(Difficulty)))
            {
                var s = GameState.Create(original, "Girl", level);
                var sim = new GameSimulation(original, s, () => DailyEvent.BankFreeze);
                var c = sim.Config;
                Assert(c.Valid() && c.loanLimit == original.loanLimit && c.loanTermDays == original.loanTermDays &&
                    c.loanInterestPercent == original.loanInterestPercent,
                    "Credit terms changed");
                int rate = level == Difficulty.Easy ? 6 : level == Difficulty.Medium ? 4 : 3;
                Equal(c.savingsInterestPercent, rate, level + " savings rate");
                s.totalMinutes = 600;
                s.money = 50;
                Assert(sim.OpenSavings() && sim.IssueCard(CreditCard.Blue, true), "Account setup");
                Do(sim, "Borrow", 100); Do(sim, "Deposit", 100);
                Equal(s.loanBalance, 110, "Bank balance");
                sim.Advance(840);
                Equal(s.savings, 100 + rate, level + " savings interest");
                Equal(s.sharkBalance, level == Difficulty.Hard ? 176 : 0, "First midnight interest");
                if (level == Difficulty.Hard)
                {
                    s.totalMinutes = 2879;
                    sim.Advance(1);
                    Equal(s.sharkBalance, 194, "Interest compounds and rounds up");
                    s.money = 100;
                    No(sim, "PayShark", 48);
                    Do(sim, "PayShark", sim.Installment(true));
                    Equal(s.sharkBalance, 135, "Installment before cap");
                    Equal(s.moneySpent, 59, "Thirty percent including interest, rounded up");
                    Equal(sim.Installment(true), 41, "Recalculate after payment");
                    Do(sim, "Eat");
                    s.sharkBalance = c.SharkCap - 1;
                    s.totalMinutes = 4319;
                    s.energy = 0;
                    Equal(sim.SleepEnergy, c.SleepEnergy / 2, "Sleep anticipates midnight cap");
                    Equal(sim.RestEnergy, c.restEnergy / 2, "Rest anticipates midnight cap");
                    Do(sim, "Sleep");
                    Equal(s.sharkBalance, 320, "Shark cap");
                    Equal(s.energy, c.SleepEnergy / 2, "Half sleep energy");
                    Do(sim, "Rest");
                    Equal(s.energy, (c.SleepEnergy + c.restEnergy) / 2, "Half rest energy");
                    s.money = 500;
                    No(sim, "PayShark", 25);
                    No(sim, "PayShark", 319);
                }
                else No(sim, "PayShark");
                ResetTestSaves();
                Assert(SaveStore.Save(s), "Save difficulty");
                Assert(SaveStore.TryLoad(out var loaded) && Snapshot(s) == Snapshot(loaded), "Load difficulty");
                var resumed = new GameSimulation(c, loaded);
                Equal(resumed.Config.cureCost, c.cureCost, "No compounding on reload");
                Equal(resumed.Config.savingsInterestPercent, rate, level + " interest after Continue");
                s.totalMinutes = (s.Day - 1) * 1440 + 600;
                s.money = 2000;
                s.cured = true; s.houseLevel = 2;
                Do(sim, "Repay", 110);
                Assert(s.won == (level == Difficulty.Easy), "Premature victory");
                if (s.sharkBalance > 0)
                {
                    Do(sim, "PayShark", s.sharkBalance);
                    Equal(sim.SleepEnergy, c.SleepEnergy, "Full sleep recovery after payment");
                    Equal(sim.RestEnergy, c.upgradedRestEnergy, "Full upgraded rest after payment");
                    sim.Advance(1440);
                    Assert(!s.won && s.sharkBalance == 0, "Paid shark cannot revive or replace mortgage");
                }
                if (s.mortgageBalance > 0)
                {
                    No(sim, "PayMortgage", s.mortgageBalance + 1);
                    No(sim, "PayMortgage", 25);
                    int quarter = s.mortgageBalance / 4;
                    for (int i = 1; i <= 4; i++)
                    {
                        Equal(sim.Installment(false), quarter, "Fixed mortgage installment");
                        Do(sim, "PayMortgage", quarter);
                        Equal(s.mortgageBalance, quarter * (4 - i), "Mortgage balance");
                    }
                }
                Assert(s.won, "Final payment must trigger victory");
            }
            var medium = original.ForDifficulty(Difficulty.Medium);
            var hard = original.ForDifficulty(Difficulty.Hard);
            Assert(original.cureCost == 400 && medium.cureCost == 448 && hard.cureCost == 500 &&
                original.jobPay > medium.jobPay && medium.jobPay > hard.jobPay &&
                original.woodMinutes < medium.woodMinutes && medium.woodMinutes < hard.woodMinutes &&
                original.fishEnergy < medium.fishEnergy && medium.fishEnergy < hard.fishEnergy &&
                original.hungerDecayPerHour < medium.hungerDecayPerHour && medium.hungerDecayPerHour < hard.hungerDecayPerHour &&
                original.mealHungerRestore > medium.mealHungerRestore && medium.mealHungerRestore > hard.mealHungerRestore &&
                original.restEnergy > medium.restEnergy && medium.restEnergy > hard.restEnergy, "Scaling order");
        }

        static void DebtRoute(Difficulty level, bool setback = false)
        {
            var config = new GameConfig();
            var s = GameState.Create(config, "Girl", level);
            var sim = new GameSimulation(config, s, () => DailyEvent.BankFreeze);
            var c = sim.Config;
            for (int day = 0; day < 70 && !s.terminal; day++)
            {
                if (s.hunger <= 48) Do(sim, "Eat");
                if (!s.cured) { Do(sim, "Feed"); Do(sim, "Medicine"); }
                float workEnergy = c.woodQuota * c.woodEnergy + c.fishQuota * c.fishEnergy + c.jobEnergy;
                while (s.energy < workEnergy) Do(sim, "Rest");
                for (int i = 0; i < c.woodQuota; i++) Do(sim, "Wood");
                for (int i = 0; i < c.fishQuota; i++) Do(sim, "Fish");
                if (setback && day == 1) Do(sim, "BuyMeal");
                else
                {
                    // Reserve enough energy to cook before bed instead of missing a day of care.
                    while (sim.CanPerform("Job", 1, out _) && s.energy >= c.jobEnergy + 3 * c.cookEnergy)
                        Do(sim, "Job");
                }
                if (s.hunger <= 48) Do(sim, "Eat");
                int recipes = Math.Max(0, (s.cured ? 3 : 4) - s.meals);
                Do(sim, "SellWood", s.wood - recipes);
                Do(sim, "SellFish", s.fish - recipes);
                if (!s.cured && s.money >= c.cureCost) Do(sim, "Cure");
                if (!s.cured && s.medicine == 0) Do(sim, "BuyMedicine");
                if (s.sharkBalance > 0 && s.money >= s.sharkBalance + c.medicinePrice) Do(sim, "PayShark", s.sharkBalance);
                if (s.cured && s.houseLevel < 2 && s.money >= sim.UpgradeCost) Do(sim, "Upgrade");
                if (s.cured && s.houseLevel == 2 && s.money >= s.mortgageBalance) Do(sim, "PayMortgage", s.mortgageBalance);
                if (s.terminal) break;
                if (s.energy < recipes * c.cookEnergy) Do(sim, "Rest");
                for (int i = 0; i < recipes; i++) Do(sim, "Cook");
                sim.Advance(180);
                if (s.hunger <= 48) Do(sim, "Eat");
                Do(sim, "Sleep");
            }
            Assert(s.won && s.money == c.startingMoney + s.moneyEarned - s.moneySpent, $"Failed {level} route on day {s.Day}");
            Results.AppendLine($"{level}{(setback ? " with a setback" : "")} simulation won on day {s.Day}, earning {s.moneyEarned} and spending {s.moneySpent}.");
        }

        static void EconomicRoute()
        {
            var sim = Fresh(out var state);
            float minChild = state.childHealth, minMom = state.momHealth, minHunger = state.hunger;
            int workDays = 0;
            for (; workDays < 16 && !state.terminal; workDays++)
            {
                if (!state.cured) Do(sim, "Feed");
                if (!state.cured)
                {
                    if (state.medicine == 0)
                    {
                        float wait = GameSimulation.HoursFor("Clinic").Opens - state.totalMinutes % 1440;
                        sim.Advance(wait);
                        Do(sim, "BuyMedicine");
                    }
                    Do(sim, "Medicine");
                }
                for (int i = 0; i < sim.Config.woodQuota; i++) Do(sim, "Wood");
                for (int i = 0; i < sim.Config.fishQuota; i++) Do(sim, "Fish");
                Do(sim, "Job"); Do(sim, "Cook"); Do(sim, "Cook"); Do(sim, "Eat");
                if (state.wood > 0) Do(sim, "SellWood", state.wood);
                if (state.fish > 0) Do(sim, "SellFish", state.fish);
                if (state.houseLevel == 0 && state.money >= sim.Config.upgrade1Cost) Do(sim, "Upgrade");
                if (!state.cured && state.money >= sim.Config.cureCost) Do(sim, "Cure");
                if (state.cured && state.houseLevel == 1 && state.money >= sim.Config.upgrade2Cost) Do(sim, "Upgrade");
                // A modest exploration allowance demonstrates that care is not balanced only around instantaneous travel.
                if (!state.terminal) { sim.Advance(180); Do(sim, "Sleep"); }
                minChild = Math.Min(minChild, state.childHealth); minMom = Math.Min(minMom, state.momHealth); minHunger = Math.Min(minHunger, state.hunger);
            }
            Assert(state.won, $"Route failed after {workDays} work days: {state.endReason}; coins {state.money}; health {state.childHealth}/{state.momHealth}");
            Assert(state.money >= 0 && state.moneyEarned > state.moneySpent, "Route did not fund progression legitimately");
            routeEvidence = $"Default abstract route: victory after {workDays} productive days (game day {state.Day}); earned {state.moneyEarned}, spent {state.moneySpent}, balance {state.money}, score {state.score}. Lowest daily sampled child/Mom health {minChild:0.0}/{minMom:0.0}; hunger {minHunger:0.0}. Includes 180 extra game minutes per nonfinal day for travel, but no observed real-time playthrough.";
        }
    }
}
#endif
