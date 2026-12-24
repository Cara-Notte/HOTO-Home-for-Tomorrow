using System;

namespace Hoto
{
    // Authoritative household clock: exploration and every skip use Advance.
    public sealed partial class GameSimulation
    {
        public readonly GameConfig Config;
        public readonly GameState State;
        internal bool Practice { get; set; }
        internal const string WorkshopUpgrades = "WorkshopUpgrades";
        internal const string UpgradeStove = "UpgradeStove", UpgradeFishingRod = "UpgradeFishingRod", UpgradeAxe = "UpgradeAxe";
        internal const int MaxToolLevel = 2;
        public string LastMessage { get; private set; } = "";
        public GameSimulation(GameConfig config, GameState state, Func<DailyEvent> eventDraw = null)
        {
            Config = config.ForDifficulty(state.difficulty);
            State = state;
            DrawDailyEvent = eventDraw ?? DrawEvent;
            InitializeWeather();
            // Previously only the date of a single shift was saved. Keep earned discounts.
            if (state.jobDay >= 1 && state.shiftsOnJobDay == 0)
            {
                state.shiftsOnJobDay = 1;
                if (state.workshopStreak == 3) state.workshopStreak = DiscountShifts;
            }
            if (state.savings > 0) state.savingsOpen = true;
            if (state.creditCard == CreditCard.None && (state.loanBalance > 0 ||
                (state.loanCreditLimit > 0 && state.loanCreditLimit != Config.loanLimit)))
                state.creditCard = CreditCard.Blue;
            // Cardholders in earlier saves already passed the application.
            if (state.creditCard != CreditCard.None) state.adultConfirmed = true;
            // Earlier saves recorded the outstanding balance without separating principal.
            if (state.loanBalance > 0 && state.loanPrincipal == 0) state.loanPrincipal = state.loanBalance;
        }

        public readonly struct ShopSchedule
        {
            public readonly string Name, HoursText, OpenNotice, ClosedNotice;
            public readonly int Opens, Closes;

            public ShopSchedule(string name, int opens, int closes)
            {
                Name = name;
                Opens = opens * 60;
                Closes = closes * 60;
                HoursText = $"{ClockLabel(Opens)} – {ClockLabel(Closes)}";
                OpenNotice = $"OPEN DAILY\n{ShortHour(opens)} - {ShortHour(closes)}";
                ClosedNotice = $"CLOSED\nOpens {ShortHour(opens)}";
            }

            public bool Contains(float minute) => minute >= Opens && minute < Closes;
            static string ShortHour(int hour) => $"{(hour + 11) % 12 + 1} {(hour < 12 ? "AM" : "PM")}";
        }

        static readonly ShopSchedule Market = new ShopSchedule("The market", 6, 20);
        static readonly ShopSchedule Clinic = new ShopSchedule("The clinic", 9, 19);
        static readonly ShopSchedule Workshop = new ShopSchedule("The workshop", 8, 20);
        static readonly ShopSchedule Bank = new ShopSchedule("The bank", 9, 15);
        public static ShopSchedule HoursFor(string kind) => kind switch
        {
            "Merchant" => Market,
            "Clinic" => Clinic,
            "Job" or WorkshopUpgrades => Workshop,
            "Banker" or "BankEnter" => Bank,
            _ => default
        };
        public static string ClockLabel(int minute) => $"{minute / 60:00}:{minute % 60:00}";
        public bool ShopOpen(string kind) => (Practice && (kind is "Clinic" or "Merchant")) ||
            (!EventCloses(kind) && HoursFor(kind).Contains(State.totalMinutes % 1440));
        public bool MotherOutside => State.totalMinutes % 1440 >= 6 * 60 && State.totalMinutes % 1440 < 19 * 60;
        public static bool IsShop(string kind) => HoursFor(kind).Closes > 0;
        public int CreditLimit => State.creditCard == CreditCard.None ? 0 :
            State.loanCreditLimit > 0 ? State.loanCreditLimit : CardTerms.Limit;
        public int AvailableCredit => State.LoanOverdue ? 0 : Math.Max(0, CreditLimit - State.loanPrincipal);
        public bool SharkAtCap => State.sharkBalance >= Config.SharkCap;
        public int Installment(bool shark)
        {
            if (shark && SharkAtCap) return State.sharkBalance;
            // Recalculate the shark payment after interest or repayment. Mortgage quarters stay fixed.
            long amount = shark ? (State.sharkBalance * 3L + 9) / 10 : (Config.MortgageFor(State.difficulty) + 3L) / 4;
            return (int)Math.Min(amount, shark ? State.sharkBalance : State.mortgageBalance);
        }
        int NextSharkBalance => (int)Math.Min(Config.SharkCap, State.sharkBalance +
            (State.sharkBalance * (long)Config.sharkInterestPercent + 99) / 100);

        // Recovery happens at the end of an action. Include a midnight crossed by the preview.
        float Recovery(float amount, float minutes) =>
            SharkAtCap || (State.totalMinutes % 1440 + minutes >= 1440 && NextSharkBalance >= Config.SharkCap)
                ? amount * .5f : amount;
        public float RestEnergy => Recovery(State.houseLevel > 0 ? Config.upgradedRestEnergy : Config.restEnergy, Config.restMinutes);
        internal const string BenchRestReminder = "You can't keep sleeping on the bench! Get some sleep in bed first.";
        public float SleepEnergy => Recovery(Config.SleepEnergy, SleepMinutes());
        public int UpgradeCost => State.houseLevel == 0 ? Config.upgrade1Cost : Config.upgrade2Cost;
        public int ShiftsLeft => GameConfig.DailyShifts(State.difficulty) - (State.jobDay == State.Day ? State.shiftsOnJobDay : 0);
        public int DiscountShifts => GameConfig.DiscountShifts(State.difficulty);
        internal bool WorkshopDiscount => State.workshopStreak >= DiscountShifts;
        internal static bool IsToolUpgrade(string action) => action is UpgradeStove or UpgradeFishingRod or UpgradeAxe;

        ref int ToolLevel(string upgrade)
        {
            switch (upgrade)
            {
                case UpgradeStove: return ref State.stoveLevel;
                case UpgradeFishingRod: return ref State.fishingRodLevel;
                case UpgradeAxe: return ref State.axeLevel;
                default: throw new ArgumentOutOfRangeException(nameof(upgrade));
            }
        }

        internal int ToolUpgradeLevel(string upgrade) => ToolLevel(upgrade);
        internal int ToolUpgradeCost(string upgrade)
        {
            int price = ToolUpgradeLevel(upgrade) == 0 ? Config.toolUpgrade1Cost : Config.toolUpgrade2Cost;
            if (WorkshopDiscount) price /= 2;
            return State.dailyEvent == DailyEvent.UpgradeDay && State.eventUses == 0 ? price / 2 : price;
        }

        internal (float Minutes, float Energy) ActionUsage(string action, bool previewUpgrade = false)
        {
            int next = previewUpgrade ? 1 : 0;
            (float Minutes, float Energy) usage = action switch
            {
                "Wood" => ToolUsage(Config.woodMinutes, Config.woodEnergy, State.axeLevel + next),
                "Fish" => ToolUsage(Config.fishMinutes, Config.fishEnergy, State.fishingRodLevel + next),
                "Cook" => ToolUsage(Config.cookMinutes, Config.cookEnergy, State.stoveLevel + next),
                "Job" => (Config.jobMinutes, Config.jobEnergy),
                "Rest" => (Config.restMinutes, 0),
                "Sleep" => (SleepMinutes(), 0),
                _ => (0, 0)
            };
            if (State.dailyEvent == DailyEvent.Downpour)
            {
                if (action == "Wood") usage.Energy *= 2;
                if (action == "Fish") usage.Minutes *= .5f;
            }
            return usage;
        }

        static (float Minutes, float Energy) ToolUsage(float minutes, float energy, int level)
        {
            if (level == 0) return (minutes, energy);
            // Both tiers use the starting cost. Charge exactly what the one-decimal preview shows.
            double fraction = level == 1 ? .5 : .2;
            float Cost(float value) => (float)Math.Round(value * fraction, 1, MidpointRounding.AwayFromZero);
            return (Cost(minutes), Cost(energy));
        }

        internal ((float Minutes, float Energy) Before, (float Minutes, float Energy) After) ToolPreview(string upgrade)
        {
            string action = upgrade switch { UpgradeStove => "Cook", UpgradeFishingRod => "Fish", _ => "Wood" };
            return (ActionUsage(action), ActionUsage(action, previewUpgrade: true));
        }

        string DescribeToolUpgrade(string upgrade)
        {
            var (current, next) = ToolPreview(upgrade);
            return $"{current.Minutes:0.#} → {next.Minutes:0.#} min\n{current.Energy:0.#} → {next.Energy:0.#} energy";
        }

        internal readonly struct TradeOffer
        {
            public readonly InventoryItem Item;
            public readonly bool IsPurchase;
            public readonly long Price, SpecialPrice;
            public readonly int SpecialUnits;

            public TradeOffer(InventoryItem item, bool isPurchase, long price, int specialUnits = 0, long specialPrice = 0)
            {
                Item = item; IsPurchase = isPurchase; Price = price;
                SpecialUnits = specialUnits; SpecialPrice = specialPrice;
            }

            public long Total(int quantity) => Price * quantity + (SpecialPrice - Price) * Math.Min(quantity, SpecialUnits);
        }

        internal TradeOffer? TradeFor(string action) => action switch
        {
            "BuyWood" => Offer(InventoryItem.Wood, true, Config.woodPrice + Config.woodBuyMarkup),
            "SellWood" => Offer(InventoryItem.Wood, false, Config.woodPrice),
            "BuyFish" => Offer(InventoryItem.Fish, true, Config.fishPrice + Config.fishBuyMarkup),
            "SellFish" => Offer(InventoryItem.Fish, false, Config.fishPrice),
            "BuyMeal" => Offer(InventoryItem.Meal, true, Config.mealPrice),
            "SellMeal" => Offer(InventoryItem.Meal, false, Math.Min(Config.mealSellPrice, Config.mealPrice - 1)),
            "BuyMedicine" => Offer(InventoryItem.Medicine, true, Config.medicinePrice),
            _ => null
        };
        public static string ShopForAction(string action)
        {
            switch (action)
            {
                case "BuyWood": case "SellWood": case "BuyFish": case "SellFish": case "BuyMeal": case "SellMeal": return "Merchant";
                case "BuyMedicine": case "Cure": return "Clinic";
                case "Job": return "Job";
                case UpgradeStove: case UpgradeFishingRod: case UpgradeAxe: return WorkshopUpgrades;
                case "Deposit": case "Withdraw": case "Borrow": case "Repay": return "Banker";
                default: return "";
            }
        }
        public static string ClosedMessage(string shop)
        {
            var hours = HoursFor(shop);
            return $"{hours.Name} is closed. Open daily {hours.HoursText}.";
        }
        public bool CanPerform(string action, int quantity, out string reason)
        {
            CheckTerminal();
            reason = "";
            string shop = ShopForAction(action);
            if (State.terminal) reason = "This campaign has ended.";
            else if (quantity < 1 || (quantity > 999 && action is not ("Borrow" or "Repay" or "PayMortgage" or "PayShark"))) reason = "Choose a quantity from 1 to 999.";
            else if (shop.Length > 0 && !ShopOpen(shop)) reason = ClosureReason(shop);
            else if (action == "Wood" && ChoppingBanned) reason = "Woodcutting is banned until you sleep again.";
            else if (action == "Withdraw" && State.dailyEvent == DailyEvent.BankFreeze) reason = "Withdrawals are frozen until you sleep again.";
            else if (action is "Deposit" or "Withdraw" && !State.savingsOpen) reason = "Open a savings account first.";
            else if (action is "Borrow" or "Repay" && State.creditCard == CreditCard.None) reason = "Sign up for a credit card first.";
            else if (IsToolUpgrade(action))
            {
                if (quantity != 1) reason = "Choose one upgrade at a time.";
                else if (ToolUpgradeLevel(action) >= MaxToolLevel) reason = "This tool is fully upgraded.";
                else
                {
                    int cost = ToolUpgradeCost(action);
                    if (State.money < cost) reason = "Not enough coins.";
                    else if (cost > int.MaxValue - State.moneySpent) reason = "Purchase total is too high.";
                }
            }
            else if (TradeFor(action) is TradeOffer trade)
            {
                long total = trade.Total(quantity);
                if (trade.IsPurchase)
                {
                    if (BagSpace(trade.Item, quantity, ref reason) && State.money < total) reason = "Not enough coins.";
                    if (reason.Length == 0 && total > int.MaxValue - State.moneySpent) reason = "Purchase total is too high.";
                }
                else if (State.ItemCount(trade.Item) < quantity) reason = "You don't have that quantity in your bag.";
                else if (total > int.MaxValue - State.money || total > int.MaxValue - State.moneyEarned ||
                    total * Config.earningsScoreMultiplier > int.MaxValue - State.score) reason = "Sale total is too high.";
            }
            else
            {
                switch (action)
                {
                    case "Wood":
                        if (State.woodActions >= Config.woodQuota) reason = "Trees need to regrow. Available again tomorrow.";
                        else if (BagSpace(InventoryItem.Wood, WoodYield, ref reason)) Energy(ActionUsage(action).Energy, ref reason);
                        break;
                    case "Fish":
                        if (State.fishActions >= Config.fishQuota) reason = "The fishing spot renews tomorrow.";
                        else if (BagSpace(InventoryItem.Fish, FishYield, ref reason)) Energy(ActionUsage(action).Energy, ref reason);
                        break;
                    case "Job":
                        if (ShiftsLeft <= 0) reason = "All shifts finished. Return tomorrow.";
                        else if (State.totalMinutes % 1440 + Config.jobMinutes > Workshop.Closes)
                            reason = $"There is not enough time to finish a shift before {ClockLabel(Workshop.Closes)}. Return at {ClockLabel(Workshop.Opens)}.";
                        else Energy(Config.jobEnergy, ref reason);
                        break;
                    case "Cook":
                        if (State.fish < 1 || State.wood < 1) reason = "You need fish and wood in your bag.";
                        else
                        {
                            int freedSlots = GameState.SlotsFor(State.fish) - GameState.SlotsFor(State.fish - 1)
                                + GameState.SlotsFor(State.wood) - GameState.SlotsFor(State.wood - 1);
                            if (BagSpace(InventoryItem.Meal, 1, ref reason, freedSlots)) Energy(ActionUsage(action).Energy, ref reason);
                        }
                        break;
                    case "Eat": if (State.meals < 1) reason = "You need a meal. Cook fish and wood, or buy one in town."; else if (State.hunger >= Config.maxStat - 0.1f) reason = "You are already full."; break;
                    case "Feed": if (State.cured) reason = "Mom is healthy and takes care of her own meals."; else if (State.meals < 1) reason = "Mom needs one cooked meal."; else if (State.mealCoverage > Config.mealCoverageHours * 60 - 30) reason = "Mom already has a full day of meals prepared."; break;
                    case "Medicine": if (State.cured) reason = "Mom is cured and no longer needs medicine."; else if (State.medicine < 1) reason = "Get medicine at the town clinic."; else if (State.medicineCoverage > Config.medicineCoverageHours * 60 - 30) reason = "Mom already has a full day of medicine prepared."; break;
                    case "Sleep": break;
                    case "Rest":
                        if (State.benchRestUsed) reason = BenchRestReminder;
                        else if (State.energy >= Config.maxStat - 0.1f) reason = "Your energy is full.";
                        break;
                    case "Upgrade": if (State.houseLevel >= 2) reason = "Your home is already adequate."; else Money(UpgradeCost, ref reason); break;
                    case "Cure": if (State.cured) reason = "Treatment is complete. Mom is cured."; else Money(Config.cureCost, ref reason); break;
                    case "PayMortgage": case "PayShark":
                        int balance = action == "PayMortgage" ? State.mortgageBalance : State.sharkBalance;
                        if (action == "PayShark" && SharkAtCap && quantity != balance) reason = "The loan shark wants the full balance.";
                        else if (quantity > balance) reason = $"Only {HotoText.CoinAmount(balance)} left to pay.";
                        else if (quantity != balance && quantity != Installment(action == "PayShark")) reason = "Pay one installment or the full balance.";
                        else if (quantity > int.MaxValue - State.moneySpent) reason = "Payment total is too high.";
                        else Money(quantity, ref reason);
                        break;
                    case "Deposit":
                        if (State.money < quantity) reason = "You don't have that many coins on hand.";
                        else if (State.savings > int.MaxValue - quantity) reason = "Your savings are full.";
                        break;
                    case "Withdraw":
                        if (State.savings < quantity) reason = "You don't have that many coins in savings.";
                        else if (State.money > int.MaxValue - quantity) reason = "Your wallet is full.";
                        break;
                    case "Borrow":
                        if (State.LoanOverdue) reason = "Clear your overdue debt before borrowing again.";
                        else if (quantity > AvailableCredit) reason = $"Available credit is {HotoText.CoinAmount(AvailableCredit)}.";
                        else if (State.money > int.MaxValue - quantity) reason = "Your wallet is full.";
                        else if (State.loanBalance + LoanTotal(quantity) > int.MaxValue) reason = "Your loan balance is full.";
                        else if (State.loanDueDay == 0 && State.Day > int.MaxValue - CardTerms.Days) reason = "There is no valid repayment date.";
                        break;
                    case "Repay":
                        if (State.loanBalance == 0) reason = "You have no loan to repay.";
                        else if (quantity > State.loanBalance) reason = $"Remaining balance is {HotoText.CoinAmount(State.loanBalance)}.";
                        else if (State.money < quantity) reason = "You don't have that many coins on hand.";
                        break;
                    default: reason = "Unknown action."; break;
                }
            }
            return reason.Length == 0;
        }
        bool BagSpace(InventoryItem item, int quantity, ref string reason, int freedSlots = 0)
        {
            if (quantity <= State.BagRoomFor(item) + freedSlots * GameState.ItemsPerSlot) return true;
            reason = "Not enough room in your bag.";
            return false;
        }
        void Energy(float cost, ref string reason)
        {
            if (State.energy + .001f < cost)
                reason = State.benchRestUsed ? "Not enough energy. Sleep in your bed at home." :
                    "Not enough energy. Rest on the garden bench for free.";
        }
        void Money(long cost, ref string reason) { if (cost < 0 || State.money < cost) reason = "Not enough coins. Gather resources or help at the town stall."; }
        public string Describe(string action, int quantity = 1)
        {
            if (TradeFor(action) is TradeOffer trade)
            {
                long total = trade.Total(quantity);
                int special = Math.Min(quantity, trade.SpecialUnits);
                string breakdown = special > 0 ? $"{special} × {trade.SpecialPrice:N0}" : "";
                if (quantity > special) breakdown += (special > 0 ? " + " : "") + $"{quantity - special} × {trade.Price:N0}";
                return $"{breakdown} coins = {total:N0}\nBalance after {State.money + (trade.IsPurchase ? -total : total):N0}";
            }
            switch (action)
            {
                case "Wood": return $"+{WoodYield} wood | {DescribeUsage(action)} | {Math.Max(0, Config.woodQuota - State.woodActions)}/{Config.woodQuota} actions left today";
                case "Fish": return $"+{FishYield} fish | {DescribeUsage(action)} | {Math.Max(0, Config.fishQuota - State.fishActions)}/{Config.fishQuota} actions left today";
                case "Job": return $"+{Config.jobPay} coins | {Config.jobMinutes:0} min | {Config.jobEnergy:0} energy | {ShiftsLeft} left today";
                case "Cook": return $"1 fish + 1 wood -> 1 meal | {DescribeUsage(action)}";
                case UpgradeStove: case UpgradeFishingRod: case UpgradeAxe: return DescribeToolUpgrade(action);
                case "Eat": return $"Use 1 meal | Restore {Config.mealHungerRestore:0} hunger | No time cost";
                case "Feed": return $"Use 1 meal | Prepare {Config.mealCoverageHours:0} hours of care (replaces remaining coverage)";
                case "Medicine": return $"Use 1 medicine | Prepare {Config.medicineCoverageHours:0} hours of care (replaces remaining coverage)";
                case "Sleep": return $"{SleepPrompt} | {SleepMinutes()/60:0.0} hours pass";
                case "Rest": return State.benchRestUsed ? BenchRestReminder :
                    $"Free rest | {Config.restMinutes:0.#} min | +{RestEnergy:0.#} energy";
                case "Upgrade": return State.houseLevel >= 2 ? "Adequate home complete." : $"Pay {UpgradeCost} coins | {(State.houseLevel==0?"Better rest recovery":"An adequate home")}";
                case "Cure": return State.cured ? "Mom is healthy and independent. No meals or medicine required." : $"Pay {Config.cureCost} coins once | Mom recovers and no longer needs daily care";
                case "Deposit": return $"Move {HotoText.CoinAmount(quantity)} to savings.";
                case "Withdraw": return $"Move {HotoText.CoinAmount(quantity)} to your wallet.";
                case "Borrow":
                    long dueDay = State.loanDueDay > 0 ? State.loanDueDay : State.Day + (long)CardTerms.Days;
                    int dueMinute = State.loanDueDay > 0 ? State.LoanDueMinute : Bank.Closes;
                    return $"Total due {HotoText.CoinAmount(State.loanBalance + LoanTotal(quantity))}   ·   Day {dueDay}, {ClockLabel(dueMinute)}";
                case "Repay": return $"Pay {HotoText.CoinAmount(quantity)} toward your loan.";
                default: return "";
            }
        }
        string DescribeUsage(string action)
        {
            var (minutes, energy) = ActionUsage(action);
            return $"{minutes:0.#} min | {energy:0.#} energy";
        }

        static long WithInterest(int amount, int percent) => amount + (amount * (long)percent + 99) / 100;
        long LoanTotal(int amount) => WithInterest(amount, CardTerms.DrawRate);
        bool WakeTomorrow => State.totalMinutes % 1440 >= Config.morningMinute;
        public string SleepPrompt => $"Sleep until {ClockLabel((int)Config.morningMinute)} {(WakeTomorrow ? "tomorrow" : "today")}.";
        public float SleepMinutes() => (WakeTomorrow ? 1440 : 0) + Config.morningMinute - State.totalMinutes % 1440;
        public bool Perform(string action, int quantity = 1)
        {
            if (!CanPerform(action, quantity, out string reason)) { LastMessage = reason; return false; }
            // Inputs and energy are paid before the skip; outputs only granted if both survive.
            var (minutes, energy) = ActionUsage(action);
            float recovered = action == "Sleep" ? SleepEnergy : action == "Rest" ? RestEnergy : 0;
            int startDay = State.Day;
            float wakeTime = (startDay - (WakeTomorrow ? 0 : 1)) * 1440f + Config.morningMinute;
            UseEnergy(energy);
            switch (action)
            {
                case "Wood": State.woodActions++; break;
                case "Fish": State.fishActions++; break;
                case "Cook": State.fish--; State.wood--; break;
            }
            Advance(minutes);
            if (State.terminal) { LastMessage = State.endReason; return false; }
            string feedback = "";
            if (TradeFor(action) is TradeOffer trade)
            {
                int total = (int)trade.Total(quantity);
                State.ChangeBagStock(trade.Item, trade.IsPurchase ? quantity : -quantity);
                if (trade.IsPurchase) Spend(total);
                else { Earn(total); State.tutorialStep = Math.Max(3, State.tutorialStep); }
                State.eventUses += Math.Min(quantity, trade.SpecialUnits);
                string item = trade.Item == InventoryItem.Meal && quantity != 1 ? "meals" : trade.Item.ToString().ToLowerInvariant();
                feedback = trade.IsPurchase ? $"+{quantity} {item}" : $"+{HotoText.CoinAmount(total)}";
            }
            else if (IsToolUpgrade(action))
            {
                Spend(ToolUpgradeCost(action));
                ToolLevel(action)++;
                if (State.dailyEvent == DailyEvent.UpgradeDay) State.eventUses = 1;
                feedback = $"{HotoText.ToolName(action)} upgraded.";
            }
            else switch (action)
            {
                case "Wood":
                    feedback = $"+{WoodYield} wood";
                    State.wood += WoodYield;
                    if (TripleChop) State.eventUses++;
                    State.tutorialStep = Math.Max(2, State.tutorialStep);
                    break;
                case "Fish":
                    feedback = $"+{FishYield} fish";
                    State.fish += FishYield;
                    State.tutorialStep = Math.Max(2, State.tutorialStep);
                    break;
                case "Job":
                    if (!WorkshopDiscount)
                        State.workshopStreak = State.jobDay == startDay || State.jobDay == startDay - 1 ? State.workshopStreak + 1 : 1;
                    State.shiftsOnJobDay = State.jobDay == startDay ? State.shiftsOnJobDay + 1 : 1;
                    State.jobDay = startDay;
                    Earn(Config.jobPay);
                    break;
                case "Cook": State.meals++; break;
                case "Eat": State.meals--; State.hunger = Math.Min(Config.maxStat, State.hunger + Config.mealHungerRestore); break;
                case "Feed": State.meals--; State.mealCoverage = Config.mealCoverageHours * 60; State.tutorialStep = Math.Max(1, State.tutorialStep); break;
                case "Medicine": State.medicine--; State.medicineCoverage = Config.medicineCoverageHours * 60; State.tutorialStep = Math.Max(1, State.tutorialStep); break;
                case "Sleep": case "Rest":
                    State.energy = Math.Min(Config.maxStat, State.energy + recovered);
                    // Only a completed bed sleep renews the bench, even if a rest crosses 06:00.
                    State.benchRestUsed = action == "Rest";
                    if (action == "Sleep")
                    {
                        SetClock(wakeTime);
                        if (State.Day > 1) WakeUp();
                    }
                    break;
                case "Upgrade": Spend(UpgradeCost); State.houseLevel++; State.score += Config.upgradeScore; break;
                case "Cure": Spend(Config.cureCost); State.cured = true; State.momHealth = Config.maxStat; State.score += Config.cureScore; break;
                case "PayMortgage": case "PayShark":
                    Spend(quantity);
                    if (action == "PayMortgage") State.mortgageBalance -= quantity;
                    else State.sharkBalance -= quantity;
                    feedback = $"Paid {HotoText.CoinAmount(quantity)}.";
                    break;
                case "Deposit":
                    State.money -= quantity;
                    State.savings += quantity;
                    feedback = $"Deposited {HotoText.CoinAmount(quantity)}.";
                    break;
                case "Withdraw":
                    State.savings -= quantity;
                    State.money += quantity;
                    if (State.savings == 0) State.savingsInterestRemainder = 0;
                    feedback = $"Withdrew {HotoText.CoinAmount(quantity)}.";
                    break;
                case "Borrow":
                    State.money += quantity;
                    State.loanPrincipal += quantity;
                    State.loanBalance += (int)LoanTotal(quantity);
                    if (State.loanDueDay == 0)
                    {
                        State.loanDueDay = State.Day + CardTerms.Days;
                        State.loanDueAtMinute = Bank.Closes;
                    }
                    feedback = $"Borrowed {HotoText.CoinAmount(quantity)}.";
                    break;
                case "Repay":
                    bool late = State.LoanOverdue;
                    State.money -= quantity;
                    State.loanBalance -= quantity;
                    State.loanPrincipal = Math.Min(State.loanPrincipal, State.loanBalance);
                    feedback = $"Repaid {HotoText.CoinAmount(quantity)}.";
                    if (State.loanBalance == 0)
                    {
                        int limit = CreditLimit;
                        State.loanCreditLimit = late
                            ? Math.Max(1, (int)(limit * (100L - CardTerms.LateLoss) / 100))
                            : (int)Math.Min(int.MaxValue, WithInterest(limit, CardTerms.OnTimeGain));
                        State.loanDueDay = State.loanDueAtMinute = 0;
                        feedback = $"Loan cleared. New credit limit {HotoText.CoinAmount(CreditLimit)}.";
                    }
                    break;
            }
            State.tutorialTasks |= HotoTaskList.FlagFor(action);
            CheckTerminal();
            LastMessage = feedback.Length > 0 ? feedback : action + " complete. " + (State.terminal ? State.endReason : "");
            return true;
        }
        void Earn(int coins) { State.money += coins; State.moneyEarned += coins; State.score += coins * Config.earningsScoreMultiplier; }
        void Spend(int coins) { State.money -= coins; State.moneySpent += coins; }
        public void Advance(float minutes)
        {
            if (Practice) return;
            CheckTerminal();
            if (State.terminal || minutes <= 0 || float.IsNaN(minutes) || float.IsInfinity(minutes)) return;
            while (minutes > .0001f && !State.terminal)
            {
                float untilMidnight = 1440 - State.totalMinutes % 1440;
                float step = Math.Min(minutes, Math.Min(5, untilMidnight));
                int oldDay = State.Day;
                float hours = step / 60;
                SetClock(State.totalMinutes + step);
                State.hunger = Math.Max(0, State.hunger - HungerRate * hours);
                if (!State.cured) { State.mealCoverage -= step; State.medicineCoverage -= step; }
                if (State.hunger <= 0) State.childHealth -= Config.starvationDamagePerHour * hours;
                else if (State.hunger > 25) State.childHealth = Math.Min(Config.maxStat, State.childHealth + Config.childHealingPerHour * hours);
                bool fed = State.cured || State.mealCoverage >= -Config.careGraceHours * 60;
                bool medicated = State.cured || State.medicineCoverage >= -Config.careGraceHours * 60;
                if (!fed) State.momHealth -= Config.uncoveredMealDamagePerHour * hours;
                if (!medicated) State.momHealth -= Config.uncoveredMedicineDamagePerHour * hours;
                if (State.cured || (State.mealCoverage > 0 && State.medicineCoverage > 0)) State.momHealth = Math.Min(Config.maxStat, State.momHealth + Config.caredHealingPerHour * hours);
                if (State.Day != oldDay)
                {
                    State.woodActions = 0;
                    State.fishActions = 0;
                    if (State.sharkBalance > 0 && State.sharkBalance < Config.SharkCap)
                        State.sharkBalance = NextSharkBalance;
                    CreditSavingsInterest();
                    if (State.LoanOverdue) State.loanBalance = (int)Math.Min(int.MaxValue, WithInterest(State.loanBalance, CardTerms.OverdueRate));
                }
                State.childHealth = Math.Max(0, State.childHealth); State.momHealth = Math.Max(0, State.momHealth);
                CheckTerminal();
                minutes -= step;
            }
        }
        void CreditSavingsInterest()
        {
            if (State.savings == 0) return;
            long hundredths = State.savings * (long)Config.savingsInterestPercent + State.savingsInterestRemainder;
            State.savings = (int)Math.Min(int.MaxValue, State.savings + hundredths / 100);
            State.savingsInterestRemainder = State.savings == int.MaxValue ? 0 : (int)(hundredths % 100);
        }

        public void CheckTerminal()
        {
            if (Practice || State.terminal) return;
            if (State.childHealth <= 0 || State.momHealth <= 0)
            {
                State.terminal = true; State.won = false;
                State.endReason = State.childHealth <= 0 ? "The child died from hunger. This campaign has ended." : "Mom died without sufficient care. This campaign has ended.";
            }
            else if (State.cured && State.houseLevel >= 2 && State.loanBalance == 0 &&
                State.mortgageBalance == 0 && State.sharkBalance == 0)
            {
                State.terminal = State.won = true;
                State.endReason = "Mom is well again, and your family finally has an adequate home.";
            }
        }
    }
}
