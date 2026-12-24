using System;

namespace Hoto
{
    // Serialized IDs. Zero also covers saves made before events were introduced.
    public enum DailyEvent
    {
        None = 0, Downpour = 1, PriceShock = 2, NationalHoliday = 3, FishRun = 4,
        OvernightHurricane = 5, ClearanceDay = 6, TimberRush = 7, MarketGlut = 8,
        BankFreeze = 9, SavingsBonus = 10, FallenBranches = 11, WoodcuttingBan = 12,
        FreeMedicine = 13, MedicineShortage = 14, UpgradeDay = 15, WorkshopClosure = 16,
        HeatWave = 17, LightAppetite = 18, SleeplessNight = 19, SecondWind = 20
    }

    public sealed partial class GameSimulation
    {
        internal const string EventPanel = "DailyEvent";
        static readonly Random EventRandom = new Random();
        internal Func<DailyEvent> DrawDailyEvent { private get; set; }
        static DailyEvent DrawEvent() => (DailyEvent)EventRandom.Next(1, (int)DailyEvent.SecondWind + 1);

        public (string Title, string Art, string Effect) EventInfo => State.dailyEvent switch
        {
            DailyEvent.Downpour => ("Downpour", "event_downpour",
                "Rain has settled in. Chopping costs twice as much energy, but fish bite in half the time."),
            DailyEvent.PriceShock => ("Price Shock", "event_price_shock",
                "Market stalls charge twice the usual price for every item."),
            DailyEvent.NationalHoliday => ("National Holiday", "event_national_holiday",
                "The market and bank are closed. The clinic and workshop keep their usual hours."),
            DailyEvent.FishRun => ("Fish Run", "event_fish_run",
                "The shallows are teeming with fish. Every catch brings in twice as many."),
            DailyEvent.OvernightHurricane => ("Overnight Hurricane", "event_overnight_hurricane",
                State.eventWakeCoins == 0
                    ? "Strong winds continue. Repairs cost up to 50 coins, but your wallet was empty. Your savings are safe."
                    : $"Strong winds continue. House repairs took {HotoText.CoinAmount(State.eventWakeCoins)} from your wallet, up to a limit of 50. Your savings are safe."),
            DailyEvent.ClearanceDay => ("Clearance Day", "event_clearance_day",
                "The first item you buy at the market is half price. Extra units in the same purchase cost the usual price."),
            DailyEvent.TimberRush => ("Timber Rush", "event_timber_rush",
                "The market pays triple for the first five units of wood you sell, including wood you already have."),
            DailyEvent.MarketGlut => ("Market Glut", "event_market_glut",
                "Market stalls pay half the usual price for your goods. Everything you buy there costs 25% less."),
            DailyEvent.BankFreeze => ("Bank Freeze", "event_bank_freeze",
                "The bank still accepts deposits, but you cannot withdraw your savings."),
            DailyEvent.SavingsBonus => ("Savings Bonus", "event_savings_bonus",
                State.eventWakeCoins == 0
                    ? "The bank pays 20% of your morning savings, up to 100 coins. You earned no bonus this morning."
                    : $"The bank added {HotoText.CoinAmount(State.eventWakeCoins)} to your savings. This one-time bonus is 20% of your morning balance, up to 100 coins."),
            DailyEvent.FallenBranches => ("Fallen Branches", "event_fallen_branches",
                "The forest floor is covered in branches. Your first five chops each yield triple the usual wood."),
            DailyEvent.WoodcuttingBan => ("Woodcutting Ban", "event_woodcutting_ban",
                "Chopping is prohibited. You can still use or sell wood you already have."),
            DailyEvent.FreeMedicine => ("Free Medicine", "event_free_medicine",
                "Your first dose of medicine from the clinic is free. Extra doses cost the usual price."),
            DailyEvent.MedicineShortage => ("Medicine Shortage", "event_medicine_shortage",
                "Supplies are running low. The clinic charges twice the usual price for medicine."),
            DailyEvent.UpgradeDay => ("Upgrade Day", "event_upgrade_day",
                "Your first tool upgrade at the workshop costs half the usual coins."),
            DailyEvent.WorkshopClosure => ("Workshop Closure", "event_workshop_closure",
                "The workshop is closed. No shifts or tool upgrades are available."),
            DailyEvent.HeatWave => ("Heat Wave", "event_heat_wave",
                "You get hungry twice as fast outdoors. Hunger drains normally indoors."),
            DailyEvent.LightAppetite => ("Light Appetite", "event_light_appetite",
                "Your hunger stays steady indoors and drains normally outside."),
            DailyEvent.SleeplessNight => ("Sleepless Night", "event_sleepless_night",
                "You tossed and turned all night. You woke up with 25% of your maximum energy."),
            DailyEvent.SecondWind => ("Second Wind", "event_second_wind",
                "The first time your energy falls to 10% or less, it instantly refills to full."),
            _ => ("", "", "")
        };

        void WakeUp()
        {
            State.dailyEvent = DrawDailyEvent();
            State.eventUses = 0;
            State.eventWakeCoins = 0;
            switch (State.dailyEvent)
            {
                case DailyEvent.OvernightHurricane:
                    State.eventWakeCoins = Math.Min(50, State.money);
                    State.money -= State.eventWakeCoins;
                    State.moneySpent = (int)Math.Min(int.MaxValue, (long)State.moneySpent + State.eventWakeCoins);
                    break;
                case DailyEvent.SavingsBonus:
                    State.eventWakeCoins = Math.Min(int.MaxValue - State.savings, Math.Min(100, State.savings / 5));
                    State.savings += State.eventWakeCoins;
                    break;
                case DailyEvent.SleeplessNight:
                    State.energy = Config.maxStat * .25f;
                    break;
            }
        }

        public string EventStatus => State.dailyEvent switch
        {
            DailyEvent.TimberRush => $"Timber Rush · {5 - State.eventUses} wood left at triple price",
            DailyEvent.FallenBranches => $"Fallen Branches · {5 - State.eventUses} bonus chops left",
            DailyEvent.ClearanceDay or DailyEvent.FreeMedicine or DailyEvent.UpgradeDay or DailyEvent.SecondWind
                when State.eventUses > 0 => EventInfo.Title + " · Used",
            _ => EventInfo.Title
        };

        public bool EventCloses(string shop) => State.dailyEvent switch
        {
            DailyEvent.NationalHoliday => shop is "Merchant" or "Banker" or "BankEnter",
            DailyEvent.WorkshopClosure => shop is "Job" or WorkshopUpgrades,
            _ => false
        };

        public string ClosureReason(string shop) => EventCloses(shop)
            ? $"{HoursFor(shop).Name} is closed until you sleep again ({EventInfo.Title})."
            : ClosedMessage(shop);

        internal bool ChoppingBanned => State.dailyEvent == DailyEvent.WoodcuttingBan;
        internal bool FastBites => State.dailyEvent == DailyEvent.Downpour;
        bool TripleChop => State.dailyEvent == DailyEvent.FallenBranches && State.eventUses < 5;
        int WoodYield => Config.woodQuantity * (TripleChop ? 3 : 1);
        int FishYield => Config.fishQuantity * (State.dailyEvent == DailyEvent.FishRun ? 2 : 1);

        float HungerRate
        {
            get
            {
                bool indoors = State.location is "Interior" or "BankInterior";
                if (indoors && State.dailyEvent == DailyEvent.LightAppetite) return 0;
                if (!indoors && State.dailyEvent == DailyEvent.HeatWave) return Config.hungerDecayPerHour * 2;
                return Config.hungerDecayPerHour;
            }
        }

        void UseEnergy(float cost)
        {
            State.energy = Math.Max(0, State.energy - cost);
            if (cost > 0 && State.dailyEvent == DailyEvent.SecondWind && State.eventUses == 0 &&
                State.energy <= Config.maxStat * .1f)
            {
                State.eventUses = 1;
                State.energy = Config.maxStat;
            }
        }

        TradeOffer Offer(InventoryItem item, bool buy, int price)
        {
            bool medicine = item == InventoryItem.Medicine;
            if (medicine)
            {
                if (State.dailyEvent == DailyEvent.FreeMedicine && State.eventUses == 0)
                    return new TradeOffer(item, buy, price, 1, 0);
                if (State.dailyEvent == DailyEvent.MedicineShortage) return new TradeOffer(item, buy, price * 2L);
            }
            else if (buy)
            {
                if (State.dailyEvent == DailyEvent.ClearanceDay && State.eventUses == 0)
                    return new TradeOffer(item, buy, price, 1, price / 2);
                if (State.dailyEvent == DailyEvent.PriceShock) return new TradeOffer(item, buy, price * 2L);
                if (State.dailyEvent == DailyEvent.MarketGlut) return new TradeOffer(item, buy, price * 3L / 4);
            }
            else
            {
                if (State.dailyEvent == DailyEvent.TimberRush && item == InventoryItem.Wood && State.eventUses < 5)
                    return new TradeOffer(item, buy, price, 5 - State.eventUses, price * 3L);
                if (State.dailyEvent == DailyEvent.MarketGlut)
                    return new TradeOffer(item, buy, (price + 1L) / 2); // Income rounds halves away from zero.
            }
            return new TradeOffer(item, buy, price);
        }
    }
}
