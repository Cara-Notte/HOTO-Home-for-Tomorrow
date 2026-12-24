using System.Collections.Generic;

namespace Hoto
{
    public readonly struct HotoTask
    {
        public readonly string Title, Detail;
        public readonly bool Complete, Urgent;
        public readonly int Order;
        public HotoTask(string title, string detail, bool complete = false, bool urgent = false, int order = 0)
        { Title = title; Detail = detail; Complete = complete; Urgent = urgent; Order = order; }
    }

    public static class HotoTaskList
    {
        public const int Feed = 1, Medicine = 2, Income = 4, Wood = 8, Fish = 16, All = 31;
        public static int FlagFor(string action) => action == "Feed" ? Feed : action == "Medicine" ? Medicine :
            action == "Wood" ? Wood : action == "Fish" ? Fish : action is "Job" or "SellWood" or "SellFish" or "SellMeal" ? Income : 0;

        public static void Build(GameState state, List<HotoTask> tasks)
        {
            tasks.Clear();
            if (state.loanBalance > 0)
                tasks.Add(new HotoTask("Repay your bank loan", HotoText.LoanRepayment(state),
                    urgent: state.LoanOverdue || state.Day >= state.loanDueDay, order: -1));
            if (state.sharkBalance > 0)
                tasks.Add(new HotoTask("Pay the loan shark", $"{HotoText.CoinAmount(state.sharkBalance)} · By the garden fence", order: 18));
            if (state.mortgageBalance > 0)
                tasks.Add(new HotoTask("Pay the mortgage", $"{HotoText.CoinAmount(state.mortgageBalance)} · Board inside home", order: 19));
            bool learning = ((state.tutorialTasks | (state.cured ? Feed | Medicine : 0)) & All) != All;
            if (learning)
            {
                Tutorial(tasks, state, Feed, "Feed Mom", "Bring a meal to her bedside.", state.mealCoverage <= 180);
                Tutorial(tasks, state, Medicine, "Give Mom medicine", "Visit her bedside with medicine.", !state.cured && state.medicineCoverage <= 180);
                Tutorial(tasks, state, Income, "Earn your first coins", "Sell supplies or help at the village stall.");
                Tutorial(tasks, state, Wood, "Gather wood", "Take your axe into the woodland.");
                Tutorial(tasks, state, Fish, "Catch some fish", "Try your fishing rod at the beach pier.");
            }
            if (state.childHealth <= 30) tasks.Add(new HotoTask("Look after yourself", "Eat and rest at home.", urgent: true, order: 10));
            if (state.hunger <= 30) tasks.Add(new HotoTask("Have a meal", "Your bag holds something to eat.", urgent: true, order: 11));
            if (state.energy <= 25) tasks.Add(new HotoTask("Take a rest", state.benchRestUsed ?
                "Sleep in your bed at home." : "Rest on the garden bench.", urgent: true, order: 12));
            if (!state.cured && state.momHealth <= 35) tasks.Add(new HotoTask("Check on Mom", "She needs some extra care.", urgent: true, order: 13));
            if (!state.cured && state.mealCoverage <= 180 && (!learning || (state.tutorialTasks & Feed) != 0))
                tasks.Add(new HotoTask("Bring Mom a meal", "Her next meal is due soon.", urgent: true, order: 14));
            if (!state.cured && state.medicineCoverage <= 180 && (!learning || (state.tutorialTasks & Medicine) != 0))
                tasks.Add(new HotoTask("Bring Mom medicine", "Her next dose is due soon.", urgent: true, order: 15));
            if (state.houseLevel < 2) tasks.Add(new HotoTask("Upgrade the family home", $"A safer home  {state.houseLevel}/2", order: 20));
            if (!state.cured) tasks.Add(new HotoTask("Cure Mom", "Save for treatment at the village clinic.", order: 21));
        }

        static void Tutorial(List<HotoTask> tasks, GameState state, int flag, string title, string detail, bool urgent = false)
        {
            bool done = (state.tutorialTasks & flag) != 0 || ((flag == Feed || flag == Medicine) && state.cured);
            int order = flag == Feed ? 0 : flag == Medicine ? 1 : flag == Income ? 2 : flag == Wood ? 3 : 4;
            if (!done) tasks.Add(new HotoTask(title, detail, urgent: urgent, order: order));
        }
    }
}
