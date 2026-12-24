using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        sealed class NpcOption
        {
            public readonly string Label, Icon, Action, Alternate;

            public NpcOption(string label, string icon, string action, string alternate = null)
            { Label = label; Icon = icon; Action = action; Alternate = alternate; }
        }

        static readonly NpcOption[] MarketOptions =
        {
            new NpcOption("Wood", "wood", "BuyWood", "SellWood"),
            new NpcOption("Fish", "fish", "BuyFish", "SellFish"),
            new NpcOption("Meals", "food", "BuyMeal", "SellMeal")
        };
        static readonly NpcOption[] ClinicOptions =
        {
            new NpcOption("Treat Mom", "health", "Cure"),
            new NpcOption("Medicine", "medicine", "BuyMedicine")
        };
        static readonly NpcOption[] WorkshopOptions =
        {
            new NpcOption("Work a shift", "hammer", "Job"),
            new NpcOption("Upgrade tools", "gear_upgrade", GameSimulation.WorkshopUpgrades)
        };
        static readonly NpcOption[] WorkshopUpgradeOptions =
        {
            new NpcOption(HotoText.ToolName(GameSimulation.UpgradeStove), "stove", GameSimulation.UpgradeStove),
            new NpcOption(HotoText.ToolName(GameSimulation.UpgradeFishingRod), "fishing_rod", GameSimulation.UpgradeFishingRod),
            new NpcOption(HotoText.ToolName(GameSimulation.UpgradeAxe), "axe", GameSimulation.UpgradeAxe)
        };
        static readonly NpcOption OpenAccount = new NpcOption("Open savings account", "bank_savings", "OpenSavings");
        static readonly NpcOption SignUp = new NpcOption("Sign up for a credit card", "bank_apply", "CardSignup");
        static readonly NpcOption Deposit = new NpcOption("Deposit", "bank_deposit", "Deposit");
        static readonly NpcOption Withdraw = new NpcOption("Withdraw", "bank_withdraw", "Withdraw");
        static readonly NpcOption Borrow = new NpcOption("Borrow", "bank_borrow", "Borrow");
        static readonly NpcOption Repay = new NpcOption("Repay", "bank_repay", "Repay");
        static readonly NpcOption[][] BankMenus =
        {
            new[] { OpenAccount, SignUp },
            new[] { OpenAccount, SignUp, Deposit, Withdraw },
            new[] { OpenAccount, SignUp, Borrow, Repay },
            new[] { OpenAccount, SignUp, Deposit, Withdraw, Borrow, Repay }
        };

        NpcOption[] NpcOptions(string key) => key switch
        {
            "Merchant" => MarketOptions,
            "Clinic" => ClinicOptions,
            "Job" => WorkshopOptions,
            GameSimulation.WorkshopUpgrades => WorkshopUpgradeOptions,
            "Banker" => BankMenus[(game.State.savingsOpen ? 1 : 0) + (game.State.creditCard != CreditCard.None ? 2 : 0)],
            _ => null
        };

        readonly Button[] npcButtons = new Button[6];
        readonly Image[] npcIcons = new Image[6];
        RectTransform npcChoices, quantityWell, toolUsageBox;
        (TextMeshProUGUI Before, TextMeshProUGUI After) toolTime, toolEnergy;
        Button npcBack, tradeBack, loanSharkAnswer, bankGuideButton;
        TextMeshProUGUI npcHours;
        int npcSelection = -1;

        NpcOption SelectedNpcOption(string key)
        {
            var options = NpcOptions(key);
            return options != null && npcSelection >= 0 && npcSelection < options.Length ? options[npcSelection] : null;
        }

        (TextMeshProUGUI Before, TextMeshProUGUI After) ToolUsageRow(string name, string art, float top)
        {
            var before = Label(name + "Before", toolUsageBox, "", 18, Ink, TextAlignmentOptions.Center, 12, top, 50, 30);
            Label(name + "Arrow", toolUsageBox, "\u2192", 18, Ink, TextAlignmentOptions.Center, 62, top, 24, 30);
            var after = Label(name + "After", toolUsageBox, "", 18, Ink, TextAlignmentOptions.Left, 98, top, 46, 30);
            Icon(name + "Icon", toolUsageBox, art, 144, top + 2, 26, 26);
            return (before, after);
        }

        void BuildNpcChoices(RectTransform card)
        {
            toolUsageBox = Box("ToolUsageBox", card, Card);
            Round(toolUsageBox);
            toolTime = ToolUsageRow("ToolTime", "icon_clock", 7);
            toolEnergy = ToolUsageRow("ToolEnergy", "icon_energy", 37);
            bankGuideButton = Button("BankGuideButton", card, "Bank guide", Vector2.zero, new Vector2(240, 44),
                () => game.OpenGuide("BankGuide"));
            npcChoices = Rect("NpcChoices", card);
            for (int i = 0; i < npcButtons.Length; i++)
            {
                int index = i;
                var button = Button("NpcOptionButton" + i, npcChoices, "", Vector2.zero, new Vector2(300, 60),
                    () => ChangeNpcSelection(index), true);
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.alignment = TextAlignmentOptions.MidlineLeft;
                Stretch(label.rectTransform, 66, 0, 12, 0);
                npcIcons[i] = Icon("OptionIcon", (RectTransform)button.transform, "icon_coin", 14, 10, 40, 40);
                npcButtons[i] = button;
            }
            npcBack = Button("NpcBackButton", card, "Cancel", Vector2.zero, new Vector2(110, 42), () => ChangeNpcSelection(-1));
            tradeBack = Button("TradeBackButton", modalHeader, "‹", Vector2.zero, new Vector2(40, 40), BackFromNpcOptions);
            var backLabel = tradeBack.GetComponentInChildren<TextMeshProUGUI>();
            backLabel.fontSizeMax = 28;
            backLabel.fontStyle = FontStyles.Bold;
            loanSharkAnswer = Button("LoanSharkAnswerButton", card, "Nothing.", Vector2.zero, new Vector2(220, 48), game.AnswerLoanShark, true);
            npcHours = Label("NpcHours", card, "", 14, Muted, TextAlignmentOptions.Midline, 0, 0, 120, 40);
            quantityWell = Box("QuantityWell", quantityRow, Card);
            Round(quantityWell);
            quantityWell.SetAsFirstSibling();
            for (int i = 0; i < 2; i++)
            {
                var row = rows[i];
                var button = (RectTransform)row.Button.transform;
                row.Price = Label("CoinTotal", button, "", 16, Pale, TextAlignmentOptions.Midline, 0, 0, 85, 25);
                row.Price.fontStyle = FontStyles.Bold;
                row.Price.enableAutoSizing = true;
                row.Price.fontSizeMin = 12;
                row.Price.fontSizeMax = 16;
                row.Price.textWrappingMode = TextWrappingModes.NoWrap;
                row.Coin = Icon("Coin", button, "icon_coin", 94, 10, 20, 20);
            }
        }

        void BackFromNpcOptions()
        {
            if (game.ActivePanel == GameSimulation.WorkshopUpgrades && npcSelection < 0) game.NavigateWorkshopUpgrades();
            else ChangeNpcSelection(-1);
        }

        void ChangeNpcSelection(int index)
        {
            var options = NpcOptions(game.ActivePanel);
            if (game.Mode != GameMode.Modal || options == null || index >= options.Length) return;
            if (index >= 0 && options[index] == OpenAccount) { game.OpenSavings(); return; }
            if (index >= 0 && options[index] == SignUp) { game.StartCardApplication(); return; }
            if (index >= 0 && options[index].Action == GameSimulation.WorkshopUpgrades)
            {
                game.NavigateWorkshopUpgrades();
                return;
            }
            npcSelection = index;
            game.ClearNpcFeedback();
            quantity = bankAmount = 1;
            bankAmountInput.SetTextWithoutNotify("1");
            modalPanel.Scroll.StopMovement();
            modalPanel.Content.anchoredPosition = Vector2.zero;
            RefreshModal();
            if (game.InTutorial)
            {
                RefreshInstruction();
                PracticeFocus()?.Select();
            }
        }

        void RefreshNpcChoices(string key, NpcOption selection)
        {
            var options = NpcOptions(key);
            bool workshopUpgrades = key == GameSimulation.WorkshopUpgrades;
            toolUsageBox.gameObject.SetActive(workshopUpgrades && selection != null &&
                game.Sim.ToolUpgradeLevel(selection.Action) < GameSimulation.MaxToolLevel);
            bankGuideButton.gameObject.SetActive(key == "Banker" && selection == null);
            npcChoices.gameObject.SetActive(options != null && selection == null);
            bool twoTrades = selection?.Alternate != null;
            npcBack.gameObject.SetActive(selection != null && !twoTrades);
            tradeBack.gameObject.SetActive(twoTrades || (workshopUpgrades && selection == null));
            npcHours.gameObject.SetActive(options != null && selection == null && key != "Banker" && !workshopUpgrades);
            quantityWell.gameObject.SetActive(selection != null && game.Sim.TradeFor(selection.Action).HasValue);
            loanSharkAnswer.gameObject.SetActive(key == "LoanShark");
            foreach (var row in rows)
            {
                if (row.Price == null) continue;
                row.Price.gameObject.SetActive(false);
                row.Coin.gameObject.SetActive(false);
            }
            if (options == null) return;
            if (selection == null)
            {
                if (key == "Banker")
                {
                    string period = game.MinuteOfDay < 720 ? "morning" : "afternoon";
                    modalBody.text = string.IsNullOrEmpty(game.Message) ? $"Good {period}! How can I help you?" : game.Message;
                }
                if (workshopUpgrades)
                    modalBody.text = game.Sim.WorkshopDiscount
                        ? "You've done right by me, kid. I'll give you my best prices."
                        : "Work hard for me every day, little one, and I'll give you a deal on your upgrades.";
                npcHours.text = GameSimulation.HoursFor(key).HoursText;
                for (int i = 0; i < npcButtons.Length; i++)
                {
                    var button = npcButtons[i];
                    button.gameObject.SetActive(i < options.Length);
                    if (i >= options.Length) continue;
                    var option = options[i];
                    bool maxed = workshopUpgrades && game.Sim.ToolUpgradeLevel(option.Action) >= GameSimulation.MaxToolLevel;
                    string caption = option.Label;
                    string icon = "icon_" + option.Icon;
                    if (option == Withdraw && game.State.dailyEvent == DailyEvent.BankFreeze)
                    {
                        maxed = true;
                        caption = "Withdrawals frozen";
                    }
                    if (option == OpenAccount)
                    {
                        maxed = game.State.savingsOpen;
                        if (maxed) caption = "Savings account open";
                        caption += $"\n<size=82%><color=#FFE49A>{SavingsRate}</color></size>";
                    }
                    if (option == SignUp && game.State.creditCard != CreditCard.None)
                    {
                        maxed = game.State.creditCard == CreditCard.Black;
                        icon = maxed ? "icon_bank_black" : game.State.creditCard == CreditCard.Blue
                            ? "icon_bank_upgrade_blue" : "icon_bank_upgrade_gold";
                        caption = maxed ? "Black card active" : $"Upgrade {game.State.creditCard} card";
                    }
                    button.interactable = !maxed && (!game.InTutorial || option.Alternate == "SellWood" || option.Action == "Cure");
                    button.GetComponentInChildren<TextMeshProUGUI>().text = caption;
                    npcIcons[i].sprite = ProceduralArt.Art(icon);
                }
                return;
            }
            if (BankAction(selection.Action)) RefreshBankDetails(selection.Action);
            else if (workshopUpgrades)
            {
                int level = game.Sim.ToolUpgradeLevel(selection.Action);
                modalBody.text = level == GameSimulation.MaxToolLevel ? "Fully upgraded." : "Per use";
                if (toolUsageBox.gameObject.activeSelf)
                {
                    var (before, after) = game.Sim.ToolPreview(selection.Action);
                    toolTime.Before.text = $"{before.Minutes:0.#}";
                    toolTime.After.text = $"{after.Minutes:0.#}";
                    toolEnergy.Before.text = $"{before.Energy:0.#}";
                    toolEnergy.After.text = $"{after.Energy:0.#}";
                }
                modalStatus.text = level == GameSimulation.MaxToolLevel ? "" :
                    $"Upgrade {level + 1} of {GameSimulation.MaxToolLevel}";
            }
            else if (selection.Action == "Cure" && !game.State.cured)
                modalBody.text = "Mom recovers and takes care of herself.";
            SetNpcConfirmation(0, selection.Action);
            if (twoTrades)
            {
                SetNpcConfirmation(1, selection.Alternate);
                for (int i = 0; i < 2; i++)
                {
                    var row = rows[i];
                    if (row.Description.text.Length > 0)
                        row.Description.text = $"{ActionVerb(row.Action)}: {row.Description.text}";
                }
            }
        }

        string SavingsRate => $"+{game.Config.savingsInterestPercent}% each midnight";

        void RefreshBankDetails(string action)
        {
            var state = game.State;
            modalBody.text = "";
            modalStatus.text = action is "Deposit" or "Withdraw"
                ? $"Savings {state.savings:N0}   \u00b7   {SavingsRate}"
                : $"Available credit {game.Sim.AvailableCredit:N0} / {game.Sim.CreditLimit:N0}";
            if (action == "Repay" && state.loanBalance > 0) modalStatus.text += "\n" + HotoText.LoanRepayment(state);
        }

        void SetNpcConfirmation(int index, string action)
        {
            SetAction(index, action);
            var row = rows[index];
            if (game.Sim.TradeFor(action) is GameSimulation.TradeOffer trade)
                row.Price.text = trade.Total(quantity) == 0 ? "Free" : $"{(trade.IsPurchase ? '−' : '+')}{trade.Total(quantity):N0}";
            else if (GameSimulation.IsToolUpgrade(action) && game.Sim.ToolUpgradeLevel(action) < GameSimulation.MaxToolLevel)
                row.Price.text = $"−{game.Sim.ToolUpgradeCost(action):N0}";
            else if (action == "Cure" && !game.State.cured) row.Price.text = $"−{game.Config.cureCost:N0}";
            else return;
            row.Price.gameObject.SetActive(true);
            row.Coin.gameObject.SetActive(row.Price.text != "Free");
        }

        void LayoutNpcModal(ResponsivePanel panel, float width, float inner)
        {
            float portraitWidth = Mathf.Min(176, inner * .32f);
            float left = 24 + portraitWidth + 16;
            float detail = inner - portraitWidth - 16;
            const float top = 102;
            float portraitHeight = Mathf.Clamp(portraitWidth * 1.42f, 125, 232);
            Place(panel, "InteractionArt", 24, top, portraitWidth, portraitHeight);
            Place(panel, "InteractionArt/Scene", 8, 8, portraitWidth - 16, portraitHeight - 16);
            if (game.ActivePanel == "Banker")
            {
                LayoutTeller(panel, width, top, portraitWidth, left, detail);
                return;
            }
            bool workshopUpgrades = game.ActivePanel == GameSimulation.WorkshopUpgrades;
            float choicesTop = top;
            if (game.ActivePanel == "LoanShark" || workshopUpgrades)
            {
                float textHeight = Mathf.Max(28, modalBody.GetPreferredValues(modalBody.text, detail, Mathf.Infinity).y + 8);
                Place(panel, "ModalBody", left, top + 18, detail, textHeight);
                choicesTop = top + 30 + textHeight;
                if (game.ActivePanel == "LoanShark" && !loanSharkAnswer.gameObject.activeSelf)
                {
                    float portraitBottom = top + portraitHeight;
                    float bottom = Mathf.Max(portraitBottom, choicesTop) + 20;
                    if (payments.gameObject.activeSelf)
                    {
                        bool inline = detail >= 310;
                        float y = inline ? choicesTop : Mathf.Max(choicesTop, portraitBottom);
                        y = Mathf.Max(y + (game.Sim.SharkAtCap ? 48 : 10), portraitBottom + 20 - 106);
                        if (inline)
                        {
                            float textSpace = y - top - (game.Sim.SharkAtCap ? 40 : 0);
                            Place(panel, "ModalBody", left, top, detail, textSpace);
                            modalBody.alignment = TextAlignmentOptions.Midline;
                        }
                        bottom = LayoutPayments(inline ? left : 24, y, inline ? detail : inner);
                    }
                    SizePanel(panel, width, bottom);
                    return;
                }
                if (loanSharkAnswer.gameObject.activeSelf)
                {
                    TopRect((RectTransform)loanSharkAnswer.transform, left, choicesTop, detail, 46);
                    SizePanel(panel, width, top + Mathf.Max(portraitHeight, textHeight + 76) + 20);
                    return;
                }
            }
            int count = NpcOptions(game.ActivePanel).Length;
            float choicesHeight = count * 68 - 8;
            if (workshopUpgrades || game.ActivePanel == "Job")
            {
                portraitHeight = Mathf.Max(portraitHeight, choicesTop - top + choicesHeight);
                Place(panel, "InteractionArt", 24, top, portraitWidth, portraitHeight);
                Place(panel, "InteractionArt/Scene", 8, 8, portraitWidth - 16, portraitHeight - 16);
            }
            TopRect(npcHours.rectTransform, 24, top + portraitHeight + 4, portraitWidth, 28);
            TopRect(npcChoices, left, choicesTop, detail, choicesHeight);
            for (int i = 0; i < count; i++)
                TopRect((RectTransform)npcButtons[i].transform, 0, i * 68, detail, 60);
            float bottomEdge = Mathf.Max(choicesTop + choicesHeight, top + portraitHeight + (npcHours.gameObject.activeSelf ? 32 : 0));
            SizePanel(panel, width, bottomEdge + 30);
            if (workshopUpgrades) LayoutNpcHeaderBack(width);
        }

        void LayoutTeller(ResponsivePanel panel, float width, float top, float portraitWidth, float left, float detail)
        {
            int count = NpcOptions("Banker").Length;
            float textHeight = Mathf.Max(38, modalBody.GetPreferredValues(modalBody.text, detail, Mathf.Infinity).y + 12);
            modalBody.alignment = TextAlignmentOptions.Midline;
            Place(panel, "ModalBody", left, top, detail, textHeight);
            float y = top + textHeight + 8;
            bool split = detail >= 300;
            float height = 0;
            for (int i = 0; i < count; i++)
            {
                bool paired = split && i >= 2;
                float w = paired ? (detail - 8) / 2 : detail;
                float x = paired && i % 2 == 1 ? w + 8 : 0;
                float row = paired ? 2 + (i - 2) / 2 : i;
                var rect = (RectTransform)npcButtons[i].transform;
                TopRect(rect, x, row * 62, w, 54);
                const float iconSize = 40;
                TopRect(npcIcons[i].rectTransform, 12, (54 - iconSize) / 2, iconSize, iconSize);
                Stretch(rect.GetComponentInChildren<TextMeshProUGUI>().rectTransform, iconSize + 20, 0, 8, 0);
                height = row * 62 + 54;
            }
            TopRect(npcChoices, left, y, detail, height);
            float portraitHeight = y - top + height + 58;
            Place(panel, "InteractionArt", 24, top, portraitWidth, portraitHeight);
            Place(panel, "InteractionArt/Scene", 8, 8, portraitWidth - 16, portraitHeight - 16);
            TopRect((RectTransform)bankGuideButton.transform, left, y + height + 12, detail, 46);
            SizePanel(panel, width, y + height + 78);
        }

        void LayoutNpcConfirmation(ResponsivePanel panel, NpcOption selection, float width, float inner)
        {
            bool bank = BankAction(selection.Action);
            float y = 102;
            if (bank) y = PlaceNpcNote(modalStatus, width, inner, y);
            y = PlaceNpcNote(modalBody, width, inner, y);
            if (toolUsageBox.gameObject.activeSelf)
            {
                const float boxWidth = 190, boxHeight = 74;
                TopRect(toolUsageBox, (width - boxWidth) / 2, y, boxWidth, boxHeight);
                y += boxHeight + 12;
            }
            if (quantityRow.gameObject.activeSelf)
            {
                Place(panel, "QuantitySelector", (width - 154) / 2, y, 154, 78);
                var label = Node(panel, "QuantitySelector/QuantityLabel").GetComponent<TextMeshProUGUI>();
                label.alignment = TextAlignmentOptions.Midline;
                TopRect(label.rectTransform, 0, 0, 154, 25);
                Place(panel, "QuantitySelector/DecreaseQuantityButton", 0, 31, 42, 42);
                Place(panel, "QuantitySelector/IncreaseQuantityButton", 112, 31, 42, 42);
                TopRect(quantityWell, 50, 31, 54, 42);
                TopRect(quantityText.rectTransform, 50, 31, 54, 42);
                Node(panel, "QuantitySelector/TransactionHelp").gameObject.SetActive(false);
                y += 90;
            }
            if (bank)
            {
                Place(panel, "BankAmount", (width - 209) / 2, y + 6, 209, 34);
                y += 50;
            }
            const float gap = 12;
            float buttonWidth = Mathf.Min(160, (inner - gap) / 2);
            float left = (width - 2 * buttonWidth - gap) / 2;
            float buttonHeight = rows[0].Price.gameObject.activeSelf ? 62 : 44;
            float buttonsBottom = y + buttonHeight;
            LayoutNpcAction(rows[0], left, y, buttonWidth, buttonHeight);
            if (selection.Alternate != null)
                LayoutNpcAction(rows[1], left + buttonWidth + gap, y, buttonWidth, buttonHeight);
            else
                TopRect((RectTransform)npcBack.transform, left + buttonWidth + gap, y, buttonWidth, buttonHeight);

            y = buttonsBottom + 8;
            if (!bank) y = PlaceNpcNote(modalStatus, width, inner, y);
            int actionCount = selection.Alternate != null ? 2 : 1;
            for (int i = 0; i < actionCount; i++)
            {
                var detail = rows[i].Description;
                detail.gameObject.SetActive(detail.text.Length > 0);
                if (!detail.gameObject.activeSelf) continue;
                float textWidth = Mathf.Min(380, inner);
                float height = Mathf.Max(22, detail.GetPreferredValues(detail.text, textWidth, Mathf.Infinity).y + 5);
                detail.alignment = TextAlignmentOptions.Midline;
                TopRect(detail.rectTransform, (width - textWidth) / 2 - rows[i].Root.anchoredPosition.x,
                    y - buttonsBottom + buttonHeight, textWidth, height);
                y += height + 4;
            }
            y = PlaceNpcNote(modalMessage, width, inner, y);
            SizePanel(panel, width, y + 21);
            if (tradeBack.gameObject.activeSelf) LayoutNpcHeaderBack(width);
        }

        void LayoutNpcHeaderBack(float width)
        {
            TopRect((RectTransform)tradeBack.transform, 20, 20, 40, 40);
            TopRect(modalTitle.rectTransform, 72, 20, width - 152, 40);
        }

        void LayoutNpcAction(ActionRow row, float left, float top, float width, float height)
        {
            TopRect(row.Root, left, top, width, height);
            row.Root.GetComponent<Image>().enabled = false;
            row.Title.gameObject.SetActive(false);
            var button = (RectTransform)row.Button.transform;
            TopRect(button, 0, 0, width, height);
            if (!row.Price.gameObject.activeSelf) return;
            var label = row.Button.GetComponentInChildren<TextMeshProUGUI>();
            TopRect(label.rectTransform, 6, 4, width - 12, 27);
            float priceWidth = Mathf.Clamp(Mathf.Ceil(row.Price.GetPreferredValues(row.Price.text).x), 20, width - 32);
            float priceLeft = (width - priceWidth - (row.Coin.gameObject.activeSelf ? 24 : 0)) / 2;
            TopRect(row.Price.rectTransform, priceLeft, 30, priceWidth, 24);
            TopRect(row.Coin.rectTransform, priceLeft + priceWidth + 4, 32, 20, 20);
        }

        float PlaceNpcNote(TextMeshProUGUI note, float width, float inner, float top)
        {
            if (note.text.Length == 0) return top;
            float textWidth = Mathf.Min(384, inner);
            float height = Mathf.Max(23, note.GetPreferredValues(note.text, textWidth, Mathf.Infinity).y + 6);
            TopRect(note.rectTransform, (width - textWidth) / 2, top, textWidth, height);
            return top + height + 6;
        }
    }
}
