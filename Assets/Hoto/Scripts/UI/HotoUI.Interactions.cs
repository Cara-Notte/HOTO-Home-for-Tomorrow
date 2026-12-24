using TMPro;
using UnityEngine;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        RectTransform interactionArt, itemDisplay, chestActions, mealEffects, recipe, cookEffects, repairCost;
        UnityEngine.UI.Image interactionPicture, eventPicture;
        UnityEngine.UI.Button depositItem, withdrawItem, cancelConfirmation;
        UnityEngine.UI.GridLayoutGroup itemGrid;
        RectTransform bankAmountRow;
        TMP_InputField bankAmountInput;
        int bankAmount = 1;
        InventoryItem? chestSelection;
        const int ChestSlots = 20;
        readonly ItemSlot[] itemSlots = new ItemSlot[ChestSlots];
        static readonly string[] ItemIcons = { "icon_wood", "icon_fish", "icon_food", "icon_medicine" };
        static readonly Color SlotRim = new Color32(132, 116, 79, 255);
        static readonly Color SlotLight = new Color32(247, 237, 207, 255);
        static readonly Color SlotWell = new Color32(194, 181, 145, 255);
        static readonly Color SlotSelected = new Color32(209, 205, 155, 255);
        RectTransform promptTime, promptEnergy;
        TextMeshProUGUI promptTimeValue, promptTimeUnit, promptEnergyValue, mealHungerValue, cookTimeValue, cookEnergyValue, repairCostValue;
        TextMeshProUGUI previewLabel;

        sealed class ItemSlot
        {
            public UnityEngine.UI.Image Rim, Well, Icon;
            public UnityEngine.UI.Button Button;
            public TextMeshProUGUI Count;
            public InventoryItem Item;
        }

        void BuildInteractionDetails(RectTransform card)
        {
            interactionArt = Box("InteractionArt", card, Card); Round(interactionArt);
            interactionPicture = Picture("Scene", interactionArt, "stove", 12, 12, 160, 120);
            eventPicture = RoundedPicture("EventFrame", interactionArt, "event_downpour", 6, 6, 360, 120, 6);
            previewLabel = Label("PreviewLabel", interactionArt, "Preview:", 15, Ink, TextAlignmentOptions.MidlineLeft, 10, 6, 96, 20);
            itemDisplay = Box("InventoryGrid", card, Card);
            itemGrid = itemDisplay.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            itemGrid.padding = new RectOffset(6, 6, 6, 6);
            itemGrid.spacing = Vector2.one * 3;
            itemGrid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            for (int i = 0; i < itemSlots.Length; i++)
            {
                var tile = Box("InventorySlot" + i, itemDisplay, SlotLight);
                var rim = Box("InsetRim", tile, SlotRim); Stretch(rim, 0, 2, 2, 0);
                var well = Box("InsetWell", tile, SlotWell); Stretch(well, 2, 2, 2, 2);
                var icon = Icon("ItemIcon", well, ItemIcons[0], 0, 0, 32, 32);
                Stretch(icon.rectTransform, 6, 9, 6, 5);
                var count = Label("Count", well, "", 15, Ink, TextAlignmentOptions.BottomRight, 0, 0, 30, 18);
                Stretch(count.rectTransform, 2, 1, 3, 0);
                count.enableAutoSizing = true; count.fontSizeMin = 10; count.fontSizeMax = 15;
                count.textWrappingMode = TextWrappingModes.NoWrap;
                var slot = new ItemSlot { Rim = tile.GetComponent<UnityEngine.UI.Image>(),
                    Well = well.GetComponent<UnityEngine.UI.Image>(), Icon = icon, Count = count };
                slot.Button = tile.gameObject.AddComponent<HotoButton>();
                slot.Button.targetGraphic = slot.Well;
                var colors = slot.Button.colors;
                colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1);
                colors.pressedColor = new Color(.82f, .85f, .73f, 1);
                colors.disabledColor = Color.white;
                slot.Button.colors = colors;
                slot.Button.onClick.AddListener(() => SelectInventoryItem(slot.Item));
                itemSlots[i] = slot;
            }
            chestActions = Rect("ChestActions", card);
            depositItem = Button("DepositItemButton", chestActions, "Deposit", Vector2.zero, new Vector2(120, 42), () => TransferChestItem(true));
            withdrawItem = Button("WithdrawItemButton", chestActions, "Withdraw", Vector2.zero, new Vector2(120, 42), () => TransferChestItem(false));
            cancelConfirmation = Button("CancelConfirmationButton", card, "Cancel", Vector2.zero, new Vector2(120, 42), () => game.CloseModal());
            mealEffects = Rect("MealEffects", card);
            var meal = BuildEffect("Meal", mealEffects, "icon_food", out var cost);
            var hunger = BuildEffect("Hunger", mealEffects, "icon_hunger", out mealHungerValue);
            cost.text = "−1";
            TopRect(meal, 0, 0, 70, 40);
            TopRect(hunger, 84, 0, 70, 40);
            recipe = Rect("CookingRecipe", card);
            string[] ingredients = { "icon_fish", "icon_wood", "icon_food" };
            for (int i = 0; i < ingredients.Length; i++) Icon("Ingredient" + i, recipe, ingredients[i], i * 80, 0, 48, 48);
            Label("Plus", recipe, "+", 22, Gold, TextAlignmentOptions.Midline, 48, 0, 32, 48);
            Label("Makes", recipe, "=", 22, Gold, TextAlignmentOptions.Midline, 128, 0, 32, 48);
        }

        RectTransform BuildEffect(string name, RectTransform parent, string icon, out TextMeshProUGUI value)
        {
            var effect = Rect(name + "Effect", parent);
            value = Label("Value", effect, "", 18, Ink, TextAlignmentOptions.MidlineRight, 0, 0, 41, 40);
            Icon("Icon", effect, icon, 44, 7, 26, 26);
            return effect;
        }

        RectTransform BuildClockEffect(RectTransform parent, out TextMeshProUGUI value, out TextMeshProUGUI unit)
        {
            var effect = BuildEffect("Time", parent, "icon_clock_plate", out value);
            TopRect(value.rectTransform, 0, 0, 34, 40);
            value.enableAutoSizing = true; value.fontSizeMin = 13; value.fontSizeMax = 18;
            value.textWrappingMode = TextWrappingModes.NoWrap;
            TopRect((RectTransform)effect.Find("Icon"), 36, 4, 60, 32);
            unit = Label("TimeUnit", effect, "M", 17, new Color32(77, 61, 48, 255), TextAlignmentOptions.Midline, 69, 4, 24, 32);
            unit.fontStyle = FontStyles.Bold;
            return effect;
        }

        void BuildActionCosts()
        {
            cookEffects = Rect("CookingCosts", rows[0].Root);
            var time = BuildClockEffect(cookEffects, out cookTimeValue, out _);
            var energy = BuildEffect("Energy", cookEffects, "icon_energy", out cookEnergyValue);
            TopRect(time, 0, 0, 100, 40);
            TopRect(energy, 100, 0, 70, 40);

            var repair = rows[0].Button.GetComponent<RectTransform>();
            repairCost = BuildEffect("RepairCost", repair, "icon_coin", out repairCostValue);
            repairCostValue.color = Pale;
            repairCostValue.enableAutoSizing = true;
            repairCostValue.fontSizeMin = 11;
            repairCostValue.fontSizeMax = 18;
            repairCostValue.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void BuildPromptEffects()
        {
            promptTime = BuildClockEffect(promptCard, out promptTimeValue, out promptTimeUnit);
            promptEnergy = BuildEffect("Energy", promptCard, "icon_energy", out promptEnergyValue);
            promptEnergyValue.enableAutoSizing = true;
            promptEnergyValue.fontSizeMin = 14;
            promptEnergyValue.fontSizeMax = 18;
        }

        void RefreshPrompt(string kind)
        {
            bool timed = kind == "Fish" || (kind == "Wood" && !game.InTutorial && !game.Sim.ChoppingBanned) ||
                (kind == "Rest" && !game.State.benchRestUsed);
            bool energy = timed || kind == "Sleep";
            promptTime.gameObject.SetActive(timed);
            promptEnergy.gameObject.SetActive(energy);
            promptText.text = game.World.Prompt.Replace(HotoWorldText.InteractPrefix, "");
            if (!energy)
            {
                Stretch(promptText.rectTransform, PromptInset, 0, 10, 0);
                return;
            }
            bool rest = kind == "Rest";
            var usage = game.Sim.ActionUsage(kind);
            promptText.text += ":";
            promptTimeValue.text = $"−{(rest ? usage.Minutes / 60 : usage.Minutes):0.#}";
            promptTimeUnit.text = rest ? "H" : "M";
            promptEnergyValue.text = kind == "Sleep" ? $"+{game.Sim.SleepEnergy:0.#}" : rest ? $"+{game.Sim.RestEnergy:0.#}" :
                $"−{usage.Energy:0.#}";
            float left = (PromptInset + promptCard.rect.width - 10 - (timed ? 223 : 133)) * .5f;
            TopRect(promptText.rectTransform, left, 0, 63, 46);
            TopRect(promptTime, left + 54, 3, 100, 40);
            TopRect(promptEnergy, left + (timed ? 150 : 60), 3, 71, 40);
        }

        void SelectInventoryItem(InventoryItem item)
        {
            if (game.ActivePanel == "Inventory")
            {
                if (item == InventoryItem.Meal) game.OpenMealConfirmation();
            }
            else if (game.ActivePanel == "Chest")
            {
                chestSelection = item;
                quantity = 1;
                RefreshModal();
            }
        }

        void TransferChestItem(bool deposit)
        {
            if (chestSelection is InventoryItem item) game.TransferChestItem(item, deposit, quantity);
        }

        void RefreshInventory(bool chest)
        {
            var state = game.State;
            int slots = chest ? ChestSlots : GameState.BagSlots;
            for (int i = 0; i < itemSlots.Length; i++) itemSlots[i].Rim.gameObject.SetActive(i < slots);
            int index = 0;
            for (int i = 0; i < ItemIcons.Length; i++)
            {
                var item = (InventoryItem)i;
                int amount = state.ItemCount(item, chest);
                if (chest) SetItemSlot(index++, item, amount, true);
                else
                {
                    while (amount > 0 && index < slots)
                    {
                        int stack = Mathf.Min(amount, GameState.ItemsPerSlot);
                        SetItemSlot(index++, item, stack, false);
                        amount -= stack;
                    }
                }
            }
            while (index < slots) SetItemSlot(index++, null, 0, false);
        }

        void SetItemSlot(int index, InventoryItem? item, int amount, bool chest)
        {
            var slot = itemSlots[index];
            bool occupied = item.HasValue;
            bool selectable = occupied && (chest || (item == InventoryItem.Meal && !game.InTutorial));
            bool selected = chest && item == chestSelection;
            slot.Icon.enabled = slot.Count.enabled = occupied;
            if (occupied)
            {
                slot.Item = item.Value;
                slot.Icon.sprite = ProceduralArt.Art(ItemIcons[(int)slot.Item]);
                slot.Count.text = amount.ToString();
            }
            slot.Well.color = selected ? SlotSelected : SlotWell;
            slot.Rim.raycastTarget = slot.Button.interactable = selectable;
        }

        void RefreshInteractionDetails(string key, bool showNpcPortrait)
        {
            bool chest = key == "Chest";
            recipe.gameObject.SetActive(key == "Cook");
            itemDisplay.gameObject.SetActive(chest || key == "Inventory");
            if (itemDisplay.gameObject.activeSelf) RefreshInventory(chest);
            chestActions.gameObject.SetActive(chest && chestSelection.HasValue);
            if (chestActions.gameObject.activeSelf && chestSelection is InventoryItem item)
            {
                depositItem.interactable = quantity <= game.State.TransferLimit(item, true);
                withdrawItem.interactable = quantity <= game.State.TransferLimit(item, false);
            }
            cancelConfirmation.gameObject.SetActive(key is "Sleep" or "Eat");
            mealEffects.gameObject.SetActive(key == "Eat");
            mealHungerValue.text = $"+{game.Config.mealHungerRestore:0.#}";
            cookEffects.gameObject.SetActive(key == "Cook");
            if (key == "Cook")
            {
                var (minutes, energy) = game.Sim.ActionUsage(key);
                cookTimeValue.text = $"−{minutes:0.#}";
                cookEnergyValue.text = $"−{energy:0.#}";
            }
            repairCost.gameObject.SetActive(key == "House" && game.State.houseLevel < 2);
            previewLabel.gameObject.SetActive(key == "House");
            if (repairCost.gameObject.activeSelf) repairCostValue.text = game.Sim.UpgradeCost.ToString("N0");
            string art = key == "Clinic" ? "npc_healer" : key == "Merchant" ? "npc_merchant" : (key is "Job" or GameSimulation.WorkshopUpgrades) ? "npc_carpenter" : key == "Banker" ? "npc_banker" :
                key == "LoanShark" ? "npc_loan_shark" : key == "House" ? "house" + Mathf.Min(2, game.State.houseLevel + 1) :
                key == GameSimulation.EventPanel ? game.Sim.EventInfo.Art : "";
            bool showArt = art.Length > 0 && (showNpcPortrait || !art.StartsWith("npc_"));
            interactionArt.gameObject.SetActive(showArt);
            bool isEvent = key == GameSimulation.EventPanel;
            eventPicture.transform.parent.gameObject.SetActive(isEvent);
            interactionPicture.gameObject.SetActive(!isEvent);
            if (showArt)
            {
                if (art.StartsWith("npc_")) art += "_talk_" + (Mathf.FloorToInt(Time.unscaledTime / .14f) % (key is "Banker" or "LoanShark" ? 6 : 8)).ToString("00");
                (isEvent ? eventPicture : interactionPicture).sprite = ProceduralArt.Art(art);
            }
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                bool care = key == "Mom" && !game.State.cured;
                if (row.CareIcon != null) row.CareIcon.enabled = care;
                row.Title.gameObject.SetActive(!care && key is not ("Cook" or "House"));
                row.Description.gameObject.SetActive(!care && key != "House");
            }
            modalPanel.Card.GetComponent<UnityEngine.UI.Image>().color = Color.white;
        }

        RectTransform payments, recoveryWarning, sharkWarning;

        RectTransform BuildRecoveryWarning(RectTransform parent, int size)
        {
            var badge = Box("RecoveryWarning", parent, new Color32(141, 54, 40, 255));
            Round(badge);
            Icon("Energy", badge, "icon_energy", 5, 2, size + 8, size + 8);
            var label = Label("Penalty", badge, "Recovery -50%", size, Color.white, TextAlignmentOptions.Midline, 0, 0, 110, 22);
            Stretch(label.rectTransform, size + 12, 0, 5, 0);
            return badge;
        }

        TextMeshProUGUI paymentSummary;
        UnityEngine.UI.Button installment, payoff;

        void BuildPayments(RectTransform card)
        {
            payments = Rect("HouseholdPayments", card);
            sharkWarning = BuildRecoveryWarning(payments, 16);
            paymentSummary = Label("Balance", payments, "", 17, Ink, TextAlignmentOptions.Midline, 0, 0, 300, 36);
            installment = Button("InstallmentButton", payments, "", Vector2.zero, new Vector2(130, 44), () => Pay(true));
            payoff = Button("PayoffButton", payments, "", Vector2.zero, new Vector2(130, 44), () => Pay(false), true);
        }

        int Balance => game.ActivePanel == "House" ? game.State.mortgageBalance : game.State.sharkBalance;
        int PaymentAmount(bool partial) => partial ? game.Sim.Installment(game.ActivePanel == "LoanShark") : Balance;
        void Pay(bool partial) => game.Perform(game.ActivePanel == "House" ? "PayMortgage" : "PayShark", PaymentAmount(partial));

        void RefreshPayments(string key)
        {
            bool shark = key == "LoanShark" && game.State.difficulty == Difficulty.Hard;
            bool house = key == "House" && game.State.difficulty != Difficulty.Easy;
            payments.gameObject.SetActive((house || shark) && Balance > 0);
            if (shark)
            {
                loanSharkAnswer.gameObject.SetActive(false);
                modalBody.text = Balance == 0 ? "We're square, kid. Keep it that way." :
                    game.Sim.SharkAtCap ? $"You owe me {Balance:N0}, kiddo. Pay it all at once or things get dicey." :
                    $"Every day you stall, kiddo, your tab grows {game.Config.sharkInterestPercent}%. Pay up!";
            }
            if (house && Balance == 0) modalStatus.text = "Mortgage paid in full. The house is yours.";
            if (!payments.gameObject.activeSelf) return;
            bool capped = shark && game.Sim.SharkAtCap;
            sharkWarning.gameObject.SetActive(capped);
            paymentSummary.text = shark ? $"Owed   {Balance:N0}" : $"Mortgage   {Balance:N0}     ·     Wallet   {game.State.money:N0}";
            int part = PaymentAmount(true), full = PaymentAmount(false);
            installment.gameObject.SetActive(part > 0 && part < full);
            bool canPay = !game.InTutorial || game.Lesson is TutorialStep.Collector or TutorialStep.Mortgage;
            installment.interactable = canPay && game.State.money >= part;
            installment.GetComponentInChildren<TextMeshProUGUI>().text = $"Pay {part}";
            payoff.GetComponentInChildren<TextMeshProUGUI>().text = capped ? "Pay in full" : full == Balance ? $"Pay off ({full})" : $"Pay {full}";
            payoff.interactable = canPay && game.State.money >= full;
        }

        float LayoutPayments(float x, float y, float width)
        {
            if (!payments.gameObject.activeSelf) return y;
            bool shark = game.ActivePanel == "LoanShark";
            float summaryHeight = shark ? 62 : Mathf.Max(36, paymentSummary.GetPreferredValues(paymentSummary.text, width, Mathf.Infinity).y + 12);
            float h = shark ? 0 : summaryHeight;
            TopRect(payments, x, y, width, summaryHeight + 44);
            TopRect(sharkWarning, (width - 166) / 2, -40, 166, 29);
            TopRect(paymentSummary.rectTransform, 0, shark ? 44 : 0, width, summaryHeight);
            float w = installment.gameObject.activeSelf ? (width - 10) / 2 : width;
            TopRect((RectTransform)installment.transform, 0, h, w, 44);
            TopRect((RectTransform)payoff.transform, width - w, h, w, 44);
            return y + summaryHeight + (shark ? 44 : 52);
        }

        void BuildBankAmount(RectTransform card)
        {
            bankAmountRow = Rect("BankAmount", card);
            TopRect(bankAmountRow, 24, 0, 209, 34);
            Label("BankAmountLabel", bankAmountRow, "Amount in coins", 16, Ink, TextAlignmentOptions.MidlineLeft, 0, 0, 118, 34);
            var field = Box("BankAmountInput", bankAmountRow, Pale, true);
            TopRect(field, 132, 2, 77, 30);
            Round(field);
            var outline = field.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(1, -1);

            var viewport = Rect("TextViewport", field);
            Stretch(viewport, 8, 2, 8, 2);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var text = Label("AmountValue", viewport, "", 17, Ink, TextAlignmentOptions.Midline, 0, 0, 80, 34);
            Stretch(text.rectTransform);
            text.enableAutoSizing = true;
            text.fontSizeMin = 12;
            text.fontSizeMax = 17;
            text.textWrappingMode = TextWrappingModes.NoWrap;

            bankAmountInput = field.gameObject.AddComponent<TMP_InputField>();
            bankAmountInput.targetGraphic = field.GetComponent<UnityEngine.UI.Image>();
            bankAmountInput.textViewport = viewport;
            bankAmountInput.textComponent = text;
            bankAmountInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            bankAmountInput.characterLimit = 10;
            bankAmountInput.onValidateInput = (_, _, character) => character >= '0' && character <= '9' ? character : '\0';
            bankAmountInput.SetTextWithoutNotify("1");
            bankAmountInput.onValueChanged.AddListener(value =>
            {
                bankAmount = int.TryParse(value, out int parsed) ? parsed : 0;
                if (game.ActivePanel == "Banker") RefreshModal();
            });
        }

        static bool BankAction(string id) => id == "Deposit" || id == "Withdraw" || id == "Borrow" || id == "Repay";

        string ActionVerb(string id)
        {
            switch (id)
            {
                case "Feed": return "Feed Mom";
                case "Medicine": return "Medicate Mom";
                case "BuyWood": case "BuyFish": case "BuyMeal": case "BuyMedicine": return "Buy";
                case "SellWood": case "SellFish": case "SellMeal": return "Sell";
                case "Eat": return "Eat";
                case "Cook": return "Cook";
                case "Cure": return "Treat Mom";
                case "Upgrade": return game.State.houseLevel >= 2 ? "Fully repaired" : "Repair";
                case GameSimulation.UpgradeStove: case GameSimulation.UpgradeFishingRod: case GameSimulation.UpgradeAxe: return "Upgrade";
                case "Job": return "Start shift";
                case "Sleep": return "Sleep";
                case "Deposit": return "Deposit";
                case "Withdraw": return "Withdraw";
                case "Borrow": return "Borrow";
                case "Repay": return "Repay";
                default: return HotoText.ActionName(id);
            }
        }

        string ActionDetail(string id)
        {
            var c = game.Config;
            if (game.Sim.TradeFor(id).HasValue) return "";
            switch (id)
            {
                case "Deposit": case "Withdraw": case "Repay":
                case "Cook": case "Upgrade": case "Cure": return "";
                case GameSimulation.UpgradeStove: case GameSimulation.UpgradeFishingRod: case GameSimulation.UpgradeAxe: return "";
                case "Job": return $"{c.jobMinutes:0} min · {c.jobEnergy:0} energy · +{c.jobPay} coins · {game.Sim.ShiftsLeft} left today";
                default: return game.Describe(id, Quantity(id));
            }
        }
    }
}
