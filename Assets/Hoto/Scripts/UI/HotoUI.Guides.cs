using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        readonly List<RectTransform> guides = new List<RectTransform>();
        static readonly Color[] LevelColors = {
            new Color32(66, 108, 64, 255), new Color32(158, 91, 22, 255), new Color32(151, 55, 44, 255)
        };

        (RectTransform left, RectTransform right) Guide(string key, string chapter, string first, string second, string back)
        {
            var screen = Screen(key, 1);
            guides.Add(screen);
            MenuBackdrop(screen, .65f);
            var (left, right) = OpenBook(screen, key + "Book");
            Chapter(left, chapter);
            Chapter(right, chapter);
            PageLine(left, "Title", first, 32, 48, 32, JournalInk);
            PageLine(right, "Title", second, 32, 48, 32, JournalInk);
            PageButton(right, back, HotoText.Back, 392, game.CloseModal, true, 190);
            return (left, right);
        }

        void GuideIcon(RectTransform page, string art, float x, float y, float size)
        {
            var image = Icon("Illustration", page, "icon_" + art, x, y, size, size);
            if (art == "urgent") image.color = LevelColors[2];
        }

        TextMeshProUGUI GuideEntry(RectTransform page, float y, string art, string title, string description)
        {
            GuideIcon(page, art, 4, y + 8, 46);
            Label("Heading", page, title, 19, JournalInk, TextAlignmentOptions.MidlineLeft, 66, y, 330, 24).fontStyle = FontStyles.Bold;
            return Label("Caption", page, description, 17, JournalInk, TextAlignmentOptions.TopLeft, 66, y + 26, 330, 48);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Nobody sees these pages before play, so the browser build makes them on first use,
        // at the same depth and with the same translation pass as the other screens.
        int guideOrder;
        void OpenGuideBook()
        {
            BuildGuides();
            for (int i = 0; i < guides.Count; i++) guides[i].SetSiblingIndex(guideOrder + i);
            TranslateLabels();
        }
#endif

        void BuildGuides()
        {
            var (goal, controls) = Guide("HowToPlay", "HOW TO PLAY", "How to win", "Getting around", "CloseModalButton");
            GuideEntry(goal, 94, "health", "Keep both of you alive", "Bring Mom meals and medicine. Save for her cure at the clinic.");
            GuideEntry(goal, 182, "fish", "Make a living", "Sell fish and wood or work a shift. Rest on the bench once between sleeps.");
            GuideEntry(goal, 270, "hammer", "Finish both repairs", "Use the board inside the cottage. Pay the mortgage there if you have one.");
            GuideEntry(goal, 358, "coin", "Clear every debt", "Clear any bank loans. On Hard, pay the loan shark by the fence too.");
            GuideEntry(controls, 94, "home", "Walk", Hint("Use WASD or the arrow keys, or click or tap the ground."));
            GuideEntry(controls, 170, "help", "Interact", Hint("Move close and press E or tap the prompt. Check time and energy first."));
            GuideEntry(controls, 246, "bag", "Open your bag", Hint("Press I or Tab to see your supplies and eat a meal."));
            GuideEntry(controls, 322, "pause", "Pause or go back", Hint("Press Esc to pause or close a page."));

            var (savings, loans) = Guide("BankGuide", "BANK GUIDE", "Your savings", "Your loan", "BankGuideBackButton");
            GuideEntry(savings, 94, OpenAccount.Icon, "Open an account", "Open savings once for free to unlock deposits and withdrawals.");
            GuideEntry(savings, 170, Deposit.Icon, Deposit.Label, "Move coins from your wallet into savings to earn interest.");
            GuideEntry(savings, 246, Withdraw.Icon, Withdraw.Label, "Move coins back into your wallet to spend them in town.");
            savingsSummary = GuideEntry(savings, 322, "clock", "Savings interest", "");
            creditSummary = PageLine(savings, "MyCard", "", 400, 36, 17, JournalInk);
            dueSummary = GuideEntry(loans, 94, Borrow.Icon, Borrow.Label, "");
            GuideEntry(loans, 170, Repay.Icon, Repay.Label, "Pay from your wallet. Interest comes first, then the amount borrowed.");
            overdueSummary = GuideEntry(loans, 246, "urgent", "Overdue", "");
            limitSummary = GuideEntry(loans, 322, "gear_upgrade", "Credit limit after payoff", "");
            BuildCardApplication();
            BuildComparison();
        }

        void BuildComparison()
        {
            var (cost, daily) = Guide("CompareDifficulty", "DIFFICULTY GUIDE", "Starting costs", "Daily life", "CompareBackButton");
            var levels = new[] { game.Preview(Difficulty.Easy), game.Preview(Difficulty.Medium), game.Preview(Difficulty.Hard) };
            foreach (var page in new[] { cost, daily })
            {
                for (int i = 0; i < levels.Length; i++)
                {
                    var header = Box("Column", page, LevelColors[i]);
                    TopRect(header, 152 + i * 82, 94, 80, 34);
                    Label("Level", header, ((Difficulty)i).ToString(), 17, Color.white, TextAlignmentOptions.Midline, 0, 0, 80, 34);
                }
            }

            void Row(RectTransform page, int row, string art, string title, System.Func<GameConfig, Difficulty, string> value)
            {
                float y = 130 + row * 36;
                if (row % 2 == 0) TopRect(Box("Stripe", page, new Color32(152, 96, 30, 26)), 0, y, PageWidth, 36);
                GuideIcon(page, art, 4, y + 4, 28);
                Label("Item", page, title, 16, JournalInk, TextAlignmentOptions.MidlineLeft, 38, y, 114, 36);
                for (int i = 0; i < levels.Length; i++)
                    Label("Value", page, value(levels[i], (Difficulty)i), 17, JournalInk, TextAlignmentOptions.Midline, 152 + i * 82, y, 80, 36);
            }
            int Loan(GameConfig c, Difficulty d) => d == Difficulty.Hard ? c.sharkPrincipal : 0;
            Row(cost, 0, "medicine", "Cure", (c, d) => c.cureCost.ToString());
            Row(cost, 1, "hammer", "Both repairs", (c, d) => (c.upgrade1Cost + c.upgrade2Cost).ToString());
            Row(cost, 2, "home", "Mortgage", (c, d) => d == Difficulty.Easy ? "Owned" : c.MortgageFor(d).ToString());
            Row(cost, 3, "urgent", "Loan shark", (c, d) => d == Difficulty.Hard ? Loan(c, d).ToString() : "-");
            Row(cost, 4, "coin", "Total coins", (c, d) => (c.cureCost + c.upgrade1Cost + c.upgrade2Cost + c.MortgageFor(d) + Loan(c, d)).ToString("N0"));
            GuideEntry(cost, 342, "clock", "On Hard", $"The loan shark adds {levels[2].sharkInterestPercent}% to what you still owe every midnight.");
            Row(daily, 0, "axe", "Chop wood", (c, d) => $"{c.woodMinutes:0.#} min");
            Row(daily, 1, "fish", "Go fishing", (c, d) => $"{c.fishMinutes:0.#} min");
            Row(daily, 2, "hammer", "Shift energy", (c, d) => $"-{c.jobEnergy:0.#}");
            Row(daily, 3, "coin", "Shift pay", (c, d) => $"+{c.jobPay} (x{GameConfig.DailyShifts(d)})");
            Row(daily, 4, "hunger", "Hunger / hr", (c, d) => $"-{c.hungerDecayPerHour:0.##}");
            Row(daily, 5, "food", "Meal restores", (c, d) => $"+{c.mealHungerRestore:0.#}");
            Row(daily, 6, "energy", "Sleep energy", (c, d) => $"+{c.SleepEnergy:0.#}");
        }
    }
}
