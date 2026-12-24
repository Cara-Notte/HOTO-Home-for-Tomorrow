#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    public static partial class HotoVerification
    {
        static GameSimulation WakeWith(DailyEvent id, int money = 500, int savings = 0)
        {
            var config = new GameConfig();
            var s = GameState.Create(config, "Girl");
            s.totalMinutes = 22 * 60;
            s.money = money;
            s.savings = savings;
            s.cured = true;
            s.meals = s.medicine = 0;
            var sim = new GameSimulation(config, s, () => id);
            Do(sim, "Sleep");
            Assert(s.dailyEvent == id && s.eventUses == 0, "Wrong wake event or initial counter for " + id);
            Equal(s.totalMinutes, 1800, "Wake time");
            sim.Advance(180); // All shops normally open at 09:00.
            return sim;
        }

        static void EventWakeRules()
        {
            var art = new HashSet<string>();
            foreach (DailyEvent id in Enum.GetValues(typeof(DailyEvent)))
            {
                if (id == DailyEvent.None) continue;
                var info = WakeWith(id).EventInfo;
                var picture = Resources.Load<Texture2D>("Coastal/" + info.Art);
                Assert(info.Title.Length > 0 && info.Effect.Length > 0 && art.Add(info.Art) &&
                    picture && picture.width == 360 && picture.height == 120, "Missing or duplicate illustration for " + id);
            }
            Equal(art.Count, 20, "Event count");
            var c = new GameConfig();
            var s = GameState.Create(c, "Girl");
            int rolls = 0;
            var sim = new GameSimulation(c, s, () => ++rolls <= 2 ? DailyEvent.ClearanceDay : DailyEvent.Downpour);
            s.cured = true;
            s.money = 500;
            Assert(s.dailyEvent == DailyEvent.None && rolls == 0, "Day one event");
            s.totalMinutes = 1440 + 120.125f;
            Do(sim, "Sleep");
            Equal(s.totalMinutes, 1800, "Same morning", 0);
            Do(sim, "BuyFish");
            s.hunger = c.maxStat;
            sim.Advance(1441);
            Assert(s.dailyEvent == DailyEvent.ClearanceDay && s.eventUses == 1 && rolls == 1, "Clock rerolled event");
            s.hunger = c.maxStat;
            Do(sim, "Sleep");
            Assert(rolls == 2 && s.dailyEvent == DailyEvent.ClearanceDay && s.eventUses == 0, "Repeat did not reset");
            s.hunger = c.maxStat;
            Do(sim, "Sleep");
            Assert(rolls == 3 && s.dailyEvent == DailyEvent.Downpour, "Event replacement");
            s.hunger = 0;
            s.childHealth = .01f;
            No(sim, "Sleep");
            Assert(s.terminal && rolls == 3, "Failed sleep rolled an event");
        }

        static void EventActivity()
        {
            var sim = WakeWith(DailyEvent.Downpour);
            var s = sim.State;
            var c = sim.Config;
            s.axeLevel = s.fishingRodLevel = 1;
            float start = s.totalMinutes;
            Do(sim, "Wood");
            Equal(s.energy, c.maxStat - c.woodEnergy, "Double upgraded chop cost");
            Do(sim, "Fish");
            Equal(s.totalMinutes - start, c.woodMinutes / 2 + c.fishMinutes / 4, "Half upgraded bite time");
            s.hunger = c.maxStat;
            sim.Advance(1440);
            Assert(s.CurrentWeather == Weather.Rainy, "Rain expired without sleep");
            sim = WakeWith(DailyEvent.FishRun);
            Do(sim, "Fish");
            Equal(sim.State.fish, 2 * c.fishQuantity, "Double fish");
            sim = WakeWith(DailyEvent.FallenBranches);
            s = sim.State;
            s.wood = GameState.BagSlots * GameState.ItemsPerSlot - c.woodQuantity;
            No(sim, "Wood");
            Equal(s.eventUses, 0, "Failed chop");
            s.wood = 0;
            for (int i = 0; i < 6; i++)
            {
                if (i == 3) sim.Advance(1440 - s.totalMinutes % 1440);
                Do(sim, "Wood");
                Equal(s.wood, c.woodQuantity * (i < 5 ? 3 : 1), "Chop " + i);
                s.wood = 0;
            }
            Equal(s.eventUses, 5, "Chop cap");
            sim = WakeWith(DailyEvent.WoodcuttingBan);
            No(sim, "Wood");
            sim.State.wood = 1;
            Do(sim, "SellWood");
            foreach (var id in new[] { DailyEvent.LightAppetite, DailyEvent.HeatWave })
            {
                sim = WakeWith(id);
                foreach (var location in new[] { "Interior", "BankInterior", "Exterior" })
                {
                    sim.State.location = location;
                    float before = sim.State.hunger;
                    sim.Advance(60);
                    bool outdoors = location == "Exterior";
                    int rate = id == DailyEvent.HeatWave ? (outdoors ? 2 : 1) : (outdoors ? 1 : 0);
                    Equal(before - sim.State.hunger, c.hungerDecayPerHour * rate, id + " " + location);
                }
            }
            sim = WakeWith(DailyEvent.SleeplessNight);
            Equal(sim.State.energy, c.maxStat / 4, "Sleepless recovery");
            sim = WakeWith(DailyEvent.SecondWind);
            sim.State.energy = c.maxStat / 10 + c.woodEnergy;
            Do(sim, "Wood");
            Equal(sim.State.energy, c.maxStat, "Second wind threshold");
            sim.State.energy = c.woodEnergy;
            Do(sim, "Wood");
            Equal(sim.State.energy, 0, "Second wind repeated");
        }

        static void EventShops()
        {
            var sim = WakeWith(DailyEvent.NationalHoliday);
            No(sim, "BuyMeal"); No(sim, "Deposit");
            Assert(!sim.ShopOpen("BankEnter") && sim.ShopOpen("Clinic") && sim.ShopOpen("Job"), "Holiday hours");
            sim = WakeWith(DailyEvent.WorkshopClosure);
            No(sim, "Job"); No(sim, "UpgradeAxe");
            sim = WakeWith(DailyEvent.BankFreeze, savings: 10);
            Do(sim, "Deposit", 10); No(sim, "Withdraw", 1);
            sim = WakeWith(DailyEvent.ClearanceDay, 0);
            var c = sim.Config;
            No(sim, "BuyMeal");
            sim.State.money = 500;
            Do(sim, "BuyMeal", 3); Do(sim, "BuyFish");
            Equal(sim.State.moneySpent, 2 * c.mealPrice + c.mealPrice / 2 + c.fishPrice + c.fishBuyMarkup, "One discounted unit");
            sim = WakeWith(DailyEvent.PriceShock);
            Do(sim, "BuyMeal"); Do(sim, "BuyWood"); Do(sim, "BuyFish"); Do(sim, "BuyMedicine");
            Equal(sim.State.moneySpent, 2 * (c.mealPrice + c.woodPrice + c.woodBuyMarkup + c.fishPrice + c.fishBuyMarkup) + c.medicinePrice, "Price shock");
            sim = WakeWith(DailyEvent.MarketGlut);
            Do(sim, "BuyMeal"); Do(sim, "BuyFish"); Do(sim, "SellFish");
            Equal(sim.State.moneySpent, c.mealPrice * 3 / 4 + (c.fishPrice + c.fishBuyMarkup) * 3 / 4, "Glut purchases");
            Equal(sim.State.moneyEarned, (c.fishPrice + 1) / 2, "Glut income");
            sim = WakeWith(DailyEvent.FreeMedicine, 0);
            No(sim, "BuyMedicine", 2);
            sim.State.money = 3 * c.medicinePrice;
            Do(sim, "BuyMedicine", 3); Do(sim, "BuyMedicine");
            Equal(sim.State.money, 0, "Free first dose");
            sim = WakeWith(DailyEvent.MedicineShortage);
            Do(sim, "BuyMedicine", 2);
            Equal(sim.State.moneySpent, 4 * c.medicinePrice, "Shortage");
            sim = WakeWith(DailyEvent.UpgradeDay, 0);
            No(sim, "UpgradeAxe");
            sim.State.money = 500;
            Do(sim, "UpgradeAxe"); Do(sim, "UpgradeStove");
            Equal(sim.State.moneySpent, c.toolUpgrade1Cost / 2 + c.toolUpgrade1Cost, "First upgrade only");
        }

        static void EventPersistence()
        {
            GameSimulation Reload(GameSimulation sim)
            {
                ResetTestSaves();
                Assert(SaveStore.Save(sim.State), "Save event");
                Assert(SaveStore.TryLoad(out var loaded), "Load event");
                var restored = new GameSimulation(sim.Config, loaded, () => throw new Exception("Rerolled on load"));
                Assert(loaded.dailyEvent == sim.State.dailyEvent && loaded.eventUses == sim.State.eventUses &&
                    restored.EventInfo == sim.EventInfo, "Event or wake-up report changed on load");
                return restored;
            }
            var sim = Reload(WakeWith(DailyEvent.OvernightHurricane, 23, 100));
            Assert(sim.State.CurrentWeather == Weather.Windy && sim.State.money == 0 && sim.State.savings == 106, "Hurricane touched savings");
            sim = Reload(WakeWith(DailyEvent.OvernightHurricane, 75));
            Equal(sim.State.money, 25, "Repair cap or repeated repair");
            sim = Reload(WakeWith(DailyEvent.SavingsBonus, savings: 100));
            Do(sim, "Deposit", 10);
            Equal(sim.State.savings, 106 + 21 + 10, "Bonus after interest without later deposits");
            Equal(WakeWith(DailyEvent.SavingsBonus, savings: 1000).State.savings, 1160, "Bonus cap");
            sim = WakeWith(DailyEvent.TimberRush);
            sim.State.wood = 8;
            No(sim, "SellWood", 9);
            Do(sim, "SellWood", 2);
            sim = Reload(sim);
            Do(sim, "SellWood", 6);
            Equal(sim.State.moneyEarned, 18 * sim.Config.woodPrice, "Split timber sale");
            Equal(sim.State.eventUses, 5, "Timber cap");
        }
    }
}
#endif
