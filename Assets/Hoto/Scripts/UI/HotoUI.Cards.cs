using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        RectTransform agePopup;
        Button ageNo;
        readonly HotoButton[] cardButtons = new HotoButton[3];
        readonly TextMeshProUGUI[] cardStatus = new TextMeshProUGUI[3];
        TextMeshProUGUI cardHint, savingsSummary, creditSummary, dueSummary, overdueSummary, limitSummary;

        void BuildCardApplication()
        {
            var screen = Screen("CardAge", .78f);
            guides.Add(screen);
            agePopup = CenterCard(screen, "AgePopup", 446, 246);
            var surface = agePopup.GetComponent<Image>();
            surface.sprite = popupSurface;
            surface.color = Color.white;
            Label("Title", agePopup, "Credit card application", 26, Pale, TextAlignmentOptions.Midline, 0, 0, 446, 80);
            Label("Question", agePopup, "Are you 18 years old or older?", 21, Ink, TextAlignmentOptions.Midline, 12, 88, 422, 70);
            ageNo = Button("AgeNo", agePopup, "No", Vector2.zero, new Vector2(174, 48), () => game.AnswerCardAge(false));
            var yes = Button("AgeYes", agePopup, "Yes", Vector2.zero, new Vector2(174, 48), () => game.AnswerCardAge(true), true);
            TopRect((RectTransform)ageNo.transform, 40, 166, 174, 48);
            TopRect((RectTransform)yes.transform, 232, 166, 174, 48);

            var (left, right) = Guide("CardChoice", "VILLAGE BANK", "Choose a card", "Compare cards", "CardsBackButton");
            var colors = new Color[] { new Color32(40, 91, 146, 255), new Color32(157, 104, 23, 255), new Color32(43, 45, 54, 255) };
            for (int i = 0; i < 3; i++)
            {
                var tier = (CreditCard)(i + 1);
                var offer = game.Sim.Offer(tier);
                var button = cardButtons[i] = PageButton(left, tier + "CardButton", tier + " card", 0, () => game.ChooseCard(tier));
                TopRect(button.Rect, 6, 96 + 98 * i, 384, 84);
                var caption = button.GetComponentInChildren<TextMeshProUGUI>();
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                TopRect(caption.rectTransform, 116, 10, 148, 30);
                var palette = button.colors;
                palette.disabledColor = new Color32(210, 195, 160, 255);
                button.colors = palette;
                Icon("Card", button.Rect, "bank_card_" + tier.ToString().ToLowerInvariant(), 10, 12, 96, 60);
                string requirement = $"{offer.RequiredCoins} coins" + (tier == CreditCard.Black ? " + home ownership" : "");
                Label("Requirement", button.Rect, requirement, 16, Ink, TextAlignmentOptions.MidlineLeft, 116, 40, 265, 30);
                cardStatus[i] = Label("Eligibility", button.Rect, "", 15, Ink, TextAlignmentOptions.MidlineRight, 256, 10, 112, 30);
                cardStatus[i].fontStyle = FontStyles.Bold;

                float x = 155 + 80 * i;
                TopRect(Box("CardHeader", right, colors[i]), x, 96, 78, 34);
                Label("Tier", right, tier.ToString(), 17, Color.white, TextAlignmentOptions.Midline, x, 96, 78, 34);
            }
            cardHint = PageLine(left, "CardHint", "", 382, 60, 16, JournalInk);
            void Row(int index, string label, System.Func<GameSimulation.CardOffer, string> format)
            {
                float y = 132 + index * 35;
                if (index % 2 == 0) TopRect(Box("Stripe", right, new Color32(152, 96, 30, 26)), 0, y, PageWidth, 35);
                Label("Term", right, label, 16, JournalInk, TextAlignmentOptions.MidlineLeft, 5, y, 150, 35);
                for (int i = 0; i < 3; i++)
                    Label("Value", right, format(game.Sim.Offer((CreditCard)(i + 1))), 17, JournalInk,
                        TextAlignmentOptions.Midline, 155 + i * 80, y, 78, 35);
            }
            Row(0, "Starting limit", c => c.Limit.ToString("N0"));
            Row(1, "Draw interest", c => $"+{c.DrawRate}%");
            Row(2, "Due in", c => $"{c.Days} days");
            Row(3, "Overdue / night", c => $"+{c.OverdueRate}%");
            Row(4, "Limit if on time", c => $"+{c.OnTimeGain}%");
            Row(5, "Limit if late", c => $"-{c.LateLoss}%");
            PageLine(right, "PayoffNote", "Your limit changes when you pay in full.", 345, 38, 16, JournalMuted);
        }

        void RefreshCardPages()
        {
            var state = game.State;
            if (game.ActivePanel == "CardChoice")
            {
                for (int i = 0; i < cardButtons.Length; i++)
                {
                    var tier = (CreditCard)(i + 1);
                    bool eligible = game.Sim.EligibleFor(tier);
                    cardButtons[i].interactable = eligible;
                    cardStatus[i].text = tier == state.creditCard ? "Active" : eligible ? "Select" :
                        tier < state.creditCard ? "Lower tier" : "Locked";
                    cardStatus[i].color = eligible ? LevelColors[0] : HeaderBrown;
                }
                cardHint.text = $"On hand   {state.money:N0} coins    ·    No signup fee\n" +
                    (state.mortgageBalance > 0 ? "Pay off your mortgage to qualify for Black." :
                    state.creditCard == CreditCard.None ? "Select a card to sign up." : "Upgrades keep any higher limit you earned.");
            }
            if (game.ActivePanel != "BankGuide") return;
            bool active = state.creditCard != CreditCard.None;
            var terms = game.Sim.CardTerms;
            savingsSummary.text = $"{SavingsRate}. Fractions carry over.";
            creditSummary.text = active ? $"{state.creditCard} card   ·   Credit limit {game.Sim.CreditLimit:N0}" : "Credit cards are available from age 18.";
            dueSummary.text = active ? $"Each draw adds {terms.DrawRate}%. All draws are due {terms.Days} days after the first." :
                "Your card sets the rate and limit. All draws share the first deadline.";
            overdueSummary.text = active ? $"Borrowing stops. Each midnight adds {terms.OverdueRate}% to the balance." :
                "Borrowing stops. Interest grows each midnight until you pay in full.";
            limitSummary.text = active ? $"On time  +{terms.OnTimeGain}%     ·     Late  -{terms.LateLoss}%" : "Pay on time to raise it. Late payoff lowers it.";
        }
    }
}
