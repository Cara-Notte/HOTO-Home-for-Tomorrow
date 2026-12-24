#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Hoto
{
    /// <summary>
    /// Opt-in release-player acceptance tests. Inactive unless launched with -hoto-self-test.
    /// Keyboard events use the real Input System; mouse UI callbacks are invoked on the real Buttons.
    /// Fixtures teleport, seed money and set needs deliberately: this is not a natural pacing playthrough.
    /// </summary>
    public sealed partial class HotoRuntimeVerification : MonoBehaviour
    {
        static bool launched;
        readonly List<string> report = new List<string>();
        readonly List<string> failures = new List<string>();
        GameController game;
        Keyboard keyboard;
        string reportFolder;
        float started;
        bool finishing;
        int checks;
        string exitFrom;
        bool quitButtonInvoked;

#if !UNITY_WEBGL || UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
#endif
        static void LaunchWhenRequested()
        {
            string[] args = Environment.GetCommandLineArgs();
            bool requested = false;
            foreach (string arg in args) if (arg == "-hoto-self-test") requested = true;
            if (!requested || launched) return;
            launched = true;
            SaveStore.DirectoryOverride = Path.Combine(Application.temporaryCachePath, "HotoSelfTest_" + Guid.NewGuid().ToString("N"));
            new GameObject("HOTO Runtime Verification").AddComponent<HotoRuntimeVerification>();
        }

        void Start()
        {
            started = Time.realtimeSinceStartup;
            string[] args = Environment.GetCommandLineArgs();
            reportFolder = Path.Combine(Application.temporaryCachePath, "HotoVerification");
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-hoto-report-dir") reportFolder = args[i + 1];
                if (args[i] == "-hoto-exit-from") exitFrom = args[i + 1];
            }
            Directory.CreateDirectory(reportFolder);
            report.Add("HOTO WINDOWS PLAYER RUNTIME ACCEPTANCE");
            report.Add("UTC: " + DateTime.UtcNow.ToString("O"));
            report.Add("Unity " + Application.unityVersion + " | " + Application.platform + " | " + SystemInfo.graphicsDeviceName);
            report.Add("Opt-in automated fixture test. Input System keyboard events and actual uGUI button callbacks.");
            report.Add("Uses isolated saves, teleport setup, seeded money and forced needs for edge cases.");
            report.Add("Does not verify physical mouse aiming, a human playthrough or normal-speed 15-30-minute pacing.");
            report.Add("Isolated save folder: " + SaveStore.DirectoryOverride);
            Application.logMessageReceived += OnLog;
            StartCoroutine(Guarded(Run()));
        }

        void Update()
        {
            if (!finishing && Time.realtimeSinceStartup - started > 240)
            {
                failures.Add("Watchdog: acceptance run exceeded 240 seconds.");
                Finish();
            }
        }

        IEnumerator Guarded(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            while (stack.Count > 0 && !finishing)
            {
                object current = null;
                bool advanced = false;
                Exception error = null;
                try { advanced = stack.Peek().MoveNext(); if (advanced) current = stack.Peek().Current; }
                catch (Exception e) { error = e; }
                if (error != null)
                {
                    failures.Add("Exception: " + error);
                    break;
                }
                if (!advanced) { stack.Pop(); continue; }
                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }
            Finish();
        }

        void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                failures.Add("Unity " + type + ": " + message + "\n" + trace);
        }

        void Assert(bool condition, string description)
        {
            checks++;
            if (!condition) throw new InvalidOperationException("FAIL: " + description);
            report.Add("PASS " + description);
        }

        void Observe(bool condition, string description)
        {
            checks++;
            if (condition) report.Add("PASS " + description);
            else failures.Add(description);
        }

        IEnumerator ShopsAndHome()
        {
            // Keep this hidden fixture player's synthetic input independent of desktop focus.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (var device in new List<InputDevice>(InputSystem.devices))
                if (device != keyboard && (device is Keyboard || device is Mouse || device is Gamepad)) InputSystem.DisableDevice(device);
            if (!keyboard.enabled) InputSystem.EnableDevice(keyboard);
            keyboard.MakeCurrent();
            yield return BeginCampaign("Boy");
            Assert(game.Config.medicinePrice == 25, "Runtime configuration prices medicine at 25 coins.");
            foreach (int day in new[] { 0, 1440 })
            foreach (string kind in new[] { "Merchant", "Clinic", "Job" })
            {
                var hours = GameSimulation.HoursFor(kind);
                foreach (float minute in new[] { hours.Opens - .01f, hours.Opens, hours.Closes - .01f, hours.Closes, 1439.99f, 0 })
                {
                    game.State.totalMinutes = day + minute;
                    game.Interact(kind);
                    bool open = hours.Contains(minute);
                    Assert((game.Mode == GameMode.Modal) == open, kind + " interaction respects boundary " + (day + minute));
                    if (open) game.CloseModal();
                    else Assert(game.Message.Contains(GameSimulation.ClockLabel(hours.Opens)), kind + " explains when it reopens.");
                    game.World.ApplyState();
                    Assert(FindTransform(kind + " Opening Hours").GetComponent<TextMesh>().text ==
                        (open ? hours.OpenNotice : hours.ClosedNotice), kind + " counter displays opening status.");
                }
            }
            foreach (string kind in new[] { "Merchant", "Clinic", "Job" })
                yield return CheckShopFade(kind, FindTransform(kind + " Villager").GetComponent<SpriteRenderer>());

            game.State.totalMinutes = 360; game.State.money = 1000;
            yield return OpenAt("Merchant");
            foreach (var button in game.UI.GetComponentsInChildren<Button>(true))
                if (button.name == "ConfirmActionButton3") Assert(!button.gameObject.activeInHierarchy, "Market has only resource sales and meals.");
            int money = game.State.money, medicine = game.State.medicine;
            game.Perform("BuyMedicine");
            Assert(game.Mode == GameMode.Modal && game.State.money == money && game.State.medicine == medicine, "Market rejects direct medicine purchase callbacks.");
            Click("CloseModalButton");
            game.State.totalMinutes = GameSimulation.HoursFor("Clinic").Opens;
            yield return OpenAt("Clinic");
            SelectNpcOption(1);
            Assert(FindButton("IncreaseQuantityButton", true).gameObject.activeInHierarchy, "Clinic exposes medicine quantity controls.");
            while (FindText("QuantityValue").text != "1") Click("DecreaseQuantityButton");
            Click("IncreaseQuantityButton"); Click("IncreaseQuantityButton");
            yield return Confirm(0, true);
            Assert(game.State.money == money - 75 && game.State.medicine == medicine + 3, "Clinic bulk medicine costs exactly 75 coins for three, once despite repeated clicks.");
            Assert(game.State.moneySpent == 75, "Medicine spending records the full 25-coin unit price.");
            Click("DecreaseQuantityButton"); Click("DecreaseQuantityButton");
            Click("CloseModalButton");

            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768), new Vector2Int(480, 800), new Vector2Int(640, 480) })
            {
                yield return Resolution(size);
                game.State.totalMinutes = GameSimulation.HoursFor("Clinic").Opens;
                yield return OpenAt("Clinic");
                CheckLayout("InteractionModal", "clinic medicine " + size);
                yield return Capture("clinic_medicine_" + size.x + "x" + size.y);
                Click("CloseModalButton");
                yield return OpenAt("Merchant");
                CheckLayout("InteractionModal", "market supplies " + size);
                yield return Capture("market_supplies_" + size.x + "x" + size.y);
                Click("CloseModalButton");
                game.SetLocation("Interior", 0, -1.65f);
                yield return Capture("home_layout_" + size.x + "x" + size.y);
                yield return PositionAt("Mom");
                yield return Capture("mom_scale_" + size.x + "x" + size.y);
                yield return OpenAt("Sleep");
                Assert(game.ActivePanel == "Sleep", "Moved bed remains reachable at " + size);
                var cotArt = FindTransform("Child's Handmade Cot").GetComponent<SpriteRenderer>();
                foreach (var edge in cotArt.GetComponentsInChildren<SpriteRenderer>())
                    if (edge.name.StartsWith("Object Highlight Edge"))
                        Assert(edge.enabled && edge.flipX, "Sleep interaction outline follows the mirrored cot at " + size);
                yield return Capture("bed_sleep_" + size.x + "x" + size.y);
                Click("CloseModalButton");
            }
            yield return Resolution(new Vector2Int(1280, 720));
            var bed = FindTransform("Child's Handmade Cot").GetComponent<SpriteRenderer>();
            var frame = FindTransform("Handmade Bed Frame").GetComponent<SpriteRenderer>();
            var face = FindTransform("Mom Head").GetComponent<SpriteRenderer>();
            Assert(bed.flipX && bed.transform.position.x > 5 && bed.bounds.max.x < 7, "Larger player bed fits the right corner with its foot pointing toward the door.");
            Assert(bed.bounds.size.x >= 2.49f && frame.bounds.size.x > 3.8f && face.bounds.size.x > 1.5f, "Both beds and Mom's head have the larger world dimensions.");
            Vector3 headPosition = face.transform.localPosition;
            yield return new WaitForSecondsRealtime(.3f);
            Assert(Mathf.Abs(face.transform.localPosition.x - headPosition.x) < .001f && Mathf.Abs(face.transform.localPosition.y - headPosition.y) < .02f, "Breathing animation retains Mom's enlarged head placement.");
            game.State.totalMinutes = 20 * 60;
            game.SetLocation("Interior", 0, -2.4f);
            yield return Hold(.8f, Key.D);
            Assert(game.World.PlayerTransform.position.x > 2.8f, "Door-to-bed lower walking lane stays clear.");
            yield return OpenAt("Sleep");
            game.Sim.DrawDailyEvent = () => DailyEvent.Downpour;
            yield return Confirm(0);
            CheckWakePopup();
            Assert(game.State.Day >= 2 && game.State.totalMinutes % 1440 < 362 && game.State.energy == game.Config.maxStat, "Moved player bed still sleeps until 06:00.");
            game.State.totalMinutes = 18 * 60; game.State.jobDay = 0;
            game.Interact("Job");
            yield return ConfirmNpc(0);
            Assert(game.Mode == GameMode.Playing && game.ActivePanel == "" && !game.Sim.ShopOpen("Job"), "A shift finishing at 20:00 closes the workshop panel.");
            game.State.totalMinutes = 20 * 60;
            game.SetLocation("Exterior", 19, -.8f);
            game.PauseGame(); game.World.ApplyState(); game.UI.Refresh();
            game.ResumeGame();
            yield return Capture("town_closed_1900");
            game.State.totalMinutes = 9 * 60;
            game.World.ApplyState(); game.UI.Refresh();
            yield return Capture("town_open_0900");
            report.Add("Focused shop-hours, clinic medicine and bedroom verification completed using isolated fixture saves.");
        }

        IEnumerator CheckShopFade(string kind, SpriteRenderer resident)
        {
            var hours = GameSimulation.HoursFor(kind);
            game.State.totalMinutes = hours.Opens - 10;
            yield return new WaitForSecondsRealtime(.55f);
            Assert(!resident.enabled && resident.color.a == 0, kind + " is hidden before opening.");
            game.State.totalMinutes = hours.Opens;
            yield return new WaitForSecondsRealtime(.17f);
            Assert(resident.enabled && resident.color.a > 0 && resident.color.a < 1, kind + " fades in through partial alpha.");
            yield return new WaitForSecondsRealtime(.35f);
            Assert(resident.enabled && resident.color.a == 1, kind + " reaches full opacity.");
            game.State.totalMinutes = hours.Closes;
            yield return new WaitForSecondsRealtime(.17f);
            Assert(resident.enabled && resident.color.a > 0 && resident.color.a < 1, kind + " fades out through partial alpha.");
            yield return new WaitForSecondsRealtime(.35f);
            Assert(!resident.enabled && resident.color.a == 0, kind + " is hidden after closing.");
        }

        IEnumerator CheckFrozenExplorationAndTrade()
        {
            yield return BeginCampaign("Boy");
            game.SetLocation("Exterior", -14f, -2.5f);
            game.State.money = 0;
            yield return Tap(Key.F8);
            Assert(game.DebugPanelOpen && !game.DebugTimeFrozen, "Freeze time starts off in a fresh campaign.");
            var input = game.UI.GetComponentInChildren<TMP_InputField>();
            input.text = "21:00";
            Click("DebugSetTime");
            Click("DebugGold500");
            Click("DebugFreezeTime");
            Assert(game.DebugTimeFrozen, "The F8 toggle freezes exploration time.");
            yield return Capture("debug_freeze_time");
            yield return Tap(Key.F8);
            float startX = game.World.PlayerTransform.position.x;
            float hunger = game.State.hunger, coverage = game.State.mealCoverage;
            yield return Hold(.55f, Key.D);
            Assert(game.WorldRunning && game.World.PlayerTransform.position.x > startX + .2f,
                "Keyboard movement continues after closing the debug panel with time frozen.");
            Assert(game.State.totalMinutes == 21 * 60 && game.State.hunger == hunger && game.State.mealCoverage == coverage,
                "The clock and needs hold at the selected hour during movement.");
            yield return PositionAt("Merchant");
            yield return Tap(Key.E);
            Assert(game.WorldRunning && game.Message == GameSimulation.ClosedMessage("Merchant") && game.State.money == 500,
                "Debug gold does not bypass shop hours at a frozen nighttime setting.");

            yield return Tap(Key.F8);
            input.text = "12:00";
            Click("DebugSetTime");
            yield return Tap(Key.F8);
            yield return OpenAt("Merchant");
            int meals = game.State.meals;
            SelectNpcOption(2);
            yield return ClickBuyAcrossRefresh(0);
            Assert(game.State.meals == meals + 1 && game.State.money == 500 - game.Config.mealPrice,
                "The market accepts debug gold for a meal during opening hours.");
            Click("CloseModalButton");
            yield return OpenAt("Clinic");
            int medicine = game.State.medicine;
            SelectNpcOption(1);
            yield return ClickBuyAcrossRefresh(0);
            Assert(game.State.medicine == medicine + 1 && game.State.money == 500 - game.Config.mealPrice - game.Config.medicinePrice,
                "The clinic accepts debug gold for medicine during opening hours.");
            Click("CloseModalButton");
            Assert(game.State.totalMinutes == 12 * 60, "Changing the selected time works while exploration remains frozen.");
            yield return Tap(Key.F8);
            Click("DebugFreezeTime");
            yield return Tap(Key.F8);
            yield return Frames(3);
            Assert(!game.DebugTimeFrozen && game.State.totalMinutes > 12 * 60, "Turning Freeze time off resumes the exploration clock.");
        }

        IEnumerator ClickBuyAcrossRefresh(int row)
        {
            var button = FindButton("ConfirmActionButton" + row, true);
            BringIntoView(button);
            yield return null; // Let the resized popup viewport update its raycast mask.
            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = ScreenRect(button.GetComponent<RectTransform>()).center
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == button,
                "The buy button is reachable by the pointer.");
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            game.UI.Refresh();
            float deadline = Time.realtimeSinceStartup + 3f;
            while (game.Mode == GameMode.Modal && Time.realtimeSinceStartup < deadline) yield return null;
            Assert(game.Mode == GameMode.Action, "Refreshing the shop does not cancel the pending buy click.");
            while (game.Mode == GameMode.Action && Time.realtimeSinceStartup < deadline) yield return null;
            Assert(game.Mode == GameMode.Modal, "The purchase completes and returns to the open shop.");
        }

        IEnumerator VillageBank()
        {
            yield return Resolution(new Vector2Int(1280, 720));
            yield return BeginCampaign("Girl");
            game.State.totalMinutes = 12 * 60;
            game.SetLocation("Exterior", -17.65f, -1.5f);
            var branch = FindTransform("Owl Perch Branch").GetComponent<SpriteRenderer>();
            var oak = Array.Find(branch.transform.parent.GetComponentsInChildren<SpriteRenderer>(),
                sprite => sprite.name == "Oak / Original Pixel Illustration");
            Assert(oak != null, "The owl perch is attached to an oak.");
            Assert(branch.color == oak.color, "The owl perch matches the oak.");

            yield return PositionAt("Job");
            Assert(FindText("InteractionPrompt").text == "Workshop", "The workshop approach uses the short interaction label.");
            var sign = FindTransform("Job Hours Plaque").Find("Timber Frame").GetComponent<SpriteRenderer>();
            var facade = FindTransform("Bank Masonry and Copper Roof").GetComponent<SpriteRenderer>();
            var cobbles = FindTransform("Village Worn Cobbles").GetComponent<SpriteRenderer>();
            var bankSign = FindTransform("Banker Hours Plaque").Find("Timber Frame").GetComponent<SpriteRenderer>();
            var bankHours = FindTransform("Banker Opening Hours").GetComponent<TextMesh>();
            Assert(facade.bounds.min.x - sign.bounds.max.x > .15f && cobbles.bounds.max.x > HotoWorld.OutdoorMaxX,
                "There is space by the workshop sign and the village cobbles continue past the bank.");
            Assert(bankSign.bounds.min.x - facade.bounds.max.x > .22f &&
                bankSign.bounds.min.x > sign.bounds.max.x && bankSign.bounds.max.x < HotoWorld.OutdoorMaxX,
                "The bank hours board has its own clear space beyond the bank and workshop board.");
            Assert(bankHours.text == "OPEN DAILY\n9 AM - 3 PM", "The hours board advertises the teller's actual schedule.");
            game.State.totalMinutes = GameSimulation.HoursFor("Banker").Closes;
            game.World.ApplyState();
            Assert(bankHours.text == "CLOSED\nOpens 9 AM", "The hours board updates when the teller closes.");
            game.State.totalMinutes = 12 * 60;

            game.SetLocation("Exterior", HotoWorld.BankDoorX + 2.60f, -.80f);
            yield return Hold(.4f, Key.W);
            Assert(game.World.PlayerTransform.position.y > -.40f && game.World.PlayerTransform.position.y < -.10f,
                "The east bank corner stops an upward approach at the facade.");
            Assert(game.World.WorldCamera.WorldToViewportPoint(game.World.PlayerTransform.position).x < .96f,
                "The east approach leaves room for the full character at the edge of the camera.");
            yield return Capture("bank_east_collision");
            game.SetLocation("Exterior", 28.65f, .32f);
            yield return Hold(.5f, Key.D);
            Assert(game.World.PlayerTransform.position.x < facade.bounds.min.x - .20f,
                "A sideways approach stops outside the bank artwork.");

            yield return PositionAt("BankEnter");
            Assert(facade.sprite.name == "HOTO_Coastal_town_bank",
                "Town loads the authored bank exterior.");
            yield return Capture("bank_exterior");
            yield return Tap(Key.E);
            Assert(game.State.location == "BankInterior" && FindTransform("Bank Interior").gameObject.activeInHierarchy,
                "The exterior door opens the bank interior through the normal interaction key.");
            yield return Hold(.26f, Key.W);
            Assert(game.World.NearestKind == "Banker", "Walking inside from the entrance reaches the teller.");
            yield return new WaitForEndOfFrame();
            var teller = FindTransform("Bank Teller Sprite").GetComponent<SpriteRenderer>();
            Assert(teller.enabled && teller.sprite.name.StartsWith("HOTO_Coastal_npc_banker_idle_"),
                "The bank teller uses the supplied idle sprite.");
            var counter = FindTransform("Oak Counter with Ledger and Scales").GetComponent<SpriteRenderer>();
            foreach (var sprite in new[] { teller, counter })
            {
                var edge = sprite.transform.Find("Object Highlight Edge 0").GetComponent<SpriteRenderer>();
                Assert(edge.enabled && edge.sprite == sprite.sprite && edge.color.a < .55f, sprite.name + " has a soft outline within interaction range.");
            }
            foreach (string side in new[] { "West", "East" })
                Assert(FindTransform(side + " Lobby Sofa").Find("Visual/Tufted Sofa") != null,
                    side + " lobby seating uses an upholstered sofa.");
            yield return Capture("bank_interior");
            yield return Tap(Key.E);
            Assert(game.Mode == GameMode.Modal && game.ActivePanel == "Banker", "Interaction opens the bank teller window.");
            Assert(FindText("ModalBody").text.Contains("Good afternoon") && GameObject.Find("NpcOptionButton2") == null &&
                GameObject.Find("BankAmountInput") == null && GameObject.Find("NpcHours") == null,
                "The teller menu shows the action choices without financial details.");
            CheckLayout("InteractionModal", "bank at 1280x720");
            yield return Capture("bank_teller");
            Assert(FindButton("NpcOptionButton0", true).GetComponentInChildren<TextMeshProUGUI>().text.Contains("+6% each midnight"),
                "Easy teller shows the savings rate before opening.");
            Click("BankGuideButton");
            yield return Capture("bank-guide");
            CheckSavingsGuide(6);
            CheckLayout("BankGuide", "Bank guide");
            Click("BankGuideBackButton");
            Assert(game.ActivePanel == "Banker" && game.Mode == GameMode.Modal, "Guide returns to teller.");

            Click("NpcOptionButton0");
            Assert(game.State.savingsOpen && !FindButton("NpcOptionButton0", false).interactable &&
                GameObject.Find("NpcOptionButton4") == null, "Only savings transactions unlock.");
            yield return Capture("savings-open");
            Click("NpcOptionButton1");
            yield return Capture("age");
            CheckLayout("CardAge", "Age prompt");
            Click("AgeNo");
            Assert(game.ActivePanel == "Banker" && FindText("ModalBody").text.Contains("18") &&
                !game.State.adultConfirmed && !game.CanPerform("Borrow"), "No leaves credit closed.");
            Click("NpcOptionButton1");
            Click("AgeYes");
            Assert(SaveStore.TryLoad(out var application) && application.adultConfirmed &&
                application.creditCard == CreditCard.None, "Yes persists before selecting a card.");
            Assert(!FindButton("BlueCardButton", false).interactable, "40 coins is below the threshold.");
            yield return Capture("cards-locked");
            Click("CardsBackButton");
            game.State.money = 50;
            Click("NpcOptionButton1");
            Assert(game.ActivePanel == "CardChoice", "No second confirmation after backing out.");
            yield return Capture("cards");
            CheckLayout("CardChoice", "Credit offers");
            Click("BlueCardButton");
            Assert(game.State.creditCard == CreditCard.Blue && game.State.money == 50, "Free Blue enrollment.");
            game.State.money = 40;
            yield return Capture("bank_services");
            CheckLayout("InteractionModal", "Teller services");
            var transactionIcons = new List<Sprite>();
            foreach (string action in new[] { "deposit", "withdraw", "borrow", "repay" })
            {
                var button = FindButton("NpcOptionButton" + (2 + transactionIcons.Count), true);
                var icon = button.transform.Find("OptionIcon").GetComponent<Image>().sprite;
                Assert(icon.name == "HOTO_Coastal_icon_bank_" + action, "Teller illustration for " + action);
                transactionIcons.Add(icon);
            }
            Click("BankGuideButton");
            var illustrations = GameObject.Find("BankGuide").GetComponentsInChildren<Image>();
            foreach (var icon in transactionIcons)
                Assert(Array.Exists(illustrations, image => image.sprite == icon), "Bank guide shares " + icon.name);
            Click("BankGuideBackButton");
            SelectNpcOption(2);
            var amount = game.UI.GetComponentInChildren<TMP_InputField>();
            Assert(amount != null && amount.name == "BankAmountInput", "The teller accepts a coin amount.");
            Assert(GameObject.Find("ModalBody") == null &&
                !FindText("ModalStatus").text.Contains("Wallet") && FindText("ModalStatus").text.Contains("Savings") &&
                FindText("ModalStatus").text.Contains("+6% each midnight"), "Deposit shows current savings and rate.");
            var amountRect = (RectTransform)amount.transform;
            var labelRect = FindText("BankAmountLabel").rectTransform;
            Assert(amountRect.rect.size == new Vector2(77, 30) && amountRect.anchoredPosition.x - labelRect.rect.width >= 12,
                "Bank amount field is compact and separated from its label.");
            yield return Capture("bank_deposit");
            amount.text = "25";
            yield return Confirm(0, true);
            Assert(game.State.money == 15 && game.State.savings == 25 && FindText("Savings").text == "25",
                "Depositing moves cash once and updates savings in the HUD.");
            SelectNpcOption(3);
            Assert(GameObject.Find("ModalBody") == null && FindText("ModalStatus").text.Contains("Savings 25") &&
                FindText("ModalStatus").text.Contains("+6% each midnight"), "Withdraw shows updated savings and rate.");
            amount.text = "5";
            yield return Confirm(0);
            Assert(game.State.money == 20 && game.State.savings == 20, "Withdrawing moves savings to cash.");
            SelectNpcOption(4);
            Assert(GameObject.Find("ModalBody") == null && FindText("ModalStatus").text.Contains("Available credit") &&
                !FindText("ModalStatus").text.Contains("Wallet"), "Borrow shows available credit only.");
            yield return Capture("bank_borrow");
            amount.text = "50";
            yield return Confirm(0);
            Assert(game.State.money == 70 && game.State.loanBalance == 55 && game.State.loanDueDay == 4,
                "Borrowing credits the principal and records interest and the due day.");
            amount.text = "200";
            Assert(!FindButton("ConfirmActionButton0", false).interactable && FindText("ModalStatus").text.Contains("150 / 200"),
                "The teller checks the remaining credit after the first draw.");
            amount.text = "150";
            Assert(FindButton("ConfirmActionButton0", false).interactable, "The teller permits another draw within remaining credit.");
            SelectNpcOption(5);
            Assert(GameObject.Find("ModalBody") == null && FindText("ModalStatus").text.Contains("Available credit") &&
                !FindText("ModalStatus").text.Contains("Wallet") && FindText("ModalStatus").text.Contains("55 coins due"), "Repay shows credit and amount due.");
            amount.text = "10";
            yield return Confirm(0);
            Assert(game.State.money == 60 && game.State.loanBalance == 45, "The teller accepts partial repayments.");
            Click("CloseModalButton");

            var hud = game.UI.transform.Find("HotoCanvas/GameplayHUD");
            var stats = hud.Find("HouseholdStatus/GoldFrame").GetComponent<HotoClockReadout>();
            var todo = hud.Find("ToDoList/GoldFrame").GetComponent<HotoClockReadout>();
            foreach (string path in new[] { "Shortcuts/InventoryButton/GoldFrame", "Shortcuts/PauseButton/GoldFrame" })
            {
                var frame = hud.Find(path).GetComponent<HotoClockReadout>();
                Assert(frame.isActiveAndEnabled && frame.CornerRadius > 0 && !frame.raycastTarget, path + " follows the rounded button and preserves input.");
            }
            Assert(FindText("LoanStatus").text.Contains("45") && FindText("LoanStatus").text.Contains("Day 4"),
                "Collapsed to-do list shows the repayment amount and due day.");
            float collapsedTodoHeight = todo.rectTransform.rect.height;
            float expandedStatsHeight = stats.rectTransform.rect.height;
            yield return Capture("bank_hud_collapsed_todo");
            Click("ToggleToDoButton");
            Click("ToggleStatsButton");
            yield return new WaitForSecondsRealtime(.35f);
            Assert(stats.isActiveAndEnabled && todo.isActiveAndEnabled && stats.CornerRadius > 0 && todo.CornerRadius > 0 &&
                stats.rectTransform.rect.height < expandedStatsHeight &&
                todo.rectTransform.rect.height > collapsedTodoHeight, "Gold frames follow both folding HUD panels.");
            Assert(FindText("TaskTitle").text == "Repay your bank loan", "Expanded to-do lists repayment.");
            yield return Capture("bank_hud_expanded_todo");

            game.SaveAndMenu();
            game.ContinueGame();
            Assert(game.State.location == "BankInterior" && game.State.savings == 20 && game.State.loanBalance == 45,
                "Continuing restores the bank room, savings and loan.");
            yield return OpenAt("Banker");
            yield return Resolution(new Vector2Int(480, 800));
            CheckLayout("InteractionModal", "bank at 480x800");
            yield return Capture("bank_teller_narrow");
            Click("BankGuideButton");
            yield return Capture("bank-guide-narrow");
            CheckLayout("BankGuide", "Bank guide portrait");
            yield return Tap(Key.Escape);
            Assert(game.ActivePanel == "Banker", "Esc returns to the banker.");
            SelectNpcOption(5);
            yield return Capture("bank_repayment_narrow");
            CheckLayout("InteractionModal", "repayment at 480x800");
            amount.text = "45";
            yield return Confirm(0);
            Assert(game.State.money == 15 && game.State.loanBalance == 0 && game.State.loanDueDay == 0 &&
                FindText("ModalStatus").text.Contains("300 / 300"), "On-time payoff clears the debt and shows the higher credit limit.");
            Click("CloseModalButton");
            Assert(FindText("LoanStatus").text == "", "The repaid loan disappears from the to-do list.");
            game.State.money = 500;
            yield return OpenAt("Banker");
            Click("NpcOptionButton1");
            Assert(game.ActivePanel == "CardChoice", "Upgrades skip confirmation after Continue.");
            yield return Capture("cards-portrait");
            CheckLayout("CardChoice", "Card upgrade portrait");
            Click("BlackCardButton");
            Assert(game.State.creditCard == CreditCard.Black && game.Sim.CreditLimit == 1000 &&
                !FindButton("NpcOptionButton1", false).interactable, "Upgrade to Black on Easy.");
            Click("CloseModalButton");
            yield return CheckShopFade("Banker", teller);
            yield return PositionAt("Banker");
            yield return Tap(Key.E);
            Assert(game.Mode == GameMode.Playing && !teller.enabled && game.World.Prompt.Contains("09:00"),
                "After closing time, the teller is unavailable and the lobby still works.");
            yield return PositionAt("BankExit");
            yield return Tap(Key.E);
            Assert(game.State.location == "Exterior" && Mathf.Abs(game.State.playerX - HotoWorld.BankDoorX) < .1f,
                "The interior door returns to the bank approach in town.");
            yield return PositionAt("BankEnter");
            yield return Tap(Key.E);
            Assert(game.State.location == "Exterior" && game.Message.Contains("09:00"),
                "After hours the bank entrance is closed and shows the reopening time.");
        }

        IEnumerator ReviewDetail(string name, Vector2 center, float zoom)
        {
            yield return Frames(4);
            var camera = game.World.WorldCamera;
            var canvas = game.UI.GetComponentInChildren<Canvas>(true);
            float previousZoom = camera.orthographicSize;
            Vector3 previousPosition = camera.transform.position;
            bool previousWorld = game.World.enabled, previousCanvas = canvas.enabled;
            var atmosphere = FindTransform("Atmosphere");
            Vector3 previousAtmospherePosition = atmosphere.position, previousAtmosphereScale = atmosphere.localScale;
            try
            {
                // Detail screenshots frame the real scene with the HUD hidden temporarily.
                game.World.enabled = false; canvas.enabled = false;
                camera.orthographicSize = zoom;
                camera.transform.position = new Vector3(center.x, center.y, -10);
                atmosphere.position = new Vector3(center.x, center.y, 0);
                atmosphere.localScale = new Vector3(zoom * camera.aspect * 2.1f, zoom * 2.1f, 1);
                yield return Capture(name);
            }
            finally
            {
                camera.orthographicSize = previousZoom;
                camera.transform.position = previousPosition;
                atmosphere.position = previousAtmospherePosition; atmosphere.localScale = previousAtmosphereScale;
                canvas.enabled = previousCanvas; game.World.enabled = previousWorld;
            }
        }

        IEnumerator SideSignsReviewScreens()
        {
            yield return BeginCampaign("Girl");
            yield return Resolution(new Vector2Int(1280, 960));
            game.SetLocation("Interior", 0, -2.4f);
            yield return ReviewDetail("review_mom_neck_before_treatment", new Vector2(-4.3f, 1), 2.2f);
            game.State.money = game.Config.cureCost; game.State.totalMinutes = 12 * 60;
            yield return OpenAt("Clinic"); yield return ConfirmNpc(0); Click("CloseModalButton");
            game.SetLocation("Interior", 0, -2.4f);
            yield return ReviewDetail("review_empty_bed_after_treatment", new Vector2(-4.3f, 1), 2.2f);
            game.SetLocation("Exterior", 2.4f, -1.65f);
            yield return ReviewDetail("review_mom_outside_1200", new Vector2(1.7f, .95f), 5.4f);
            game.State.totalMinutes = 20 * 60;
            game.SetLocation("Interior", 0, -1.7f);
            yield return ReviewDetail("review_mom_inside_2000", new Vector2(0, .95f), 5.4f);
            yield return Resolution(new Vector2Int(1000, 960));
            string[] kinds = { "Merchant", "Clinic", "Job" };
            string[] labels = { "market", "clinic", "workshop" };
            for (int i = 0; i < kinds.Length; i++)
            {
                game.State.totalMinutes = 12 * 60;
                float x = FindTransform(kinds[i] + " Counter").position.x;
                game.SetLocation("Exterior", x, -2.15f);
                float cameraX = Mathf.Min(x + .65f, 30 - 3.8f * 1000f / 960f);
                yield return ReviewDetail("review_" + labels[i] + "_side_sign", new Vector2(cameraX, 1.4f), 3.8f);
            }
            yield return Resolution(new Vector2Int(1280, 720));
            game.State.totalMinutes = 20 * 60;
            game.SetLocation("Exterior", 19, -2.15f);
            yield return ReviewDetail("review_all_shops_closed_2000", new Vector2(19.4f, .95f), 6);
            report.Add("Additional review screenshots show each distinct side sign and Mom's neck, outside/inside schedule and empty treated bed. These detail captures temporarily hide the HUD and frame the unchanged real scene.");
        }

        void CheckBuntingAttachments()
        {
            for (int i = 0; i < 2; i++)
            {
                var art = FindTransform("Village Bunting " + i).GetComponent<SpriteRenderer>();
                Bounds b = art.sprite.bounds;
                float leftY = b.max.y - b.size.y * (i == 0 ? 52.5f : 5.5f) / 84f;
                float rightY = b.max.y - b.size.y * (i == 0 ? 5.5f : 52.5f) / 84f;
                Vector3 left = art.transform.TransformPoint(new Vector3(b.min.x + b.size.x * .5f / 192f, leftY, 0));
                Vector3 right = art.transform.TransformPoint(new Vector3(b.max.x - b.size.x * .5f / 192f, rightY, 0));
                Assert(Vector3.Distance(left, FindTransform("Bunting Attachment " + i + " Left").position) < .01f &&
                    Vector3.Distance(right, FindTransform("Bunting Attachment " + i + " Right").position) < .01f,
                    "Bunting " + i + " rope texels meet both building fasteners without a gap.");
                Assert(art.sortingOrder == -550, "Attached bunting stays behind the building faces.");
            }
        }

        void CheckSourceGroundLine(SpriteRenderer art, float sourceY, float feetY, string description)
        {
            Bounds bounds = art.sprite.bounds;
            float y = bounds.max.y - bounds.size.y * sourceY / art.sprite.texture.height;
            float worldY = art.transform.TransformPoint(new Vector3(0, y, 0)).y;
            Assert(Mathf.Abs(worldY - feetY) < .001f, description);
        }

        IEnumerator GardenGrounding()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (var device in new List<InputDevice>(InputSystem.devices))
                if (device != keyboard && (device is Keyboard || device is Mouse || device is Gamepad)) InputSystem.DisableDevice(device);
            if (!keyboard.enabled) InputSystem.EnableDevice(keyboard);
            yield return BeginCampaign("Girl");
            game.State.totalMinutes = 12 * 60;
            var bench = FindTransform("Free Rest Bench");
            var benchArt = FindTransform("Timber Garden Bench").GetComponent<SpriteRenderer>();
            var logs = FindTransform("Gathered Wood");
            var logArt = FindTransform("Gathered Wood Art").GetComponent<SpriteRenderer>();
            Assert(benchArt.sprite.name == "HOTO_Coastal_bench" && benchArt.sprite.texture.width == 144,
                "Garden bench uses the new complete cedar frame, slatted seat and armrest illustration.");
            Assert(logArt.sprite.name == "HOTO_Coastal_forest_logs" && logArt.sprite.texture.height == 80,
                "The timber pile uses the new supported three-two-one stack and compact earth contact patch.");
            CheckSourceGroundLine(logArt, 72.5f, logs.position.y, "The actual bottom-log source contact line meets its world foot without a transparent-margin gap.");
            CheckSourceGroundLine(benchArt, 100.5f, bench.position.y, "The bench's drawn front soles meet the world ground anchor.");
            foreach (string side in new[] { "Left", "Right" })
            {
                var fence = FindTransform("Cottage Garden Fence " + side);
                var art = fence.Find("Joined Cedar Rails").GetComponent<SpriteRenderer>();
                Assert(art.sprite.name == "HOTO_Coastal_garden_fence_" + side.ToLowerInvariant() && art.sortingOrder == -540,
                    side + " fence uses its detailed joined-rail illustration behind the garden planting.");
                CheckSourceGroundLine(art, 100.5f, fence.position.y, side + " fence post contact line meets the garden ground.");
                var trunk = FindTransform("Cottage Garden Tree " + side).GetComponent<BoxCollider2D>();
                Assert(fence.position.y - trunk.bounds.max.y > .4f,
                    side + " tree trunk has clear ground between it and the fence behind it.");
                var rails = fence.GetComponentInChildren<BoxCollider2D>();
                Assert(rails != null && rails.bounds.size.x < art.bounds.size.x,
                    side + " fence blocks across its rails and leaves clearance at the ends.");
            }
            var rightTree = FindTransform("Cottage Garden Tree Right");
            Assert(rightTree.position.x - .75f > benchArt.bounds.max.x,
                "The right tree root spread clears the bench.");
            foreach (var art in new[] { benchArt, logArt })
                Assert(art.sprite.texture.filterMode == FilterMode.Point, art.name + " keeps sharp point-filtered pixels.");
            foreach (var root in new[] { bench, logs })
            {
                var obstacle = root.GetComponent<BoxCollider2D>();
                var shadow = root.Find("Visual/Ground Contact Shadow").GetComponent<SpriteRenderer>();
                Assert(obstacle != null && shadow.bounds.center.y < root.position.y &&
                    Mathf.Abs(shadow.bounds.max.y - root.position.y) < .02f,
                    root.name + " retains a physical foot and an aligned contact shadow.");
                game.SetLocation("Exterior", root.position.x, root.position.y - .8f);
                yield return Hold(.6f, Key.W);
                Assert(game.World.PlayerTransform.position.y < obstacle.bounds.min.y, root.name + " blocks walking through its base.");
                int objectOrder = root.Find("Visual").GetComponent<SortingGroup>().sortingOrder;
                var playerOrder = game.World.PlayerTransform.Find("Visual").GetComponent<SortingGroup>();
                Assert(playerOrder.sortingOrder > objectOrder, "Actor in front of " + root.name + " sorts above its drawn frame.");
                game.SetLocation("Exterior", root.position.x, root.position.y + 1.2f);
                yield return Frames(3);
                Assert(playerOrder.sortingOrder < objectOrder, "Actor behind " + root.name + " sorts below its drawn frame.");
            }
            game.State.energy = 25;
            yield return PositionAt("Rest");
            int money = game.State.money;
            float energy = game.State.energy;
            yield return Gather("Rest");
            Assert(game.State.money == money && game.State.energy > energy,
                "The bench restores energy directly without charging coins.");
            float restedEnergy = game.State.energy, restedAt = game.State.totalMinutes;
            game.Interact("Rest");
            Assert(game.WorldRunning && game.State.energy == restedEnergy && game.State.totalMinutes == restedAt &&
                FindText("StatusMessage").text == GameSimulation.BenchRestReminder,
                "A second bench attempt leaves energy and time unchanged and explains the limit.");
            Assert(FindText("InteractionPrompt").text.Contains("Sleep in bed"),
                "The spent bench directs the player to bed.");
            game.State.totalMinutes = 12 * 60;
            foreach (var size in new[] { new Vector2Int(1280,720), new Vector2Int(1024,768), new Vector2Int(480,800) })
            {
                yield return Resolution(size);
                game.SetLocation("Exterior", 4.7f, -1.6f);
                yield return Capture("garden_" + size.x + "x" + size.y);
                CheckLayout("GameplayHUD", "garden " + size.x + "x" + size.y);
                game.SetLocation("Exterior", -12.6f, -1.6f);
                yield return Capture("grounded_logs_" + size.x + "x" + size.y);
                CheckLayout("GameplayHUD", "grounded logs " + size.x + "x" + size.y);
            }
            yield return Resolution(new Vector2Int(1280,720));
            for (int level = 0; level < 3; level++)
            {
                // Exterior fixtures check fence/house clearance at every existing art stage.
                game.State.houseLevel = level;
                game.World.ApplyState();
                var houseShadow = FindTransform("Cottage Ground Shadow").GetComponent<SpriteRenderer>();
                var facade = FindTransform("Cedar Cottage / Condition").GetComponent<SpriteRenderer>();
                CheckSourceGroundLine(facade, 245, houseShadow.transform.parent.position.y,
                    "Cottage foundation meets the lawn at stage " + level + ".");
                float foundationWidth = level == 0 ? 4.88f : level == 1 ? 5.96f : 6.64f;
                Assert(houseShadow.bounds.max.y < 0 && houseShadow.bounds.size.x < foundationWidth,
                    "Cottage shadow stays on the lawn within its foundation at stage " + level + ".");
                var cottage = FindTransform("Family Home").GetComponent<BoxCollider2D>();
                game.SetLocation("Exterior", -1.9f, -.95f);
                yield return Hold(.5f, Key.W);
                Assert(Mathf.Abs(cottage.bounds.size.x - foundationWidth) < .001f &&
                    game.World.PlayerTransform.position.y < cottage.bounds.min.y,
                    "Walking toward the cottage stops in front of its foundation at stage " + level + ".");
                game.SetLocation("Exterior", -1.9f, .26f);
                Assert(game.World.PlayerTransform.position.y < cottage.bounds.min.y - .25f,
                    "A saved position inside the old façade returns to open ground at stage " + level + ".");
                game.SetLocation("Exterior", 0, -1.7f);
                yield return ReviewDetail("review_garden_house_stage" + level, new Vector2(0,1.8f), 5.65f);
                yield return PositionAt("DoorEnter");
                yield return Tap(Key.E);
                Assert(game.State.location == "Interior", "Home entrance remains reachable beside the garden at stage " + level + ".");
            }
            yield return Resolution(new Vector2Int(1000,800));
            game.SetLocation("Exterior", 0, -2.4f);
            yield return ReviewDetail("review_fence", new Vector2(-6.35f,1.15f), 2.7f);
            yield return ReviewDetail("review_bench_and_fence", new Vector2(6.35f,1.15f), 2.7f);
            game.SetLocation("Exterior", -14.6f, -1.6f);
            yield return ReviewDetail("review_grounded_logs", new Vector2(-11.5f,.31f), 1.05f);
            yield return Resolution(new Vector2Int(1280,720));
            yield return PositionAt("Wood");
            int wood = game.State.wood;
            yield return Gather("Wood");
            Assert(game.State.wood == wood + game.Config.woodQuantity, "The grounded log pile leaves the real chopping interaction and reward intact.");
            report.Add("Focused garden verification covers imported fence/bench art, source contact lines, collisions and both sides of actor depth, free rest, three home exterior fixtures, front-door access, chopping, and three HUD viewport layouts. Review captures show the actual scene with its HUD temporarily hidden.");
        }

        IEnumerator TreeDetail()
        {
            yield return GardenGrounding();
            game.State.totalMinutes = 12 * 60;
            var forestVariants = new HashSet<string>();
            int trees = 0;
            foreach (var root in game.World.GetComponentsInChildren<Transform>(true))
            {
                if (root.name != "Woodland Tree" && !root.name.StartsWith("Cottage Garden Tree ")) continue;
                SpriteRenderer art = null;
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (renderer.name == "Oak / Original Pixel Illustration") art = renderer;
                Assert(art != null && (art.sprite.name == "HOTO_Coastal_tree0" || art.sprite.name == "HOTO_Coastal_tree1") &&
                    art.sprite.texture.width == 160 && art.sprite.texture.height == 220,
                    root.name + " loads one of the complete detailed oak illustrations.");
                Assert(art.sprite.texture.filterMode == FilterMode.Point && root.GetComponent<BoxCollider2D>() != null,
                    root.name + " retains sharp pixels and its solid trunk foot.");
                if (root.name == "Woodland Tree") forestVariants.Add(art.sprite.name);
                else
                {
                    string side = root.name.EndsWith("Left") ? "Left" : "Right";
                    int order = root.Find("Visual").GetComponent<SortingGroup>().sortingOrder;
                    int fence = FindTransform("Cottage Garden Fence " + side).Find("Joined Cedar Rails").GetComponent<SpriteRenderer>().sortingOrder;
                    Assert(order > fence, side + " tree sits on the near side of the fence line.");
                }
                trees++;
            }
            Assert(trees == 10 && forestVariants.Count == 2, "All ten world trees are present and the forest uses both bark/branch variants.");
            game.SetLocation("Exterior", -15, -.35f);
            yield return Hold(.7f, Key.D);
            Assert(game.World.PlayerTransform.position.x < -14f, "The detailed foreground tree still blocks walking through its trunk.");
            game.SetLocation("Exterior", -15, .05f);
            yield return Hold(.7f, Key.D);
            Assert(game.World.PlayerTransform.position.x > -13f, "The existing passage beneath the woodland canopy remains open.");
            yield return Resolution(new Vector2Int(1280,720));
            game.SetLocation("Exterior", -20, -2);
            yield return ReviewDetail("review_forest_trees", new Vector2(-14.1f,1.8f), 4.3f);
            yield return Resolution(new Vector2Int(1000,900));
            game.SetLocation("Exterior", 0, -2.4f);
            float leftTreeX = FindTransform("Cottage Garden Tree Left").position.x;
            float rightTreeX = FindTransform("Cottage Garden Tree Right").position.x;
            yield return ReviewDetail("review_garden_tree_left", new Vector2(leftTreeX,2.85f), 2.9f);
            yield return ReviewDetail("review_garden_trunk_left", new Vector2(leftTreeX,1.45f), 1.4f);
            yield return ReviewDetail("review_garden_trunk_right", new Vector2(rightTreeX,1.55f), 1.55f);
            game.SetLocation("Exterior", -20, -2);
            yield return ReviewDetail("review_forest_trunk", new Vector2(-13.7f,.6f), 1.55f);
            yield return Resolution(new Vector2Int(1280,720));
            game.MainMenu();
            yield return Capture("menu_tree_detail");
            CheckLayout("MainMenu", "tree detail title menu");
            report.Add("Tree verification additionally covers all ten detailed trees, both forest variants, retained fence/bench ordering, foreground trunk collision and the canopy passage. New trunk/full-tree close-ups and the recomposed title are captured from the built player.");
        }

        IEnumerator LandscapeContinuity()
        {
            yield return TreeDetail();
            yield return BeginCampaign("Girl");
            game.State.totalMinutes = 12 * 60;
            var panorama = FindTransform("Coast, Forest & Mountain Panorama").GetComponent<SpriteRenderer>();
            Assert(panorama.sprite.name == "HOTO_Coastal_world_landscape" && panorama.sprite.texture.width == 3072,
                "The coast, forest foothills and home mountains use one continuous panorama.");
            var panoramaExtension = FindTransform("Coast, Forest & Mountain Panorama / East Extension").GetComponent<SpriteRenderer>();
            Assert(panorama.bounds.min.x < HotoWorld.OutdoorMinX && panoramaExtension.bounds.max.x > HotoWorld.OutdoorMaxX &&
                Mathf.Approximately(panorama.bounds.max.x, panoramaExtension.bounds.min.x) &&
                panorama.sprite.texture.filterMode == FilterMode.Point,
                "The panorama and its adjoining east extension cover the full outdoor route with sharp source pixels.");
            var clouds = FindTransform("Coastal Clouds").GetComponent<SpriteRenderer>();
            var sun = FindTransform("Moving Sun").GetComponent<SpriteRenderer>();
            var moon = FindTransform("Night Moon").GetComponent<SpriteRenderer>();
            var clearSky = FindTransform("Coastal Skyscape").GetComponent<SpriteRenderer>();
            Assert(clearSky.sortingOrder < sun.sortingOrder && sun.sortingOrder == moon.sortingOrder &&
                moon.sortingOrder < clouds.sortingOrder && clouds.sortingOrder < panorama.sortingOrder,
                "Sun and moon render between the clear sky and clouds, with the mountains in front.");
            Assert(clouds.bounds == clearSky.bounds, "Clear sky and cloud layers share the same artwork registration.");
            Assert(sun.sprite.name == "HOTO_Coastal_sky_sun" && moon.sprite.name == "HOTO_Coastal_sky_moon" &&
                sun.sprite.texture.filterMode == FilterMode.Point && moon.sprite.texture.filterMode == FilterMode.Point,
                "The sun and moon use their detailed point-filtered artwork.");
            game.SetLocation("Exterior", -19.8f, -1.55f);
            yield return Hold(1.25f, Key.A);
            Assert(game.World.PlayerTransform.position.x < -23, "The forest-to-beach route remains physically open when walking west.");
            yield return Hold(1.25f, Key.D);
            Assert(game.World.PlayerTransform.position.x > -20.5f, "The same route remains open when walking back into the forest.");
            foreach (var size in new[] { new Vector2Int(1280,720), new Vector2Int(1024,768), new Vector2Int(480,800) })
            {
                yield return Resolution(size);
                game.SetLocation("Exterior", -21.7f, -1.55f);
                yield return Capture("coast_forest_transition_" + size.x + "x" + size.y);
                CheckLayout("GameplayHUD", "continuous coast " + size.x + "x" + size.y);
                game.State.houseLevel = 2;
                game.World.ApplyState();
                game.SetLocation("Exterior", 0, -1.7f);
                yield return Capture("home_mountains_" + size.x + "x" + size.y);
                CheckLayout("GameplayHUD", "home mountains " + size.x + "x" + size.y);
                var landmark = game.World.WorldCamera.WorldToViewportPoint(new Vector3(-2.6f,5.84f,0));
                Assert(landmark.x > 0 && landmark.x < 1 && landmark.y > 0 && landmark.y < 1,
                    "The home mountain peak stays inside the normal camera at " + size.x + "x" + size.y + ".");
            }
            yield return Resolution(new Vector2Int(1280,720));
            game.SetLocation("Exterior", 0, -1.7f);
            var cottage = FindTransform("Cedar Cottage / Condition").GetComponent<SpriteRenderer>();
            Assert(cottage.bounds.max.y < 5.84f, "The restored mountain peak rises above the complete upgraded cottage image.");
            yield return ReviewDetail("review_home_mountains", new Vector2(0,1.7f), 4.6f);
            game.State.totalMinutes = 12 * 60 + 30;
            game.SetLocation("Exterior", 0, -1.7f);
            yield return ReviewDetail("review_sun_detail", new Vector2(0,5.5f), .85f);
            game.State.totalMinutes = 30;
            yield return ReviewDetail("review_moon_detail", new Vector2(0,5.4f), .85f);
            game.State.totalMinutes = 12 * 60 + 30;
            game.SetLocation("Exterior", 2.625f, -1.7f);
            yield return ReviewDetail("review_sun_behind_cloud", new Vector2(2.625f,5.45f), .95f);
            game.State.totalMinutes = 30;
            yield return ReviewDetail("review_moon_behind_cloud", new Vector2(2.625f,5.45f), .95f);
            game.State.totalMinutes = 12 * 60;
            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return CheckShoreMotion();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-shore-motion-screens") >= 0)
                yield return CaptureShoreMotion();
            yield return ReviewDetail("review_coast_forest_transition", new Vector2(-23.8f,1.65f), 4.6f);
            yield return ReviewDetail("review_wooded_coast", new Vector2(-20.7f,1.6f), 3.8f);
            yield return ReviewDetail("review_beach_pier_and_stores", new Vector2(-25.25f, -.25f), 3f);
            yield return PositionAt("Fish");
            int fish = game.State.fish;
            yield return Gather("Fish");
            Assert(game.State.fish == fish + game.Config.fishQuantity, "Fishing still grants the configured catch beside the revised coast.");
            game.State.totalMinutes = 20 * 60;
            game.SetLocation("Exterior", -21.7f, -1.55f);
            yield return Capture("transition_evening_1280x720");
            Assert(!FindTransform("Moving Sun").GetComponent<SpriteRenderer>().enabled &&
                FindTransform("Night Moon").GetComponent<SpriteRenderer>().enabled,
                "The continuous landscape retains the evening sun/moon cycle.");
            game.State.totalMinutes = 12 * 60;
            game.SetLocation("Exterior", 19, -2.15f);
            CheckBuntingAttachments();
            yield return ReviewDetail("review_village_bunting", new Vector2(19, 1f), 5.5f);
            yield return ReviewDetail("review_village_road", new Vector2(19, -.9f), 3.2f);
            yield return ReviewDetail("review_market_clinic_bunting", new Vector2(15.45f, 2.8f), 2.25f);
            yield return ReviewDetail("review_clinic_workshop_bunting", new Vector2(22.65f, 2.8f), 2.25f);
            report.Add("Landscape verification covers the continuous panorama, visible home peaks in three viewports, live surf/rowboat motion, shore prop spacing, fishing and evening rendering.");
        }

        IEnumerator CheckShoreMotion()
        {
            var surf = FindTransform("Rolling Shore Waves").GetComponent<SpriteRenderer>();
            var boat = FindTransform("Moored Timber Rowboat");
            var wake = FindTransform("Rowboat Water Contact");
            var pier = FindTransform("Fishing Pier").Find("Visual").GetComponent<SortingGroup>();
            Assert(surf.sortingOrder < pier.sortingOrder && surf.sprite.rect.size == new Vector2(640, 126),
                "Wave cels span the visible shore beneath the pier.");
            int wakeOrder = wake.GetComponent<SpriteRenderer>().sortingOrder;
            int sandOrder = FindTransform("Shell Sand & Dune Edge").GetComponent<SpriteRenderer>().sortingOrder;
            Assert(surf.sortingOrder < wakeOrder && wakeOrder < pier.sortingOrder && wakeOrder < sandOrder,
                "The boat wake stays on the water and is occluded by the pier and beach.");
            var crate = FindTransform("Beach Supply Crate Art").GetComponent<SpriteRenderer>();
            var rocks = FindTransform("Headland Rocks Art").GetComponent<SpriteRenderer>();
            Assert(crate.bounds.max.x < rocks.bounds.min.x, "The beach crate clears the rocks, including the full sprite bounds.");
            Sprite before = surf.sprite;
            Vector3 position = boat.localPosition, wakeBefore = wake.localPosition;
            Quaternion pitch = boat.localRotation;
            yield return new WaitForSecondsRealtime(.52f);
            float pitchChange = Quaternion.Angle(pitch, boat.localRotation);
            yield return new WaitForSecondsRealtime(.35f);
            Assert(surf.sprite != before && Vector3.Distance(position, boat.localPosition) > .025f &&
                Mathf.Max(pitchChange, Quaternion.Angle(pitch, boat.localRotation)) > .18f && wake.localPosition != wakeBefore,
                "The surf advances while the boat drifts, pitches and carries its own wake.");
            Assert(boat.localPosition.y > 1.55f && boat.localPosition.y < 1.75f && wake.localPosition.y > 1f,
                "Boat and wake remain offshore at the live wave position.");

            var panorama = FindTransform("Coast, Forest & Mountain Panorama").GetComponent<SpriteRenderer>();
            var gulls = new SpriteRenderer[3];
            var gullStarts = new Vector3[gulls.Length];
            var wingPoses = new HashSet<Sprite>[gulls.Length];
            for (int i = 0; i < gulls.Length; i++)
            {
                gulls[i] = FindTransform("Distant Gull " + (i + 1)).GetComponent<SpriteRenderer>();
                Assert(gulls[i].sortingOrder > panorama.sortingOrder && gulls[i].sortingOrder < surf.sortingOrder &&
                    gulls[i].color == panorama.color && gulls[i].sprite.texture.filterMode == FilterMode.Point,
                    "Distant gull " + (i + 1) + " follows the background layer, tint and pixel filtering.");
                gullStarts[i] = gulls[i].transform.localPosition;
                wingPoses[i] = new HashSet<Sprite>();
            }
            float sampleEnd = Time.realtimeSinceStartup + 3.05f;
            while (Time.realtimeSinceStartup < sampleEnd)
            {
                for (int i = 0; i < gulls.Length; i++) wingPoses[i].Add(gulls[i].sprite);
                yield return null;
            }
            for (int i = 0; i < gulls.Length; i++)
                Assert(wingPoses[i].Count >= 3 && Vector3.Distance(gullStarts[i], gulls[i].transform.localPosition) > .1f,
                    "Distant gull " + (i + 1) + " travels over the coast and cycles through wing poses.");

            game.PauseGame();
            Vector3 pausedGullPosition = gulls[0].transform.localPosition;
            Sprite pausedWingPose = gulls[0].sprite;
            yield return new WaitForSecondsRealtime(.26f);
            Assert(gulls[0].transform.localPosition == pausedGullPosition && gulls[0].sprite == pausedWingPose,
                "Pause freezes distant gull flight and wing motion.");
            game.ResumeGame();
        }

        IEnumerator CaptureShoreMotion()
        {
            var canvas = game.UI.GetComponentInChildren<Canvas>(true);
            bool visible = canvas.enabled;
            canvas.enabled = false;
            try
            {
                yield return Frames(8);
                float start = Time.realtimeSinceStartup;
                for (int i = 0; i < 16; i++)
                {
                    while (Time.realtimeSinceStartup < start + i * 3.75f / 16)
                        yield return null;
                    yield return Capture("shore_motion_" + i.ToString("00"));
                }
            }
            finally
            {
                canvas.enabled = visible;
            }
        }

        IEnumerator EnvironmentPropDetail()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (var device in new List<InputDevice>(InputSystem.devices))
                if (device != keyboard && (device is Keyboard || device is Mouse || device is Gamepad)) InputSystem.DisableDevice(device);
            if (!keyboard.enabled) InputSystem.EnableDevice(keyboard);
            yield return BeginCampaign("Girl");
            game.State.totalMinutes = 12 * 60;
            string[] names = { "Moored Timber Rowboat", "Woven Catch Hamper", "Salt Worn Cask Art", "Beach Supply Crate Art", "Gathered Wood Art" };
            string[] assets = { "rowboat", "fishbasket", "barrel", "crate", "forest_logs" };
            for (int i = 0; i < names.Length; i++)
            {
                var renderer = FindTransform(names[i]).GetComponent<SpriteRenderer>();
                Assert(renderer.sprite.name == "HOTO_Coastal_" + assets[i] && renderer.sprite.texture.filterMode == FilterMode.Point,
                    names[i] + " uses its detailed pixel illustration with point filtering.");
            }
            foreach (string name in new[] { "Fishing Basket", "Salt Worn Cask", "Beach Supply Crate", "Gathered Wood" })
            {
                var root = FindTransform(name);
                var shadow = root.Find("Visual/Ground Contact Shadow").GetComponent<SpriteRenderer>();
                Assert(root.GetComponent<BoxCollider2D>() != null && shadow.bounds.center.y < root.position.y &&
                    Mathf.Abs(shadow.bounds.max.y - root.position.y) < .06f,
                    name + " has a solid foot and a ground-level contact shadow.");
            }
            Assert(FindTransform("Gathered Wood").GetComponentsInChildren<SpriteRenderer>().Length == 2,
                "The log pile uses one complete timber illustration and its shadow instead of overlapping primitive capsules.");
            var crate = FindTransform("Beach Supply Crate").GetComponent<BoxCollider2D>();
            var cask = FindTransform("Salt Worn Cask").GetComponent<BoxCollider2D>();
            Assert(!crate.bounds.Intersects(cask.bounds), "Detailed crate and cask retain separate physical footprints.");
            foreach (string name in new[] { "Beach Supply Crate", "Salt Worn Cask", "Gathered Wood" })
            {
                var obstacle = FindTransform(name).GetComponent<BoxCollider2D>();
                game.SetLocation("Exterior", obstacle.transform.position.x, obstacle.transform.position.y - .8f);
                yield return Hold(.6f, Key.W);
                Assert(game.World.PlayerTransform.position.y < obstacle.bounds.min.y, name + " blocks walking through its base.");
                var playerSort = game.World.PlayerTransform.Find("Visual").GetComponent<SortingGroup>();
                Assert(playerSort.sortingOrder > obstacle.transform.Find("Visual").GetComponent<SortingGroup>().sortingOrder,
                    "Player sorts in front of " + name + " when standing below its foot.");
            }
            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return Frames(4);
            Assert(game.World.NearestKind == "Fish", "The pier remains reachable after replacing the fishing stores.");
            yield return Hold(.3f, Key.W);
            Assert(game.World.PlayerTransform.position.y > -.2f, "The walkable pier deck remains clear.");
            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return Hold(.9f, Key.D);
            Assert(game.World.PlayerTransform.position.x < -25.65f, "The pier rail still blocks walking through the right side.");
            foreach (var size in new[] { new Vector2Int(1280,720), new Vector2Int(1024,768), new Vector2Int(480,800) })
            {
                yield return Resolution(size);
                yield return PositionAt("Fish");
                yield return Capture("beach_" + size.x + "x" + size.y);
                CheckLayout("GameplayHUD", "detailed beach " + size.x + "x" + size.y);
                game.SetLocation("Exterior", -12.6f, -1.6f);
                yield return Capture("forest_" + size.x + "x" + size.y);
                CheckLayout("GameplayHUD", "detailed forest " + size.x + "x" + size.y);
            }
            yield return Resolution(new Vector2Int(1280,720));
            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return ReviewDetail("review_beach", new Vector2(-27.1f,.65f), 3.2f);
            yield return Resolution(new Vector2Int(1000,800));
            yield return ReviewDetail("review_beach_boat", new Vector2(-30.35f,1.24f), 1.55f);
            yield return ReviewDetail("review_beach_stores", new Vector2(-24.2f,.25f), 1.5f);
            game.SetLocation("Exterior", -14.6f, -1.6f);
            yield return ReviewDetail("review_forest_logs", new Vector2(-11.5f,.3f), 1.05f);
            yield return Resolution(new Vector2Int(1280,720));
            yield return PositionAt("Fish");
            int fish = game.State.fish;
            yield return Tap(Key.E);
            Assert(game.Mode == GameMode.Action, "E at the unchanged fishing anchor starts the actual fishing action.");
            yield return Capture("fishing_action");
            while (game.Mode == GameMode.Action) yield return null;
            Assert(game.State.fish == fish + game.Config.fishQuantity, "Fishing awards the configured catch after the prop redesign.");
            yield return PositionAt("Wood");
            int wood = game.State.wood;
            yield return Gather("Wood");
            Assert(game.State.wood == wood + game.Config.woodQuantity, "Chopping still awards the configured wood beside the detailed log pile.");
            report.Add("Focused environment verification covers imported art, solid footprints, actor depth, pier access, fishing/chopping rewards and three viewport layouts. Detail captures use the real world with the HUD temporarily hidden.");
        }

        IEnumerator BuildingIdentity()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (var device in new List<InputDevice>(InputSystem.devices))
                if (device != keyboard && (device is Keyboard || device is Mouse || device is Gamepad)) InputSystem.DisableDevice(device);
            if (!keyboard.enabled) InputSystem.EnableDevice(keyboard);
            yield return BeginCampaign("Girl");
            game.State.totalMinutes = 12 * 60;
            game.State.money = game.Config.upgrade1Cost + game.Config.upgrade2Cost + 50;
            var cottage = FindTransform("Cedar Cottage / Condition").GetComponent<SpriteRenderer>();
            for (int level = 0; level < 3; level++)
            {
                if (level > 0)
                {
                    yield return OpenAt("House");
                    Image preview = null;
                    foreach (var picture in game.UI.GetComponentsInChildren<Image>(true))
                        if (picture.name == "Scene" && picture.transform.parent.name == "InteractionArt") preview = picture;
                    Assert(preview != null && preview.sprite.name == "HOTO_Coastal_house" + level, "Repair panel previews the next structural exterior.");
                    yield return Confirm(0);
                    Assert(game.State.houseLevel == level && !game.State.won, "Real repair action advances exterior stage " + level + " while Mom awaits treatment.");
                    Click("CloseModalButton");
                }
                game.SetLocation("Exterior", 0, -1.65f);
                if (level == 0) CheckBuntingAttachments();
                Assert(cottage.sprite.name == "HOTO_Coastal_house" + level, "Upgraded exterior uses structural stage " + level);
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768), new Vector2Int(480, 800) })
                {
                    yield return Resolution(size);
                    yield return Capture("home_stage" + level + "_" + size.x + "x" + size.y);
                }
                yield return Resolution(new Vector2Int(1000, 800));
                yield return ReviewDetail("review_home_stage" + level, new Vector2(.1f, 2.25f), 3.85f);
                yield return PositionAt("DoorEnter");
                yield return Tap(Key.E);
                Assert(game.State.location == "Interior", "Front door stays reachable at exterior stage " + level);
            }
            Assert(game.State.money == 50, "Two structural house upgrades charge their normal prices exactly once.");
            yield return Resolution(new Vector2Int(1280, 720));
            string[] kinds = { "Merchant", "Clinic", "Job" };
            string[] buildings = { "market", "clinic", "workshop" };
            for (int i = 0; i < kinds.Length; i++)
            {
                string kind = kinds[i];
                var root = FindTransform(kind + " Counter");
                var front = FindTransform(kind + " Handcrafted Counter").GetComponent<SpriteRenderer>();
                var owner = FindTransform(kind + " Villager").GetComponent<SpriteRenderer>();
                Assert(front.sprite.name == "HOTO_Coastal_town_" + buildings[i] + "_front", kind + " has its own business-specific stock and counter.");
                Assert(root.Find("Visual/" + kind + " Supply Crate") == null && root.Find("Visual/" + kind + " Stock Cask") == null,
                    kind + " no longer repeats generic crate/barrel dressing.");
                Assert(owner.sortingOrder < front.sortingOrder && owner.enabled, kind + " owner remains behind its themed counter and is present at noon.");
                if (kind == "Merchant")
                {
                    var hoursArt = FindTransform("Merchant Hours Plaque").Find("Timber Frame").GetComponent<SpriteRenderer>();
                    Assert(hoursArt.sprite.name == "HOTO_Coastal_market_hours", "Market hours board uses its textured artwork and centred emblem.");
                    Assert(Mathf.Abs(FindTransform("Merchant Shop Plaque").localPosition.y - 2.56f) < .001f,
                        "Market name board is mounted directly on the canopy valance.");
                }
                if (kind == "Clinic")
                {
                    var hoursArt = FindTransform("Clinic Hours Plaque").Find("Timber Frame").GetComponent<SpriteRenderer>();
                    Assert(hoursArt.sprite.name == "HOTO_Coastal_clinic_hours", "Clinic hours have a textured enamel board with a mounted medical emblem.");
                    Assert(Vector3.Distance(FindTransform("Clinic Shop Plaque").localPosition, new Vector3(0, 2.65f, 0)) < .001f,
                        "Clinic name is centred on its text-only wall plaque.");
                    foreach (string propName in new[] { "Clinic Herb Planter", "Clinic Medical Chest" })
                    {
                        var prop = FindTransform(propName);
                        var art = prop.Find("Visual/" + propName + " Art").GetComponent<SpriteRenderer>();
                        var shadow = prop.Find("Visual/Ground Contact Shadow").GetComponent<SpriteRenderer>();
                        Assert(prop.position.y < 0 && shadow.bounds.center.y < art.bounds.min.y &&
                            Mathf.Abs(art.bounds.min.y - shadow.bounds.max.y) < .02f,
                            propName + " is a separate ground-level object with a foot-aligned contact shadow.");
                    }
                }
                if (kind == "Job")
                {
                    var hoursArt = FindTransform("Job Hours Plaque").Find("Timber Frame").GetComponent<SpriteRenderer>();
                    Assert(hoursArt.sprite.name == "HOTO_Coastal_workshop_hours", "Workshop hours use the textured, supported timber sign.");
                    Assert(Mathf.Abs(FindTransform("Job Opening Hours").localPosition.y - .72f) < .001f,
                        "Workshop status text has clear space below the tool emblem.");
                    Assert(Mathf.Abs(FindTransform("Job Shop Plaque").localPosition.y - 2.67f) < .001f,
                        "Workshop nameplate aligns with its bolted gable mounting.");
                    Assert(Mathf.Abs(owner.transform.localPosition.y - 1.49f) < .001f,
                        "Carpenter placement keeps every supplied pose below the real header.");
                }
                yield return OpenAt(kind);
                Assert(game.ActivePanel == kind, kind + " retains its original interaction.");
                if (kind == "Clinic")
                {
                    int money = game.State.money, medicine = game.State.medicine;
                    yield return ConfirmNpc(1);
                    Assert(game.State.medicine == medicine + 1 && game.State.money == money - game.Config.medicinePrice,
                        "Detailed clinic still sells one medicine for the configured price through the real confirmation button.");
                }
                if (kind == "Job")
                {
                    int money = game.State.money;
                    yield return ConfirmNpc(0);
                    Assert(game.State.money == money + game.Config.jobPay && game.State.jobDay == game.State.Day && !game.CanPerform("Job"),
                        "Detailed workshop pays one configured shift and preserves its once-per-day rule.");
                }
                if (game.Mode == GameMode.Modal) Click("CloseModalButton");
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(480, 800) })
                {
                    yield return Resolution(size);
                    game.SetLocation("Exterior", root.position.x, -2.15f);
                    yield return Capture(buildings[i] + "_" + size.x + "x" + size.y);
                }
                yield return Resolution(new Vector2Int(1000, 960));
                yield return ReviewDetail("review_" + buildings[i], new Vector2(root.position.x + .65f, 1.4f), 3.8f);
                if (kind == "Merchant") CheckMarketHoursSpacing();
                game.State.totalMinutes = 20 * 60;
                game.World.ApplyState();
                yield return ReviewDetail("review_" + buildings[i] + "_closed", new Vector2(root.position.x + .65f, 1.4f), 3.8f);
                Assert(FindTransform(kind + " Opening Hours").GetComponent<TextMesh>().text.Contains("CLOSED"), kind + " textured board retains its live closing notice.");
                if (kind == "Merchant") CheckMarketHoursSpacing();
                game.State.totalMinutes = 12 * 60;
                game.World.ApplyState();
            }
            game.State.totalMinutes = 20 * 60;
            game.SetLocation("Exterior", 19, -2.15f);
            yield return Resolution(new Vector2Int(1280, 720));
            yield return ReviewDetail("review_town_closed", new Vector2(19.4f, 1.4f), 6.6f);
            foreach (string kind in kinds)
                Assert(!FindTransform(kind + " Villager").GetComponent<SpriteRenderer>().enabled &&
                    FindTransform(kind + " Opening Hours").GetComponent<TextMesh>().text.Contains("CLOSED"), kind + " retains closed-hour behavior and side notice.");
            report.Add("Verified actual upgrade callbacks, preview art, all three exteriors, reachable doors, themed stock, residents, shop interactions and closing notices. Detail screenshots frame the actual world with HUD temporarily hidden; other captures use regular gameplay framing.");
        }

        void CheckMarketHoursSpacing()
        {
            var plaque = FindTransform("Merchant Hours Plaque");
            var text = plaque.Find("Merchant Opening Hours").GetComponent<MeshRenderer>().bounds;
            // The basket ends at row 55 and the chalkboard face at row 80 of the 100px artwork.
            float basketBottom = plaque.TransformPoint(new Vector3(0, .90f, 0)).y;
            float panelBottom = plaque.TransformPoint(new Vector3(0, .40f, 0)).y;
            Assert(basketBottom - text.max.y > .045f && text.min.y > panelBottom,
                "The market hours sit below the basket with a visible gap and stay on the chalkboard.");
        }

        IEnumerator MotherRecovery()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (var device in new List<InputDevice>(InputSystem.devices))
                if (device != keyboard && (device is Keyboard || device is Mouse || device is Gamepad)) InputSystem.DisableDevice(device);
            if (!keyboard.enabled) InputSystem.EnableDevice(keyboard);
            keyboard.MakeCurrent();
            yield return BeginCampaign("Girl");
            var face = FindTransform("Mom Head").GetComponent<SpriteRenderer>();
            var blanket = FindTransform("Breathing Blanket").GetComponent<SpriteRenderer>();
            float neckRight = face.bounds.min.x + face.bounds.size.x * 122f / 124f;
            float neckOverlap = neckRight - blanket.bounds.min.x;
            Assert(neckOverlap > .07f && neckOverlap < .10f && blanket.sortingOrder > face.sortingOrder,
                "Blanket overlaps the neck by seven source pixels and renders in front of Mom's head.");
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768), new Vector2Int(480, 800), new Vector2Int(640, 480) })
            {
                yield return Resolution(size);
                yield return PositionAt("Mom");
                yield return Capture("bed_neck_seam_" + size.x + "x" + size.y);
            }
            yield return Resolution(new Vector2Int(1280, 720));
            var drip = FindTransform("Roof Drip");
            var moon = FindTransform("Moonlit Coast").GetComponent<SpriteRenderer>();
            var table = FindTransform("Walnut Table and Flowers");
            var pendulum = FindTransform("Cottage Pendulum");
            var hourHand = FindTransform("Cottage Hour Hand");
            var minuteHand = FindTransform("Cottage Minute Hand");
            var previousWeather = game.State.weather;
            game.State.totalMinutes = 12 * 60;
            for (int level = 0; level <= 2; level++)
            {
                game.State.houseLevel = level;
                game.SetLocation("Interior", 0, -2.15f);
                yield return Frames(3);
                string stage = level == 0 ? "" : level.ToString();
                Assert(FindTransform("Timber Room & Woven Rug").GetComponent<SpriteRenderer>().sprite.name == "HOTO_Coastal_room" + stage &&
                    blanket.sprite.name == "HOTO_Coastal_blanket" + stage && blanket.bounds.Intersects(face.bounds),
                    "Room and breathing blanket match house level " + level + " and overlap Mom's neck.");
                Assert(moon.sprite.name == "HOTO_Coastal_home_night" + stage && moon.color.a < .4f &&
                    drip.gameObject.activeSelf == (level == 0), "Daylight and roof repair match level " + level);
                Assert(table.gameObject.activeInHierarchy == (level == 2) && pendulum.gameObject.activeInHierarchy == (level == 2),
                    "Freestanding table and clock appear only after the final repair.");
                if (level == 2)
                {
                    game.State.totalMinutes = 10 * 60 + 8;
                    game.World.ApplyState();
                    Assert(Mathf.Abs(Mathf.DeltaAngle(hourHand.localEulerAngles.z, -304f)) < .1f &&
                        Mathf.Abs(Mathf.DeltaAngle(minuteHand.localEulerAngles.z, -48f)) < .1f,
                        "The wall clock follows campaign time after a jump.");
                    Quaternion start = pendulum.localRotation;
                    yield return new WaitForSecondsRealtime(.24f);
                    Quaternion middle = pendulum.localRotation;
                    yield return new WaitForSecondsRealtime(.24f);
                    Assert(Quaternion.Angle(start, middle) > .2f || Quaternion.Angle(middle, pendulum.localRotation) > .2f,
                        "The brass pendulum swings while the game runs.");
                }
                yield return Capture("family_interior_" + level);
                if (level == 0)
                {
                    game.State.weather = Weather.Rainy;
                    game.State.totalMinutes = 21 * 60;
                    yield return new WaitForSecondsRealtime(HotoWeatherVisuals.TransitionSeconds);
                    float until = Time.realtimeSinceStartup + 3;
                    while (drip.localScale.y < .09f && Time.realtimeSinceStartup < until) yield return null;
                    Assert(drip.localScale.y >= .09f && moon.color.a > .99f, "Rain drips into the pail under a moonlit window.");
                    yield return Capture("family_interior_rain", false);
                    game.State.totalMinutes = 12 * 60;
                    game.State.weather = previousWeather;
                    yield return new WaitForSecondsRealtime(HotoWeatherVisuals.TransitionSeconds);
                }
            }
            game.State.money = game.Config.cureCost;
            game.State.houseLevel = 0; game.State.totalMinutes = GameSimulation.HoursFor("Clinic").Opens;
            yield return OpenAt("Clinic");
            yield return ConfirmNpc(0);
            Assert(game.State.cured && !game.State.terminal && game.State.money == 0, "Real clinic treatment restores Mom before house completion and charges once.");
            Assert(!face.gameObject.activeSelf && !blanket.gameObject.activeSelf, "Treatment removes the bed head and blanket immediately.");
            Assert(!FindTransform("Mom and Bed").GetComponent<HotoTarget>().enabled, "The empty bed no longer offers care interactions.");
            Assert(!game.CanPerform("Feed") && !game.CanPerform("Medicine"), "Cured Mom rejects both daily care actions.");
            Click("CloseModalButton");
            var mom = FindTransform("Healthy Mom");
            var art = mom.Find("Visual").GetComponent<SpriteRenderer>();
            float visibleHeight = art.transform.lossyScale.y * 513 / art.sprite.pixelsPerUnit;
            foreach (var (name, pixels) in new[] { ("Merchant Villager", 186), ("Clinic Villager", 187) })
            {
                var owner = FindTransform(name).GetComponent<SpriteRenderer>();
                float ownerHeight = owner.transform.lossyScale.y * pixels / owner.sprite.pixelsPerUnit;
                Assert(Mathf.Abs(visibleHeight - ownerHeight) < .02f, "Mom matches the visible height of " + name);
            }
            Assert(Resources.LoadAll<Sprite>("Characters/mom-idle").Length == 6, "All six supplied full-body idle poses are available in the Windows player.");
            game.SetLocation("Exterior", 2.4f, -1.65f);
            var seen = new HashSet<string>();
            var sequence = new List<string>();
            Vector3 feet = mom.position;
            float deadline = Time.realtimeSinceStartup + 6;
            while (sequence.Count < 8 && Time.realtimeSinceStartup < deadline)
            {
                string pose = art.sprite.name;
                if (sequence.Count == 0 || sequence[sequence.Count - 1] != pose)
                {
                    if (sequence.Count > 0)
                    {
                        int previous = int.Parse(sequence[sequence.Count - 1].Substring(9));
                        Assert(pose == "mom_idle_" + ((previous + 1) % 6).ToString("00"), "Full-body Mom plays every idle pose in source order, including the loop seam.");
                    }
                    sequence.Add(pose); seen.Add(pose);
                }
                Assert(Vector3.Distance(mom.position, feet) < .001f, "Mom's feet stay anchored during the six-pose idle loop.");
                yield return null;
            }
            Assert(seen.Count == 6 && sequence.Count >= 8, "The live idle loop includes all six supplied poses and wraps continuously.");
            report.Add("Observed Mom idle sequence: " + string.Join(", ", sequence));
            foreach (int day in new[] { 0, 1440 })
            foreach (float minute in new[] { 0, 359.99f, 360, 1139.99f, 1140, 1439.99f })
            {
                game.State.totalMinutes = day + minute;
                bool outside = minute >= 360 && minute < 1140;
                game.SetLocation(outside ? "Exterior" : "Interior", 0, -1.7f);
                Assert(mom.parent.name == (outside ? "Outdoor" : "House Interior") && mom.gameObject.activeInHierarchy,
                    "Cured Mom appears in the scheduled region at " + (day + minute));
                Assert(Mathf.Abs(mom.position.x - (outside ? 3.6f : 2.2f)) < .001f, "Mom uses her home-side or stove-side position.");
                Assert(!face.gameObject.activeSelf && !blanket.gameObject.activeSelf, "Bedridden art stays removed across day and night transitions.");
            }
            game.State.totalMinutes = 12 * 60;
            game.State.mealCoverage = game.State.medicineCoverage = -999;
            game.State.tutorialTasks = 0;
            var tasks = new List<HotoTask>(); HotoTaskList.Build(game.State, tasks);
            Assert(!tasks.Exists(t => t.Title.Contains("Mom")), "Completed treatment suppresses all Mom care tutorial and urgent tasks.");
            game.UI.Refresh();
            foreach (var text in game.UI.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (text.name == "MomCare") Assert(text.text == "Healthy and independent", "HUD no longer displays Mom's meal or medicine timers.");
            yield return OpenAt("Mom");
            Assert(FindText("ModalBody").text == "I'm feeling so much better. Thank you for looking after me.",
                "Healthy Mom says the shortened thank-you.");
            foreach (var button in game.UI.GetComponentsInChildren<Button>(true))
                if (button.name.StartsWith("ConfirmActionButton")) Assert(!button.gameObject.activeInHierarchy, "Healthy Mom's conversation has no feed or medicine actions.");
            yield return Capture("healthy_mom_conversation");
            Click("CloseModalButton");
            game.PauseGame(); game.SaveAndMenu(); game.ContinueGame();
            Assert(game.State.cured && !face.gameObject.activeSelf && !blanket.gameObject.activeSelf && mom.parent.name == "Outdoor", "Continue restores healthy Mom from saved treatment and time.");
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768), new Vector2Int(480, 800), new Vector2Int(640, 480) })
            {
                yield return Resolution(size);
                string suffix = size.x + "x" + size.y;
                game.State.totalMinutes = 12 * 60;
                game.SetLocation("Exterior", 2.4f, -1.65f);
                yield return Capture("healthy_mom_outside_" + suffix);
                game.SetLocation("Interior", 0, -1.7f);
                Assert(!mom.gameObject.activeInHierarchy, "No indoor Mom duplicate during daytime at " + suffix);
                yield return Capture("empty_mom_bed_day_" + suffix);
                game.State.totalMinutes = 20 * 60;
                game.World.ApplyState(); game.UI.Refresh();
                yield return Capture("healthy_mom_stove_" + suffix);
                yield return OpenAt("Mom");
                CheckLayout("InteractionModal", "healthy Mom conversation " + suffix);
                yield return Capture("healthy_mom_talk_" + suffix);
                Click("CloseModalButton");
                game.SetLocation("Exterior", 3.6f, -1.65f);
                Assert(!mom.gameObject.activeInHierarchy, "No outdoor Mom duplicate overnight at " + suffix);
            }
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768), new Vector2Int(480, 800) })
            {
                yield return Resolution(size);
                foreach (bool open in new[] { true, false })
                {
                    game.State.totalMinutes = open ? 12 * 60 : 20 * 60;
                    game.SetLocation("Exterior", 19, -.8f);
                    foreach (string kind in new[] { "Merchant", "Clinic", "Job" })
                    {
                        Transform notice = FindTransform(kind + " Opening Hours");
                        Assert(notice.parent.name == kind + " Hours Plaque" && notice.parent.Find("Timber Frame") != null && notice.parent.Find("Iron Nail") != null,
                            kind + " hours have their own framed physical sign.");
                        Assert(FindTransform(kind + " Hours Sign").position.x > FindTransform(kind + " Counter").position.x + 3,
                            kind + " hours stand beside the shop and clear its central emblem.");
                        var hours = GameSimulation.HoursFor(kind);
                        Assert(notice.GetComponent<TextMesh>().text == (open ? hours.OpenNotice : hours.ClosedNotice), kind + " physical notice follows operating status.");
                    }
                    yield return Capture("physical_shop_signs_" + (open ? "open_" : "closed_") + size.x + "x" + size.y);
                }
            }
            report.Add("Focused recovery verification covers treatment, independent needs, save/continue, six-pose idle playback, exact day/night boundaries, physical shop notices and responsive captures.");
        }

        IEnumerator CheckWildlife()
        {
            yield return BeginCampaign("Boy");
            game.State.totalMinutes = 12 * 60;
            game.SetLocation("Exterior", 0, -2.5f);
            var wildlife = game.World.transform.Find("Outdoor/Wildlife");
            Assert(wildlife.childCount >= HotoWildlifeHabitats.All.Length, "The outdoor world builds every wildlife habitat.");
            SpriteRenderer AnimalArt(string name) => wildlife.Find(name + "/Animal Sprite").GetComponent<SpriteRenderer>();
            Transform deer = wildlife.Find("Woodland Deer");
            Transform cat = wildlife.Find("Market Cat");
            var pigeon = AnimalArt("Workshop Pigeon");
            var chicken = AnimalArt("West Garden Chicken");
            var owl = game.World.transform.Find("Outdoor/Forest/Woodland Owl/Animal Sprite").GetComponent<SpriteRenderer>();
            var firefly = AnimalArt("West Garden Firefly");
            var deerArt = AnimalArt("Woodland Deer");
            var crab = AnimalArt("West Strand Crab");

            Assert(deerArt.enabled && chicken.enabled && crab.enabled && pigeon.enabled &&
                !owl.enabled && !firefly.enabled, "Daytime wildlife spans the forest, garden, beach and town.");
            Assert(wildlife.Find("Nearshore Fish") == null && wildlife.Find("Offshore Fish") == null,
                "The beach has no permanent fish sprites above the water.");
            Vector3 startDeer = deer.position;
            yield return new WaitForSecondsRealtime(.55f);
            Assert(Vector3.Distance(startDeer, deer.position) > .06f, "Forest animals roam during exploration.");
            game.PauseGame();
            startDeer = deer.position;
            Sprite pausedPose = deerArt.sprite;
            yield return new WaitForSecondsRealtime(.33f);
            Assert(deer.position == startDeer && deerArt.sprite == pausedPose, "Wildlife motion and animation freeze while paused.");
            game.ResumeGame();

            startDeer = deer.position;
            float pursuitSide = startDeer.x < -17.85f ? 1 : -1;
            game.SetLocation("Exterior", startDeer.x + pursuitSide * 1.15f, startDeer.y);
            Vector3 player = game.World.PlayerTransform.position;
            yield return new WaitForSecondsRealtime(.35f);
            Assert(Vector3.Distance(deer.position, player) > Vector3.Distance(startDeer, player) + .23f,
                "A deer retreats from an approaching player.");
            bool hidFromPursuit = false;
            for (int step = 0; step < 8 && !hidFromPursuit; step++)
            {
                startDeer = deer.position;
                game.SetLocation("Exterior", startDeer.x + pursuitSide * .54f, startDeer.y);
                player = game.World.PlayerTransform.position;
                yield return new WaitForSecondsRealtime(.34f);
                hidFromPursuit = !deerArt.enabled;
                Assert(hidFromPursuit || Vector3.Distance(deer.position, player) > Vector3.Distance(startDeer, player) + .20f,
                    "The deer keeps gaining distance or takes cover during continued pursuit, step " + (step + 1) + ".");
            }

            Vector3 startCat = cat.position;
            game.SetLocation("Exterior", startCat.x + (startCat.x < 14.4f ? 1.28f : -1.28f), startCat.y);
            player = game.World.PlayerTransform.position;
            yield return new WaitForSecondsRealtime(.55f);
            Assert(Vector3.Distance(cat.position, player) < Vector3.Distance(startCat, player) - .21f,
                "The market cat approaches and greets the player.");

            Vector3 pigeonFoot = pigeon.transform.parent.position;
            game.SetLocation("Exterior", pigeonFoot.x, pigeonFoot.y - .35f);
            float maxLift = 0;
            float flightStart = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - flightStart < 2.95f)
            {
                maxLift = Mathf.Max(maxLift, pigeon.transform.localPosition.y);
                yield return null;
            }
            Assert(maxLift > 2.9f && Mathf.Abs(pigeonFoot.x - pigeon.transform.parent.position.x) > 5f &&
                Mathf.Abs(pigeon.transform.localPosition.y) < .01f, "A startled pigeon flies high and lands several world units away.");

            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return CheckShoreMotion();
            CheckDolphinBreaches();

            game.State.totalMinutes = 22 * 60;
            game.SetLocation("Exterior", 0, -2.15f);
            bool hasSleepingPose = false;
            for (int i = 0; i < HotoWildlifeArt.FrameCount; i++)
                hasSleepingPose |= chicken.sprite == HotoWildlifeArt.Frame(WildlifeSpecies.Chicken, WildlifePose.Sleeping, i);
            Assert(!deerArt.enabled && !crab.enabled && !pigeon.enabled && owl.enabled && firefly.enabled && chicken.enabled &&
                hasSleepingPose,
                "Night schedules hide daytime wildlife, put garden chickens to sleep and bring out owls and fireflies.");
            Vector3 sleepingFoot = chicken.transform.parent.position;
            Vector3 firstPerch = owl.transform.position;
            var perches = game.World.transform.Find("Outdoor/Forest").GetComponentsInChildren<Transform>();
            Transform nextPerch = null;
            bool firstPerchIsBranch = false;
            foreach (var perch in perches)
            {
                if (perch.name != "Owl Perch" || perch.parent.Find("Owl Perch Branch") == null) continue;
                if (Vector3.Distance(perch.position, firstPerch) < .001f) firstPerchIsBranch = true;
                else nextPerch = perch;
            }
            Assert(firstPerchIsBranch && nextPerch != null, "The owl starts on a branch anchored to an oak and has a second tree perch.");
            yield return new WaitForSecondsRealtime(.65f);
            Assert(chicken.transform.parent.position == sleepingFoot, "A sleeping chicken stays in its roost.");
            Assert(owl.transform.position == firstPerch, "The owl stays still while perched.");
            float owlDeadline = Time.realtimeSinceStartup + HotoOwl.PerchSeconds + HotoOwl.FlightSeconds;
            bool flyingBetweenTrees = false;
            while (Vector3.Distance(owl.transform.position, nextPerch.position) > .001f && Time.realtimeSinceStartup < owlDeadline)
            {
                if (owl.transform.position.y > firstPerch.y + .55f) flyingBetweenTrees = true;
                yield return null;
            }
            Assert(flyingBetweenTrees && Vector3.Distance(owl.transform.position, nextPerch.position) < .001f,
                "After a long perch the owl flies to the second tree and rests on its branch.");

            game.State.totalMinutes = (24 + 8) * 60;
            game.World.ApplyState();
            Assert(deerArt.enabled && crab.enabled && pigeon.enabled && !owl.enabled && !firefly.enabled,
                "Skipping to the next morning restores the daytime wildlife immediately.");
            Assert(wildlife.GetComponentsInChildren<Collider2D>().Length == 0, "Wildlife stays clear of movement and interaction physics.");
        }

        void CheckDolphinBreaches()
        {
            var reef = game.World.transform.Find("Outdoor/Beach/Dolphins");
            var body = reef.Find("Dolphin").GetComponent<SpriteRenderer>();
            var takeoff = reef.Find("Takeoff Splash").GetComponent<SpriteRenderer>();
            var landing = reef.Find("Landing Splash").GetComponent<SpriteRenderer>();
            var dolphins = game.World.Dolphins;
            dolphins.Animate(0);
            Assert(!body.enabled && !takeoff.enabled && !landing.enabled, "The dolphin is completely submerged between breaches.");
            foreach (float start in new[] { HotoDolphins.FirstBreachSeconds, HotoDolphins.SecondBreachSeconds })
            {
                dolphins.Animate(start + .22f);
                Vector3 rising = body.transform.position;
                Sprite firstSplash = takeoff.sprite;
                Assert(body.enabled && takeoff.enabled && !landing.enabled, "The dolphin emerges with a takeoff splash.");
                dolphins.Animate(start + HotoDolphins.BreachSeconds * .5f);
                Assert(body.enabled && body.transform.position.y > rising.y + .35f && takeoff.sprite != firstSplash,
                    "The dolphin travels upward through its breach as splash frames play.");
                dolphins.Animate(start + 1.21f);
                Assert(!body.enabled && !takeoff.enabled && landing.enabled &&
                    Mathf.Abs(landing.transform.position.x - takeoff.transform.position.x) > 1.8f,
                    "The dolphin submerges with a separate landing splash farther out.");
                dolphins.Animate(start + 2.2f);
                Assert(!body.enabled && !takeoff.enabled && !landing.enabled, "Spray clears and the dolphin stays submerged.");
            }
        }

        IEnumerator WildlifeReviewScreens()
        {
            yield return Resolution(new Vector2Int(1280, 720));
            game.State.totalMinutes = 12 * 60;
            game.SetLocation("Exterior", -27.5f, -2.3f);
            game.PauseGame();
            game.World.Dolphins.Animate(0);
            yield return ReviewDetail("wildlife_beach", new Vector2(-25.9f, 1.45f), 4.05f);
            game.World.Dolphins.Animate(HotoDolphins.FirstBreachSeconds + .48f);
            yield return ReviewDetail("wildlife_dolphin_breach", new Vector2(-29.25f, 2.65f), 1.95f);
            game.World.Dolphins.Animate(HotoDolphins.FirstBreachSeconds + 1.22f);
            yield return ReviewDetail("wildlife_dolphin_landing", new Vector2(-29.25f, 2.65f), 1.95f);
            game.ResumeGame();
            game.SetLocation("Exterior", -14, -2.55f);
            yield return ReviewDetail("wildlife_forest", new Vector2(-15.4f, .02f), 3.65f);
            game.SetLocation("Exterior", 0, -2.55f);
            yield return ReviewDetail("wildlife_garden", new Vector2(1, .74f), 3.75f);
            game.SetLocation("Exterior", 19, -2.55f);
            yield return ReviewDetail("wildlife_town", new Vector2(17.6f, .46f), 3.8f);
            game.State.totalMinutes = 22 * 60;
            game.SetLocation("Exterior", 0, -2.55f);
            yield return ReviewDetail("wildlife_garden_night", new Vector2(-1.4f, -.62f), 2.35f);
            game.SetLocation("Exterior", -14, -2.55f);
            yield return ReviewDetail("wildlife_forest_night", new Vector2(-15.4f, .02f), 3.65f);
        }

        IEnumerator WalkAcrossHome(Mouse mouse, Vector2 destination, string description)
        {
            Vector2 screen = game.World.WorldCamera.WorldToScreenPoint(destination);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(MouseButton.Left));
            yield return Frames(2);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
            float deadline = Time.realtimeSinceStartup + 6;
            var player = game.World.PlayerTransform;
            while (Vector2.Distance(player.position, destination) > .06f && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return Frames(3);
            Assert(Vector2.Distance(player.position, destination) < .09f,
                description + " by click-to-walk, reached " + player.position + " for " + destination);
        }

        IEnumerator HomeFurnishings()
        {
            yield return Resolution(new Vector2Int(1280, 720));
            yield return BeginCampaign("Girl");
            var mouse = InputSystem.AddDevice<Mouse>("CottageTestMouse");
            var player = game.World.PlayerTransform;
            var table = FindTransform("Walnut Table").GetComponent<BoxCollider2D>();
            var board = FindTransform("Household Improvement Board").GetComponent<BoxCollider2D>();
            var drawing = FindTransform("Cottage Improvement Plan").GetComponent<SpriteRenderer>();
            var bucket = FindTransform("Water Bucket").GetComponent<BoxCollider2D>();
            var momBed = FindTransform("Mom and Bed").GetComponent<BoxCollider2D>();
            var stove = FindTransform("Cooking Point").GetComponent<BoxCollider2D>();
            var pot = FindTransform("Floor Flowerpot").GetComponent<BoxCollider2D>();
            var fire = FindTransform("Firebox").GetComponent<SpriteRenderer>();
            var ray = Array.Find(game.World.GetComponentsInChildren<SpriteRenderer>(true),
                r => r.name == "Weather window ray" && r.transform.parent.name == "House Interior");
            game.State.weather = Weather.Sunny;
            game.State.totalMinutes = 9 * 60;
            foreach (int level in new[] { 0, 1, 2 })
            {
                game.State.houseLevel = level;
                game.SetLocation("Interior", 0, -2.15f);
                yield return Frames(4);
                Assert(table.gameObject.activeInHierarchy == (level == 2) && pot.gameObject.activeInHierarchy == (level == 1),
                    "Only the visible furniture blocks level " + level);
                Assert(bucket.gameObject.activeInHierarchy == (level == 0), "Bucket collision follows the leak.");
                foreach (var item in new[] { bucket, momBed, stove, board })
                {
                    if (!item.gameObject.activeInHierarchy) continue;
                    Vector2 edge = item.transform.position;
                    game.SetLocation("Interior", edge.x, .45f);
                    Assert(player.position.y <= edge.y - .25f, "Loaded positions clear " + item.name);
                    game.SetLocation("Interior", edge.x, -1.15f);
                    yield return Hold(.6f, Key.W);
                    Assert(player.position.y <= edge.y - .23f && player.position.y > edge.y - .36f,
                        "Feet stop at the front of " + item.name + " at level " + level);
                }
                game.SetLocation("Interior", 0, -2.15f);
                string plan = level == 0 ? "board" : "board" + level;
                var momBoard = FindTransform("Mom's Headboard").GetComponent<SpriteRenderer>();
                var cotBoard = FindTransform("Child's Headboard").GetComponent<SpriteRenderer>();
                string expectedBoard = "HOTO_Coastal_headboard" + (level == 0 ? "" : level.ToString());
                Assert(momBoard.sprite.name == expectedBoard &&
                    cotBoard.sprite == momBoard.sprite && cotBoard.flipX && !momBoard.flipX,
                    "Both headboards face the pillows and match house level " + level);
                Assert(drawing.sprite.name == "HOTO_Coastal_" + plan, "The board shows the current cottage at level " + level);
                yield return Capture("cottage_" + level);
                foreach (float offset in new[] { -.59f, .59f })
                {
                    game.SetLocation("Interior", board.transform.position.x + offset, -1.45f);
                    yield return Hold(.45f, Key.W);
                    Assert(Mathf.Abs(player.position.y - (board.transform.position.y - .25f)) < .06f &&
                        game.World.NearestKind == "House", "Board edge blocks walking and offers repairs at " + offset);
                }
                game.SetLocation("Interior", 0, -2.15f);
                var before = fire.sprite;
                yield return new WaitForSecondsRealtime(.25f);
                Assert(fire.sprite != before, "Fire animates at level " + level);
                if (level > 0)
                {
                    var obstacle = level == 1 ? pot : table;
                    Vector2 foot = obstacle.transform.position;
                    game.SetLocation("Interior", foot.x, foot.y + .05f);
                    Assert(player.position.y <= foot.y - .25f, "Old save clears " + obstacle.name);
                    game.SetLocation("Interior", foot.x, -.95f);
                    yield return Hold(.6f, Key.W);
                    Assert(player.position.y <= foot.y - .23f && player.position.y >= foot.y - .35f,
                        "Walking up stops at the front of " + obstacle.name);
                    yield return Capture("contact_" + level);
                    game.SetLocation("Interior", -2.25f, -.62f);
                    yield return WalkAcrossHome(mouse, new Vector2(3.10f, -.62f), "Pass in front of " + obstacle.name);
                }
                game.SetLocation("Interior", 0, -2.15f);
                foreach (var kind in new[] { "Storage", "Mom", "Cook", "House", "Sleep", "DoorExit" })
                {
                    var target = Array.Find(game.World.GetComponentsInChildren<HotoTarget>(), t => t.Kind == kind && t.enabled);
                    yield return WalkAcrossHome(mouse, target.WorldAnchor, "Level " + level + " " + kind);
                    Assert(game.World.NearestKind == kind, kind + " offers its prompt after walking there.");
                }
                yield return WalkAcrossHome(mouse, new Vector2(.23f, -.34f), "Stand in the window light");
                Assert(ray.enabled && ray.sortingOrder > player.Find("Visual").GetComponent<SortingGroup>().sortingOrder &&
                    ray.sortingOrder > FindTransform("Walnut Table and Flowers").GetComponent<SpriteRenderer>().sortingOrder,
                    "Cottage ray draws across the player and furnishings.");
                yield return Capture("window_light_" + level);
            }
            game.PauseGame();
            var pausedFire = fire.sprite;
            yield return new WaitForSecondsRealtime(.25f);
            Assert(fire.sprite == pausedFire, "Pause freezes the fire.");
            yield return Capture("pause");
            yield return Resolution(new Vector2Int(640, 800));
            yield return Capture("pause_portrait");
            InputSystem.RemoveDevice(mouse);
        }

        IEnumerator CheckLanguagePicker()
        {
            Click("TitleSettingsButton");
            yield return new WaitForSecondsRealtime(.4f);
            Click("LanguageDropdown");
            yield return Capture("language-list");
            yield return Tap(Key.Escape);
            Assert(game.UI.SettingsOpen && GameObject.Find("LanguageMenu") == null, "Escape dismisses only the list.");
            for (int i = 1; i <= HotoLanguage.Codes.Length; i++)
            {
                int index = i % HotoLanguage.Codes.Length;
                Click("LanguageDropdown");
                var option = FindButton("Language_" + HotoLanguage.Codes[index], true);
                Assert(option.GetComponentInChildren<TextMeshProUGUI>().text == HotoLanguage.Names[index], "Native language label " + index);
                Click(option.name);
                yield return Frames(2);
                var text = FindText("SettingsTitle");
                text.ForceMeshUpdate();
                Assert(game.Language.Index == index && text.GetParsedText() == game.Language.PreprocessText("Settings") &&
                    (index == 0 || text.GetParsedText() != "Settings"), "Live settings translation " + text.GetParsedText());
                yield return Capture("settings-" + HotoLanguage.Codes[index]);
            }
            Click("SettingsBackButton");
            yield return new WaitForSecondsRealtime(.3f);
        }

        IEnumerator RevealBook(string prefix)
        {
            Assert(game.EndingPage && !game.WorldRunning && GameObject.Find("CampaignEnding") == null, "Score waits for the ending illustration.");
            var photo = game.UI.transform.Find("HotoCanvas/OpeningStory/PhotoMount/Illustration").GetComponent<Image>().sprite;
            Assert(photo.name == "HOTO_Coastal_" + game.EndingArt && FindText("Narration").text == game.EndingLine, "Correct ending and caption.");
            yield return new WaitForSecondsRealtime(.45f);
            yield return Capture(prefix + "-illustration");
            CheckPaperText("Narration");
            Click("OpeningStory");
            yield return Frames(3);
            var book = game.UI.transform.Find("HotoCanvas/CampaignEnding/EndingCard/ResponsiveViewport/ResponsiveContent/LeftPage/EndingArtwork/EndingIllustration/Picture");
            Assert(!game.EndingPage && book.gameObject.activeInHierarchy && book.GetComponent<Image>().sprite == photo,
                "One tap reveals the score and the same photograph.");
        }

        IEnumerator LocalizedCampaigns()
        {
            UnityEngine.Rendering.SplashScreen.Stop(UnityEngine.Rendering.SplashScreen.StopBehavior.StopImmediate);
            yield return Resolution(new Vector2Int(1280, 720));
            for (int i = 1; i < HotoLanguage.Codes.Length; i++)
            {
                string code = HotoLanguage.Codes[i];
                game.MainMenu();
                game.UI.OpenDiary(false, true);
                Click("TitleSettingsButton");
                yield return new WaitForSecondsRealtime(.4f);
                Click("LanguageDropdown");
                Click("Language_" + code);
                Click("SettingsBackButton");
                yield return new WaitForSecondsRealtime(.4f);
                Click("NewGameButton");
                Click("EasyButton");
                bool win = (i % 2 == 1);
                Click(win ? "ChooseBoyButton" : "ChooseGirlButton");
                yield return new WaitForSecondsRealtime(.4f);
                CheckTranslation("Narration");
                ReadOpening();
                Click("StartTutorialButton");
                yield return new WaitForSecondsRealtime(.4f);
                CheckTranslation("Instruction");
                CheckTranslation("PracticeStep");
                yield return Capture("practice-" + code);
                Click("LeaveTutorialButton");
                yield return Frames(3);
                yield return OpenAt("Mom");
                yield return new WaitForSecondsRealtime(.4f);
                yield return Capture("care-" + code);
                Click("CloseModalButton");
                game.PauseGame();
                Click("PausedSettingsButton");
                yield return new WaitForSecondsRealtime(.4f);
                Assert(game.Language.Index == i, "Pause retained language " + code);
                CheckTranslation("SettingsTitle");
                Click("LanguageDropdown");
                Click("Language_en");
                var title = FindText("SettingsTitle");
                title.ForceMeshUpdate();
                Assert(title.GetParsedText() == "Settings", "Language can be reset during pause.");
                Click("LanguageDropdown");
                Click("Language_" + code);
                CheckTranslation("SettingsTitle");
                Click("SettingsBackButton");
                yield return new WaitForSecondsRealtime(.4f);
                game.ResumeGame();
                foreach (DailyEvent day in Enum.GetValues(typeof(DailyEvent)))
                {
                    if (day == DailyEvent.None) continue;
                    game.State.dailyEvent = day;
                    var info = game.Sim.EventInfo;
                    Assert(game.Language.PreprocessText(info.Title) != info.Title &&
                        game.Language.PreprocessText(info.Effect) != info.Effect, code + " event " + day);
                }
                game.State.dailyEvent = DailyEvent.None;
                foreach (int coins in new[] { 1, 1250 })
                {
                    string amount = HotoText.CoinAmount(coins);
                    string deposit = game.Language.PreprocessText("Deposited " + amount + ".");
                    Assert(!deposit.Contains("Deposited") && deposit.Contains(coins.ToString("N0")),
                        "Localized amount " + deposit);
                }
                game.State.terminal = true;
                game.State.won = win;
                game.State.cured = win;
                game.State.houseLevel = win ? 2 : 0;
                yield return Frames(3);
                CheckTranslation("Narration");
                yield return RevealBook(code);
                yield return Capture("journal-" + code);
            }
        }

        void CheckTranslation(string name)
        {
            var label = FindText(name);
            label.ForceMeshUpdate();
            var expected = game.Language.PreprocessText(label.text);
            Assert(!label.isTextTruncated && label.GetParsedText() == expected && expected != label.text,
                $"{name} translated and fits ({HotoLanguage.Codes[game.Language.Index]}): {label.GetParsedText()}");
        }

        IEnumerator DifficultyScreens()
        {
            UnityEngine.Rendering.SplashScreen.Stop(UnityEngine.Rendering.SplashScreen.StopBehavior.StopImmediate);
            yield return Resolution(new Vector2Int(1280, 720));
            game.UI.OpenDiary(false, true);
            yield return CheckLanguagePicker();
            Click("HowToPlayButton");
            yield return Capture("how-to-play");
            CheckLayout("HowToPlay", "How to Play");
            Click("CloseModalButton");
            Click("NewGameButton");
            Assert(game.Mode == GameMode.DifficultyChoice, "Difficulty precedes character choice.");
            Assert(EventSystem.current.currentSelectedGameObject == FindButton("EasyButton", true).gameObject, "Easy has initial focus.");
            yield return Tap(Key.Tab);
            Assert(EventSystem.current.currentSelectedGameObject == FindButton("MediumButton", true).gameObject, "Tab focuses Medium.");
            yield return Capture("difficulty");
            CheckLayout("DifficultyChoice", "Difficulty");
            Click("CompareButton");
            yield return Capture("compare");
            CheckLayout("CompareDifficulty", "Comparison");
            Click("CompareBackButton");
            Click("MediumButton");
            yield return Tap(Key.Escape);
            Assert(game.Mode == GameMode.DifficultyChoice, "Esc returns to difficulty without starting a save.");
            Click("MediumButton");
            Click("BackButton");
            Click("HardButton");
            yield return Capture("characters");
            CheckLayout("CharacterChoice", "Characters");
            Click("ChooseGirlButton");
            foreach (string page in new[] { "forest", "mom", "house", "debt", "girl" })
            {
                yield return new WaitForSecondsRealtime(.45f);
                if (page == "mom") yield return Tap(Key.Escape);
                Assert(game.Mode == GameMode.Opening && game.StoryPage.Art == page, "Forward-only page " + page);
                yield return Capture("story-" + page);
                CheckPaperText("Narration");
                if (page == "forest")
                {
                    yield return Resolution(new Vector2Int(800, 600));
                    yield return Capture("story-wrapped");
                    CheckPaperText("Narration");
                    Assert(FindText("Narration").textInfo.lineCount > 1, "The narrow caption exercises wrapping.");
                    yield return Resolution(new Vector2Int(1280, 720));
                }
                var tap = new PointerEventData(EventSystem.current)
                {
                    button = PointerEventData.InputButton.Left,
                    position = page == "debt" ? ScreenRect(FindText("TapHint").rectTransform).center :
                        new Vector2(Screen.width * .35f, Screen.height * .6f)
                };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(tap, hits);
                Assert(hits.Count > 0 && hits[0].gameObject.name == "OpeningStory", "Pointer reaches story on " + page);
                ExecuteEvents.Execute(hits[0].gameObject, tap, ExecuteEvents.pointerClickHandler);
            }
            yield return Tap(Key.Escape);
            Assert(game.Mode == GameMode.TutorialChoice, "Escape cannot dismiss the tutorial decision.");
            yield return PracticeMorning();
            var state = game.State;
            Assert(state.difficulty == Difficulty.Hard && state.sharkBalance > 0 && state.mortgageBalance > 0,
                "Hard starts both debts.");
            game.PauseGame();
            yield return Capture("pause");
            CheckLayout("PauseScreen", "Pause");
            Click("PausedHowToPlayButton");
            yield return Tap(Key.Escape);
            Assert(game.Mode == GameMode.Paused, "Guide returns to pause.");
            Click("ResumeButton");
            state.money = 800;
            state.cured = true;
            state.houseLevel = 2;
            yield return OpenAt("House");
            yield return Capture("mortgage");
            CheckLayout("InteractionModal", "Mortgage");
            Click("InstallmentButton");
            while (game.Mode == GameMode.Action) yield return null;
            int remaining = state.mortgageBalance;
            Assert(remaining == game.Config.hardMortgage - 70 && state.money == 730, "Installment charged once.");
            game.CloseModal();
            game.SaveAndMenu();
            game.ContinueGame();
            Assert(game.State.difficulty == Difficulty.Hard && game.State.mortgageBalance == remaining, "Debt survived Continue.");
            yield return OpenAt("House");
            Click("PayoffButton");
            while (game.Mode == GameMode.Action) yield return null;
            Assert(!game.State.terminal && game.State.mortgageBalance == 0, "Shark still blocks victory.");
            yield return OpenAt("LoanShark");
            yield return Capture("loan-shark");
            CheckLayout("InteractionModal", "Shark");
            Assert(FindText("ModalBody").text.Contains("10%") && !FindText("ModalBody").text.Contains("320") &&
                !FindText("Balance").text.Contains("Wallet"), "Shark gives the rate without a cap or wallet.");
            int previousDebt = game.State.sharkBalance;
            Click("InstallmentButton");
            while (game.Mode == GameMode.Action) yield return null;
            Assert(game.State.sharkBalance == previousDebt - (previousDebt * 3 + 9) / 10, "Shark takes thirty percent of the current balance.");
            game.State.sharkBalance = game.Config.SharkCap;
            game.UI.Refresh();
            yield return Capture("loan-shark-limit");
            CheckLayout("InteractionModal", "Shark at limit");
            Assert(GameObject.Find("InstallmentButton") == null && FindText("Penalty").text.Contains("-50%") &&
                FindText("ModalBody").text.Contains("320"), "At cap only payoff is allowed and recovery is halved.");
            yield return Resolution(new Vector2Int(480, 800));
            yield return Capture("loan-shark-narrow");
            CheckLayout("InteractionModal", "Shark at limit portrait");
            yield return Resolution(new Vector2Int(1280, 720));
            Click("PayoffButton");
            while (game.Mode == GameMode.Action) yield return null;
            Assert(game.Mode == GameMode.Victory, "Shark payoff completes Hard.");
            yield return RevealBook("victory");
            yield return Capture("victory");
            CheckLayout("CampaignEnding", "Victory");
            Click("EndingNewGameButton");
            Click("MediumButton");
            Click("ChooseBoyButton");
            SkipPractice();
            Assert(game.State.sharkBalance == 0 && game.State.mortgageBalance == game.Config.mediumMortgage,
                "Medium starts only the mortgage.");
            game.State.childHealth = 0;
            yield return Frames(3);
            Assert(game.Mode == GameMode.Defeat, "Defeat ends Medium.");
            yield return RevealBook("defeat");
            yield return Capture("defeat");
            CheckLayout("CampaignEnding", "Defeat");
            Click("EndingNewGameButton");
            yield return Resolution(new Vector2Int(800, 600));
            yield return Capture("small");
            CheckLayout("DifficultyChoice", "Small book");
            Click("CompareButton");
            yield return Capture("compare-small");
            CheckLayout("CompareDifficulty", "Small comparison");
            yield return Tap(Key.Escape);
            Assert(game.Mode == GameMode.DifficultyChoice, "Esc returns to difficulty selection.");
            yield return Resolution(new Vector2Int(640, 800));
            yield return Capture("portrait");
            CheckLayout("DifficultyChoice", "Narrow book");
            Click("CompareButton");
            yield return Capture("compare-portrait");
            CheckLayout("CompareDifficulty", "Narrow comparison");
            Click("CompareBackButton");
            Click("EasyButton"); Click("ChooseBoyButton");
            yield return new WaitForSecondsRealtime(.45f);
            yield return Capture("story-portrait");
            CheckPaperText("Narration");
            ReadOpening();
            Click("StartTutorialButton");
            yield return Capture("practice-portrait");
            CheckPaperText("PracticeStep");
            CheckPaperText("Instruction");
            Click("LeaveTutorialButton");
            Assert(game.State.difficulty == Difficulty.Easy && game.State.sharkBalance == 0 && game.State.mortgageBalance == 0 &&
                game.Config.cureCost == 400, "Easy reset removes both balances and multipliers.");
            yield return Resolution(new Vector2Int(1280, 720));
            foreach (var difficulty in new[] { Difficulty.Medium, Difficulty.Easy })
            {
                game.NewGame();
                Click(difficulty + "Button");
                Click("ChooseBoyButton");
                ReadOpening();
                yield return PracticeMorning();
            }
        }

        IEnumerator Run()
        {
            float timeout = Time.realtimeSinceStartup + 15;
            while (game == null && Time.realtimeSinceStartup < timeout)
            {
                game = UnityEngine.Object.FindAnyObjectByType<GameController>();
                yield return null;
            }
            Assert(game != null && game.World != null && game.UI != null, "Scene boots the complete controller, world and UI.");
            keyboard = InputSystem.AddDevice<Keyboard>("HotoVerificationKeyboard");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-offscreen") >= 0)
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var device in new List<InputDevice>(InputSystem.devices))
                    if (device != keyboard && (device is Keyboard || device is Mouse || device is Gamepad)) InputSystem.DisableDevice(device);
                if (!keyboard.enabled) InputSystem.EnableDevice(keyboard);
                keyboard.MakeCurrent();
            }
            Assert(Keyboard.current == keyboard, "Synthetic keyboard is the active Input System device.");
            game.MainMenu();
            Assert(!game.HasContinue, "An isolated missing save disables Continue.");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-motion-only") >= 0)
            {
                yield return MotionAndWeather();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-home-living-only") >= 0)
            {
                yield return HomeFurnishings();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-languages-only") >= 0)
            {
                yield return LocalizedCampaigns();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-difficulty-only") >= 0)
            {
                yield return DifficultyScreens();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-gathering-only") >= 0)
            {
                yield return BeginCampaign("Boy");
                yield return GameplayLoop();
                foreach (var (level, limit) in new[] { (Difficulty.Medium, 4), (Difficulty.Hard, 3) })
                {
                    game.NewGame();
                    Click(level + "Button");
                    Click("ChooseGirlButton");
                    SkipPractice();
                    foreach (string kind in new[] { "Fish", "Wood" })
                    {
                        yield return PositionAt(kind);
                        for (int i = 1; i <= limit; i++)
                        {
                            yield return Gather(kind);
                            int amount = kind == "Fish" ? game.State.fish : game.State.wood;
                            Assert(amount == i * 2 && game.Message == "+2 " + kind.ToLowerInvariant(),
                                $"{level} {kind} action {i} awards and displays two items.");
                        }
                        game.Interact(kind);
                        Assert(game.Mode == GameMode.Playing && game.Message.Contains("tomorrow"),
                            $"{level} {kind} stops after {limit} actions.");
                    }
                }
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-weather-only") >= 0)
            {
                yield return WeatherControls();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-debug-only") >= 0)
            {
                yield return CheckFrozenExplorationAndTrade();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-journal-only") >= 0)
            {
                yield return TitleJournalScreens();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-wildlife-only") >= 0)
            {
                yield return CheckWildlife();
                yield return WildlifeReviewScreens();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-landscape-only") >= 0)
            {
                yield return LandscapeContinuity();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-trees-only") >= 0)
            {
                yield return TreeDetail();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-garden-only") >= 0)
            {
                yield return GardenGrounding();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-environment-props-only") >= 0)
            {
                yield return EnvironmentPropDetail();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-buildings-only") >= 0)
            {
                yield return BuildingIdentity();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-mother-recovery-only") >= 0)
            {
                yield return MotherRecovery();
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-side-signs-screens") >= 0)
                    yield return SideSignsReviewScreens();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-shops-home-only") >= 0)
            {
                yield return ShopsAndHome();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-workshop-upgrades-only") >= 0)
            {
                yield return WorkshopUpgrades();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-bank-only") >= 0)
            {
                yield return VillageBank();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-sfx-only") >= 0)
            {
                yield return SoundEffects();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-music-only") >= 0)
            {
                yield return MusicPlayback();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-calls-only") >= 0)
            {
                yield return WildlifePlayback();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-family-npc-only") >= 0)
            {
                yield return FamilyNPCPresentation();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-character-art-only") >= 0)
            {
                yield return CharacterPresentation();
                yield break;
            }
            if (!string.IsNullOrEmpty(exitFrom))
            {
                Assert(exitFrom == "main" || exitFrom == "pause", "Quit test selects an explicit supported menu.");
                if (exitFrom == "pause")
                {
                    yield return BeginCampaign("Girl");
                    game.State.money += 7; game.State.score += 3; // Unsaved fixture changes must survive Quit.
                    Click("PauseButton");
                    Assert(game.Mode == GameMode.Paused, "Quit fixture enters the real pause screen.");
                }
                else game.UI.OpenDiary(false, true);
                yield return Capture("quit_from_" + exitFrom);
                Application.quitting += RecordMenuQuit;
                quitButtonInvoked = true;
                Click(exitFrom == "main" ? "QuitButton" : "PausedQuitButton");
                yield return new WaitForSecondsRealtime(4);
                Assert(false, "Quit button must terminate the player process.");
                yield break;
            }
            yield return TitleAnimation();
            yield return LayoutScreens();
            yield return BeginCampaign("Boy");
            yield return ResponsiveScreensAndHome();
            yield return InventoryInteractions();
            yield return LoanSharkConversation();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-ui-only") >= 0)
            {
                var graphics = game.UI.GetComponentsInChildren<Image>(true);
                foreach (string key in new[] { "icon_wood", "icon_fish", "icon_hunger", "icon_medicine", "icon_food", "icon_health", "icon_energy", "icon_coin", "icon_bag", "icon_pause", "icon_clock", "icon_help", "icon_minus", "icon_plus" })
                {
                    bool found = false;
                    foreach (var graphic in graphics) if (graphic.sprite != null && graphic.sprite.name == "HOTO_Coastal_" + key) found = true;
                    Assert(found, "Distinct UI artwork is assigned: " + key);
                }
                Assert(Array.Exists(graphics, image => image.name == "SectionIcon" && image.transform.parent.name == "DebugWeatherPanel"
                    && image.sprite.name == "HOTO_Coastal_sky_sun"), "The weather control uses the sun illustration.");
                Assert(game.UI.transform.Find("HotoCanvas/GameplayHUD/HouseholdStatus/StatsBody/HungerMeter/HungerIcon").GetComponent<Image>().sprite.name == "HOTO_Coastal_icon_hunger", "Hunger meter uses chicken thigh rather than meal artwork.");
                yield return VerifyUpgradeAndTradeMotion();
                game.MainMenu();
                game.UI.OpenDiary(false, true);
                Assert(FindButton("HowToPlayButton", true).transform.Find("GuideBook") != null, "How to Play keeps its pixel-book icon.");
                report.Add("Focused UI verification completed; gameplay and environment regression stages omitted by -hoto-ui-only.");
                yield break;
            }
            yield return HudAndSceneryScreens();
            yield return EnvironmentScreens();
            yield return VisualRedesignScreens();
            yield return TownBeachScreens();
            yield return BeginCampaign("Boy");
            yield return MovementAndPause();
            yield return InteractionAnchors();
            yield return GameplayLoop();
            yield return SaveAndContinue();
            yield return DeathAndRestart(false);
            yield return DeathAndRestart(true);
            yield return Progression(false);
            yield return EndingScreens("victory");
            Click("EndingMainMenuButton");
            Assert(game.Mode == GameMode.MainMenu && !game.HasContinue, "Victory Main Menu has no playable ended save.");
            yield return BeginCampaign("Girl");
            yield return Progression(true);
            yield return RevealBook("victory-girl");
            yield return Resolution(new Vector2Int(1280, 720));
            yield return Capture("victory_girl_1280x720");
            CheckLayout("CampaignEnding", "girl victory");
            Click("EndingNewGameButton"); Click("EasyButton");
            Assert(game.Mode == GameMode.CharacterChoice, "Victory New Game reaches character choice.");
            Click("ChooseBoyButton");
            SkipPractice();
            yield return null;
            AssertReset("Victory restart");
            Assert(UnityEngine.Object.FindObjectsByType<GameController>().Length == 1, "Repeated restarts retain one GameController.");
            Assert(UnityEngine.Object.FindObjectsByType<EventSystem>().Length == 1, "Repeated restarts retain one active EventSystem.");
            Click("PauseButton");
            Click("SaveAndMenuButton");
            Assert(game.Mode == GameMode.MainMenu && game.HasContinue, "Final living campaign can save and return to Main Menu.");
        }

        IEnumerator VisualRedesignScreens()
        {
            // Fixture-only art review. All seeded state stays in this runner's isolated save.
            yield return Resolution(new Vector2Int(1280, 720));
            for (int level = 0; level < 3; level++)
            {
                game.State.houseLevel = level;
                game.SetLocation("Exterior", 0, -1.4f);
                yield return Frames(4);
                var cottage = FindTransform("Cedar Cottage / Condition").GetComponent<SpriteRenderer>();
                Assert(cottage.sprite.name == "HOTO_Coastal_house" + level, "House condition " + level + " displays its original coastal illustration.");
                foreach (HotoTarget target in game.World.GetComponentsInChildren<HotoTarget>(true))
                    Observe(target.Label != null && !target.Label.gameObject.activeSelf, "World target " + target.Kind + " uses the contextual HUD instead of a floating label.");
                yield return Capture("redesign_house_stage" + level + "_1280x720");
                CheckLayout("GameplayHUD", "redesigned house stage " + level);
            }
            game.State.character = "Girl";
            game.World.ApplyState(); game.UI.Refresh();
            Assert(game.World.GetComponentInChildren<HotoCharacterFrames>().GetComponent<SpriteRenderer>().sprite.name.StartsWith("girl_"), "Girl character uses its supplied animated sprite.");
            yield return Capture("redesign_girl_house_1280x720");
            yield return PositionAt("Mom");
            yield return Capture("redesign_mom_care_1280x720");
            yield return Tap(Key.E);
            yield return Capture("redesign_care_menu_1280x720");
            CheckLayout("InteractionModal", "redesigned care menu");
            Click("CloseModalButton");
        }

        IEnumerator TownBeachScreens()
        {
            yield return Resolution(new Vector2Int(1280, 720));
            game.State.totalMinutes = 10 * 60;
            game.SetLocation("Exterior", 19, -1.4f);
            yield return new WaitForSecondsRealtime(.55f);
            string[] kinds = { "Merchant", "Clinic", "Job" };
            string[] buildings = { "market", "clinic", "workshop" };
            string[] roles = { "merchant", "healer", "carpenter" };
            for (int i = 0; i < kinds.Length; i++)
            {
                var back = FindTransform(kinds[i] + " Timber Building").GetComponent<SpriteRenderer>();
                var front = FindTransform(kinds[i] + " Handcrafted Counter").GetComponent<SpriteRenderer>();
                var npc = FindTransform(kinds[i] + " Villager").GetComponent<SpriteRenderer>();
                Assert(back.sprite.name == "HOTO_Coastal_town_" + buildings[i] + "_back" &&
                    front.sprite.name == "HOTO_Coastal_town_" + buildings[i] + "_front" &&
                    npc.sprite.name.StartsWith("HOTO_Coastal_npc_" + roles[i]), kinds[i] + " has original layered artwork and a distinct resident.");
                var collider = FindTransform(kinds[i] + " Counter").GetComponent<BoxCollider2D>();
                Assert(collider.size.x > 4f && collider.bounds.min.y < collider.transform.position.y,
                    kinds[i] + " has a solid footprint at the visible counter base.");
            }
            yield return Capture("town_square_1280x720");
            CheckLayout("GameplayHUD", "town square HUD");
            yield return PositionAt("Merchant"); yield return Capture("market_resident_1280x720");
            yield return PositionAt("Job"); yield return Capture("workshop_resident_1280x720");
            Transform resident = FindTransform("Clinic Villager");
            var surf = FindTransform("Rolling Shore Waves").GetComponent<SpriteRenderer>();
            Sprite idleBefore = resident.GetComponent<SpriteRenderer>().sprite;
            Sprite tideBefore = surf.sprite;
            yield return new WaitForSecondsRealtime(.35f);
            Assert(resident.GetComponent<SpriteRenderer>().sprite != idleBefore && surf.sprite != tideBefore, "Resident idle and waves advance on actual gameplay frames.");
            Click("PauseButton"); yield return Frames(2);
            idleBefore = resident.GetComponent<SpriteRenderer>().sprite; tideBefore = surf.sprite;
            yield return new WaitForSecondsRealtime(.25f);
            Assert(resident.GetComponent<SpriteRenderer>().sprite == idleBefore && surf.sprite == tideBefore, "Pause freezes resident and shoreline animation.");
            Click("ResumeButton");
            yield return PositionAt("Fish");
            Assert(FindTransform("Timber Pier Deck").GetComponent<SpriteRenderer>().sprite.name == "HOTO_Coastal_pier" &&
                FindTransform("Woven Catch Hamper").GetComponent<SpriteRenderer>().sprite.name == "HOTO_Coastal_fishbasket",
                "Fishing pier and catch hamper use the coastal art set.");
            yield return Capture("beach_pier_1280x720");
            CheckLayout("GameplayHUD", "beach HUD");
            yield return Tap(Key.E);
            Assert(game.Mode == GameMode.Action, "E at the pier begins fishing directly.");
            Assert(game.Mode == GameMode.Action, "Direct fishing starts the action flow.");
            yield return new WaitForSecondsRealtime(.25f);
            yield return Capture("beach_fishing_action_1280x720");
            while (game.Mode == GameMode.Action) yield return null;
            Assert(game.State.fish >= game.Config.fishQuantity, "Fishing still awards its declared catch after the art replacement.");
            if (game.Mode == GameMode.Modal) Click("CloseModalButton");
            yield return Resolution(new Vector2Int(1024, 768));
            game.SetLocation("Exterior", 19, -1.4f); yield return Capture("town_square_1024x768");
            CheckLayout("GameplayHUD", "town 4:3 HUD");
            yield return PositionAt("Fish"); yield return Capture("beach_pier_1024x768");
            CheckLayout("GameplayHUD", "beach 4:3 HUD");
            yield return Resolution(new Vector2Int(1280, 720));
        }

        IEnumerator ResponsiveScreensAndHome()
        {
            Transform hudRoot = game.UI.transform.Find("HotoCanvas/GameplayHUD");
            var purse = hudRoot.Find("ClockAndCoins/CoinPurse").GetComponent<RectTransform>();
            var number = hudRoot.Find("ClockAndCoins/CoinPurse/Money").GetComponent<TextMeshProUGUI>();
            var icon = hudRoot.Find("ClockAndCoins/CoinPurse/CoinGraphic").GetComponent<RectTransform>();
            Assert(number.alignment == TextAlignmentOptions.Midline && Mathf.Abs(number.rectTransform.anchoredPosition.x + number.rectTransform.rect.width * .5f - purse.rect.width * .5f) < .1f,
                "Coin number is centered within the pill.");
            Assert(icon.anchoredPosition == new Vector2(7, -5) && icon.sizeDelta == new Vector2(18, 18), "Coin graphic keeps its original position and size.");
            int deckOrder = FindTransform("Fishing Pier").Find("Visual").GetComponent<SortingGroup>().sortingOrder;
            Assert(FindTransform("Rolling Shore Waves").GetComponent<SpriteRenderer>().sortingOrder < deckOrder,
                "Animated foam remains underneath the pier deck.");
            int matOrder = FindTransform("Interior Exit").Find("Visual").GetComponent<SortingGroup>().sortingOrder;
            foreach (float y in new[] { -2.2f, -2.65f })
            {
                game.SetLocation("Interior", 0, y); yield return Frames(3);
                Assert(game.World.PlayerTransform.Find("Visual").GetComponent<SortingGroup>().sortingOrder > matOrder,
                    "Player feet stay above the exit mat on both sides of its former depth threshold.");
            }
            foreach (var size in new[] { new Vector2Int(800, 900), new Vector2Int(480, 800), new Vector2Int(640, 480) })
            {
                yield return Resolution(size); string suffix = size.x + "x" + size.y;
                game.MainMenu();
                game.UI.OpenDiary(false, true);
                yield return Capture("responsive_start_" + suffix);
                CheckLayout("MainMenu", "responsive title " + suffix);
                var menu = game.UI.transform.Find("HotoCanvas/MainMenu");
                Assert(menu.Find("ForestGreenBackdrop").gameObject.activeInHierarchy &&
                    !menu.Find("IllustratedBackdrop").gameObject.activeInHierarchy, "The narrow title uses the journal and a forest-green backdrop.");
                Assert(OnScreen((RectTransform)FindButton("QuitButton", true).transform), "The short-window title keeps its footer visible.");
                Click("HowToPlayButton"); yield return Capture("responsive_help_" + suffix); CheckLayout("HowToPlay", "responsive help " + suffix);
                if (size.y == 480)
                {
                    var scroll = FindButton("CloseModalButton", true).GetComponentInParent<ScrollRect>();
                    Assert(scroll.verticalScrollbar != null && scroll.verticalScrollbar.gameObject.activeInHierarchy, "Short windows show a scrollbar for overflowing content.");
                    float before = scroll.content.anchoredPosition.y; scroll.verticalScrollbar.value = 0; yield return Frames(3);
                    Assert(scroll.content.anchoredPosition.y > before + 20, "Scrollbar moves overflowing help content to its lower controls.");
                    yield return Capture("responsive_help_scrolled_" + suffix);
                }
                Click("CloseModalButton");
                Click("NewGameButton"); Click("EasyButton"); yield return Capture("responsive_choice_" + suffix); CheckLayout("CharacterChoice", "responsive choice " + suffix);
                Click("ChooseBoyButton"); SkipPractice(); yield return Frames(3);
                game.State.totalMinutes = 10 * 60;
                game.SetLocation("Interior", -6.4f, -1.4f); yield return Frames(3);
                float leftX = game.World.WorldCamera.transform.position.x;
                Assert(leftX < -Mathf.Min(1, (7.68f - game.World.WorldCamera.orthographicSize * game.World.WorldCamera.aspect) * .8f) && game.World.WorldCamera.WorldToViewportPoint(new Vector3(-6.4f, -1.4f, 0)).x > .05f,
                    "Narrow indoor camera pans left and keeps the player visible.");
                yield return Capture("responsive_home_left_" + suffix);
                game.SetLocation("Interior", 6.4f, -1.4f); yield return Frames(3);
                Assert(game.World.WorldCamera.transform.position.x > Mathf.Min(1, (7.68f - game.World.WorldCamera.orthographicSize * game.World.WorldCamera.aspect) * .8f) && game.World.WorldCamera.WorldToViewportPoint(new Vector3(6.4f, -1.4f, 0)).x < .95f,
                    "Narrow indoor camera pans right and keeps the player visible.");
                yield return Capture("responsive_home_right_" + suffix);
                Click("PauseButton"); yield return Capture("responsive_pause_" + suffix); CheckLayout("PauseScreen", "responsive pause " + suffix);
                var paper = GameObject.Find("BookBinding").GetComponent<Image>();
                var left = ScreenRect((RectTransform)GameObject.Find("LeftPage").transform);
                var right = ScreenRect((RectTransform)GameObject.Find("RightPage").transform);
                Assert(paper.sprite.name.StartsWith("HOTO_Coastal_diary_") && !left.Overlaps(right),
                    "The pause journal keeps both pages separate on the bound paper.");
                Click("ResumeButton");
                Click("InventoryButton"); yield return Capture("responsive_inventory_" + suffix); CheckLayout("InteractionModal", "responsive inventory " + suffix);
                var slots = GameObject.Find("InventoryGrid").GetComponentsInChildren<Button>();
                Assert(slots.Length == 8, "The Bag has eight visible slots at " + suffix);
                float slotHeight = ScreenRect((RectTransform)slots[0].transform).center.y;
                foreach (var slot in slots)
                    Assert(Mathf.Abs(ScreenRect((RectTransform)slot.transform).center.y - slotHeight) < 1, "Bag slots share one row at " + suffix);
                Click("CloseModalButton");
                foreach (string kind in new[] { "Merchant", "Mom", "House", "Cook", "Clinic", "Job", "Sleep", "Storage" })
                {
                    yield return OpenAt(kind); yield return Frames(3); CheckLayout("InteractionModal", "responsive " + kind + " " + suffix);
                    yield return Capture("interaction_" + kind.ToLowerInvariant() + "_" + suffix);
                    if (kind == "Merchant")
                    {
                        SelectNpcOption(2);
                        yield return Capture("responsive_merchant_confirmation_" + suffix);
                        CheckLayout("InteractionModal", "market confirmation " + suffix);
                        var button = FindButton("ConfirmActionButton0", false); BringIntoView(button);
                        var pointer = new PointerEventData(EventSystem.current) { position = ScreenRect(button.GetComponent<RectTransform>()).center };
                        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
                        Assert(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button, "Market confirmation is reachable by mouse.");
                    }
                    Click("CloseModalButton");
                }
                yield return PositionAt("Fish");
                AssertReadableTimeUnit("M");
                yield return Capture("responsive_minute_badge_" + suffix);
                yield return PositionAt("Rest");
                AssertReadableTimeUnit("H");
            }
            yield return Resolution(new Vector2Int(1280, 720)); yield return BeginCampaign("Boy");
        }

        IEnumerator HudAndSceneryScreens()
        {
            yield return Resolution(new Vector2Int(1280, 720));
            game.SetLocation("Exterior", 19, -1.4f); yield return Frames(5);
            foreach (string kind in new[] { "Merchant", "Clinic", "Job" })
            {
                var roof = FindTransform(kind + " Foreground Roof").GetComponent<SpriteRenderer>();
                var npc = FindTransform(kind + " Villager").GetComponent<SpriteRenderer>();
                Assert(roof.sortingOrder > npc.sortingOrder, kind + " roof occludes the resident correctly.");
            }
            var sun = FindTransform("Moving Sun").GetComponent<SpriteRenderer>();
            var moon = FindTransform("Night Moon").GetComponent<SpriteRenderer>();
            Assert(sun.sortingOrder < FindTransform("Coast, Forest & Mountain Panorama").GetComponent<SpriteRenderer>().sortingOrder &&
                sun.sortingOrder > FindTransform("Coastal Skyscape").GetComponent<SpriteRenderer>().sortingOrder && moon.sortingOrder == sun.sortingOrder,
                "Sun and moon render between the open sky and mountain silhouettes.");
            CheckBuntingAttachments();
            yield return Capture("village_roof_flags");
            game.State.tutorialTasks = 0; game.State.hunger = 100; game.State.energy = 100; game.State.childHealth = game.State.momHealth = 100;
            game.State.mealCoverage = game.State.medicineCoverage = 720;
            game.SetLocation("Interior", 0, -1.4f); game.UI.Refresh(); yield return Frames(3);
            Transform hudRoot = game.UI.transform.Find("HotoCanvas/GameplayHUD");
            Assert(!hudRoot.Find("ToDoList/TaskScroll").gameObject.activeSelf, "To-do list is collapsed by default in a new campaign.");
            var timePill = hudRoot.Find("ClockAndCoins/TimeBacking").GetComponent<RectTransform>();
            var coinPill = hudRoot.Find("ClockAndCoins/CoinPurse").GetComponent<RectTransform>();
            Assert(timePill.rect.size == coinPill.rect.size, "Time and coin pills have exactly matching dimensions.");
            float glassAlpha = hudRoot.Find("HouseholdStatus").GetComponent<Image>().color.a;
            Assert(glassAlpha > .4f && glassAlpha < .7f && hudRoot.Find("ToDoList").GetComponent<Image>().color.a == glassAlpha &&
                hudRoot.Find("ClockAndCoins/ClockRim/ClockFace").GetComponent<Image>().color.a > glassAlpha, "HUD is translucent and clock face is more opaque.");
            foreach (string shortcut in new[] { "InventoryButton", "PauseButton" })
                foreach (var text in hudRoot.Find("Shortcuts/" + shortcut).GetComponentsInChildren<TextMeshProUGUI>())
                    Assert(string.IsNullOrEmpty(text.text), shortcut + " contains an icon without a key label.");
            yield return Capture("hud_compact_default_1280x720");
            yield return Resolution(new Vector2Int(480, 800)); yield return Frames(6);
            Assert(!hudRoot.Find("HouseholdStatus/StatsBody").gameObject.activeSelf, "Stats default to folded in narrow windows.");
            yield return Capture("hud_compact_default_480x800"); CheckHudRegions();
            yield return Resolution(new Vector2Int(1280, 720)); yield return Frames(6);
            var statsCard = hudRoot.Find("HouseholdStatus").GetComponent<RectTransform>();
            float expandedTop = hudRoot.Find("ToDoList").GetComponent<RectTransform>().anchoredPosition.y;
            Click("ToggleStatsButton"); yield return new WaitForSecondsRealtime(.11f);
            Assert(statsCard.rect.height > 36 && statsCard.rect.height < 204, "Stats passes through an intermediate height while folding.");
            yield return new WaitForSecondsRealtime(.3f);
            Assert(!hudRoot.Find("HouseholdStatus/StatsBody").gameObject.activeSelf &&
                hudRoot.Find("ToDoList").GetComponent<RectTransform>().anchoredPosition.y > expandedTop + 100, "Folding stats moves the to-do list upward beneath its header.");
            yield return Capture("hud_both_folded");
            Click("ToggleStatsButton"); Click("ToggleToDoButton"); yield return new WaitForSecondsRealtime(.26f);
            foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(800, 900), new Vector2Int(480, 800), new Vector2Int(1600, 650) })
            {
                yield return Resolution(size); yield return Frames(6);
                yield return Capture("hud_tutorial_" + size.x + "x" + size.y);
                CheckLayout("GameplayHUD", "responsive HUD " + size.x + "x" + size.y);
                CheckHudRegions();
                if (size.x == 480)
                {
                    var canvas = game.UI.GetComponentInChildren<Canvas>();
                    var hud = game.UI.transform.Find("HotoCanvas/GameplayHUD");
                    Assert(FindText("Key").fontSize * canvas.scaleFactor * hud.localScale.x >= 14, "Interaction key remains readable in the thinnest window.");
                }
                Click("ToggleToDoButton"); yield return new WaitForSecondsRealtime(.11f);
                Assert(hudRoot.Find("ToDoList").GetComponent<RectTransform>().rect.height > 36, "To-do list animates before folding shut.");
                yield return new WaitForSecondsRealtime(.26f);
                Assert(!game.UI.transform.Find("HotoCanvas/GameplayHUD/ToDoList/TaskScroll").gameObject.activeSelf, "To-do list folds closed.");
                Click("ToggleToDoButton"); yield return new WaitForSecondsRealtime(.26f);
                Assert(game.UI.transform.Find("HotoCanvas/GameplayHUD/ToDoList/TaskScroll").gameObject.activeSelf, "To-do list opens again.");
            }
            Assert(game.Sim.Perform("Feed"), "Completing only Feed succeeds in the tutorial fixture.");
            game.UI.Refresh();
            Transform fading = null;
            foreach (var text in hudRoot.Find("ToDoList").GetComponentsInChildren<TextMeshProUGUI>(true))
                if (text.name == "TaskTitle" && text.text == "Feed Mom") fading = text.transform.parent;
            Assert(fading != null, "Completed task remains briefly for its removal animation.");
            yield return new WaitForSecondsRealtime(.16f);
            Assert(fading.gameObject.activeSelf && fading.GetComponent<CanvasGroup>().alpha > 0 && fading.GetComponent<CanvasGroup>().alpha < 1 &&
                fading.GetComponent<LayoutElement>().preferredHeight < 42, "Completed task fades and shrinks smoothly before disappearing.");
            yield return new WaitForSecondsRealtime(.4f);
            Assert(!fading.gameObject.activeSelf, "Completed task disappears independently of other tutorial tasks.");
            var pending = new List<HotoTask>(); HotoTaskList.Build(game.State, pending);
            Assert(pending.Count == 6 && pending[0].Title == "Give Mom medicine", "Other tutorial tasks remain after the individual completion.");
            yield return Capture("hud_single_task_completed");
            game.State.tutorialTasks = HotoTaskList.All; game.State.hunger = 19; game.State.energy = 20; game.State.mealCoverage = 100;
            game.UI.Refresh(); yield return Frames(3);
            var items = new List<HotoTask>(); HotoTaskList.Build(game.State, items);
            Assert(items.Count == 5 && items[0].Urgent && items[items.Count - 1].Title == "Cure Mom", "Completed tutorial yields to urgent needs and main objectives.");
            yield return Resolution(new Vector2Int(800, 900)); yield return new WaitForSecondsRealtime(.6f); yield return Capture("hud_urgent_narrow"); CheckLayout("GameplayHUD", "urgent narrow HUD"); CheckHudRegions();
            game.State.hunger = game.State.energy = 100; game.State.mealCoverage = game.State.medicineCoverage = 720;
            yield return Resolution(new Vector2Int(1280, 720));
            yield return PositionAt("Mom"); game.UI.Refresh(); yield return Frames(3);
            var button = FindButton("InteractionPromptCard", true);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = ScreenRect(button.GetComponent<RectTransform>()).center };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
            Assert(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button, "Mouse raycast reaches the interaction prompt.");
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            yield return new WaitForSecondsRealtime(.13f);
            Assert(game.Mode == GameMode.Modal && game.ActivePanel == "Mom", "Mouse click on E prompt opens the same interaction as the keyboard.");
            Click("CloseModalButton");
            yield return BeginCampaign("Boy");
        }

        IEnumerator InventoryInteractions()
        {
            game.State.wood = 3;
            game.State.fish = 2;
            game.State.hunger = 30;
            yield return OpenAt("Storage");
            Assert(FindText("ModalTitle").text == "Chest", "Home storage opens a separate Chest.");
            foreach (InventoryItem item in new[] { InventoryItem.Wood, InventoryItem.Fish, InventoryItem.Meal, InventoryItem.Medicine })
            {
                int owned = game.State.ItemCount(item);
                Click("InventorySlot" + (int)item);
                Click("DepositItemButton");
                Assert(game.State.ItemCount(item) == owned - 1 && game.State.ItemCount(item, true) == 1,
                    "Chest deposits one " + item + " from the Bag.");
                Assert(SaveStore.TryLoad(out var saved) && saved.ItemCount(item, true) == 1, "Chest transfer survives a reload.");
                Click("WithdrawItemButton");
                Assert(game.State.ItemCount(item) == owned && game.State.ItemCount(item, true) == 0,
                    "Chest withdraws one " + item + " into the Bag.");
            }
            Click("InventorySlot0");
            Click("IncreaseQuantityButton");
            Click("DepositItemButton");
            Assert(game.State.wood == 1 && game.State.chestWood == 2, "A selected quantity transfers together.");
            yield return Capture("chest_transfer_1280x720");
            CheckLayout("InteractionModal", "Chest transfer");
            Click("WithdrawItemButton");
            Click("CloseModalButton");

            Click("InventoryButton");
            Assert(FindText("ModalTitle").text == "Bag" && !FindButton("InventorySlot0", false).interactable &&
                !FindButton("InventorySlot1", false).interactable && !FindButton("InventorySlot3", false).interactable,
                "The Bag makes only meals actionable.");
            yield return Capture("bag_items_1280x720");
            int meals = game.State.meals;
            float hunger = game.State.hunger;
            ClickMealSlot();
            yield return Capture("bag_eat_1280x720");
            CheckLayout("InteractionModal", "Meal confirmation");
            Click("CancelConfirmationButton");
            Assert(game.ActivePanel == "Inventory" && game.State.meals == meals && game.State.hunger == hunger,
                "Cancelling a meal returns to the Bag without consuming food.");
            ClickMealSlot();
            yield return Confirm(0, true);
            Assert(game.ActivePanel == "Inventory" && game.State.meals == meals - 1,
                "Confirming consumes exactly one meal and returns to the Bag.");
            float expectedHunger = Mathf.Min(game.Config.maxStat, hunger + game.Config.mealHungerRestore);
            Assert(Mathf.Abs(game.State.hunger - expectedHunger) < .001f,
                $"Meal restores hunger once. Expected {expectedHunger:R}, got {game.State.hunger:R}.");
            Click("CloseModalButton");

            yield return OpenAt("Sleep");
            Assert(FindText("ModalBody").text == "Sleep until 06:00 tomorrow.", "Sleep explains its destination in one sentence.");
            float before = game.State.totalMinutes;
            Click("CancelConfirmationButton");
            Assert(game.WorldRunning && game.State.totalMinutes == before, "Cancelling sleep leaves the clock untouched.");

            foreach (string kind in new[] { "Fish", "Wood", "Rest", "Sleep" })
            {
                yield return PositionAt(kind);
                yield return Capture("prompt_" + kind.ToLowerInvariant() + "_1280x720");
                if (kind == "Sleep") continue;
                var timeIcon = (RectTransform)GameObject.Find("InteractionPromptCard").transform.Find("TimeEffect/Icon");
                var energyIcon = (RectTransform)GameObject.Find("InteractionPromptCard").transform.Find("EnergyEffect/Icon");
                Assert(Mathf.Abs(ScreenRect(timeIcon).center.y - ScreenRect(energyIcon).center.y) < 1,
                    kind + " time icon is level with its energy icon.");
                game.Interact(kind);
                Assert(game.Mode == GameMode.Action, kind + " begins through its normal interaction.");
                while (game.Mode == GameMode.Action && game.ActionProgress < .3f) yield return null;
                Assert(game.Mode == GameMode.Action, kind + " remains active at partial progress.");
                var fill = (RectTransform)GameObject.Find("ProgressFill").transform;
                Assert(fill.anchorMax.x > .2f && fill.anchorMax.x < 1, kind + " shows the actual progress in the meter.");
                CheckLayout("ActionInProgress", kind + " progress");
                yield return Capture("progress_" + kind.ToLowerInvariant() + "_1280x720", false);
                while (game.Mode == GameMode.Action) yield return null;
            }
            yield return BeginCampaign("Boy");
        }

        IEnumerator LoanSharkConversation()
        {
            var actor = FindTransform("Loan Shark");
            Assert(Vector2.Distance(actor.position, new Vector2(-7.24f, -.043f)) < .01f,
                "Loan Shark stands at the feet position mapped from the reference screenshot.");
            var sprite = actor.Find("Visual/Loan Shark Sprite").GetComponent<SpriteRenderer>();
            Assert(sprite.enabled && sprite.color.a > .99f, "Loan Shark is visible independently of shop hours.");
            game.State.totalMinutes = 14 * 60 + 25;
            game.SetLocation("Exterior", actor.position.x, -2.4f);
            yield return Capture("loan_shark_location_1280x720");
            string idle = sprite.sprite.name;
            yield return new WaitForSecondsRealtime(.32f);
            Assert(idle.StartsWith("HOTO_Coastal_npc_loan_shark_idle_") && sprite.sprite.name != idle,
                "Loan Shark animates the supplied idle poses in the world.");

            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(480, 800) })
            {
                yield return Resolution(size);
                yield return OpenAt("LoanShark");
                float time = game.State.totalMinutes;
                int coins = game.State.money;
                Assert(FindText("ModalTitle").text == "Loan Shark" && FindText("ModalBody").text == "What do you want, kid?",
                    "Loan Shark opens the requested conversation.");
                var portrait = GameObject.Find("InteractionArt").transform.Find("Scene").GetComponent<Image>();
                string talking = portrait.sprite.name;
                yield return new WaitForSecondsRealtime(.32f);
                Assert(talking.StartsWith("HOTO_Coastal_npc_loan_shark_talk_") && portrait.sprite.name != talking &&
                    ScreenRect(portrait.rectTransform).center.x < ScreenRect(FindText("ModalBody").rectTransform).center.x,
                    "The full-body talking portrait animates to the left of the dialogue.");
                var answer = FindButton("LoanSharkAnswerButton", true);
                Assert(answer.GetComponentInChildren<TextMeshProUGUI>().text == "Nothing.", "Nothing is the conversation answer.");
                string suffix = size.x + "x" + size.y;
                yield return Capture("loan_shark_talk_" + suffix);
                CheckLayout("InteractionModal", "Loan Shark conversation " + suffix);
                Click("LoanSharkAnswerButton");
                Assert(game.ActivePanel == "LoanSharkReply" && FindText("ModalBody").text == "Get lost then!" &&
                    GameObject.Find("InteractionArt") == null && GameObject.Find("LoanSharkAnswerButton") == null,
                    "Selecting Nothing opens a text-only reply.");
                Assert(game.State.totalMinutes == time && game.State.money == coins, "The conversation leaves the clock and coins untouched.");
                yield return Capture("loan_shark_reply_" + suffix);
                CheckLayout("InteractionModal", "Loan Shark reply " + suffix);
                Click("CloseModalButton");
                Assert(game.WorldRunning, "Closing the reply returns to exploration.");
            }
            yield return Resolution(new Vector2Int(1280, 720));
            yield return BeginCampaign("Boy");
        }

        void CheckHudRegions()
        {
            Transform screen = game.UI.transform.Find("HotoCanvas/GameplayHUD");
            string[] names = { "HouseholdStatus", "ClockAndCoins", "ToDoList", "Shortcuts", "InteractionPromptCard" };
            for (int i = 0; i < names.Length; i++)
            {
                var first = screen.Find(names[i]).GetComponent<RectTransform>();
                if (!first.gameObject.activeInHierarchy) continue;
                Assert(OnScreen(first), "HUD region stays on screen: " + names[i]);
                for (int j = i + 1; j < names.Length; j++)
                {
                    var second = screen.Find(names[j]).GetComponent<RectTransform>();
                    if (second.gameObject.activeInHierarchy) Assert(!ScreenRect(first).Overlaps(ScreenRect(second)), "HUD regions do not collide: " + names[i] + "/" + names[j]);
                }
            }
        }

        IEnumerator EnvironmentScreens()
        {
            float oldTime = game.State.totalMinutes;
            float[] hours = { 5.5f, 8, 14, 17, 18.7f, 23 };
            string[] phases = { "dawn", "morning", "afternoon", "evening", "dusk", "night" };
            yield return Resolution(new Vector2Int(1280, 720));
            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return new WaitForSecondsRealtime(.6f);
            for (int i = 0; i < hours.Length; i++)
            {
                game.State.totalMinutes = hours[i] * 60;
                game.UI.Refresh();
                yield return Capture("coast_" + phases[i]);
                var sun = FindTransform("Moving Sun").GetComponent<SpriteRenderer>();
                Assert(sun.enabled == (hours[i] >= 6 && hours[i] < 19), "Sun visibility matches " + phases[i] + ".");
                if (i == 1) Assert(sun.color.a > .95f && FindTransform("Atmosphere").GetComponent<SpriteRenderer>().color.a < .01f,
                    "Morning has a visible sun and clear daylight without the night veil.");
                if (i == 5) Assert(FindTransform("Atmosphere").GetComponent<SpriteRenderer>().color.a > .2f &&
                    FindTransform("Atmosphere").GetComponent<SpriteRenderer>().color.a <= .26f, "Night uses a restrained, readable atmosphere.");
            }
            Assert(FindTransform("Night Moon").GetComponent<SpriteRenderer>().enabled, "The moon replaces the sun at night.");
            Assert(Vector4.Distance(HotoWorld.SkyTint(23.999f), HotoWorld.SkyTint(0)) < .001f, "Sky tint is continuous across midnight.");
            for (float hour = 0; hour < 24; hour += .05f)
                Assert(Vector4.Distance(HotoWorld.SkyTint(hour), HotoWorld.SkyTint(hour + .05f)) < .025f, "Sky transitions remain gradual at hour " + hour.ToString("0.00"));
            game.State.totalMinutes = oldTime;
            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return Frames(4);
            Assert(game.World.NearestKind == "Fish", "Fishing remains available from the walkable deck.");
            Assert(game.World.PlayerTransform.Find("Visual").GetComponent<SortingGroup>().sortingOrder >
                FindTransform("Fishing Pier").Find("Visual").GetComponent<SortingGroup>().sortingOrder, "Player renders on top of the pier deck.");
            yield return Hold(.3f, Key.W);
            Assert(game.World.PlayerTransform.position.y > -.2f, "Player can walk forward along the pier.");
            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return Hold(.9f, Key.D);
            Assert(game.World.PlayerTransform.position.x < -25.65f, "Pier side rail prevents walking through its right edge.");
            var crate = FindTransform("Beach Supply Crate").GetComponent<BoxCollider2D>();
            var cask = FindTransform("Salt Worn Cask").GetComponent<BoxCollider2D>();
            Assert(crate != null && cask != null && !crate.bounds.Intersects(cask.bounds), "Beach crate and barrel have separate solid footprints.");
            game.SetLocation("Exterior", crate.transform.position.x, crate.transform.position.y - .7f);
            yield return Hold(.5f, Key.W);
            Assert(game.World.PlayerTransform.position.y < crate.bounds.min.y, "Beach crate blocks walking through its base.");
            game.SetLocation("Exterior", cask.transform.position.x, cask.transform.position.y - .7f);
            yield return Hold(.5f, Key.W);
            Assert(game.World.PlayerTransform.position.y < cask.bounds.min.y, "Beach barrel blocks walking through its base.");
            Assert(game.World.GetComponentsInChildren<HotoTarget>(true)[0].GetComponentInChildren<SpriteRenderer>() != null, "Interactables retain object visuals.");
            bool legacyCue = false;
            foreach (Transform item in game.World.GetComponentsInChildren<Transform>(true))
                legacyCue |= item.name == "Route Sign" || item.name == "Interaction Highlight";
            Assert(!legacyCue, "Route signposts and ground-ring indicators are removed.");
            game.SetLocation("Exterior", -27.5f, -.55f);
            yield return Frames(4);
            bool highlighted = false;
            foreach (var sprite in FindTransform("Fishing Pier").GetComponentsInChildren<SpriteRenderer>())
                if (sprite.name.StartsWith("Object Highlight Edge") && sprite.enabled) highlighted = true;
            Assert(highlighted, "Nearby fishing pier is highlighted along its object silhouette.");
            yield return Capture("pier_object_highlight");
            game.State.totalMinutes = oldTime;
            game.UI.Refresh();
        }

        IEnumerator TitleAnimation()
        {
            yield return Resolution(new Vector2Int(1280, 720));
            var menu = game.UI.transform.Find("HotoCanvas/MainMenu");
            var boy = menu.Find("IllustratedBackdrop/TitleBoy").GetComponent<Image>();
            var sky = menu.Find("IllustratedBackdrop/TitleSky").GetComponent<Image>();
            var sun = menu.Find("IllustratedBackdrop/TitleSun").GetComponent<Image>();
            var moon = menu.Find("IllustratedBackdrop/TitleMoon").GetComponent<Image>();
            var firstFrame = boy.sprite;
            Color dayColor = sky.color;
            float initialHour = game.UI.TitleHour, realStart = Time.unscaledTime;
            float campaignTime = game.State.totalMinutes;
            yield return new WaitForSecondsRealtime(.45f);
            Assert(firstFrame.name.StartsWith("boy_idle_") && boy.sprite.name.StartsWith("boy_idle_") && boy.sprite != firstFrame,
                "The title boy advances through the authored idle frames.");
            float hoursPerSecond = 20 * game.Config.explorationMinutesPerSecond / 60;
            Assert(Mathf.Abs(Mathf.Repeat(game.UI.TitleHour - initialHour, 24) - (Time.unscaledTime - realStart) * hoursPerSecond) < .15f &&
                game.State.totalMinutes == campaignTime, "The title clock advances at 20 times the configured gameplay rate.");
            Assert(sun.enabled && !moon.enabled, $"The title sky shows the sun during the day ({game.UI.TitleHour:0.00}h, sun {sun.enabled}, moon {moon.enabled}).");
            yield return Capture("title_day");

            yield return new WaitForSecondsRealtime(Mathf.Repeat(24 - game.UI.TitleHour, 24) / hoursPerSecond);
            Assert(!sun.enabled && moon.enabled && sky.color.r < dayColor.r * .6f, "The title sky reaches a distinct night palette and switches to the moon.");
            yield return Capture("title_night");
            yield return Resolution(new Vector2Int(480, 800));
            Assert(!menu.Find("IllustratedBackdrop").gameObject.activeInHierarchy &&
                menu.Find("ForestGreenBackdrop").gameObject.activeInHierarchy, "The narrow diary has its own forest-green backdrop.");
            yield return Capture("title_diary_480x800");
        }

        IEnumerator TitleJournalScreens()
        {
            var menu = game.UI.transform.Find("HotoCanvas/MainMenu");
            var book = menu.Find("MainMenuComposition");
            var cover = book.Find("FrontCover").GetComponent<HotoDiaryLeaf>();
            var hitTarget = cover.rectTransform;
            var print = book.Find("MainMenuCard/PrintedMenu").GetComponent<CanvasGroup>();
            var foley = menu.Find("DiarySounds").GetComponent<AudioSource>();
            var clasp = book.Find("WraparoundStrap/BrassCloverClasp").GetComponent<Button>();
            var opensInstantly = game.UI.DiaryPrefersReducedMotion;
            Assert(menu.Find("HomeCaption") == null, "The title menu omits the slogan and its pill.");

            try
            {
                game.UI.DiaryPrefersReducedMotion = () => true;
                game.UI.ResetDiary();
                yield return Resolution(new Vector2Int(480, 800));
                Queue(Key.Enter);
                yield return null;
                yield return new WaitForEndOfFrame();
                var newGame = FindButton("NewGameButton", true);
                Assert(game.UI.IsDiaryOpen && EventSystem.current.currentSelectedGameObject == newGame.gameObject,
                    "With reduced motion, Enter reveals the fresh diary and focuses New Game in one frame.");
                Queue();
                yield return Frames(3);
                Assert(newGame.colors.normalColor == new Color32(65, 82, 50, 255),
                    "New Game has the primary treatment with an empty save slot.");
                EventSystem.current.SetSelectedGameObject(null);
                yield return Capture("diary-fresh-480x800");

                var save = GameState.Create(game.Config, "Boy");
                save.money = 126;
                save.totalMinutes += 3 * 1440;
                Assert(SaveStore.Save(save), "The isolated Day 4 fixture saves.");
                game.MainMenu();
                game.UI.DiaryPrefersReducedMotion = () => false;

                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(480, 800), new Vector2Int(947, 707) })
                {
                    bool compact = size.x != 1280;
                    string suffix = size.x + "x" + size.y;
                    yield return Resolution(size);
                    game.UI.ResetDiary();
                    Canvas.ForceUpdateCanvases();
                    Vector2 hinge = RectTransformUtility.WorldToScreenPoint(null, cover.rectTransform.position);
                    Assert(cover.sprite.name == "FrontCloth" && !print.blocksRaycasts && !print.interactable,
                        suffix + " starts on the closed cover with the printed actions gated.");
                    Assert(book.Find("OpenJournalLabel").gameObject.activeInHierarchy == compact &&
                        menu.Find("IllustratedBackdrop").gameObject.activeInHierarchy != compact,
                        suffix + " uses the correct backdrop and touch cue.");
                    if (compact)
                    {
                        var bounds = ScreenRect((RectTransform)book.Find("PageStack"));
                        Assert(Mathf.Abs(bounds.center.x - Screen.width / 2f) < 1.5f,
                            suffix + " centers the closed journal.");
                    }
                    yield return Capture("diary-closed-" + suffix);

                    var pointer = new ExtendedPointerEventData(EventSystem.current)
                    {
                        position = ScreenRect(hitTarget).center,
                        button = PointerEventData.InputButton.Left,
                        pointerType = compact ? UIPointerType.Touch : UIPointerType.MouseOrPen
                    };
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(pointer, hits);
                    Assert(hits.Count > 0 && hits[0].gameObject == hitTarget.gameObject,
                        suffix + " pointer reaches the cover (hit " + (hits.Count == 0 ? "none" : hits[0].gameObject.name) + ").");
                    ExecuteEvents.Execute(hitTarget.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                    if (compact)
                    {
                        yield return Frames(2);
                        Assert(game.UI.DiaryOpeningProgress == 0, "A touch enter waits for a tap.");
                        ExecuteEvents.Execute(hitTarget.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                    }
                    else ExecuteEvents.Execute(hitTarget.gameObject, pointer, ExecuteEvents.pointerExitHandler);

                    Assert(foley.clip != null && foley.clip.name == "Diary opening" &&
                        DiarySoundPeak(foley.clip, 0, .12f) > .12f && DiarySoundPeak(foley.clip, .28f, .65f) > .035f,
                        suffix + " starts the brass release and paper rustle cue.");
                    float startedOpening = Time.unscaledTime;
                    while (game.UI.DiaryOpeningProgress < .47f && Time.unscaledTime < startedOpening + 2)
                        yield return null;
                    Assert(game.UI.DiaryOpeningProgress >= .47f && game.UI.DiaryOpeningProgress < .72f &&
                        !print.blocksRaycasts && !print.interactable && print.alpha == 1,
                        suffix + " has fully printed, gated controls during the opening sweep.");
                    yield return Capture("diary-half-open-" + suffix, settle: false);
                    report.Add(suffix + " captured at " + game.UI.DiaryOpeningProgress.ToString("P0") + " of opening time.");
                    while (!game.UI.IsDiaryOpen && Time.unscaledTime < startedOpening + 2)
                        yield return null;
                    Assert(game.UI.IsDiaryOpen && Time.unscaledTime - startedOpening >= .98f &&
                        Time.unscaledTime - startedOpening < 1.45f, suffix + " opens in a little over one second.");
                    Assert(Vector2.Distance(hinge, RectTransformUtility.WorldToScreenPoint(null, cover.rectTransform.position)) < .1f &&
                        cover.sprite.name == "InsideCloth" && book.Find("FacingLeaf2").gameObject.activeInHierarchy,
                        suffix + " keeps the hinge fixed as the cover and facing page settle.");
                    Assert(cover.ProjectedExtent < -345 && book.Find("FacingLeaf2").GetComponent<HotoDiaryLeaf>().ProjectedExtent < -330,
                        suffix + " renders a full-width facing page and cover beyond the hinge.");
                    Vector2 foreEdge = RectTransformUtility.WorldToScreenPoint(null,
                        cover.rectTransform.TransformPoint(new Vector3(cover.ProjectedExtent, 0)));
                    Assert(size.x == 480 ? foreEdge.x < 0 : foreEdge.x >= 0,
                        suffix + " uses the actual viewport edge when the full cover cannot fit.");
                    Assert(print.blocksRaycasts && print.interactable, suffix + " enables the controls once open.");
                    var primary = FindButton("ContinueButton", true);
                    Assert(primary.colors.normalColor != FindButton("NewGameButton", true).colors.normalColor &&
                        FindText("SaveHint").text == "Day 4 \u00b7 126 coins", suffix + " emphasizes Continue and prints the saved day and coins.");
                    CheckLayout("MainMenu", "open diary " + suffix);
                    yield return Capture("diary-open-" + suffix);
                }

                yield return Frames(2);
                var closePointer = new ExtendedPointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(null, clasp.transform.position),
                    button = PointerEventData.InputButton.Left,
                    pointerType = UIPointerType.MouseOrPen
                };
                var claspHits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(closePointer, claspHits);
                Assert(claspHits.Count > 0 && claspHits[0].gameObject == clasp.gameObject,
                    "The hanging clover receives the click.");
                var mouse = InputSystem.AddDevice<Mouse>("DiaryVerificationMouse");
                try
                {
                    ExecuteEvents.Execute(clasp.gameObject, closePointer, ExecuteEvents.pointerClickHandler);
                    Assert(!game.UI.IsDiaryOpen && !print.blocksRaycasts && !clasp.IsInteractable(),
                        "The clover starts a close and disables the exposed actions.");
                    Assert(foley.clip.name == "Diary closing and locking" &&
                        DiarySoundPeak(foley.clip, .83f, .93f) > .25f && DiarySoundPeak(foley.clip, .97f, 1.055f) > .14f,
                        "Closing plays distinct cover contact and brass lock sounds.");
                    mouse.MakeCurrent();
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = ScreenRect(hitTarget).center });
                    yield return new WaitForSecondsRealtime(.48f);
                    Assert(game.UI.DiaryOpeningProgress > .24f && game.UI.DiaryOpeningProgress < .65f && foley.isPlaying,
                        "The cover visibly swings shut while the closing cue plays.");
                    yield return Capture("diary-closing-947x707", settle: false);
                    yield return new WaitForSecondsRealtime(.66f);
                    Assert(game.UI.DiaryOpeningProgress == 0 && cover.sprite.name == "FrontCloth" && cover.raycastTarget,
                        "The cover closes and stays shut under a stationary pointer.");
                    ExecuteEvents.Execute(hitTarget.gameObject, closePointer, ExecuteEvents.pointerEnterHandler);
                    yield return Frames(2);
                    Assert(game.UI.DiaryOpeningProgress == 0, "The return of the cover cannot retrigger hover under that pointer.");

                    InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(3, 3) });
                    yield return Frames(3);
                    ExecuteEvents.Execute(hitTarget.gameObject, closePointer, ExecuteEvents.pointerEnterHandler);
                    yield return Frames(3);
                    Assert(game.UI.DiaryOpeningProgress > 0, "Leaving the closed cover restores hover opening.");
                }
                finally { InputSystem.RemoveDevice(mouse); }

                yield return Resolution(new Vector2Int(640, 480));
                game.UI.ResetDiary();
                yield return Tap(Key.Enter);
                yield return new WaitForSecondsRealtime(1.18f);
                var continueAction = FindButton("ContinueButton", true);
                Assert(EventSystem.current.currentSelectedGameObject == continueAction.gameObject &&
                    continueAction.GetComponent<Outline>().enabled, "Keyboard opening focuses Continue after the cover settles.");
                yield return Tap(Key.DownArrow);
                Assert(EventSystem.current.currentSelectedGameObject == FindButton("NewGameButton", true).gameObject, "Down moves to New Game.");
                yield return Tap(Key.Tab);
                Assert(EventSystem.current.currentSelectedGameObject == FindButton("HowToPlayButton", true).gameObject, "Tab reaches the guide.");
                yield return Tap(Key.Tab);
                var quit = FindButton("QuitButton", true);
                Assert(EventSystem.current.currentSelectedGameObject == quit.gameObject && quit.GetComponent<Outline>().enabled &&
                    OnScreen((RectTransform)quit.transform), "Quit stays visible and keyboard-focusable on a short window.");
                yield return Capture("diary-short-640x480");

                yield return Resolution(new Vector2Int(480, 400));
                foreach (var name in new[] { "ContinueButton", "NewGameButton", "HowToPlayButton", "QuitButton" })
                {
                    var rect = (RectTransform)FindButton(name, true).transform;
                    Assert(OnScreen(rect) && ScreenRect(rect).height >= 44, name + " remains visible with a 44-pixel target at 480x400.");
                }

                game.UI.DiaryPrefersReducedMotion = () => true;
                clasp.Select();
                yield return Tap(Key.Enter);
                Assert(game.UI.DiaryOpeningProgress == 0 && foley.clip.name == "Diary closing and locking (reduced motion)",
                    "With reduced motion the focused clover locks immediately, and the same Enter does not reopen it.");
                yield return Tap(Key.Enter);
                Assert(game.UI.IsDiaryOpen, "A new Enter reopens the closed diary.");
                game.UI.DiaryPrefersReducedMotion = () => false;

                EventSystem.current.SetSelectedGameObject(null);
                var interaction = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
                ExecuteEvents.Execute(continueAction.gameObject, interaction, ExecuteEvents.pointerEnterHandler);
                yield return new WaitForSecondsRealtime(.10f);
                Assert(continueAction.targetGraphic.canvasRenderer.GetColor() == continueAction.colors.highlightedColor,
                    "Hover applies the printed row's highlight.");
                ExecuteEvents.Execute(continueAction.gameObject, interaction, ExecuteEvents.pointerDownHandler);
                yield return new WaitForSecondsRealtime(.10f);
                Assert(continueAction.targetGraphic.canvasRenderer.GetColor() == continueAction.colors.pressedColor,
                    "Press applies a distinct fill without moving the row.");
                ExecuteEvents.Execute(continueAction.gameObject, interaction, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(continueAction.gameObject, interaction, ExecuteEvents.pointerExitHandler);

                Click("HowToPlayButton");
                Assert(game.Mode == GameMode.Modal && game.ActivePanel == "HowToPlay", "The diary opens the guide.");
                Click("CloseModalButton");
                Assert(game.UI.IsDiaryOpen, "Returning to the menu keeps the diary open.");
                Click("ContinueButton");
                Assert(game.Mode == GameMode.Playing && game.State.Day == 4 && game.State.money == 126,
                    "Continue opens the displayed household.");
            }
            finally { game.UI.DiaryPrefersReducedMotion = opensInstantly; }
        }

        static float DiarySoundPeak(AudioClip clip, float start, float finish)
        {
            var samples = new float[clip.samples];
            if (!clip.GetData(samples, 0)) return 0;
            float peak = 0;
            for (int i = Mathf.FloorToInt(start * clip.frequency); i < Mathf.Min(samples.Length, finish * clip.frequency); i++)
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            return peak;
        }

        IEnumerator LayoutScreens()
        {
            // Exercise playback and interpolation independently of local volume and desktop preferences.
            game.Sounds.Music = 1;
            HotoTween.Reduced = false;
            game.UI.OpenDiary(false, true);
            foreach (Vector2Int size in Sizes())
            {
                yield return Resolution(size);
                string suffix = size.x + "x" + size.y;
                game.MainMenu();
                yield return Capture("menu_" + suffix);
                CheckLayout("MainMenu", "main menu " + suffix);
                var music = game.UI.GetComponent<AudioSource>();
                Assert(music != null && music.loop && music.clip != null && music.isPlaying && music.volume > 0,
                    "Main menu plays the looping title score.");
                AudioClip menuScore = music.clip;
                int playback = music.timeSamples;
                var newGame = (HotoButton)FindButton("NewGameButton", true);
                BringIntoView(newGame);
                Rect hitArea = ScreenRect(newGame.Rect);
                var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = hitArea.center };
                ExecuteEvents.Execute(newGame.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                yield return new WaitForSecondsRealtime(.12f);
                Assert(newGame.VisualScale == 1 && newGame.VisualOffset == 0 && ScreenRect(newGame.Rect) == hitArea,
                    "New Game stays printed in place on press.");
                ExecuteEvents.Execute(newGame.gameObject, pointer, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(newGame.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                Assert(game.Mode == GameMode.MainMenu, "A quick click shows its press before switching screens.");
                yield return new WaitForSecondsRealtime(.13f);
                Assert(game.Mode == GameMode.DifficultyChoice, "New Game opens difficulty choice.");
                Assert(((HotoButton)FindButton("HardButton", true)).VisualOffset > 0, "Difficulty options still slide in.");
                yield return Capture("difficulty_" + suffix);
                CheckLayout("DifficultyChoice", "difficulty " + suffix);
                Click("HardButton");
                Assert(game.Mode == GameMode.CharacterChoice, "Redesigned New Game opens character portraits.");
                yield return Capture("choice_" + suffix);
                CheckLayout("CharacterChoice", "character choice " + suffix);
                Assert(music.isPlaying && music.clip == menuScore && music.timeSamples != playback,
                    "Character selection continues the same advancing score.");
                Click("BackButton");
                Assert(game.Mode == GameMode.DifficultyChoice, "Back returns to difficulty choice.");
                Click("DifficultyBackButton");
                Assert(game.Mode == GameMode.MainMenu, "Character-choice Back returns to the main menu.");
                yield return BeginCampaign("Boy");
                yield return Capture("interior_" + suffix);
                CheckLayout("GameplayHUD", "gameplay HUD " + suffix);
                Click("PauseButton");
                yield return Capture("pause_" + suffix);
                CheckLayout("PauseScreen", "pause journal " + suffix);
                Assert(!game.UI.transform.Find("HotoCanvas/GameplayHUD").gameObject.activeSelf, "Pause journal hides the underlying gameplay HUD.");
                Click("PausedHowToPlayButton");
                yield return Capture("howto_" + suffix);
                CheckLayout("HowToPlay", "How to Play " + suffix);
                Assert(music.isPlaying && music.clip == menuScore && music.volume > 0,
                    "How to Play plays the shared menu score.");
                Click("CloseModalButton");
                Assert(game.Mode == GameMode.Paused, "How to Play returns to its originating pause screen.");
                Click("ResumeButton");
                yield return OpenAt("Merchant");
                yield return Capture("shop_" + suffix);
                CheckLayout("InteractionModal", "merchant " + suffix);
                Click("CloseModalButton");
                game.SetLocation("Exterior", 0, -1.4f);
                yield return Capture("exterior_" + suffix);
                Click("PauseButton"); Click("SaveAndMenuButton");
            }
            yield return Resolution(new Vector2Int(1280, 720));
        }

        IEnumerator WorkshopUpgrades()
        {
            yield return BeginCampaign("Girl");
            var state = game.State;
            state.cured = true;
            int opens = GameSimulation.HoursFor("Job").Opens;
            state.totalMinutes = opens;
            yield return OpenAt("Job");
            var work = (RectTransform)FindButton("NpcOptionButton0", true).transform;
            var upgrade = (RectTransform)FindButton("NpcOptionButton1", true).transform;
            Assert(work.anchoredPosition.y > upgrade.anchoredPosition.y, "Upgrade tools appears below Work a shift.");
            game.Perform(GameSimulation.UpgradeStove);
            Assert(game.Mode == GameMode.Modal && state.stoveLevel == 0, "The work menu cannot purchase an upgrade directly.");
            Click("NpcOptionButton1");
            Assert(game.ActivePanel == GameSimulation.WorkshopUpgrades && FindText("ModalBody").text.Contains("every day"),
                "Tool Upgrades opens the carpenter's hint.");
            Assert(FindButton("NpcOptionButton2", true).GetComponentInChildren<TextMeshProUGUI>().text == "Axe", "Tool choices show their names.");
            yield return Capture("workshop_upgrades");
            CheckLayout("InteractionModal", "workshop upgrades");
            state.money = 0;
            Click("NpcOptionButton0");
            Assert(!FindButton("ConfirmActionButton0", false).IsInteractable() && FindText("ToolEnergyAfter").text.Length > 0,
                "An unaffordable upgrade still previews its benefit and disables purchase.");
            yield return Capture("workshop_upgrade_confirmation");
            Click("NpcBackButton");
            Click("TradeBackButton");
            Assert(game.ActivePanel == "Job", "The back arrow returns to the Workshop menu.");

            for (int day = 0; day < 3; day++)
            {
                state.totalMinutes = day * 1440 + opens;
                yield return ConfirmNpc(0);
                Assert(game.Sim.WorkshopDiscount == (day == 2), "Half-price loyalty starts after three completed consecutive shifts.");
                if (day == 0)
                    Assert(SaveStore.TryLoad(out var partial) && partial.workshopStreak == 1 && partial.jobDay == state.Day,
                        "An unfinished loyalty streak survives the campaign save.");
            }
            Click("NpcBackButton");
            Click("NpcOptionButton1");
            Assert(FindText("ModalBody").text.Contains("best prices"), "The carpenter acknowledges loyalty in dialogue.");
            yield return Resolution(new Vector2Int(480, 800));
            yield return Capture("workshop_upgrades_narrow");
            CheckLayout("InteractionModal", "workshop upgrades narrow");
            state.money = 1000;
            string[] tools = { GameSimulation.UpgradeStove, GameSimulation.UpgradeFishingRod, GameSimulation.UpgradeAxe };
            for (int i = 0; i < tools.Length; i++)
            {
                Click("NpcOptionButton" + i);
                var preview = game.Sim.ToolPreview(tools[i]);
                Assert(FindText("ToolTimeAfter").text == $"{preview.After.Minutes:0.#}" &&
                    FindText("ToolEnergyAfter").text == $"{preview.After.Energy:0.#}",
                    "Upgrade confirmation previews both savings for " + HotoText.ToolName(tools[i]) + ".");
                for (int tier = 1; tier <= 2; tier++)
                {
                    int price = (tier == 1 ? game.Config.toolUpgrade1Cost : game.Config.toolUpgrade2Cost) / 2;
                    int before = state.money;
                    Assert(FindText("CoinTotal").text == $"−{price:N0}", "Confirmation shows the half-price charge.");
                    yield return Confirm(0, true);
                    Assert(state.money == before - price && game.Sim.ToolUpgradeLevel(tools[i]) == tier,
                        "Repeat clicks grant and charge exactly one tier.");
                }
                Click("NpcBackButton");
                Assert(!FindButton("NpcOptionButton" + i, false).IsInteractable(), "A fully upgraded tool is disabled in the list.");
            }
            Click("CloseModalButton");
            state.totalMinutes = (state.Day - 1) * 1440 + 12 * 60;
            game.SetLocation("BankInterior", 0, -1.4f);
            game.Interact("Banker");
            Canvas.ForceUpdateCanvases();
            var lastChoice = FindButton("BankGuideButton", true);
            var content = lastChoice.transform.parent;
            var portrait = (RectTransform)content.Find("InteractionArt");
            var bottom = ScreenRect((RectTransform)lastChoice.transform);
            Assert(Mathf.Abs(ScreenRect(portrait).yMin - bottom.yMin) < 1 &&
                portrait.Find("Scene").GetComponent<Image>().preserveAspect,
                "Teller portrait frame reaches Bank guide and preserves its sprite aspect ratio.");
            yield return Capture("bank_portrait_narrow");
            Assert(SaveStore.TryLoad(out var loaded) && loaded.stoveLevel == 2 && loaded.fishingRodLevel == 2 &&
                loaded.axeLevel == 2 && loaded.workshopStreak == 3, "Purchased upgrades and loyalty survive the campaign save.");
            Click("CloseModalButton");
            yield return Resolution(new Vector2Int(1280, 720));
            foreach (var (level, shifts) in new[] { (Difficulty.Medium, 2), (Difficulty.Hard, 3) })
            {
                game.NewGame();
                Click(level + "Button");
                Click("ChooseBoyButton");
                SkipPractice();
                game.State.totalMinutes = opens;
                yield return OpenAt("Job");
                SelectNpcOption(0);
                for (int i = 0; i < shifts; i++)
                {
                    yield return Confirm(0);
                    Assert(game.Sim.ShiftsLeft == shifts - i - 1 && !game.Sim.WorkshopDiscount,
                        level + " counts today's shifts without granting an early discount.");
                    if (i == 0) yield return Capture(level + "-shift");
                }
                Assert(!FindButton("ConfirmActionButton0", false).interactable, "Shift cap disables the next shift.");
                Click("CloseModalButton");
                game.State.money = 500;
                game.State.totalMinutes = 10 * 60;
                yield return OpenAt("Job");
                Click("NpcOptionButton1");
                Click("NpcOptionButton1");
                yield return Capture(level + "-rod");
                CheckLayout("InteractionModal", level + " rod preview");
                var box = GameObject.Find("ToolUsageBox").transform;
                foreach (string part in new[] { "Before", "Arrow", "After", "Icon" })
                {
                    var time = (RectTransform)box.Find("ToolTime" + part);
                    var energy = (RectTransform)box.Find("ToolEnergy" + part);
                    var topRow = ScreenRect(time);
                    var bottomRow = ScreenRect(energy);
                    // Adjacent text boxes share an edge. Icons are inset within each row.
                    Assert(Mathf.Abs(topRow.center.x - bottomRow.center.x) < .1f &&
                        topRow.yMin >= bottomRow.yMax - .1f &&
                        Mathf.Abs(topRow.center.y - ScreenRect(FindText("ToolTimeAfter").rectTransform).center.y) < .1f &&
                        Mathf.Abs(bottomRow.center.y - ScreenRect(FindText("ToolEnergyAfter").rectTransform).center.y) < .1f,
                        part + " aligns across both rows.");
                }
                Assert(box.Find("ToolTimeIcon").GetComponent<Image>().sprite == ProceduralArt.Art("icon_clock") &&
                    box.Find("ToolEnergyIcon").GetComponent<Image>().sprite == ProceduralArt.Art("icon_energy"),
                    "Tool units use the clock and energy sprites.");
                Click("CloseModalButton");
                yield return OpenAt("Sleep");
                Assert(FindText("ModalBody").text == "Sleep until 06:00 tomorrow.", "Sleep shows only the wake time.");
                yield return Capture(level + "-sleep");
                Click("CloseModalButton");
                yield return OpenAt("Banker");
                Assert(FindText("ModalBody").text.Contains("Good morning"), "Morning greeting.");
                int rate = level == Difficulty.Medium ? 4 : 3;
                Assert(FindButton("NpcOptionButton0", true).GetComponentInChildren<TextMeshProUGUI>().text.Contains($"+{rate}% each midnight"),
                    level + " savings rate before signup.");
                Click("BankGuideButton");
                yield return Capture(level + "-savings-guide");
                CheckSavingsGuide(rate);
                Click("BankGuideBackButton");
                Click("NpcOptionButton1");
                Assert(!game.State.adultConfirmed && game.ActivePanel == "CardAge", "New campaigns ask again.");
                Click("AgeYes");
                Assert(!FindButton("BlackCardButton", false).interactable, "Mortgage blocks Black.");
                yield return Capture(level + "-offers");
                Click("GoldCardButton");
                yield return Capture(level + "-gold");
                Assert(!game.State.savingsOpen && game.State.creditCard == CreditCard.Gold &&
                    FindButton("NpcOptionButton2", true).GetComponentInChildren<TextMeshProUGUI>().text == "Borrow",
                    "Credit can be opened independently.");
                Click("NpcOptionButton0");
                SelectNpcOption(2);
                Assert(FindText("ModalStatus").text.Contains($"+{rate}% each midnight"), level + " deposit rate.");
                yield return Capture(level + "-deposit");
                game.UI.GetComponentInChildren<TMP_InputField>().text = "100";
                yield return Confirm(0);
                Click("CloseModalButton");
                game.SaveAndMenu();
                game.ContinueGame();
                yield return OpenAt("Sleep");
                game.Sim.DrawDailyEvent = () => DailyEvent.BankFreeze;
                yield return Confirm(0);
                CheckWakePopup();
                Assert(game.State.savings == 100 + rate, level + " first midnight pays the displayed rate after Continue.");
            }
        }

        IEnumerator CharacterPresentation()
        {
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080),
                new Vector2Int(1024, 768), new Vector2Int(640, 480), new Vector2Int(480, 800) })
            {
                yield return Resolution(size);
                string suffix = size.x + "x" + size.y;
                game.MainMenu();
                game.UI.OpenDiary(false, true);
                yield return Capture("character_title_" + suffix);
                CheckLayout("MainMenu", "updated character title " + suffix);
                Click("NewGameButton"); Click("EasyButton");
                foreach (string who in new[] { "Boy", "Girl" })
                {
                    var picture = game.UI.transform.Find("HotoCanvas/CharacterChoice/CharacterChoiceCard/ResponsiveViewport/ResponsiveContent/" + (who == "Girl" ? "RightPage/" : "LeftPage/") + who + "PortraitCard/CharacterIllustration/Picture").GetComponent<Image>();
                    Assert(picture.sprite.name == "HOTO_Coastal_menu_choice_" + who.ToLowerInvariant(), who + " selection uses the supplied image-3 illustration.");
                }
                yield return Capture("character_selection_" + suffix);
                CheckLayout("CharacterChoice", "updated character selection " + suffix);
                foreach (string who in new[] { "Boy", "Girl" })
                {
                    yield return BeginCampaign(who);
                    var portrait = game.UI.transform.Find("HotoCanvas/GameplayHUD/HouseholdStatus/ToggleStatsButton/ChildPortrait").GetComponent<Image>();
                    Assert(portrait.sprite.name == "HOTO_Coastal_portrait_" + who.ToLowerInvariant(), who + " stats use the new head-only crop.");
                    Assert(portrait.preserveAspect && portrait.sprite.rect.height < 90 && portrait.sprite.rect.width < 120, who + " head crop fits its icon without stretching.");
                    foreach (var image in game.UI.GetComponentsInChildren<Image>(true))
                        Assert(image.sprite == null || (image.sprite.name != "HOTO_Coastal_head_boy" && image.sprite.name != "HOTO_Coastal_head_girl"), "UI excludes old modular heads: " + image.name);
                    yield return Capture("character_stats_" + who.ToLowerInvariant() + "_" + suffix);
                    CheckLayout("GameplayHUD", who + " updated portrait HUD " + suffix);
                    game.PauseGame();
                    yield return Capture("character_pause_" + who.ToLowerInvariant() + "_" + suffix);
                    CheckLayout("PauseScreen", who + " pause " + suffix);
                    game.ResumeGame();
                    // Visual-only ending fixture in this runner's isolated save.
                    game.State.cured = true; game.State.houseLevel = 1;
                    game.State.terminal = true; game.State.won = true;
                    game.State.endReason = "Character artwork verification fixture.";
                    yield return Frames(3);
                    Assert(game.Mode == GameMode.Victory, who + " fixture enters the victory screen.");
                    yield return RevealBook("win-" + who + suffix);
                    var ending = game.UI.transform.Find("HotoCanvas/CampaignEnding/EndingCard/ResponsiveViewport/ResponsiveContent/LeftPage/EndingArtwork/EndingIllustration/Picture");
                    Assert(ending != null && ending.GetComponent<Image>().sprite.name == "HOTO_Coastal_Ending/victory_" + who.ToLowerInvariant(), who + " victory illustration matches the character.");
                    yield return Capture("character_ending_" + who.ToLowerInvariant() + "_" + suffix);
                    CheckLayout("CampaignEnding", who + " updated victory " + suffix);
                    yield return BeginCampaign(who);
                    game.State.terminal = true; game.State.won = false;
                    game.State.endReason = "Character artwork defeat fixture.";
                    yield return Frames(3);
                    Assert(game.Mode == GameMode.Defeat, who + " fixture enters the defeat screen.");
                    yield return RevealBook("loss-" + who + suffix);
                    Assert(ending.GetComponent<Image>().sprite.name == "HOTO_Coastal_Ending/defeat_" + who.ToLowerInvariant(), who + " defeat illustration matches the character.");
                    yield return Capture("character_defeat_" + who.ToLowerInvariant() + "_" + suffix);
                    CheckLayout("CampaignEnding", who + " updated defeat " + suffix);
                }
            }
            report.Add("Character presentation verification covers title, selection, both head icons, pause and both endings at five sizes; uses isolated visual fixtures.");
        }

        IEnumerator Resolution(Vector2Int size)
        {
            Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.35f);
            yield return null;
            Assert(Screen.width == size.x && Screen.height == size.y, "Player resolution is " + size.x + "x" + size.y + " (actual " + Screen.width + "x" + Screen.height + ").");
        }

        static Vector2Int[] Sizes() => new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1024, 768) };

        IEnumerator FamilyNPCPresentation()
        {
            report.Add("Focused art fixtures call Interact directly; they verify rendered animation states rather than OS keyboard focus.");
            UnityEngine.Rendering.SplashScreen.Stop(UnityEngine.Rendering.SplashScreen.StopBehavior.StopImmediate);
            yield return new WaitForSecondsRealtime(.5f);
            yield return Resolution(new Vector2Int(1280, 720));
            yield return BeginCampaign("Girl");
            yield return PositionAt("Mom");
            var face = FindTransform("Mom Head").GetComponent<SpriteRenderer>();
            var blanket = FindTransform("Breathing Blanket").GetComponent<SpriteRenderer>();
            Assert(face.sprite.name.StartsWith("HOTO_Coastal_mom_bed_"), "Bed uses the supplied face-up strip.");
            Assert(face.bounds.Intersects(blanket.bounds), "Blanket overlaps the neck edge of the head bounds.");
            var before = face.sprite;
            yield return new WaitForSecondsRealtime(.21f);
            Assert(face.sprite != before, "Mom's bed strip advances on real gameplay frames.");
            yield return Capture("mom_bed_1280x720");
            game.Interact("Mom"); yield return Frames(3);
            yield return Capture("mom_care_1280x720");
            Click("CloseModalButton");
            string[] kinds = { "Merchant", "Clinic", "Job" };
            string[] roles = { "merchant", "healer", "carpenter" };
            for (int i = 0; i < kinds.Length; i++)
            {
                yield return PositionAt(kinds[i]);
                var npc = FindTransform(kinds[i] + " Villager").GetComponent<SpriteRenderer>();
                Assert(npc.sprite.name.StartsWith("HOTO_Coastal_npc_" + roles[i] + "_idle_"), kinds[i] + " uses its supplied idle row.");
                before = npc.sprite;
                yield return new WaitForSecondsRealtime(.25f);
                Assert(npc.sprite != before, kinds[i] + " idle animation advances.");
                yield return Capture(roles[i] + "_idle");
                game.Interact(kinds[i]); yield return Frames(3);
                yield return new WaitForSecondsRealtime(.16f);
                Assert(npc.sprite.name.StartsWith("HOTO_Coastal_npc_" + roles[i] + "_talk_"), kinds[i] + " switches to its talking row during interaction.");
                before = npc.sprite;
                yield return new WaitForSecondsRealtime(.17f);
                Assert(npc.sprite != before, kinds[i] + " talking animation advances while the popup is open.");
                Image picture = null;
                foreach (var candidate in game.UI.GetComponentsInChildren<Image>(true))
                    if (candidate.name == "Scene" && candidate.transform.parent.name == "InteractionArt") picture = candidate;
                Assert(picture != null && picture.sprite.name.StartsWith("HOTO_Coastal_npc_" + roles[i] + "_talk_"), kinds[i] + " popup displays the matching animated owner.");
                yield return Capture(roles[i] + "_talk");
                Click("CloseModalButton");
                yield return Frames(3);
                Assert(npc.sprite.name.Contains("_idle_"), kinds[i] + " returns to idle after closing interaction.");
            }
            foreach (string who in new[] { "Boy", "Girl" })
            {
                yield return BeginCampaign(who);
                game.State.cured = true; game.State.houseLevel = 1;
                game.State.terminal = true; game.State.won = true;
                yield return Frames(3);
                yield return Capture("mom_ending_" + who.ToLowerInvariant());
            }
        }

        IEnumerator WeatherControls()
        {
            yield return BeginCampaign("Girl");
            yield return Resolution(new Vector2Int(1280, 720));
            var light = FindTransform("Clear sky light").GetComponent<SpriteRenderer>();
            var gusts = FindTransform("Wind gusts");
            var shower = FindTransform("Rain shower");
            var windows = Array.FindAll(game.World.GetComponentsInChildren<SpriteRenderer>(true), r => r.name == "Weather window ray");
            Assert(!light.enabled && Array.FindAll(windows, r => r.isVisible || (r.enabled && r.gameObject.activeInHierarchy)).Length == 1,
                "The cottage has one window ray and no outdoor overlay.");
            yield return Capture("weather_cottage_window");
            float originalTime = game.State.totalMinutes;
            game.State.totalMinutes = 720;
            game.SetLocation("BankInterior", 0, -1.9f);
            Assert(!light.enabled && Array.FindAll(windows, r => r.enabled && r.gameObject.activeInHierarchy).Length == 2,
                "Both bank windows light the room locally.");
            yield return Capture("bank_open");
            game.State.totalMinutes = 900;
            yield return Frames(3);
            var lobby = FindTransform("Bank Lobby and Vault").GetComponent<SpriteRenderer>();
            foreach (int hour in new[] { 15, 22 })
            {
                game.State.totalMinutes = hour * 60;
                yield return Frames(3);
                Assert(lobby.sprite == ProceduralArt.Art("bank_room_unlit") &&
                    Array.FindAll(windows, r => r.enabled && r.gameObject.activeInHierarchy).Length == 2,
                    "Bank lamps off with both windows still lit at " + hour);
                yield return Capture(hour == 15 ? "bank_closed" : "bank_moonlight");
            }
            game.State.totalMinutes = originalTime;
            Assert(!Array.Exists(game.UI.GetComponentsInChildren<Transform>(true), t => t.name == "WeatherBacking"),
                "The clock HUD has no weather readout.");
            game.SetLocation("Exterior", -25, -1.9f);
            var mouse = InputSystem.AddDevice<Mouse>("WeatherTestMouse");
            yield return Tap(Key.F8);
            Click("DebugFreezeTime");
            var clock = FindButton("DebugSetTime", true).transform.parent.GetComponentInChildren<TMP_InputField>();
            clock.SetTextWithoutNotify("09:00");
            Click("DebugSetTime");
            var previous = Weather.Sunny;
            (Color32[] pixels, float cameraX) dayPattern = default;
            foreach (Weather weather in new[] { Weather.Windy, Weather.Rainy, Weather.Sunny })
            {
                Click("Debug" + weather);
                Assert(game.State.weather == weather, "Debug menu selects " + weather);
                if (weather == Weather.Windy) yield return Capture("weather_debug");
                yield return Tap(Key.F8);
                yield return new WaitForSecondsRealtime(.55f);
                Assert(light.enabled == (weather == Weather.Sunny || previous == Weather.Sunny) &&
                    gusts.gameObject.activeSelf == (weather == Weather.Windy || previous == Weather.Windy) &&
                    shower.gameObject.activeSelf == (weather == Weather.Rainy || previous == Weather.Rainy),
                    "Outgoing and incoming visuals overlap during transition to " + weather);
                if (weather == Weather.Rainy) yield return Capture("weather_transition");
                yield return new WaitForSecondsRealtime(HotoWeatherVisuals.TransitionSeconds);
                Assert(light.enabled == (weather == Weather.Sunny) && gusts.gameObject.activeSelf == (weather == Weather.Windy) &&
                    shower.gameObject.activeSelf == (weather == Weather.Rainy), "Crossfade settles on " + weather);
                if (weather == Weather.Windy)
                {
                    var stroke = Array.Find(gusts.GetComponentsInChildren<LineRenderer>(), line => line.enabled);
                    Assert(stroke != null, "Wind has a visible gust.");
                    Vector3 tip = stroke.GetPosition(stroke.positionCount - 1), tail = stroke.GetPosition(0);
                    yield return new WaitForSecondsRealtime(.14f);
                    Assert(!stroke.enabled || stroke.GetPosition(0) != tail || stroke.GetPosition(stroke.positionCount - 1) != tip,
                        "A gust changes its drawn path over time.");
                    var leaves = FindTransform("Airborne leaves");
                    Assert(leaves.childCount > 1 && leaves.GetChild(0).localScale.y != leaves.GetChild(1).localScale.y &&
                        leaves.GetChild(0).rotation != leaves.GetChild(1).rotation, "Leaves have independent sizes and rotations.");
                }
                if (weather == Weather.Sunny)
                {
                    CheckWeatherLight(light, "day");
                    dayPattern = SampleWeatherLight(light);
                }
                yield return Capture("weather_" + weather);
                if (weather == Weather.Sunny)
                {
                    yield return WalkThroughLight(light, "sunlight");
                    yield return CheckOutdoorRayDirections(light);
                }
                if (weather == Weather.Rainy) yield return RainImpactsAndLightning(shower);
                Queue(Key.D);
                yield return Frames(3);
                yield return new WaitForFixedUpdate();
                var body = game.World.PlayerTransform.GetComponent<Rigidbody2D>();
                float expected = game.Config.movementSpeed * (weather == Weather.Windy ? 2 : weather == Weather.Rainy ? .75f : 1.25f);
                Assert(Mathf.Abs(body.linearVelocity.x - expected) < .01f, weather + " applies its walking speed");
                Queue();
                yield return Frames(3);
                Vector2 target = game.World.WorldCamera.WorldToScreenPoint(body.position + Vector2.right * 3);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = target }.WithButton(MouseButton.Left));
                yield return Frames(2);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = target });
                yield return new WaitForFixedUpdate();
                Assert(Mathf.Abs(body.linearVelocity.magnitude - expected) < .02f, weather + " applies its click-to-walk speed");
                yield return Tap(Key.F8);
                previous = weather;
            }
            var drop = shower.GetChild(0).GetComponent<SpriteRenderer>();
            Click("DebugRainy");
            yield return new WaitForSecondsRealtime(.6f);
            float partialRain = drop.color.a;
            Assert(partialRain > 0 && partialRain < .48f, "Rain builds up gradually.");
            Click("DebugWindy");
            yield return Frames(2);
            Assert(drop.color.a > 0 && Mathf.Abs(drop.color.a - partialRain) < .08f, "Changing weather mid-fade preserves current rain opacity.");
            game.SetDebugTimeOfDay(16 * 60);
            Click("DebugSunny");
            yield return new WaitForSecondsRealtime(HotoWeatherVisuals.TransitionSeconds + .1f);
            CheckStationaryLight(dayPattern, SampleWeatherLight(light), "late afternoon");
            game.SetDebugTimeOfDay(23 * 60);
            Click("DebugSunny");
            yield return Tap(Key.F8);
            yield return new WaitForSecondsRealtime(HotoWeatherVisuals.TransitionSeconds + .1f);
            CheckStationaryLight(dayPattern, SampleWeatherLight(light), "night");
            CheckWeatherLight(light, "night");
            yield return Capture("weather_moonlight");
            yield return WalkThroughLight(light, "moonlight");
        }

        IEnumerator RainImpactsAndLightning(Transform shower)
        {
            var contacts = Array.FindAll(shower.GetComponentsInChildren<SpriteRenderer>(), r => r.name == "Rain contact");
            int ripples = 0, splashes = 0;
            float until = Time.realtimeSinceStartup + 3;
            while ((ripples == 0 || splashes == 0) && Time.realtimeSinceStartup < until)
            {
                foreach (var contact in contacts)
                {
                    if (!contact.enabled) continue;
                    if (contact.sprite == ProceduralArt.Get("Ring"))
                    {
                        Assert(HotoShore.IsRainWater(contact.transform.position), "Expanding ring lands on open water.");
                        ripples++;
                    }
                    else splashes++;
                }
                yield return null;
            }
            Assert(ripples > 0 && splashes > 0, "Coastal rain produces both ground spray and water rings.");
            Assert(!HotoShore.IsRainWater(new Vector2(-27.5f, 1.25f)) && HotoShore.IsRainWater(new Vector2(-29, 1.25f)),
                "The pier deck and adjacent sea use different impacts.");
            yield return CheckLightningCluster("weather_lightning", 2);
            Vector2 coast = game.World.PlayerTransform.position;
            yield return Resolution(new Vector2Int(600, 800));
            game.SetLocation("Exterior", 37, -1.9f);
            yield return CheckLightningCluster("weather_lightning_east", 1);
            yield return Resolution(new Vector2Int(1280, 720));
            game.SetLocation("Exterior", coast.x, coast.y);
        }

        IEnumerator CheckLightningCluster(string capture, int minimumInView)
        {
            var flash = FindTransform("Lightning screen flash").GetComponent<SpriteRenderer>();
            var cloud = FindTransform("Lightning inside clouds").GetComponent<SpriteRenderer>();
            var bolts = Array.FindAll(game.World.GetComponentsInChildren<LineRenderer>(), line => line.name == "Cloud lightning");
            float until = Time.realtimeSinceStartup + 18;
            while ((!flash.enabled || flash.color.a < .12f ||
                Array.FindAll(bolts, bolt => bolt.enabled && bolt.startColor.a > .28f).Length < 2) &&
                Time.realtimeSinceStartup < until) yield return null;
            Assert(flash.enabled && flash.color.a >= .12f, "A rainy spell flashes the screen.");
            var glows = cloud.sharedMaterial.GetVectorArray("_StrikeLights");
            var sources = new List<float>();
            int inView = 0;
            foreach (var bolt in bolts)
            {
                if (!bolt.enabled || bolt.startColor.a <= .05f) continue;
                Vector3 source = bolt.GetPosition(0);
                Assert(Array.Exists(glows, g => Mathf.Abs(g.x - source.x) < .01f && g.z > .05f),
                    "A cloud glows at the origin of its own bolt.");
                Assert(!sources.Exists(x => Mathf.Abs(x - source.x) < 1), "Simultaneous bolts originate in separate clouds.");
                sources.Add(source.x);
                Vector3 viewport = game.World.WorldCamera.WorldToViewportPoint(source);
                if (viewport.x > .02f && viewport.x < .98f && viewport.y > 0 && viewport.y < 1) inView++;
            }
            Assert(cloud.enabled && sources.Count >= 2 && sources.Count <= 3 && inView >= minimumInView,
                "Two or three clouds thunder together with visible bolts in the current viewport.");
            yield return Capture(capture, false);
            yield return new WaitForSecondsRealtime(1);
            Assert(!flash.enabled && !cloud.enabled, "The flash and cloud afterglow subside.");
        }

        (Color32[] pixels, float cameraX) SampleWeatherLight(SpriteRenderer light)
        {
            // Isolate the rendered pattern from changing sky colours, HUD, and moving characters.
            var backdrop = ProceduralArt.Shape("Lighting test backdrop", null, light.transform.position,
                light.transform.localScale, 0x333333, light.sortingOrder - 1);
            var canvas = game.UI.GetComponentInChildren<Canvas>(true);
            var material = light.sharedMaterial;
            var tint = material.GetColor("_LightColor");
            float strength = material.GetFloat("_Strength");
            bool canvasEnabled = canvas.enabled;
            try
            {
                canvas.enabled = false;
                material.SetColor("_LightColor", Color.white);
                material.SetFloat("_Strength", .5f);
                var frame = CaptureOffscreen();
                var pixels = frame.GetPixels32();
                Destroy(frame);
                return (pixels, game.World.WorldCamera.transform.position.x);
            }
            finally
            {
                backdrop.gameObject.SetActive(false);
                Destroy(backdrop.gameObject);
                canvas.enabled = canvasEnabled;
                material.SetColor("_LightColor", tint);
                material.SetFloat("_Strength", strength);
            }
        }

        void CheckStationaryLight((Color32[] pixels, float cameraX) before, (Color32[] pixels, float cameraX) after, string phase)
        {
            // Compare only the scenery visible in both captures, allowing for a subpixel camera offset.
            float pixelsPerUnit = Screen.height / (2 * game.World.WorldCamera.orthographicSize);
            int shift = Mathf.RoundToInt((after.cameraX - before.cameraX) * pixelsPerUnit);
            int changed = 0, compared = 0;
            for (int y = 4; y < Screen.height - 4; y += 7)
            for (int x = 4 + Mathf.Max(0, shift); x < Screen.width - 4 + Mathf.Min(0, shift); x += 7)
            {
                int i = y * Screen.width + x;
                if (Math.Abs(before.pixels[i].r - after.pixels[i - shift].r) > 4) changed++;
                compared++;
            }
            Assert(compared > 1000 && changed < compared * .01f, "Light stays on the same scenery " + phase);
        }

        IEnumerator WalkThroughLight(SpriteRenderer light, string when)
        {
            var player = game.World.PlayerTransform;
            var camera = game.World.WorldCamera;
            Vector2 original = player.position;
            game.SetLocation("Exterior", -15, -1.9f);
            var shade = SampleWeatherLight(light);
            int ChestPixel()
            {
                Vector2 point = camera.WorldToScreenPoint(player.position + Vector3.up * .75f);
                return Mathf.FloorToInt(point.y) * Screen.width + Mathf.FloorToInt(point.x);
            }
            int shadeLevel = shade.pixels[ChestPixel()].r;
            yield return Capture("weather_" + when + "_shade");
            Queue(Key.D);
            float until = Time.realtimeSinceStartup + 3;
            while (player.position.x < -11.25f && Time.realtimeSinceStartup < until) yield return null;
            Queue();
            yield return Frames(3);
            var lit = SampleWeatherLight(light);
            Assert(lit.cameraX - shade.cameraX > 2.5f, "The camera follows the walk through " + when);
            Assert(lit.pixels[ChestPixel()].r > shadeLevel + 20, "The character walks from shade into " + when);
            CheckStationaryLight(shade, lit, "while the camera follows the character in " + when);
            yield return Capture("weather_" + when + "_lit");
            Queue(Key.A);
            until = Time.realtimeSinceStartup + 3;
            while (player.position.x > -15 && Time.realtimeSinceStartup < until) yield return null;
            Queue();
            yield return Frames(3);
            int returnLevel = SampleWeatherLight(light).pixels[ChestPixel()].r;
            Assert(player.position.x <= -15 && Math.Abs(returnLevel - shadeLevel) < 5,
                "The character walks back out of " + when + " into the original shade.");
            game.SetLocation("Exterior", original.x, original.y);
        }

        void CheckWeatherLight(SpriteRenderer light, string when)
        {
            Assert(light.sortingOrder > game.World.PlayerTransform.Find("Visual").GetComponent<SortingGroup>().sortingOrder,
                "Weather light draws over the character by " + when);
            var lit = CaptureOffscreen();
            light.enabled = false;
            var unlit = CaptureOffscreen();
            light.enabled = true;
            var a = lit.GetPixels32();
            var b = unlit.GetPixels32();
            int[] hits = new int[4], gaps = new int[4], samples = new int[4];
            for (int y = 4; y < lit.height; y += 8)
            for (int x = 4; x < lit.width; x += 8)
            {
                int i = y * lit.width + x;
                int quadrant = (x < lit.width / 2 ? 0 : 1) + (y < lit.height / 2 ? 0 : 2);
                int gain = a[i].r - b[i].r + a[i].g - b[i].g + a[i].b - b[i].b;
                if (gain > 28) hits[quadrant]++;
                if (gain <= 2) gaps[quadrant]++;
                samples[quadrant]++;
            }
            Destroy(lit);
            Destroy(unlit);
            for (int i = 0; i < samples.Length; i++)
                Assert(hits[i] > samples[i] * .03f && gaps[i] > samples[i] * .25f,
                    "Bright patches and untouched gaps are visible in quadrant " + i + " by " + when);
        }

        IEnumerator CheckOutdoorRayDirections(SpriteRenderer light)
        {
            Vector2 original = game.World.PlayerTransform.position;
            Vector2 source = light.sharedMaterial.GetVector("_OutdoorLightSource");
            foreach (float center in new[] { -13f, 6f, 25f })
            {
                game.SetLocation("Exterior", center, -1.9f);
                var pixels = SampleWeatherLight(light).pixels;
                CheckLocalRayAlignment(pixels, center, source);
                int w = Screen.width;
                for (int half = 0; half < 2; half++)
                {
                    // Measure the ground and canopy. Dapple varies in both directions while retaining a southeast bias.
                    double along = 0, across = 0;
                    for (int y = 8; y < Screen.height * 3 / 4; y += 8)
                    for (int x = half * w / 2 + 8; x < (half + 1) * w / 2 - 8; x += 8)
                    {
                        int i = y * w + x;
                        int alongDelta = pixels[i + 8 - 6 * w].r - pixels[i].r;
                        int acrossDelta = pixels[i + 6 + 8 * w].r - pixels[i].r;
                        along += alongDelta * alongDelta;
                        across += acrossDelta * acrossDelta;
                    }
                    Assert(along > .10 * across && along < .65 * across,
                        "Ground and tree light breaks into patches along the southeast rays around world x=" + center + ", view half " + half);
                }
            }
            yield return Capture("weather_town_light");
            game.SetLocation("Exterior", original.x, original.y);
        }

        void CheckLocalRayAlignment(Color32[] pixels, float center, Vector2 source)
        {
            // Compare brightness peaks across two arcs around the source. A patch can end between
            // arcs, but a continuing bright core must stay on the same ray.
            var camera = game.World.WorldCamera;
            var near = new int[127];
            var far = new int[near.Length];
            int continuing = 0, shifted = 0;
            int Red(Vector2 point)
            {
                Vector3 screen = camera.WorldToScreenPoint(point);
                int x = Mathf.FloorToInt(screen.x), y = Mathf.FloorToInt(screen.y);
                return x >= 0 && x < Screen.width && y >= 0 && y < Screen.height ? pixels[y * Screen.width + x].r : -1;
            }
            foreach (float height in new[] { -1.5f, .4f, 2.5f })
            {
                float radius = Vector2.Distance(source, new Vector2(center, height));
                for (int i = 0; i < near.Length; i++)
                {
                    Vector2 direction = (new Vector2(center + (i - near.Length / 2) * .11f, height) - source).normalized;
                    near[i] = Red(source + direction * radius);
                    far[i] = Red(source + direction * (radius + 1.2f));
                }
                for (int i = 4; i < near.Length - 4; i++)
                {
                    if (near[i - 4] < 0 || near[i + 4] < 0 || near[i] < 90 || far[i] < 88 ||
                        near[i] < near[i - 1] || near[i] <= near[i + 1] ||
                        near[i] - Mathf.Max(near[i - 4], near[i + 4]) < 3) continue;
                    continuing++;
                    if (Mathf.Max(far[i - 3], far[i + 3]) > far[i] + 3) shifted++;
                }
            }
            Assert(continuing > 0 && shifted == 0, "Individual light patches keep their direction around world x=" + center);
        }

        IEnumerator BeginCampaign(string character)
        {
            if (game.Mode != GameMode.MainMenu) game.MainMenu();
            game.UI.OpenDiary(false, true);
            Click("NewGameButton"); Click("EasyButton");
            Assert(game.Mode == GameMode.CharacterChoice, "New Game opens character selection.");
            Click(character == "Girl" ? "ChooseGirlButton" : "ChooseBoyButton");
            SkipPractice();
            Assert(game.Mode == GameMode.Playing && game.State.character == character && game.State.location == "Interior", "Character selection starts a " + character + " campaign at home.");
            yield return null;
            AssertReset(character + " new campaign");
        }

        void ReadOpening()
        {
            string child = game.State.character == "Girl" ? "girl" : "boy";
            string[] pages = game.SelectedDifficulty == Difficulty.Hard
                ? new[] { "forest", "mom", "house", "debt", child }
                : new[] { "forest", "mom", "house", child };
            foreach (string page in pages)
            {
                Assert(game.Mode == GameMode.Opening && !game.WorldRunning && game.StoryPage.Art == page &&
                    game.UI.transform.Find("HotoCanvas/OpeningStory/PhotoMount/Illustration").GetComponent<Image>().sprite.name.EndsWith("/" + page),
                    "Correct prologue illustration: " + page);
                Click("OpeningStory");
            }
            Assert(game.Mode == GameMode.TutorialChoice, "Practice is offered after the last page.");
        }

        void SkipPractice()
        {
            ReadOpening();
            Click("SkipTutorialButton");
        }

        void CheckPaperText(string name)
        {
            var label = FindText(name);
            label.ForceMeshUpdate();
            var panel = (RectTransform)label.transform.parent;
            var bounds = label.textBounds;
            float above = panel.rect.yMax - panel.InverseTransformPoint(label.transform.TransformPoint(bounds.max)).y;
            float below = panel.InverseTransformPoint(label.transform.TransformPoint(bounds.min)).y - panel.rect.yMin;
            // The inner rules are 18 units from the top and 22 from the bottom, including the shadow.
            Assert(!label.isTextTruncated && above >= 24 && below >= 28,
                $"{name} clears both rules, top {above:F1}, bottom {below:F1}, at {Screen.width}x{Screen.height}.");
        }

        IEnumerator CaptureLesson(string name)
        {
            if (game.SelectedDifficulty != Difficulty.Hard) yield break;
            yield return new WaitForSecondsRealtime(.4f);
            yield return Capture("practice-" + name);
            if (name != "choice" && name != "finished")
            {
                CheckPaperText("PracticeStep");
                CheckPaperText("Instruction");
            }
        }

        IEnumerator PracticeMorning()
        {
            yield return CaptureLesson("choice");
            Click("StartTutorialButton");
            var practice = game.State;
            float morning = practice.totalMinutes;
            yield return CaptureLesson("bedroom");
            yield return OpenAt("Mom");
            yield return CaptureLesson("care");
            Assert(!game.CanPerform("Medicine"), "Practice guides the meal first.");
            yield return Confirm(0);
            yield return Confirm(1);
            if (game.SelectedDifficulty == Difficulty.Hard)
            {
                yield return Resolution(new Vector2Int(800, 600));
                yield return CaptureLesson("village");
                yield return Resolution(new Vector2Int(1280, 720));
            }
            yield return PositionAt("DoorExit");
            yield return Tap(Key.E);
            Assert(game.State.location == "Exterior", "Practice leaves the cottage.");
            yield return CaptureLesson("woods");
            yield return PositionAt("Wood");
            yield return Gather("Wood");
            Click("InventoryButton");
            Assert(game.ActivePanel == "Inventory" && practice.wood > 0, "Practice wood in bag.");
            Click("CloseModalButton");
            yield return OpenAt("Merchant");
            Click("NpcOptionButton0");
            yield return CaptureLesson("sale");
            yield return Confirm(1);
            Assert(game.Lesson == TutorialStep.Clinic && !game.CanPerform("Upgrade"), "Sale leads to Mom's cure.");
            yield return OpenAt("Clinic");
            Click("NpcOptionButton0");
            yield return CaptureLesson("clinic");
            yield return Confirm(0);
            Assert(practice.cured && !practice.terminal, "Practice treatment cures Mom.");
            if (practice.sharkBalance > 0)
            {
                yield return OpenAt("LoanShark");
                yield return CaptureLesson("collector");
                Click("InstallmentButton");
                while (game.Mode == GameMode.Action) yield return null;
                Assert(game.Lesson == TutorialStep.Collector && practice.sharkBalance > 0, "Partial payments keep the lesson open.");
                Click("PayoffButton");
                while (game.Mode == GameMode.Action) yield return null;
            }
            yield return PositionAt("DoorEnter");
            yield return Tap(Key.E);
            Assert(game.Lesson == TutorialStep.Repair && practice.location == "Interior", "Practice returns home.");
            yield return CaptureLesson("plan");
            yield return OpenAt("House");
            Assert(!game.CanPerform("PayMortgage"), "Practice repairs the house first.");
            yield return Confirm(0);
            yield return CaptureLesson("repairs");
            yield return Confirm(0);
            if (practice.mortgageBalance > 0)
            {
                yield return CaptureLesson("mortgage");
                Click("PayoffButton");
                while (game.Mode == GameMode.Action) yield return null;
            }
            Assert(practice.cured && practice.houseLevel == 2 && practice.mortgageBalance == 0 &&
                practice.sharkBalance == 0 && !practice.terminal, "All objectives complete without triggering a campaign victory.");
            Assert(game.Mode == GameMode.TutorialComplete && practice.moneyEarned > 0 &&
                practice.totalMinutes == morning && practice.hunger == game.Config.maxStat, "All lessons finish without time passing.");
            yield return CaptureLesson("finished");
            Click("BeginDayButton");
            AssertReset("Practice");
            Assert(!game.InTutorial && game.WorldRunning && game.State.location == "Interior" && game.State.wood == 0 &&
                game.State.moneyEarned == 0 && game.State.meals == game.Config.startingMeals &&
                game.State.totalMinutes == morning, "Day one starts fresh.");
        }

        void AssertReset(string prefix)
        {
            Assert(!game.State.terminal && !game.State.cured && game.State.houseLevel == 0 && game.State.woodActions == 0 &&
                   game.State.fishActions == 0 && game.State.jobDay == -1 && game.State.money == game.Config.startingMoney &&
                   game.State.meals == game.Config.startingMeals && game.State.medicine == game.Config.startingMedicine &&
                   game.State.wood == 0 && game.State.fish == 0 && game.State.score == 0 && game.State.Day == 1,
                prefix + " resets inventory, money, needs progression, quotas, score and job availability.");
        }

        IEnumerator MovementAndPause()
        {
            Key[] directions = { Key.D, Key.A, Key.UpArrow, Key.DownArrow };
            Vector2[] expected = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
            for (int i = 0; i < directions.Length; i++)
            {
                game.SetLocation("Exterior", 2, -1.3f);
                yield return Frames(3);
                Vector2 before = game.World.PlayerTransform.position;
                yield return Hold(.2f, directions[i]);
                Vector2 delta = (Vector2)game.World.PlayerTransform.position - before;
                Assert(Vector2.Dot(delta, expected[i]) > .35f && Mathf.Abs(Vector2.Dot(delta, new Vector2(expected[i].y, -expected[i].x))) < .15f,
                    "Input " + directions[i] + " moves in the expected ground direction (" + delta + ").");
            }
            game.SetLocation("Exterior", 0, -2.4f); yield return Frames(3);
            Vector2 start = game.World.PlayerTransform.position;
            yield return Hold(.6f, Key.D);
            float straight = Vector2.Distance(start, game.World.PlayerTransform.position);
            game.SetLocation("Exterior", 0, -2.4f); yield return Frames(3);
            start = game.World.PlayerTransform.position;
            yield return Hold(.6f, Key.D, Key.W);
            float diagonal = Vector2.Distance(start, game.World.PlayerTransform.position);
            Assert(straight > 1.5f && Mathf.Abs(diagonal / straight - 1) < .15f, "Diagonal movement is normalized (straight " + straight.ToString("0.00") + ", diagonal " + diagonal.ToString("0.00") + ").");

            game.SetLocation("Exterior", HotoWorld.OutdoorMaxX - .4f, -1.5f); yield return Hold(.45f, Key.D);
            Assert(game.World.PlayerTransform.position.x <= HotoWorld.OutdoorMaxX + .05f, "Outdoor right collision bound prevents escape.");
            float right = game.World.WorldCamera.transform.position.x + game.World.WorldCamera.orthographicSize * game.World.WorldCamera.aspect;
            Assert(right <= HotoWorld.OutdoorMaxX + .05f, "Camera right edge respects world bounds.");
            game.SetLocation("Exterior", -31.6f, -1.5f); yield return Hold(.45f, Key.A);
            Assert(game.World.PlayerTransform.position.x >= HotoWorld.OutdoorMinX - .05f, "Outdoor left collision bound prevents escape.");
            float left = game.World.WorldCamera.transform.position.x - game.World.WorldCamera.orthographicSize * game.World.WorldCamera.aspect;
            Assert(left >= HotoWorld.OutdoorMinX - .05f, "Camera left edge respects world bounds.");
            game.SetLocation("Exterior", 2, .35f); yield return Hold(.35f, Key.W);
            Assert(game.World.PlayerTransform.position.y <= HotoWorld.GroundMaxY + .05f, "Shallow ground upper collision bound holds.");
            game.SetLocation("Exterior", 2, -2.65f); yield return Hold(.35f, Key.S);
            Assert(game.World.PlayerTransform.position.y >= HotoWorld.GroundMinY - .2f, "Shallow ground lower collision bound holds.");
            game.SetLocation("Exterior", -15, -.35f); yield return Hold(.7f, Key.D);
            Assert(game.World.PlayerTransform.position.x < -14f, "Tree foot collider blocks movement through the trunk.");
            game.SetLocation("Exterior", -15, .05f); yield return Hold(.7f, Key.D);
            Assert(game.World.PlayerTransform.position.x > -13f, "The gap between foreground and background trunks permits passage beneath the canopy.");
            var sort = game.World.PlayerTransform.Find("Visual").GetComponent<SortingGroup>();
            game.SetLocation("Exterior", 2, -.5f); yield return Frames(2); int behind = sort.sortingOrder;
            game.SetLocation("Exterior", 2, -2.4f); yield return Frames(2);
            Assert(sort.sortingOrder > behind, "Player render depth follows its feet.");

            game.SetLocation("Interior", 0, -1.4f); yield return Frames(2);
            Transform blanket = FindTransform("Breathing Blanket");
            Vector3 beforeBreath = blanket.localScale;
            float beforeTime = game.State.totalMinutes;
            bool breathed = false;
            float deadline = Time.realtimeSinceStartup + .4f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (Vector3.Distance(blanket.localScale, beforeBreath) > .0001f) breathed = true;
                yield return null;
            }
            Assert(game.State.totalMinutes > beforeTime && breathed, "Exploration clock and Mom breathing animate in gameplay.");
            var walkingArt = game.World.GetComponentInChildren<HotoCharacterFrames>().GetComponent<SpriteRenderer>();
            string oldWalkFrame = walkingArt.sprite.name;
            bool walked = false;
            Queue(Key.D); deadline = Time.realtimeSinceStartup + .25f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (walkingArt.sprite.name.Contains("_walk_") && walkingArt.sprite.name != oldWalkFrame) walked = true;
                yield return null;
            }
            Assert(walked, "Player walking animation responds to movement.");
            Queue(); yield return Frames(3);
            Click("PauseButton"); yield return Frames(2);
            beforeTime = game.State.totalMinutes;
            beforeBreath = blanket.localScale;
            Vector2 beforePosition = game.World.PlayerTransform.position;
            yield return Hold(.4f, Key.D);
            Assert(game.Mode == GameMode.Paused && game.State.totalMinutes == beforeTime && Vector2.Distance(beforePosition, game.World.PlayerTransform.position) < .01f && blanket.localScale == beforeBreath,
                "Pause freezes clock, movement and Mom animation despite held movement input.");
            yield return Tap(Key.Escape);
            Assert(game.Mode == GameMode.Playing, "Escape resumes pause.");
            yield return Tap(Key.I);
            Assert(game.Mode == GameMode.Modal && game.ActivePanel == "Inventory", "I opens inventory through gameplay input.");
            beforeTime = game.State.totalMinutes; beforePosition = game.World.PlayerTransform.position; beforeBreath = blanket.localScale;
            yield return Hold(.35f, Key.A);
            Assert(game.State.totalMinutes == beforeTime && Vector2.Distance(beforePosition, game.World.PlayerTransform.position) < .01f && blanket.localScale == beforeBreath,
                "Inventory modal freezes exploration and world animation.");
            yield return Tap(Key.Escape);
            Assert(game.Mode == GameMode.Playing, "Escape closes the top modal.");
            yield return Tap(Key.Tab);
            Assert(game.ActivePanel == "Inventory", "Tab also opens inventory.");
            Click("CloseModalButton");
        }

        bool ObjectIsHighlighted(string kind)
        {
            foreach (var target in game.World.GetComponentsInChildren<HotoTarget>(true))
                if (target.Kind == kind)
                {
                    Transform visual = kind == "DoorEnter" ? FindTransform("Family Home") : target.transform;
                    foreach (var sprite in visual.GetComponentsInChildren<SpriteRenderer>())
                        if (sprite.name.StartsWith("Object Highlight Edge") && sprite.enabled) return true;
                }
            return false;
        }

        IEnumerator InteractionAnchors()
        {
            game.State.totalMinutes = 10 * 60;
            string[] kinds = { "Merchant", "Clinic", "Job", "Mom", "Cook", "Sleep", "Storage", "House" };
            foreach (string kind in kinds)
            {
                yield return OpenAt(kind);
                Assert(game.ActivePanel == (kind == "Storage" ? "Chest" : kind), "E opens the nearest highlighted " + kind + " target.");
                Assert(ObjectIsHighlighted(kind), kind + " highlights its actual object silhouette.");
                Click("CloseModalButton");
            }
            yield return PositionAt("DoorExit");
            Assert(ObjectIsHighlighted("DoorExit"), "The exit mat has an object highlight.");
            int money = game.State.money, meals = game.State.meals;
            yield return Tap(Key.E);
            Assert(game.State.location == "Exterior" && game.State.money == money && game.State.meals == meals, "Front door exits without duplicating or losing inventory.");
            yield return PositionAt("DoorEnter");
            Assert(ObjectIsHighlighted("DoorEnter"), "The home entrance has an object highlight.");
            yield return Tap(Key.E);
            Assert(game.State.location == "Interior" && game.State.money == money && game.State.meals == meals, "Front door enters and preserves household state.");
        }

        IEnumerator GameplayLoop()
        {
            yield return OpenAt("Mom");
            int meals = game.State.meals, medicine = game.State.medicine;
            yield return Confirm(0);
            Assert(game.State.meals == meals - 1 && game.State.mealCoverage > 1439, "Mom meal consumes one stack and prepares 24-hour coverage.");
            yield return Confirm(1);
            Assert(game.State.medicine == medicine - 1 && game.State.medicineCoverage > 1439, "Mom medicine consumes one stack and prepares 24-hour coverage.");
            Click("CloseModalButton");
            yield return PositionAt("Wood");
            for (int i = 0; i < game.Config.woodQuota; i++)
            {
                int before = game.State.wood;
                float time = game.State.totalMinutes;
                yield return Gather("Wood", true);
                Assert(game.State.wood == before + game.Config.woodQuantity && Mathf.Abs(game.State.totalMinutes - time - game.Config.woodMinutes) < 1,
                    "Direct wood action grants one reward and rejects repeated input while busy.");
            }
            Assert(!game.CanPerform("Wood"), "Daily wood quota blocks further gathering.");
            int woodAtQuota = game.State.wood; game.Interact("Wood");
            Assert(game.Mode == GameMode.Playing && game.State.wood == woodAtQuota, "Exhausted gathering stays in world without reward.");
            yield return PositionAt("Fish");
            for (int i = 0; i < game.Config.fishQuota; i++) yield return Gather("Fish");
            Assert(game.State.fish == game.Config.fishQuota * game.Config.fishQuantity && !game.CanPerform("Fish"), "Direct fishing respects rewards and daily quota.");
            yield return OpenAt("Job");
            int money = game.State.money;
            yield return ConfirmNpc(0);
            Assert(game.State.money == money + game.Config.jobPay && game.State.jobDay == game.State.Day && !game.CanPerform("Job"), "Paid job pays once and becomes unavailable for that day.");
            Click("CloseModalButton");

            yield return OpenAt("Merchant");
            SelectNpcOption(0);
            Click("IncreaseQuantityButton");
            Assert(FindText("QuantityValue").text == "2", "Merchant quantity button changes the actual selected amount.");
            money = game.State.money; int wood = game.State.wood, score = game.State.score;
            Assert(FindText("CoinTotal").text == $"−{(game.Config.woodPrice + game.Config.woodBuyMarkup) * 2:N0}", "Market confirmation shows the total for the chosen quantity.");
            yield return Frames(2);
            var buy = FindButton("ConfirmActionButton0", false);
            Assert(game.State.BagSlotsUsed == GameState.BagSlots && !buy.interactable,
                "A full Easy harvest fills the starting bag and blocks another wood purchase.");
            var sell = FindButton("ConfirmActionButton1", true);
            var buyBounds = ScreenRect((RectTransform)buy.transform);
            var sellBounds = ScreenRect((RectTransform)sell.transform);
            var bag = FindText("ModalStatus");
            Assert(buy.GetComponentInChildren<TextMeshProUGUI>().text == "Buy" &&
                sell.GetComponentInChildren<TextMeshProUGUI>().text == "Sell" &&
                buyBounds.xMax < sellBounds.xMin && Mathf.Abs(buyBounds.yMin - sellBounds.yMin) < 1 &&
                ScreenRect(FindText("QuantityValue").rectTransform).yMin > buyBounds.yMax &&
                ScreenRect(bag.rectTransform).yMax < buyBounds.yMin && bag.text == $"In Bag {wood:N0}",
                "Market confirmation stacks quantity, paired actions and bag count.");
            CheckLayout("InteractionModal", "market trade confirmation");
            yield return Capture("market_trade_confirmation");
            yield return Confirm(1, true);
            Assert(buy.interactable, "Selling two wood makes room to buy two back.");
            Assert(game.State.wood == wood - 2 && game.State.money == money + game.Config.woodPrice * 2 && game.State.score == score + game.Config.woodPrice * 2 * game.Config.earningsScoreMultiplier,
                "Resource sale validates quantity, pays once and records independent score.");
            SelectNpcOption(1);
            money = game.State.money; int fish = game.State.fish;
            yield return Confirm(1);
            Assert(game.State.fish == fish - 1 && game.State.money == money + game.Config.fishPrice, "Fish sale uses the displayed unit price.");
            SelectNpcOption(2);
            money = game.State.money; meals = game.State.meals; score = game.State.score;
            yield return Confirm(0);
            Assert(game.State.meals == meals + 1 && game.State.money == money - game.Config.mealPrice && game.State.score == score, "Meal purchase charges correctly without erasing score.");
            Click("CloseModalButton");
            yield return OpenAt("Clinic");
            SelectNpcOption(0);
            Assert(GameObject.Find("QuantitySelector") == null && GameObject.Find("ModalStatus") == null &&
                FindButton("ConfirmActionButton0", false).GetComponentInChildren<TextMeshProUGUI>().text == "Treat Mom" &&
                FindButton("NpcBackButton", true).GetComponentInChildren<TextMeshProUGUI>().text == "Cancel",
                "Treatment offers a single procedure with Cancel and no inventory counter.");
            yield return Capture("clinic_treatment_confirmation");
            Click("NpcBackButton");
            Assert(GameObject.Find("NpcOptionButton0") != null, "Cancel returns to clinic choices.");
            money = game.State.money; medicine = game.State.medicine;
            SelectNpcOption(1);
            Assert(FindButton("ConfirmActionButton0", true).GetComponentInChildren<TextMeshProUGUI>().text == "Buy" &&
                FindButton("NpcBackButton", true).GetComponentInChildren<TextMeshProUGUI>().text == "Cancel" &&
                GameObject.Find("ConfirmActionButton1") == null, "Medicine offers Buy and Cancel.");
            yield return Capture("clinic_medicine_confirmation");
            yield return Confirm(0);
            Assert(game.State.medicine == medicine + 1 && game.State.money == money - game.Config.medicinePrice, "Medicine purchase charges correctly.");
            Click("CloseModalButton");
            yield return OpenAt("Cook");
            wood = game.State.wood; fish = game.State.fish; meals = game.State.meals;
            yield return Confirm(0);
            Assert(game.State.wood == wood - 1 && game.State.fish == fish - 1 && game.State.meals == meals + 1, "Cooking consumes one fish and one wood and produces exactly one meal.");
            Click("CloseModalButton");
            game.State.hunger = 35;
            yield return Tap(Key.I); meals = game.State.meals;
            ClickMealSlot();
            yield return Confirm(0);
            Assert(game.State.meals == meals - 1 && game.State.hunger >= 99, "Inventory Eat restores hunger and consumes one meal.");
            Click("CloseModalButton");
            yield return OpenAt("Mom");
            yield return Confirm(0); yield return Confirm(1);
            Click("CloseModalButton");
            yield return OpenAt("Sleep");
            int day = game.State.Day;
            float coverage = game.State.mealCoverage, hunger = game.State.hunger;
            game.Sim.DrawDailyEvent = () => DailyEvent.TimberRush;
            yield return Confirm(0);
            CheckWakePopup();
            Assert(game.State.Day == day + 1 && Mathf.Abs(game.State.totalMinutes % 1440 - game.Config.morningMinute) < 1 && game.State.energy == game.Config.maxStat,
                "Sleep advances to the next morning once and restores energy.");
            Assert(game.State.mealCoverage < coverage && game.State.hunger < hunger && game.State.woodActions == 0 && game.State.fishActions == 0 &&
                game.State.jobDay != game.State.Day && !game.CanPerform("Job"),
                "Sleep renews daily supplies and work before the workshop opens.");
            game.State.money = 0;
            yield return OpenAt("Merchant");
            SelectNpcOption(2);
            Assert(!FindButton("ConfirmActionButton0", false).interactable && !game.CanPerform("BuyMeal"), "Unaffordable merchant purchase is disabled.");
            GameState beforeReject = JsonUtility.FromJson<GameState>(JsonUtility.ToJson(game.State));
            game.Perform("BuyMeal", 0); game.Perform("BuyMeal", 999);
            Assert(game.State.money == beforeReject.money && game.State.meals == beforeReject.meals, "Zero and unaffordable quantities cannot create free items or negative balances.");
            Click("CloseModalButton");
            game.State.energy = 0;
            yield return PositionAt("Wood");
            game.Interact("Wood");
            Assert(game.Mode == GameMode.Playing && !game.CanPerform("Wood"), "Insufficient energy blocks direct gathering.");
            yield return PositionAt("Rest");
            yield return Tap(Key.E);
            Assert(game.Mode == GameMode.Action, "E starts bench rest directly.");
            while (game.Mode == GameMode.Action) yield return null;
            Assert(game.State.energy > 0 && game.State.money == 0, "Free rest recovers energy when out of money.");
        }

        IEnumerator SaveAndContinue()
        {
            game.SetLocation("Exterior", -18.2f, -1.7f); yield return Frames(3);
            Click("PauseButton"); yield return Frames(2);
            string state = JsonUtility.ToJson(game.State);
            Click("SaveAndMenuButton");
            Assert(game.Mode == GameMode.MainMenu && game.HasContinue && SaveStore.TryLoad(out _), "Save and Main Menu preserves a valid living campaign.");
            yield return Capture("menu_continue_1280x720");
            CheckLayout("MainMenu", "living-save main menu");
            Click("HowToPlayButton");
            game.SendMessage("OnApplicationQuit", SendMessageOptions.DontRequireReceiver);
            Assert(SaveStore.TryLoad(out var afterHelp) && JsonUtility.ToJson(afterHelp) == state,
                "Quitting from main-menu help cannot overwrite an existing living campaign.");
            Click("CloseModalButton");
            Click("ContinueButton");
            Assert(game.Mode == GameMode.Playing && JsonUtility.ToJson(game.State) == state, "Continue restores the exact serialized state before the next exploration frame.");
            Assert(Vector2.Distance(new Vector2(game.State.playerX, game.State.playerY), game.World.PlayerTransform.position) < .01f, "Continue restores the player's location and feet position.");
            yield return null;
        }

        IEnumerator DeathAndRestart(bool mom)
        {
            // Force an almost-dead fixture, then let a real confirmed action's time skip cause death.
            game.State.childHealth = game.State.momHealth = game.State.hunger = game.State.energy = 100;
            game.State.mealCoverage = game.State.medicineCoverage = 1440;
            yield return OpenAt("Sleep");
            // Apply the near-death values only after the modal has stopped exploration.
            game.State.childHealth = mom ? 100 : .01f;
            game.State.momHealth = mom ? .01f : 100;
            game.State.hunger = mom ? 100 : 0;
            game.State.energy = 100;
            game.State.mealCoverage = mom ? -game.Config.careGraceHours * 60 - 1 : 1440;
            game.State.medicineCoverage = mom ? -game.Config.careGraceHours * 60 - 1 : 1440;
            game.UI.Refresh();
            int wood = game.State.wood, money = game.State.money;
            yield return Confirm(0);
            Assert(game.Mode == GameMode.Defeat && game.State.terminal && !game.State.won && (mom ? game.State.momHealth : game.State.childHealth) <= 0,
                (mom ? "Mom" : "Child") + " death during a confirmed action opens permanent defeat.");
            Assert(game.State.wood == wood && game.State.money == money && !game.HasContinue && !SaveStore.TryLoad(out _), "Death grants no post-death action rewards and invalidates Continue.");
            string terminal = JsonUtility.ToJson(game.State);
            yield return Hold(.3f, Key.D);
            Assert(JsonUtility.ToJson(game.State) == terminal, "Defeat freezes the complete terminal state.");
            yield return EndingScreens(mom ? "defeat_mom" : "defeat_child");
            yield return Resolution(new Vector2Int(1280, 720));
            Click("EndingMainMenuButton");
            Assert(game.Mode == GameMode.MainMenu && !game.HasContinue, "Defeat Main Menu cannot continue the ended campaign.");
            yield return BeginCampaign(mom ? "Boy" : "Girl");
        }

        IEnumerator Progression(bool cureFirst)
        {
            game.State.totalMinutes = 10 * 60;
            game.State.money = game.Config.upgrade1Cost + game.Config.upgrade2Cost + game.Config.cureCost + 50;
            game.State.hunger = game.State.childHealth = game.State.momHealth = game.State.energy = game.Config.maxStat;
            game.State.mealCoverage = game.State.medicineCoverage = 1440;
            int score = game.State.score;
            if (cureFirst)
            {
                yield return OpenAt("Clinic"); yield return ConfirmNpc(0);
                Assert(game.State.cured && game.Mode == GameMode.Modal && !game.CanPerform("Cure"), "Clinic-first cure charges once and continues until house completion.");
                Click("CloseModalButton");
            }
            yield return OpenAt("House"); yield return Confirm(0);
            Assert(game.State.houseLevel == 1 && game.Mode == GameMode.Modal, "First house upgrade reaches Substandard without ending the campaign.");
            yield return Confirm(0);
            Assert(game.State.houseLevel == 2, "Second house upgrade reaches Adequate with the same interaction layout.");
            if (!cureFirst)
            {
                Assert(game.Mode == GameMode.Modal && !game.State.won, "House-first completion waits for Mom's cure.");
                Click("CloseModalButton");
                yield return OpenAt("Clinic"); yield return ConfirmNpc(0);
            }
            Assert(game.Mode == GameMode.Victory && game.State.won && game.State.cured && game.State.houseLevel == 2 && game.State.childHealth > 0 && game.State.momHealth > 0,
                (cureFirst ? "Clinic-first" : "House-first") + " progression reaches victory with both characters alive.");
            Assert(game.State.money == 50 && game.State.score == score + game.Config.upgradeScore * 2 + game.Config.cureScore,
                "Progression charges each milestone once and awards declared score once.");
            string terminal = JsonUtility.ToJson(game.State);
            game.Perform("Cure"); yield return Hold(.3f, Key.A);
            Assert(JsonUtility.ToJson(game.State) == terminal && !game.HasContinue && !SaveStore.TryLoad(out _), "Victory freezes world and rejects repeated treatment or rewards.");
        }

        IEnumerator EndingScreens(string prefix)
        {
            yield return RevealBook(prefix);
            foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1024, 768), new Vector2Int(480, 800), new Vector2Int(640, 480) })
            {
                yield return Resolution(size);
                yield return Capture(prefix + "_" + size.x + "x" + size.y);
                CheckLayout("CampaignEnding", prefix + " " + size.x + "x" + size.y);
                var title = FindText("EndingTitle");
                Rect titleBounds = ScreenRect(title.rectTransform);
                Assert(title.alignment == TextAlignmentOptions.Midline && Mathf.Abs(titleBounds.center.x - ScreenRect((RectTransform)title.transform.parent).center.x) < 1,
                    "The ending title is centered at " + size);
                var record = GameObject.Find("CampaignRecord").transform;
                Assert(record.childCount == 8 && record.Find("ScoreStat/StatValue").GetComponent<TextMeshProUGUI>().text == game.State.score.ToString("N0"),
                    "The final stats show seven separate metrics and the actual score.");
                if (game.Mode == GameMode.Defeat)
                    Assert(title.text == "Game Over" && GameObject.Find("EndingStory") == null,
                        "The Game Over screen has no cause-of-defeat text.");
                else
                    Assert(FindText("EndingStory").text == "Congrats, you reached all your goals!",
                        "Victory uses the single congratulatory line.");
            }
        }

        IEnumerator PositionAt(string kind)
        {
            if (game.Mode == GameMode.Modal) Click("CloseModalButton");
            HotoTarget target = null;
            foreach (HotoTarget candidate in game.World.GetComponentsInChildren<HotoTarget>(true)) if (candidate.Kind == kind && candidate.enabled) { target = candidate; break; }
            Assert(target != null, "World has a " + kind + " interaction anchor.");
            bool indoors = kind == "Mom" || kind == "Cook" || kind == "Sleep" || kind == "Storage" || kind == "House" || kind == "DoorExit";
            if (kind == "Mom" && game.State.cured) indoors = !game.Sim.MotherOutside;
            Vector2 anchor = target.WorldAnchor;
            string location = kind == "Banker" || kind == "BankExit" ? "BankInterior" : indoors ? "Interior" : "Exterior";
            game.SetLocation(location, anchor.x, anchor.y);
            Queue(); yield return Frames(3);
            Assert(game.World.NearestKind == kind, "Reachable " + kind + " anchor is the nearest target.");
        }

        IEnumerator OpenAt(string kind)
        {
            yield return PositionAt(kind);
            yield return Tap(Key.E);
            Assert(game.Mode == GameMode.Modal && game.ActivePanel == (kind == "Storage" ? "Chest" : kind), "Interaction input opens " + kind + " panel (actual " + game.Mode + "/" + game.ActivePanel + ", keyboard " + (Keyboard.current == keyboard) + ").");
        }

        void ClickMealSlot()
        {
            int index = GameState.SlotsFor(game.State.wood) + GameState.SlotsFor(game.State.fish);
            Click("InventorySlot" + index);
            Assert(game.ActivePanel == "Eat", "The meal slot opens its confirmation.");
        }

        IEnumerator Gather(string kind, bool repeated = false)
        {
            game.Interact(kind);
            Assert(game.Mode == GameMode.Action, kind + " starts directly without a popup.");
            if (repeated) { game.Interact(kind); game.Interact(kind); }
            float deadline = Time.realtimeSinceStartup + 10;
            while (game.Mode == GameMode.Action && Time.realtimeSinceStartup < deadline) yield return null;
            Assert(game.Mode == GameMode.Playing, kind + " returns to exploration.");
        }

        void CheckSavingsGuide(int rate)
        {
            var labels = GameObject.Find("BankGuide").GetComponentsInChildren<TextMeshProUGUI>();
            Assert(Array.Exists(labels, t => t.text.Contains($"+{rate}% each midnight")),
                "Bank guide shows the active campaign rate of " + rate + "%.");
        }

        void SelectNpcOption(int index)
        {
            if (GameObject.Find("TradeBackButton") != null) Click("TradeBackButton");
            else if (GameObject.Find("NpcBackButton") != null) Click("NpcBackButton");
            Click("NpcOptionButton" + index);
        }

        IEnumerator ConfirmNpc(int option)
        {
            SelectNpcOption(option);
            yield return Confirm(0);
        }

        void AssertReadableTimeUnit(string expected)
        {
            game.UI.Refresh();
            var badge = FindText("TimeUnit");
            var canvas = badge.canvas;
            float effectiveSize = badge.fontSize * canvas.scaleFactor * badge.rectTransform.lossyScale.y / canvas.transform.lossyScale.y;
            Assert(badge.text == expected && (badge.fontStyle & FontStyles.Bold) != 0 && effectiveSize >= 12,
                expected + " badge has bold text at a readable screen size.");
        }

        void CheckWakePopup()
        {
            var info = game.Sim.EventInfo;
            Assert(game.Mode == GameMode.Modal && game.ActivePanel == GameSimulation.EventPanel &&
                game.State.dailyEvent != DailyEvent.None && FindText("ModalTitle").text == info.Title &&
                FindText("ModalBody").text == info.Effect, "Successful sleep presents the daily event.");
            var picture = GameObject.Find("EventFrame").transform.Find("Picture").GetComponent<Image>();
            Assert(picture.sprite == ProceduralArt.Art(info.Art) &&
                Mathf.Abs(picture.rectTransform.rect.width - picture.rectTransform.rect.height * 3) < .1f,
                "The daily event uses its own full-width illustration.");
            CheckLayout("InteractionModal", info.Title);
            Click("CloseModalButton");
            Assert(game.WorldRunning, "Closing the daily event resumes play.");
        }

        IEnumerator Confirm(int row, bool repeated = false)
        {
            var button = FindButton("ConfirmActionButton" + row, true);
            button.onClick.Invoke();
            Assert(game.Mode == GameMode.Action, "Confirm button starts one controller action.");
            if (repeated) { button.onClick.Invoke(); button.onClick.Invoke(); }
            float deadline = Time.realtimeSinceStartup + 10;
            while (game.Mode == GameMode.Action && Time.realtimeSinceStartup < deadline) yield return null;
            Assert(game.Mode != GameMode.Action, "Action animation completes within ten seconds.");
            yield return null;
        }

        void Queue(params Key[] keys)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        IEnumerator Tap(Key key)
        {
            Queue(key); yield return Frames(2); Queue(); yield return Frames(2);
        }

        IEnumerator Hold(float seconds, params Key[] keys)
        {
            Queue(keys);
            yield return new WaitForSecondsRealtime(seconds);
            Queue(); yield return Frames(3);
        }

        static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        Button FindButton(string name, bool requireInteractable)
        {
            foreach (Button button in game.UI.GetComponentsInChildren<Button>(true))
                if (button.name == name && button.gameObject.activeInHierarchy && (!requireInteractable || button.IsInteractable())) return button;
            throw new InvalidOperationException("No active " + (requireInteractable ? "enabled " : "") + "button named " + name + " in " + game.Mode + "/" + game.ActivePanel);
        }

        void Click(string name)
        {
            var button = FindButton(name, true); BringIntoView(button); button.onClick.Invoke();
        }

        void BringIntoView(Button button)
        {
            var scroll = button.GetComponentInParent<ScrollRect>(); if (scroll == null || !scroll.vertical || !button.transform.IsChildOf(scroll.content)) return;
            Canvas.ForceUpdateCanvases(); scroll.StopMovement();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, button.GetComponent<RectTransform>());
            float shift = bounds.min.y < scroll.viewport.rect.yMin ? scroll.viewport.rect.yMin - bounds.min.y + 8 :
                bounds.max.y > scroll.viewport.rect.yMax ? scroll.viewport.rect.yMax - bounds.max.y - 8 : 0;
            scroll.content.anchoredPosition = new Vector2(0, Mathf.Clamp(scroll.content.anchoredPosition.y + shift, 0, Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height)));
            Canvas.ForceUpdateCanvases();
        }

        TextMeshProUGUI FindText(string name)
        {
            foreach (TextMeshProUGUI text in game.UI.GetComponentsInChildren<TextMeshProUGUI>(true)) if (text.name == name && text.gameObject.activeInHierarchy) return text;
            throw new InvalidOperationException("Text not found: " + name);
        }

        Transform FindTransform(string name)
        {
            foreach (Transform item in game.World.GetComponentsInChildren<Transform>(true)) if (item.name == name) return item;
            throw new InvalidOperationException("World transform not found: " + name);
        }

        IEnumerator Capture(string name, bool settle = true)
        {
            if (settle) yield return Frames(3);
            Canvas.ForceUpdateCanvases();
            string path = Path.Combine(reportFolder, name + ".png");
            yield return new WaitForEndOfFrame();
            Texture2D screenshot = Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-offscreen") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-family-npc-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-character-art-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-shops-home-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-mother-recovery-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-buildings-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-environment-props-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-wildlife-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-garden-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-trees-only") >= 0 ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-landscape-only") >= 0
                ? CaptureOffscreen() : ScreenCapture.CaptureScreenshotAsTexture();
            Assert(screenshot != null && screenshot.width == Screen.width && screenshot.height == Screen.height,
                "Screenshot readback matches player viewport: " + name);
            Color32[] pixels = screenshot.GetPixels32();
            int lightest = 0, darkest = 765, visible = 0;
            for (int i = 0; i < pixels.Length; i += 97)
            {
                int brightness = pixels[i].r + pixels[i].g + pixels[i].b;
                lightest = Mathf.Max(lightest, brightness); darkest = Mathf.Min(darkest, brightness);
                if (brightness > 30) visible++;
            }
            bool rendered = lightest - darkest > 60 && visible > pixels.Length / 97 / 4;
            File.WriteAllBytes(path, screenshot.EncodeToPNG());
            Destroy(screenshot);
            Assert(rendered, "Screenshot contains a rendered scene rather than an empty/black frame: " + name);
            Assert(File.Exists(path) && new FileInfo(path).Length > 1000, "Screenshot saved: " + name + ".png");
        }

        Texture2D CaptureOffscreen()
        {
            // Hidden Windows players can return a black swap-chain readback. Render
            // the same world and overlay Canvas explicitly for fixture captures.
            var camera = game.World.WorldCamera;
            var canvas = game.UI.GetComponentInChildren<Canvas>(true);
            var mode = canvas.renderMode; var uiCamera = canvas.worldCamera;
            int order = canvas.sortingOrder; bool overrideOrder = canvas.overrideSorting;
            float plane = canvas.planeDistance;
            var target = camera.targetTexture; var active = RenderTexture.active;
            var buffer = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            try
            {
                camera.targetTexture = buffer;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera; canvas.planeDistance = 1;
                canvas.overrideSorting = true; canvas.sortingOrder = 32760;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = buffer;
                var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                image.Apply();
                return image;
            }
            finally
            {
                canvas.renderMode = mode; canvas.worldCamera = uiCamera; canvas.planeDistance = plane;
                canvas.overrideSorting = overrideOrder; canvas.sortingOrder = order;
                camera.targetTexture = target; RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(buffer);
                Canvas.ForceUpdateCanvases();
            }
        }

        void CheckLayout(string screenName, string context)
        {
            Transform screen = null;
            foreach (Transform item in game.UI.GetComponentsInChildren<Transform>(true)) if (item.name == screenName) { screen = item; break; }
            Assert(screen != null && screen.gameObject.activeInHierarchy, context + " screen exists and is active.");
            Canvas.ForceUpdateCanvases();
            if (screenName == "InteractionModal")
            {
                var header = screen.GetComponentInChildren<Transform>().Find("InteractionCard/ModalHeader");
                Assert(header != null, context + " shared popup header exists.");
                var title = header.Find("ModalTitle").GetComponent<TextMeshProUGUI>();
                var close = header.Find("CloseModalButton").GetComponent<Button>();
                Rect h = ScreenRect(header.GetComponent<RectTransform>());
                Rect t = ScreenRect(title.rectTransform), x = ScreenRect(close.GetComponent<RectTransform>());
                Observe(h.Contains(t.min) && h.Contains(t.max) && h.Contains(x.min) && h.Contains(x.max), context + " title and X are contained by the brown header.");
                Observe(!t.Overlaps(x) && Mathf.Abs(t.center.y - x.center.y) < 1, context + " header title and X align without overlap.");
                var closeIcon = close.transform.Find("ButtonIcon").GetComponent<Image>();
                Rect glyph = ScreenRect(closeIcon.rectTransform);
                Observe(title.color == (Color)new Color32(241, 230, 199, 255) && closeIcon.sprite.name == "HOTO_Coastal_icon_close" &&
                    x.Contains(glyph.min) && x.Contains(glyph.max), context + " header uses a cream title and centered close icon.");
                Observe(header.parent.GetComponent<Image>().sprite.name == "HotoPopupSurface" && header.parent.GetComponent<Image>().color == Color.white, context + " popup retains the shared cream body.");
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = x.center }, hits);
                Observe(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == close, context + " fixed header X remains clickable.");
                if (game.ActivePanel == "Cook")
                {
                    var ingredients = screen.GetComponentsInChildren<Image>();
                    Rect previous = new Rect(); int count = 0;
                    foreach (var ingredient in ingredients)
                    {
                        if (!ingredient.name.StartsWith("Ingredient")) continue;
                        Rect bounds = ScreenRect(ingredient.rectTransform);
                        if (count++ > 0) Observe(bounds.xMin - previous.xMax < bounds.width, context + " recipe ingredients have compact spacing.");
                        previous = bounds;
                    }
                    Observe(count == 3, context + " all three recipe graphics remain visible.");
                }
            }
            foreach (TextMeshProUGUI text in screen.GetComponentsInChildren<TextMeshProUGUI>())
            {
                if (!text.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(text.text)) continue;
                text.ForceMeshUpdate();
                Observe(!text.isTextOverflowing, context + " text fits: " + FullName(text.transform));
                var scroll = text.GetComponentInParent<ScrollRect>();
                if (scroll == null) Observe(OnScreen(text.rectTransform), context + " text rectangle stays on screen: " + FullName(text.transform));
                else Observe(scroll.viewport != null && OnScreen(scroll.viewport), context + " scrolling text has an on-screen clipped viewport: " + FullName(text.transform));
            }
            Button[] buttons = screen.GetComponentsInChildren<Button>();
            foreach (Button button in buttons) if (button.gameObject.activeInHierarchy)
            {
                var scroll = button.GetComponentInParent<ScrollRect>();
                if (scroll != null && !button.transform.IsChildOf(scroll.content)) scroll = null;
                if (scroll != null)
                {
                    var viewport = ScreenRect(scroll.viewport); var bounds = ScreenRect(button.GetComponent<RectTransform>());
                    Observe(OnScreen(scroll.viewport) && bounds.xMin >= viewport.xMin - 1 && bounds.xMax <= viewport.xMax + 1,
                        context + " control fits its responsive viewport horizontally: " + button.name);
                    if (!viewport.Contains(bounds.center))
                    {
                        Observe(scroll.vertical, context + " offscreen control is reachable by vertical scrolling: " + button.name);
                        continue;
                    }
                }
                Observe(OnScreen(button.GetComponent<RectTransform>()), context + " control stays on screen: " + button.name);
                if (button.IsInteractable())
                {
                    var pointer = new PointerEventData(EventSystem.current) { position = ScreenRect(button.GetComponent<RectTransform>()).center };
                    var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
                    Observe(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button,
                        context + " pointer raycast reaches the intended button: " + button.name);
                }
            }
            for (int i = 0; i < buttons.Length; i++)
            for (int j = i + 1; j < buttons.Length; j++)
            {
                if (!buttons[i].gameObject.activeInHierarchy || !buttons[j].gameObject.activeInHierarchy) continue;
                Rect a = ScreenRect(buttons[i].GetComponent<RectTransform>()), b = ScreenRect(buttons[j].GetComponent<RectTransform>());
                Observe(!a.Overlaps(b), context + " controls do not overlap: " + buttons[i].name + " / " + buttons[j].name);
            }
        }

        static bool OnScreen(RectTransform rect)
        {
            Rect bounds = ScreenRect(rect);
            return bounds.xMin >= -1 && bounds.yMin >= -1 && bounds.xMax <= Screen.width + 1 && bounds.yMax <= Screen.height + 1;
        }

        static Rect ScreenRect(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4]; rect.GetWorldCorners(corners);
            Vector2 bottom = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 top = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(bottom.x, bottom.y, top.x, top.y);
        }

        static string FullName(Transform item)
        {
            string result = item.name;
            for (Transform parent = item.parent; parent != null && parent.name != "HotoCanvas"; parent = parent.parent) result = parent.name + "/" + result;
            return result;
        }

        void RecordMenuQuit()
        {
            Application.quitting -= RecordMenuQuit;
            Observe(quitButtonInvoked, "Actual Quit button callback reached Application.quitting.");
            bool loaded = SaveStore.TryLoad(out var saved);
            Observe(exitFrom == "pause" ? loaded && !saved.terminal && saved.character == "Girl" &&
                saved.money == game.Config.startingMoney + 7 && saved.score == 3 : !loaded,
                exitFrom == "pause" ? "Pause Quit saved the unsaved living fixture changes." : "Main-menu Quit did not create a placeholder campaign save.");
            finishing = true;
            report.Add("Quit route: " + exitFrom + " | Checks: " + checks);
            report.Add("RESULT: " + (failures.Count == 0 ? "PASS" : "FAIL") + " | Failures: " + failures.Count);
            foreach (string failure in failures) report.Add("FAIL " + failure);
            File.WriteAllLines(Path.Combine(reportFolder, "quit-report.txt"), report, Encoding.UTF8);
        }

        void Finish()
        {
            if (finishing) return;
            finishing = true;
            if (keyboard != null) InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Application.logMessageReceived -= OnLog;
            report.Add("Checks: " + checks + " | Runtime: " + (Time.realtimeSinceStartup - started).ToString("0.0") + " real seconds");
            report.Add("RESULT: " + (failures.Count == 0 ? "PASS" : "FAIL") + " | Failures: " + failures.Count);
            foreach (string failure in failures) report.Add("FAIL " + failure);
            try { File.WriteAllLines(Path.Combine(reportFolder, "runtime-report.txt"), report, Encoding.UTF8); }
            catch (Exception e) { Debug.LogError("Could not write runtime report: " + e.Message); }
            Debug.Log("HOTO runtime acceptance " + (failures.Count == 0 ? "PASS" : "FAIL") + ": " + Path.Combine(reportFolder, "runtime-report.txt"));
            Application.Quit(failures.Count == 0 ? 0 : 1);
        }
    }
}
#endif
