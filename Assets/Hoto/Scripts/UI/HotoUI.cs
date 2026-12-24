using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Hoto
{
    /// <summary>One cached Canvas for the complete PC game. World simulation remains in GameController.</summary>
    public sealed partial class HotoUI : MonoBehaviour
    {
        static readonly Color Ink = new Color32(39, 57, 44, 255);
        static readonly Color HeaderBrown = new Color32(112, 78, 40, 255);
        static readonly Color Panel = new Color32(238, 226, 195, 255);
        static readonly Color Card = new Color32(223, 211, 176, 255);
        static readonly Color Cream = new Color32(49, 64, 48, 255);
        static readonly Color Muted = new Color32(101, 111, 85, 255);
        static readonly Color Mint = new Color32(95, 121, 78, 255);
        static readonly Color Gold = new Color32(147, 112, 57, 255);
        static readonly Color Coral = new Color32(161, 87, 63, 255);
        static readonly Color Pale = new Color32(241, 230, 199, 255);
        const float ClockHudWidth = 156;
        const float ClockHudScale = .82f;
        const float PanelCornerRadius = 18f;
        const float ClockDialSize = 144;
        const float ClockReadoutWidth = 116;
        const float ClockReadoutHeight = 28;
        const float ClockTimeTop = ClockDialSize + 14;
        const float ClockCoinsTop = ClockTimeTop + ClockReadoutHeight + 10;
        const float ClockSavingsTop = ClockCoinsTop + ClockReadoutHeight + 7;
        GameController game;
        TMP_FontAsset font;
        Sprite whiteSprite, roundedSprite, popupSurface;
        RectTransform root, hud, mainMenu, choice, modal, pause, ending, action;
        TextMeshProUGUI moneyText, timeText, dayText, promptText, toastText, momCareText;
        TextMeshProUGUI savingsText, todoLoanStatus;
        TextMeshProUGUI modalTitle, modalBody, modalStatus, modalMessage, quantityText;
        TextMeshProUGUI actionLabel, actionPercent, pauseMessage;
        UnityEngine.UI.Image actionIcon, childPortrait, todoChevron, statsChevron;
        RectTransform actionFill, actionHighlight;
        TextMeshProUGUI menuSaveHint, pauseDay, pauseSummary;
        RectTransform promptCard, householdStatus, clockHud, statsBody, todoCard, todoViewport, todoContent, shortcuts, hourHand, minuteHand;
        readonly List<HotoClockReadout> hudFrames = new List<HotoClockReadout>();
        UnityEngine.UI.Button interactButton;
        UnityEngine.UI.ScrollRect todoScroll;
        bool todoExpanded, statsExpanded = true, statsManuallyChosen;
        float statsReveal, todoReveal;
        string taskCampaign;
        readonly List<HotoTask> taskItems = new List<HotoTask>();
        readonly TaskRow[] taskRows = new TaskRow[28];
        Vector2 lastHudSize;
        float lastCanvasScale;
        sealed class TaskRow
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public UnityEngine.UI.LayoutElement Layout;
            public string Key;
            public int Order;
            public bool Removing;
            public float Fade;
            public UnityEngine.UI.Image Mark;
            public UnityEngine.UI.Image Tick, Urgent;
            public TextMeshProUGUI Title, Detail;
        }
        TextMeshProUGUI placeText;
        RectTransform quantityRow, modalHeader;
        readonly StatBar[] childStats = new StatBar[3];
        StatBar momHealth;
        readonly ActionRow[] rows = new ActionRow[4];
        string lastPanel, lastMode;
        int quantity = 1;
        float nextRefresh;
        string lastToast;
        float toastUntil;
        bool initialized;

        sealed class StatBar
        {
            public UnityEngine.UI.Image Fill;
            public TextMeshProUGUI Label, Value;
            public Color Normal;
            float target = -1;
            void Paint(float amount)
            {
                Fill.fillAmount = amount;
                Fill.rectTransform.anchorMax = new Vector2(amount, 1);
                Fill.enabled = amount > 0;
            }

            public void Set(string title, float value, float maximum)
            {
                float normalized = Mathf.Clamp01(value / Mathf.Max(1, maximum));
                // Routine hunger drain is continuous. Tween discrete costs and recoveries once.
                if (target < 0 || HotoTween.Reduced || !Fill.gameObject.activeInHierarchy) Paint(normalized);
                else if (Mathf.Abs(target - normalized) > .012f)
                {
                    float from = Fill.fillAmount;
                    HotoTween.Play(Fill, .42f, iTween.EaseType.easeOutCubic, t => Paint(Mathf.Lerp(from, target, t)));
                }
                else if (target != normalized && Mathf.Abs(target - Fill.fillAmount) < .012f) Paint(normalized);
                if (normalized < .25f && target >= .25f)
                    HotoTween.Play(Value, .54f, iTween.EaseType.linear, t =>
                        Value.transform.localScale = Vector3.one * (1 + .18f * Mathf.Sin(Mathf.PI * t)));
                target = normalized;
                Fill.color = normalized < .25f ? Coral : Normal;
                Label.text = title;
                Value.text = Mathf.CeilToInt(Mathf.Max(0, value)).ToString();
                Value.color = normalized < .25f ? Coral : Ink;
            }
        }
        sealed class ActionRow
        {
            public RectTransform Root;
            public TextMeshProUGUI Title, Description, Price;
            public UnityEngine.UI.Button Button;
            public UnityEngine.UI.Image CareIcon, Coin;
            public string Action;
        }

        public void Initialize(GameController controller)
        {
            if (initialized) return;
            game = controller;
            initialized = true;
            var white = Texture2D.whiteTexture;
            whiteSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), new Vector2(.5f, .5f));
            whiteSprite.name = "HotoUIWhite";
            roundedSprite = CreateRoundedSprite();
            gameObject.AddComponent<HotoMenuMusic>().Initialize(game);
#if UNITY_WEBGL && !UNITY_EDITOR
            var webFont = Resources.Load<Font>("Manrope");
            if (webFont != null)
                font = TMP_FontAsset.CreateFontAsset(webFont, 48, 5, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            // New labels start from this face, so the unused sample atlas is not downloaded.
            TMP_Settings.defaultFontAsset = font;
#endif
            if (font == null) font = Resources.Load<TMP_FontAsset>("HotoFont");
            if (font == null && TMP_Settings.instance != null) font = TMP_Settings.defaultFontAsset;
            if (font == null)
            {
                var source = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                font = TMP_FontAsset.CreateFontAsset(source, 48, 5, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
                font.name = "HotoRuntimeFont";
                font.isMultiAtlasTexturesEnabled = true;
            }
            var canvasObject = new GameObject("HotoCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            root = canvasObject.GetComponent<RectTransform>();
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            ConfigureEventSystem();
            CompleteInterface();
        }
        internal void CompleteInterface()
        {
            BuildHud();
            hud.SetAsFirstSibling();
            BuildMainMenu();
            BuildDifficulty();
            BuildChoice();
            BuildModal();
#if UNITY_WEBGL && !UNITY_EDITOR
            guideOrder = root.childCount;
#else
            BuildGuides();
#endif
            BuildPause();
            BuildEnding();
            BuildAction();
            BuildDebugPanel();
            BuildOpening();
            BuildSettings();
            ConfigureLanguages();
            InitializeResponsiveScreens();
            HotoTween.Reduced = reduceTitleMotion;
            pauseMotion = HotoPopup.Bind((RectTransform)pause.Find("PauseCard"));
#if !UNITY_WEBGL || UNITY_EDITOR
            modalMotion = HotoPopup.Bind(modalPanel.Card);
            debugMotion = HotoPopup.Bind(debugPanel.Card);
#endif
            settingsMotion = HotoPopup.Bind(settingsCard);
            Refresh();
        }

        void ConfigureEventSystem()
        {
            var systems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
            EventSystem selected;
            if (systems.Length == 0)
            {
                var eventObject = new GameObject("HotoEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventObject.transform.SetParent(transform, false);
                selected = eventObject.GetComponent<EventSystem>();
            }
            else
            {
                selected = systems[0];
                for (int i = 1; i < systems.Length; i++) systems[i].gameObject.SetActive(false);
                var oldModule = selected.GetComponent<StandaloneInputModule>();
                if (oldModule != null) Destroy(oldModule);
                if (selected.GetComponent<InputSystemUIInputModule>() == null) selected.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            selected.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            selected.sendNavigationEvents = true;
        }

        void BuildHud()
        {
            hud = Rect("GameplayHUD", root); Stretch(hud);
            householdStatus = Box("HouseholdStatus", hud, Panel); GoldHudFrame(householdStatus);
            var statToggle = Button("ToggleStatsButton", householdStatus, "STATS", new Vector2(0, -2), new Vector2(260, 32), () =>
            {
                statsManuallyChosen = true;
                statsExpanded = !statsExpanded;
                float from = statsReveal;
                HotoTween.Play(householdStatus, .29f, iTween.EaseType.easeInOutCubic, t =>
                {
                    statsReveal = Mathf.Lerp(from, statsExpanded ? 1 : 0, t);
                    LayoutHud();
                });
                game.Sounds.Play(statsExpanded ? Sound.Expand : Sound.Collapse);
                LayoutHud();
            }, false, new Vector2(0, 1));
            StyleHudToggle(statToggle);
            var statsLabel = statToggle.GetComponentInChildren<TextMeshProUGUI>(); statsLabel.alignment = TextAlignmentOptions.MidlineLeft;
            statsLabel.margin = new Vector4(39, 0, 35, 0); statsLabel.fontSizeMin = 11; statsLabel.fontSizeMax = 13;
            childPortrait = Icon("ChildPortrait", statToggle.GetComponent<RectTransform>(), "portrait_boy", 4, 1, 30, 30);
            recoveryWarning = BuildRecoveryWarning((RectTransform)statToggle.transform, 12);
            SetRect(recoveryWarning, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-34, 0), new Vector2(122, 24));
            statsChevron = ToggleChevron("StatsExpandCollapse", statToggle);
            statsBody = Rect("StatsBody", householdStatus); TopRect(statsBody, 0, 38, 260, 166); StretchX(statsBody);
            statsBody.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            childStats[0] = Bar(statsBody, "Health", 0, "icon_health", new Color32(172, 103, 85, 255));
            childStats[1] = Bar(statsBody, "Hunger", 31, "icon_hunger", new Color32(175, 139, 69, 255));
            childStats[2] = Bar(statsBody, "Energy", 62, "icon_energy", new Color32(92, 139, 137, 255));
            var rule = Box("CareDivider", statsBody, new Color(Gold.r, Gold.g, Gold.b, .2f)); TopRect(rule, 12, 96, 236, 1); StretchX(rule, 12, 12);
            momHealth = Bar(statsBody, "Mom", 105, "momhead", new Color32(139, 117, 144, 255));
            momCareText = Label("MomCare", statsBody, "", 10, Ink, TextAlignmentOptions.MidlineLeft, 42, 138, 205, 18);
            StretchX(momCareText.rectTransform, 42, 10); momCareText.enableAutoSizing = true; momCareText.fontSizeMin = 9; momCareText.fontSizeMax = 10;
            BuildClock();
            BuildTodoList();
            placeText = Label("Place", hud, "", 12, Pale, TextAlignmentOptions.Midline, 0, 0, 240, 25);
            SetRect(placeText.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -18), new Vector2(240, 25));
            placeText.characterSpacing = 2;
            promptCard = Box("InteractionPromptCard", hud, Panel, true); GoldHudFrame(promptCard);
            interactButton = promptCard.gameObject.AddComponent<HotoButton>();
            interactButton.targetGraphic = promptCard.GetComponent<UnityEngine.UI.Image>();
            interactButton.onClick.AddListener(() => { if (game.WorldRunning) game.World.TriggerNearest(); });
            var key = Box("InteractionKey", promptCard, Ink); TopRect(key, 9, 8, 30, 30); Round(key);
            key.gameObject.SetActive(KeyHints);
            key.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = 2.25f;
            Label("Key", key, "E", 18, Pale, TextAlignmentOptions.Midline, 0, 0, 30, 30);
            promptText = Label("InteractionPrompt", promptCard, "", 17, Cream, TextAlignmentOptions.Midline, 45, 0, 285, 46);
            Stretch(promptText.rectTransform, PromptInset, 0, 10, 0);
            promptText.enableAutoSizing = true; promptText.fontSizeMin = 13; promptText.fontSizeMax = 17;
            BuildPromptEffects();
            shortcuts = Rect("Shortcuts", hud);
            var bag = Button("InventoryButton", shortcuts, "", Vector2.zero, new Vector2(48, 48), () => game.OpenInventory(), false, Vector2.zero);
            bagGraphic = Icon("BagGraphic", bag.GetComponent<RectTransform>(), "icon_bag", 8, 7, 32, 34).rectTransform;
            bagGraphic.pivot = Vector2.one * .5f;
            bagGraphic.anchoredPosition = new Vector2(24, -24);
            GoldHudFrame(bag.GetComponent<RectTransform>());
            var pauseButton = Button("PauseButton", shortcuts, "", Vector2.zero, new Vector2(48, 48), () => game.PauseGame(), false, new Vector2(1, 0));
            var pauseRect = pauseButton.GetComponent<RectTransform>();
            ButtonIcon(pauseButton, "icon_pause", 34);
            GoldHudFrame(pauseRect);
            toastText = Label("StatusMessage", hud, "", 14, Pale, TextAlignmentOptions.Midline, 0, 0, 540, 36);
            var shadow = toastText.gameObject.AddComponent<UnityEngine.UI.Shadow>(); shadow.effectColor = new Color(0, 0, 0, .7f); shadow.effectDistance = new Vector2(0, -1);
            LayoutHud();
        }

        void BuildClock()
        {
            clockHud = Rect("ClockAndCoins", hud);
            var rim = Rect("ClockRim", clockHud);
            TopRect(rim, (ClockHudWidth - ClockDialSize) * .5f, 0, ClockDialSize, ClockDialSize);
            var face = Box("ClockFace", rim, Color.white);
            Stretch(face);
            face.GetComponent<UnityEngine.UI.Image>().sprite = ProceduralArt.Dial("ClockDial");
            var shadow = face.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(.12f, .08f, .04f, .4f);
            shadow.effectDistance = new Vector2(0, -2);

            var dialInk = new Color32(71, 49, 32, 255);
            for (int quarter = 0; quarter < 4; quarter++)
            {
                float angle = quarter * Mathf.PI / 2;
                string number = (quarter == 0 ? 12 : quarter * 3).ToString();
                var numeral = Label("Dial" + number, face, number, 16, dialInk, TextAlignmentOptions.Midline,
                    59 + Mathf.Sin(angle) * 45, 61 - Mathf.Cos(angle) * 45, 26, 22);
                numeral.fontStyle = FontStyles.Bold;
            }

            hourHand = BuildClockHand("HourHand", "ClockHourHand", face, 12, 43);
            minuteHand = BuildClockHand("MinuteHand", "ClockMinuteHand", face, 8, 54);
            var spindle = Box("Spindle", face, dialInk);
            TopRect(spindle, 66.5f, 66.5f, 11, 11);
            spindle.GetComponent<UnityEngine.UI.Image>().sprite = ProceduralArt.Get("Circle");
            var spindleCap = Box("SpindleCap", spindle, new Color32(219, 175, 100, 255));
            TopRect(spindleCap, 2, 1.5f, 7, 7);
            spindleCap.GetComponent<UnityEngine.UI.Image>().sprite = ProceduralArt.Get("Circle");

            var timeBacking = BuildClockReadout("TimeBacking", ClockTimeTop, .76f);
            var divider = Box("ReadoutDivider", timeBacking, new Color32(169, 132, 82, 210));
            TopRect(divider, 63, 6, 1, 16);
            timeText = Label("Time", timeBacking, "", 17, Ink, TextAlignmentOptions.Midline, 5, 0, 55, ClockReadoutHeight);
            timeText.fontStyle = FontStyles.Bold;
            timeText.textWrappingMode = TextWrappingModes.NoWrap;
            timeText.enableAutoSizing = true;
            timeText.fontSizeMin = 14;
            timeText.fontSizeMax = 17;
            dayText = Label("Day", timeBacking, "", 12, dialInk, TextAlignmentOptions.Midline, 66, 0, 45, ClockReadoutHeight);
            dayText.textWrappingMode = TextWrappingModes.NoWrap;
            dayText.enableAutoSizing = true;
            dayText.fontSizeMin = 8;
            dayText.fontSizeMax = 12;

            var coins = BuildClockReadout("CoinPurse", ClockCoinsTop, .50f);
            Icon("CoinGraphic", coins, "icon_coin", 7, 5, 18, 18);
            moneyText = Label("Money", coins, "", 17, Ink, TextAlignmentOptions.Midline, 30, 0, 56, ClockReadoutHeight);
            moneyText.enableAutoSizing = true; moneyText.fontSizeMin = 12; moneyText.fontSizeMax = 17;

            var savings = BuildClockReadout("SavingsBacking", ClockSavingsTop, .65f);
            Label("SavingsLabel", savings, "Savings", 12, Ink, TextAlignmentOptions.MidlineLeft, 7, 0, 44, ClockReadoutHeight);
            savingsText = Label("Savings", savings, "", 15, Ink, TextAlignmentOptions.MidlineRight, 51, 0, 58, ClockReadoutHeight);
            savingsText.fontStyle = FontStyles.Bold;
            savingsText.textWrappingMode = TextWrappingModes.NoWrap;
            savingsText.enableAutoSizing = true; savingsText.fontSizeMin = 9; savingsText.fontSizeMax = 15;
        }

        RectTransform BuildClockReadout(string name, float top, float opacity)
        {
            var rect = Rect(name, clockHud);
            TopRect(rect, (ClockHudWidth - ClockReadoutWidth) * .5f, top, ClockReadoutWidth, ClockReadoutHeight);
            var readout = AddHudFrame(rect);
            readout.color = new Color(Panel.r, Panel.g, Panel.b, opacity);
            return rect;
        }

        HotoClockReadout AddHudFrame(RectTransform rect)
        {
            var frame = rect.gameObject.AddComponent<HotoClockReadout>();
            frame.raycastTarget = false;
            hudFrames.Add(frame);
            return frame;
        }

        void GoldHudFrame(RectTransform rect, float cornerRadius = PanelCornerRadius)
        {
            var image = rect.GetComponent<UnityEngine.UI.Image>();
            Round(rect);
            image.pixelsPerUnitMultiplier = PanelCornerRadius / cornerRadius;
            image.color = new Color(Panel.r, Panel.g, Panel.b, .58f);
            var outline = rect.GetComponent<UnityEngine.UI.Outline>();
            if (outline != null) outline.enabled = false;
            var border = Rect("GoldFrame", rect);
            Stretch(border);
            var frame = AddHudFrame(border);
            frame.BorderOnly = true;
            frame.CornerRadius = cornerRadius;
            frame.StrokeWidth *= ClockHudScale;
        }

        void StyleHudToggle(UnityEngine.UI.Button toggle)
        {
            StretchX((RectTransform)toggle.transform, 2, 2);
            toggle.targetGraphic.color = new Color(Panel.r, Panel.g, Panel.b, .16f);
            toggle.GetComponent<UnityEngine.UI.Outline>().enabled = false;
        }

        RectTransform BuildClockHand(string name, string artwork, RectTransform face, float width, float height)
        {
            var hand = Box(name, face, Color.white);
            hand.GetComponent<UnityEngine.UI.Image>().sprite = ProceduralArt.Dial(artwork);
            Vector2 center = Vector2.one * .5f;
            // Both hand sprites allow nine units below the spindle for the counterweight.
            SetRect(hand, center, center, new Vector2(.5f, 9 / height), Vector2.zero, new Vector2(width, height));
            return hand;
        }

        void BuildTodoList()
        {
            todoCard = Box("ToDoList", hud, Panel); GoldHudFrame(todoCard);
            var toggle = Button("ToggleToDoButton", todoCard, "TO DO LIST", new Vector2(0, -2), new Vector2(260, 32), () =>
            {
                todoExpanded = !todoExpanded;
                float from = todoReveal;
                HotoTween.Play(todoCard, .29f, iTween.EaseType.easeInOutCubic, t =>
                {
                    todoReveal = Mathf.Lerp(from, todoExpanded ? 1 : 0, t);
                    LayoutHud();
                });
                game.Sounds.Play(todoExpanded ? Sound.Expand : Sound.Collapse);
                LayoutHud();
            }, false, new Vector2(0, 1));
            StyleHudToggle(toggle);
            var title = toggle.GetComponentInChildren<TextMeshProUGUI>(); title.alignment = TextAlignmentOptions.MidlineLeft; title.margin = new Vector4(14, 0, 40, 0); title.fontSizeMin = 11; title.fontSizeMax = 13;
            todoChevron = ToggleChevron("ExpandCollapse", toggle);
            todoLoanStatus = Label("LoanStatus", (RectTransform)toggle.transform, "", 12, Ink, TextAlignmentOptions.MidlineRight, 0, 0, 105, 32);
            Vector2 right = new Vector2(1, .5f);
            SetRect(todoLoanStatus.rectTransform, right, right, right, new Vector2(-36, 0), new Vector2(105, 32));
            todoLoanStatus.textWrappingMode = TextWrappingModes.NoWrap;
            todoLoanStatus.enableAutoSizing = true; todoLoanStatus.fontSizeMin = 9; todoLoanStatus.fontSizeMax = 12;
            var scroll = Rect("TaskScroll", todoCard); Stretch(scroll, 6, 6, 6, 42);
            todoScroll = scroll.gameObject.AddComponent<UnityEngine.UI.ScrollRect>(); todoScroll.horizontal = false; todoScroll.vertical = true; todoScroll.scrollSensitivity = 26;
            todoViewport = Box("Viewport", scroll, Color.white, true); Stretch(todoViewport);
            var mask = todoViewport.gameObject.AddComponent<UnityEngine.UI.Mask>(); mask.showMaskGraphic = false;
            todoContent = Rect("Content", todoViewport);
            SetRect(todoContent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), Vector2.zero, Vector2.zero);
            var layout = todoContent.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false; layout.spacing = 3;
            var fitter = todoContent.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>(); fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            todoScroll.viewport = todoViewport; todoScroll.content = todoContent;
            for (int i = 0; i < taskRows.Length; i++)
            {
                var row = new TaskRow(); row.Root = Rect("Task" + i, todoContent);
                row.Layout = row.Root.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); row.Layout.preferredHeight = 42; row.Layout.minHeight = 0;
                row.Group = row.Root.gameObject.AddComponent<CanvasGroup>(); row.Root.gameObject.SetActive(false);
                var mark = Box("TaskState", row.Root, Card); TopRect(mark, 8, 7, 17, 17); Round(mark); mark.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = 3;
                row.Mark = mark.GetComponent<UnityEngine.UI.Image>();
                row.Tick = Icon("Checkmark", mark, "icon_check", 0, 0, 17, 17);
                row.Urgent = Icon("UrgentMark", mark, "icon_urgent", 0, 0, 17, 17);
                row.Title = Label("TaskTitle", row.Root, "", 14, Ink, TextAlignmentOptions.MidlineLeft, 35, 1, 245, 24); StretchX(row.Title.rectTransform, 35, 6);
                row.Detail = Label("TaskDetail", row.Root, "", 11, Muted, TextAlignmentOptions.MidlineLeft, 35, 24, 245, 17); StretchX(row.Detail.rectTransform, 35, 6);
                row.Detail.enableAutoSizing = true; row.Detail.fontSizeMin = 9; row.Detail.fontSizeMax = 11;
                taskRows[i] = row;
            }
        }

        void RefreshTasks()
        {
            if (taskCampaign != game.State.campaignId)
            {
                taskCampaign = game.State.campaignId; todoExpanded = false; todoReveal = 0;
                foreach (var row in taskRows) { row.Key = null; row.Removing = false; row.Root.gameObject.SetActive(false); }
            }
            HotoTaskList.Build(game.State, taskItems);
            foreach (var row in taskRows)
            {
                if (row.Key == null) continue;
                bool found = taskItems.Exists(item => item.Title == row.Key);
                if (!found && !row.Removing) { row.Removing = true; row.Fade = 0; row.Tick.enabled = true; row.Mark.color = Mint; row.Urgent.enabled = false; row.Title.color = Muted; row.Detail.text = "Done"; }
            }
            foreach (var item in taskItems)
            {
                TaskRow row = Array.Find(taskRows, candidate => candidate.Key == item.Title);
                if (row == null) row = Array.Find(taskRows, candidate => candidate.Key == null);
                if (row == null) continue;
                row.Key = item.Title; row.Order = item.Order; row.Removing = false; row.Fade = 0;
                row.Group.alpha = 1; row.Layout.preferredHeight = 42; row.Root.gameObject.SetActive(true);
                row.Title.text = item.Title; row.Detail.text = item.Detail; row.Title.color = item.Urgent ? Coral : Ink;
                row.Mark.color = item.Urgent ? Coral : new Color(Card.r, Card.g, Card.b, .5f);
                row.Tick.enabled = false; row.Urgent.enabled = item.Urgent;
            }
            var ordered = new List<TaskRow>(taskRows);
            ordered.Sort((first, second) => first.Order.CompareTo(second.Order));
            foreach (var row in ordered) if (row.Key != null) row.Root.SetAsLastSibling();
            LayoutHud();
        }

        void AnimateTasks()
        {
            bool changing = false;
            foreach (var row in taskRows)
            {
                if (!row.Removing) continue;
                changing = true; row.Fade = Mathf.Min(1, row.Fade + Time.unscaledDeltaTime / .42f);
                float ease = Mathf.SmoothStep(0, 1, row.Fade);
                row.Group.alpha = 1 - ease; row.Layout.preferredHeight = 42 * (1 - ease);
                if (row.Fade >= 1) { row.Key = null; row.Removing = false; row.Root.gameObject.SetActive(false); }
            }
            if (changing) { UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild(todoContent); LayoutHud(); }
        }

        void LayoutHud()
        {
            if (hud == null || todoCard == null) return;
            Vector2 size = root.rect.size; if (size.x < 1 || size.y < 1) size = new Vector2(1280, 720);
            lastHudSize = size;
            lastCanvasScale = root.GetComponent<Canvas>().scaleFactor;
            float hudScale = Mathf.Max(1, .8f * PixelDensity / Mathf.Max(.1f, lastCanvasScale));
            size /= hudScale;
            SetRect(hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, size);
            hud.localScale = Vector3.one * hudScale;
            bool narrow = size.x < 1040;
            if (!statsManuallyChosen)
            {
                statsExpanded = !narrow;
                statsReveal = statsExpanded ? 1 : 0;
            }
            float statusWidth = Mathf.Min(260, size.x - 162);
            float statusHeight = Mathf.Lerp(36, 204, statsReveal);
            SetRect(householdStatus, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(statusWidth, statusHeight));
            SetRect(clockHud, Vector2.one, Vector2.one, Vector2.one, new Vector2(-14, -14),
                new Vector2(ClockHudWidth, ClockSavingsTop + ClockReadoutHeight));
            clockHud.localScale = Vector3.one * ClockHudScale;
            float statsBodyHeight = Mathf.Max(0, statusHeight - 38);
            statsBody.sizeDelta = new Vector2(statsBody.sizeDelta.x, statsBodyHeight);
            statsBody.gameObject.SetActive(statsBodyHeight > 0);
            statsChevron.sprite = ProceduralArt.Art(statsExpanded ? "icon_collapse" : "icon_expand");
            float listTop = 14 + statusHeight + 8;
            float listWidth = size.x < 640 ? size.x * .40f : Mathf.Min(260, size.x - 28);
            float contentHeight = 0;
            foreach (var row in taskRows) if (row.Key != null) contentHeight += row.Layout.preferredHeight + 3;
            float openListHeight = Mathf.Min(48 + contentHeight, Mathf.Max(82, size.y - listTop - (narrow ? 184 : 18)));
            float listHeight = Mathf.Lerp(36, openListHeight, todoReveal);
            SetRect(todoCard, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -listTop), new Vector2(listWidth, listHeight));
            todoLoanStatus.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(listWidth - 124, 0, 105), 32);
            todoScroll.gameObject.SetActive(listHeight > 48);
            todoChevron.sprite = ProceduralArt.Art(todoExpanded ? "icon_collapse" : "icon_expand");
            if (placeText != null) placeText.gameObject.SetActive(!narrow && !game.InTutorial);
            householdStatus.gameObject.SetActive(!game.InTutorial || ScreenArea.x >= 1250);
            clockHud.gameObject.SetActive(!game.InTutorial || ScreenArea.x >= 1000);
            SetRect(shortcuts, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, narrow ? 74 : 14), new Vector2(104, 48));
            SetRect(promptCard, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(Mathf.Min(300, size.x - 28), 46));
            toastBase = narrow ? 134 : 72;
            SetRect(toastText.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, toastBase), new Vector2(Mathf.Min(540, size.x - 36), 36));
            foreach (var frame in hudFrames) frame.SetVerticesDirty();
        }

        UnityEngine.UI.Image Icon(string name, RectTransform parent, string artwork, float left, float top, float width, float height)
        {
            var rect = Rect(name, parent); TopRect(rect, left, top, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = ProceduralArt.Art(artwork); image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        UnityEngine.UI.Image ToggleChevron(string name, UnityEngine.UI.Button button)
        {
            var icon = Icon(name, button.GetComponent<RectTransform>(), "icon_expand", 0, 0, 18, 18);
            Vector2 right = new Vector2(1, .5f);
            SetRect(icon.rectTransform, right, right, Vector2.one * .5f, new Vector2(-20, 0), new Vector2(18, 18));
            return icon;
        }

        void ButtonIcon(UnityEngine.UI.Button button, string artwork, float size)
        {
            var icon = Icon("ButtonIcon", button.GetComponent<RectTransform>(), artwork, 0, 0, size, size);
            Vector2 center = Vector2.one * .5f;
            SetRect(icon.rectTransform, center, center, center, Vector2.zero, new Vector2(size, size));
        }

        void Frame(RectTransform rect, bool dark)
        {
            var image = rect.GetComponent<UnityEngine.UI.Image>();
            Round(rect);
            image.color = dark ? new Color(Ink.r, Ink.g, Ink.b, .96f) : Panel;
            var shadow = rect.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .24f); shadow.effectDistance = new Vector2(2, -3);
        }

        UnityEngine.UI.Image Picture(string name, RectTransform parent, string artwork, float left, float top, float width, float height)
        {
            var rect = Rect(name, parent); TopRect(rect, left, top, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = ProceduralArt.Art(artwork); image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        UnityEngine.UI.Image RoundedPicture(string name, RectTransform parent, string artwork, float left, float top,
            float width, float height, float cornerInset = 0)
        {
            var frame = Box(name, parent, Color.white);
            Round(frame);
            frame.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = PanelCornerRadius / (PanelCornerRadius - cornerInset);
            frame.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;

            var image = Picture("Picture", frame, artwork, 0, 0, width, height);
            Stretch(image.rectTransform);
            FitRoundedPicture(frame, left, top, width, height);
            return image;
        }

        static void FitRoundedPicture(RectTransform frame, float left, float top, float width, float height)
        {
            // Fit the clip to the picture so its corners remain rounded when the slot has extra space.
            Vector2 imageSize = frame.GetChild(0).GetComponent<UnityEngine.UI.Image>().sprite.rect.size;
            float scale = Mathf.Min(width / imageSize.x, height / imageSize.y);
            Vector2 fitted = imageSize * scale;
            TopRect(frame, left + (width - fitted.x) * .5f, top + (height - fitted.y) * .5f, fitted.x, fitted.y);
        }

        void MenuBackdrop(RectTransform screen, float dim)
        {
            var image = Picture("IllustratedBackdrop", screen, "menu_landscape", 0, 0, 1280, 720);
            Stretch(image.rectTransform);
            var aspect = image.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            aspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = 16f / 9f;
            var shade = Box("IllustrationShade", screen, new Color(Ink.r, Ink.g, Ink.b, dim)); Stretch(shade);
        }

        void BuildModal()
        {
            modal = Screen("InteractionModal", .78f);
            // One sliced surface owns both colors and the outer antialiased corners.
            // Layering two rounded images lets the cream show through the brown edge.
            popupSurface = CreatePopupSurface();
            WhenShown(modal, FillModal);
        }

        void FillModal()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Text and input fields initialize only in an active screen. The popup hides it again.
            modal.gameObject.SetActive(true);
#endif
            var card = CenterCard(modal, "InteractionCard", 760, 620);
            card.GetComponent<UnityEngine.UI.Image>().sprite = popupSurface;
            card.GetComponent<UnityEngine.UI.Image>().color = Color.white;
            modalHeader = Box("ModalHeader", card, Color.clear); TopRect(modalHeader, 0, 0, 760, 80);
            modalTitle = Label("ModalTitle", modalHeader, "", 32, Pale, TextAlignmentOptions.MidlineLeft, 24, 20, 656, 40);
            modalTitle.enableAutoSizing = true; modalTitle.fontSizeMin = 22; modalTitle.fontSizeMax = 32;
            var close = Button("CloseModalButton", modalHeader, "", new Vector2(-20, -20), new Vector2(42, 40), () => game.CloseModal(), false, new Vector2(1, 1));
            var closeCream = new Color32(229, 215, 179, 255);
            close.targetGraphic.color = closeCream;
            close.GetComponent<UnityEngine.UI.Outline>().effectColor = closeCream;
            ButtonIcon(close, "icon_close", 22);
            modalBody = Label("ModalBody", card, "", 18, Muted, TextAlignmentOptions.TopLeft, 30, 87, 700, 94);
            BuildInteractionDetails(card);
            modalStatus = Label("ModalStatus", card, "", 17, Gold, TextAlignmentOptions.TopLeft, 30, 184, 700, 45);
            quantityRow = Rect("QuantitySelector", card); TopRect(quantityRow, 30, 192, 700, 40);
            Label("QuantityLabel", quantityRow, "QUANTITY", 16, Cream, TextAlignmentOptions.MidlineLeft, 0, 0, 140, 40);
            var decrease = Button("DecreaseQuantityButton", quantityRow, "", new Vector2(-190, 0), new Vector2(46, 38), () => { quantity = Mathf.Max(1, quantity - 1); RefreshModal(); });
            ButtonIcon(decrease, "icon_minus", 22);
            quantityText = Label("QuantityValue", quantityRow, "1", 22, Gold, TextAlignmentOptions.Midline, 190, 0, 65, 38);
            var increase = Button("IncreaseQuantityButton", quantityRow, "", new Vector2(-63, 0), new Vector2(46, 38), () =>
            {
                int limit = game.ActivePanel == "Chest" && chestSelection is InventoryItem item
                    ? Mathf.Max(game.State.TransferLimit(item, true), game.State.TransferLimit(item, false)) : 99;
                quantity = Mathf.Max(1, Mathf.Min(limit, quantity + 1));
                RefreshModal();
            });
            ButtonIcon(increase, "icon_plus", 22);
            Label("TransactionHelp", quantityRow, "The total below includes all items.", 14, Muted, TextAlignmentOptions.MidlineRight, 330, 0, 370, 40);
            BuildBankAmount(card);
            for (int i = 0; i < rows.Length; i++)
            {
                var row = new ActionRow();
                row.Root = Box("ActionRow" + i, card, Card); TopRect(row.Root, 30, 242 + i * 72, 700, 66);
                row.Title = Label("ActionName", row.Root, "", 18, Cream, TextAlignmentOptions.TopLeft, 12, 7, 525, 23);
                row.Description = Label("ActionCostAndOutcome", row.Root, "", 14, Muted, TextAlignmentOptions.TopLeft, 12, 32, 518, 32);
                row.Description.enableAutoSizing = true; row.Description.fontSizeMin = 13; row.Description.fontSizeMax = 14;
                row.Button = Button("ConfirmActionButton" + i, row.Root, HotoText.Confirm, new Vector2(-10, -12), new Vector2(132, 42), () =>
                {
                    if (!string.IsNullOrEmpty(row.Action) && game.CanPerform(row.Action, Quantity(row.Action))) game.Perform(row.Action, Quantity(row.Action));
                    Refresh();
                }, true, new Vector2(1, 1));
                if (i < 2) row.CareIcon = Icon("CareIcon", row.Button.GetComponent<RectTransform>(), i == 0 ? "icon_food" : "icon_medicine", 14, 10, 30, 30);
                rows[i] = row;
            }
            BuildActionCosts();
            BuildNpcChoices(card);
            BuildPayments(card);
            modalMessage = Label("ModalFeedback", card, "", 15, Gold, TextAlignmentOptions.TopLeft, 30, 540, 530, 60);
#if UNITY_WEBGL && !UNITY_EDITOR
            modalPanel = ScrollablePanel(card, modalHeader);
            modalMotion = HotoPopup.Bind(modalPanel.Card);
#endif
        }

        Sprite CreateRoundedSprite()
        {
            const int size = 64;
            const float radius = PanelCornerRadius;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "HotoRoundedPanel"; texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - (x + .5f), x + .5f - (size - radius), 0);
                    float dy = Mathf.Max(radius - (y + .5f), y + .5f - (size - radius), 0);
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f));
                }
            texture.SetPixels(pixels); texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * radius);
        }

        Sprite CreatePopupSurface()
        {
            // Keep the frame and the 80-unit header fixed as the cream body expands.
            var texture = ProceduralArt.Art("popup_frame").texture;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                Vector2.one * .5f, 50, 0, SpriteMeshType.FullRect, new Vector4(28, 26, 28, 46));
            sprite.name = "HotoPopupSurface";
            return sprite;
        }

        void Round(RectTransform rect)
        {
            var image = rect.GetComponent<UnityEngine.UI.Image>();
            image.sprite = roundedSprite; image.type = UnityEngine.UI.Image.Type.Sliced;
        }

        void BuildAction()
        {
            action = Screen("ActionInProgress", .10f);
            var card = Box("ActionProgressCard", action, Panel);
            SetRect(card, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 82), new Vector2(426, 90));
            var badge = Box("ActionBadge", card, Card); TopRect(badge, 14, 15, 52, 60); Round(badge);
            actionIcon = Icon("ActionIcon", badge, "icon_wood", 8, 12, 36, 36);
            actionLabel = Label("ActionLabel", card, "", 21, Ink, TextAlignmentOptions.MidlineLeft, 80, 14, 262, 35);
            actionLabel.enableAutoSizing = true; actionLabel.fontSizeMin = 14; actionLabel.fontSizeMax = 21;
            actionLabel.textWrappingMode = TextWrappingModes.NoWrap;
            actionPercent = Label("ActionPercent", card, "", 15, Muted, TextAlignmentOptions.MidlineRight, 352, 14, 57, 35);
            var track = Box("ProgressTrack", card, Panel);
            TopRect(track, 80, 55, 329, 17);
            var well = Rect("ProgressWell", track);
            Stretch(well, 2, 2, 2, 2);
            actionFill = Box("ProgressFill", well, new Color32(91, 127, 83, 255)); Stretch(actionFill); Round(actionFill);
            actionFill.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = 2.8f;
            actionHighlight = Box("ProgressHighlight", actionFill, new Color32(151, 174, 112, 255));
            SetRect(actionHighlight, new Vector2(0, 1), Vector2.one, new Vector2(.5f, 1), new Vector2(0, -2), new Vector2(-8, 3));
            Round(actionHighlight);
            GoldHudFrame(track, 7);
        }

        void RefreshActionProgress()
        {
            float progress = game.ActionProgress;
            actionFill.gameObject.SetActive(progress > 0);
            actionFill.anchorMax = new Vector2(progress, 1);
            actionHighlight.gameObject.SetActive(actionFill.rect.width > 12);
            actionPercent.SetText("{0:0}%", Mathf.Floor(progress * 100));
        }

        static string ActionArtwork(string actionKind) => actionKind switch
        {
            "Wood" or "BuyWood" or "SellWood" => "icon_wood",
            "Fish" or "BuyFish" or "SellFish" => "icon_fish",
            "Eat" or "Cook" or "Feed" or "BuyMeal" or "SellMeal" => "icon_food",
            "Medicine" or "BuyMedicine" or "Cure" => "icon_medicine",
            "Rest" => "icon_energy",
            "Sleep" => "icon_stopwatch",
            "Upgrade" => "icon_home",
            "Job" => "icon_hammer",
            GameSimulation.UpgradeStove => "icon_stove",
            GameSimulation.UpgradeFishingRod => "icon_fishing_rod",
            GameSimulation.UpgradeAxe => "icon_axe",
            _ => "icon_coin"
        };

        void Update()
        {
            if (!initialized || game == null) return;
            UpdateSettingsNavigation();
            UpdateBookFocus();
            UpdateTutorialMarker();
            AnimateTasks();
            AnimateToast();
            AnimateTitleScene();
            if (root.rect.size != lastHudSize || root.GetComponent<Canvas>().scaleFactor != lastCanvasScale) LayoutHud();
            if (root.rect.size != lastResponsiveSize || root.GetComponent<Canvas>().scaleFactor != lastResponsiveScale) LayoutResponsiveScreens();
            if (game.Mode == GameMode.Action) RefreshActionProgress();
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .1f;
            if (lastMode != game.Mode.ToString() || lastPanel != game.ActivePanel) Refresh();
            else
            {
                RefreshHud();
                if (game.DebugPanelOpen) RefreshDebugPanel();
                else if (ModalOpen) RefreshModal();
            }
        }

        bool ModalOpen => modalMotion != null && modalMotion.Open;

        public void Refresh()
        {
            if (!initialized || game == null) return;
            string panelKey = game.ActivePanel ?? "";
            bool openingDebug = game.DebugPanelOpen && lastPanel != panelKey;
            if (game.Mode == GameMode.Modal && !game.DebugPanelOpen && !game.GuideOpen) Fill(modal);
            if (lastPanel != panelKey && lastPanel != GameController.DebugPanelKey && !game.DebugPanelOpen)
            {
                quantity = 1;
                npcSelection = -1;
                if (panelKey == "Chest") chestSelection = null;
                if (panelKey == "Banker" && bankAmountInput != null) { bankAmount = 1; bankAmountInput.SetTextWithoutNotify("1"); }
            }
            bool difficultyOpens = game.Mode == GameMode.DifficultyChoice && !difficultyScreen.gameObject.activeSelf;
            bool newPanel = !ModalOpen || lastPanel != panelKey;
            bool returning = lastMode == nameof(GameMode.Action);
            lastPanel = panelKey;
            lastMode = game.Mode.ToString();
            bool hasRun = game.State != null;
            bool playing = game.Mode == GameMode.Playing || game.Mode == GameMode.Action || (game.Mode == GameMode.Modal && !game.GuideOpen);
            hud.gameObject.SetActive(hasRun && playing);
            mainMenu.gameObject.SetActive(game.Mode == GameMode.MainMenu);
            Show(difficultyScreen, game.Mode == GameMode.DifficultyChoice);
            Show(choice, game.Mode == GameMode.CharacterChoice);
            if (choiceDifficulty != null) choiceDifficulty.text = game.SelectedDifficulty.ToString().ToUpperInvariant() + " - DAY ONE";
            RefreshOpening();
            bool resume = game.Mode == GameMode.Playing;
            modalMotion?.Show(game.Mode == GameMode.Modal && !game.DebugPanelOpen && !game.GuideOpen, resume,
                panelKey is "Mom" or "LoanShark" or "Banker" or "Sleep" or GameSimulation.EventPanel ||
                (returning && game.ActionKind != "Upgrade"));
#if UNITY_WEBGL && !UNITY_EDITOR
            if (game.GuideOpen && guides.Count == 0) OpenGuideBook();
#endif
            foreach (var guide in guides) guide.gameObject.SetActive(game.GuideOpen && guide.name == panelKey);
            if (game.GuideOpen) RefreshCardPages();
            if (game.DebugPanelOpen) Fill(debugScreen);
            debugMotion?.Show(game.DebugPanelOpen, resume, true);
            pauseMotion.Show(game.Mode == GameMode.Paused, resume);
            if (SettingsOpen && game.Mode is not (GameMode.MainMenu or GameMode.Paused)) CloseSettings();
            Show(ending, game.ShowingEnding && !game.EndingPage);
            action.gameObject.SetActive(game.Mode == GameMode.Action);
            if (game.Mode == GameMode.MainMenu) RefreshTitleActions();
            pauseMessage.text = !string.IsNullOrEmpty(game.Message) && game.Message.StartsWith("Save failed", StringComparison.OrdinalIgnoreCase)
                ? game.Message : "";
            if (game.State != null)
            {
                pauseDay.text = HotoText.TimeLabel(game.State.totalMinutes) + " - " + game.State.difficulty.ToString().ToUpperInvariant();
                pauseEvent.text = game.State.dailyEvent == DailyEvent.None ? "Time is still. Take a breath." : game.Sim.EventStatus;
                var s = game.State;
                pauseDebt.text = s.difficulty == Difficulty.Easy ? "House owned" :
                    (s.mortgageBalance > 0 ? $"Mortgage   {s.mortgageBalance:N0}" : "House owned") +
                    (s.difficulty == Difficulty.Hard ? $"     ·     Loan shark   {s.sharkBalance:N0}" : "");
                pauseSummary.text = $"{game.State.money:N0}\n{game.State.score:N0}\n{HotoText.HouseCondition(game.State.houseLevel)}\n{(game.State.cured ? "Cured" : "Needs treatment")}";
            }
            RefreshHud();
            if (game.DebugPanelOpen) RefreshDebugPanel(openingDebug);
            else if (ModalOpen) RefreshModal();
            if (ending.gameObject.activeSelf) RefreshEnding();
            if (game.Mode == GameMode.Action)
            {
                actionLabel.text = game.ActionLabel;
                actionIcon.sprite = ProceduralArt.Art(ActionArtwork(game.ActionKind));
                RefreshActionProgress();
            }
            LayoutResponsiveScreens();
            if (ModalOpen && newPanel) AnimatePanelContents(panelKey, returning);
            if (!SettingsOpen && EventSystem.current != null)
            {
                var book = books.Find(b => b.Card.gameObject.activeInHierarchy);
                var first = game.Mode == GameMode.Opening || game.EndingPage ? storyTap :
                    game.Mode == GameMode.TutorialChoice ? tutorialStart :
                    game.Mode == GameMode.TutorialComplete ? finishPractice :
                    game.InTutorial ? PracticeFocus() :
                    game.Mode == GameMode.DifficultyChoice ? firstDifficulty :
                    panelKey == "CardAge" ? ageNo : book?.Content.GetComponentInChildren<UnityEngine.UI.Button>();
                EventSystem.current.SetSelectedGameObject(first?.gameObject);
                if (difficultyOpens)
                    for (int i = 0; i < levelButtons.Length; i++) levelButtons[i].SlideIn(i);
            }
        }

        void RefreshHud()
        {
            var state = game.State;
            if (state == null) return;
            childStats[0].Set(HotoText.Health, state.childHealth, game.Config.maxStat);
            childStats[1].Set(HotoText.Hunger, state.hunger, game.Config.maxStat);
            recoveryWarning.gameObject.SetActive(game.Sim.SharkAtCap);
            childStats[2].Set(HotoText.Energy, state.energy, game.Config.maxStat);
            momHealth.Set("Mom", state.momHealth, game.Config.maxStat);
            momCareText.text = state.cured ? "Healthy and independent" : "Meal " + CareShort(state.mealCoverage) + "  /  Medicine " + CareShort(state.medicineCoverage);
            momCareText.color = !state.cured && (state.mealCoverage <= 180 || state.medicineCoverage <= 180) ? Coral : Muted;
            ShowBalance(state);
            savingsText.text = state.savings.ToString("N0");
            int minute = game.MinuteOfDay;
            timeText.text = (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
            dayText.text = "Day " + state.Day;
            hourHand.localRotation = Quaternion.Euler(0, 0, -minute * .5f);
            minuteHand.localRotation = Quaternion.Euler(0, 0, -minute * 6);
            RefreshTasks();
            todoLoanStatus.text = state.loanBalance == 0 ? "" : state.LoanOverdue
                ? $"{state.loanBalance:N0} overdue" : $"{state.loanBalance:N0} due Day {state.loanDueDay}";
            todoLoanStatus.color = state.LoanOverdue ? Coral : Ink;
            string target = game.World != null ? game.World.NearestKind : "";
            interactButton.interactable = game.WorldRunning && target.Length > 0;
            promptCard.gameObject.SetActive(target.Length > 0);
            if (target.Length > 0) RefreshPrompt(target);
            if (game.InTutorial && game.WorldRunning) RefreshInstruction();
            childPortrait.sprite = ProceduralArt.Art(state.character == "Girl" ? "portrait_girl" : "portrait_boy");
            float x = state.playerX;
            bool bankInterior = state.location == "BankInterior";
            placeText.text = bankInterior ? "BANK" : state.location == "Interior" ? "THE FAMILY HOME" : x < -22 ? "THE COAST" : x < -7 ? "THE WOODLAND" : x > 9 ? "THE VILLAGE" : "THE FAMILY HOME";
            placeText.color = bankInterior || state.location == "Interior" ? Pale : Ink;

            bool redundantHelp = string.IsNullOrEmpty(game.Message) || game.Message == "Check the cost, then confirm your choice." || game.Message.StartsWith("Day 1: prepare Mom");
            ShowToast(game.Mode == GameMode.Playing && !redundantHelp ? game.Message : "");
        }

        static string CareShort(float minutes) => minutes <= 0 ? "due" : Mathf.CeilToInt(minutes / 60f) + "h";

        void RefreshModal()
        {
            string panelKey = game.ActivePanel ?? "";
            bool npc = NpcOptions(panelKey) != null;
            var npcOption = SelectedNpcOption(panelKey);
            var trade = npcOption != null ? game.Sim.TradeFor(npcOption.Action) : null;
            modalTitle.text = npcOption?.Label ?? HotoText.PanelTitle(panelKey);
            modalBody.text = npc ? "" : HotoText.PanelBody(panelKey);
            modalBody.color = panelKey == GameSimulation.EventPanel ? Ink : Muted;
            if (panelKey == "Mom" && game.State.cured)
            {
                modalTitle.text = "Mom";
                modalBody.text = "I'm feeling so much better. Thank you for looking after me.";
            }
            if (panelKey == "Sleep") modalBody.text = game.Sim.SleepPrompt;
            if (panelKey == GameSimulation.EventPanel)
            {
                var info = game.Sim.EventInfo;
                modalTitle.text = info.Title;
                modalBody.text = info.Effect;
            }
            TopRect(modalBody.rectTransform, 30, 87, 700, 94);
            bool transfer = panelKey == "Chest" && chestSelection.HasValue;
            quantityRow.gameObject.SetActive(trade.HasValue || transfer);
            if (transfer && chestSelection is InventoryItem item)
            {
                int limit = Mathf.Max(game.State.TransferLimit(item, true), game.State.TransferLimit(item, false));
                quantity = Mathf.Clamp(quantity, 1, Mathf.Max(1, limit));
            }
            bankAmountRow.gameObject.SetActive(npcOption != null && BankAction(npcOption.Action));
            quantityText.text = quantity.ToString();
            modalBody.alignment = modalStatus.alignment = modalMessage.alignment = npcOption != null || panelKey == GameSimulation.EventPanel ?
                TextAlignmentOptions.Midline : TextAlignmentOptions.TopLeft;
            foreach (var row in rows) row.Action = null;
            var state = game.State;
            modalStatus.text = "";
            if (state != null)
            {
                if (trade is GameSimulation.TradeOffer offer)
                    modalStatus.text = $"In Bag {state.ItemCount(offer.Item):N0}";
                else if (transfer && chestSelection is InventoryItem selected)
                {
                    modalStatus.text = $"In Bag: {state.ItemCount(selected)}";
                    if (state.ItemCount(selected, true) > 0 && state.BagRoomFor(selected) == 0) modalStatus.text += "   ·   Bag full";
                }
                else if (panelKey == "Wood") modalStatus.text = "Gatherings left today: " + Mathf.Max(0, game.Config.woodQuota - state.woodActions) + "   |   Energy " + state.energy.ToString("0");
                else if (panelKey == "Fish") modalStatus.text = "Catches left today: " + Mathf.Max(0, game.Config.fishQuota - state.fishActions) + "   |   Energy " + state.energy.ToString("0");
                else if (panelKey == "Cook") modalStatus.text = $"You have {state.fish} fish, and {state.wood} wood.";
                else if (panelKey == "Eat" && !game.Sim.CanPerform("Eat", 1, out string reason)) modalStatus.text = reason;
            }
            switch (panelKey)
            {
                case "Eat": SetAction(0, "Eat"); break;
                case "Mom": if (!state.cured) { SetAction(0, "Feed"); SetAction(1, "Medicine"); } break;
                case "Cook": SetAction(0, "Cook"); break;
                case "Sleep": SetAction(0, "Sleep"); break;
                case "House": SetAction(0, "Upgrade"); break;
                case "Wood": SetAction(0, "Wood"); break;
                case "Fish": SetAction(0, "Fish"); break;
            }
            RefreshNpcChoices(panelKey, npcOption);
            RefreshPayments(panelKey);
            modalBody.gameObject.SetActive(modalBody.text.Length > 0);
            modalStatus.gameObject.SetActive(modalStatus.text.Length > 0);
            // Keep active buttons enabled through refreshes so their pending clicks can finish.
            foreach (var row in rows) row.Root.gameObject.SetActive(row.Action != null);
            modalMessage.text = (npc && npcOption == null) || panelKey == "Sleep" ||
                game.Message == "Check the cost, then confirm your choice." || game.Message == "Prepare her next day of care before leaving home." ? "" : game.Message;
            RefreshInteractionDetails(panelKey, npcOption == null);
            LayoutResponsiveModal();
        }

        int Quantity(string actionId) => BankAction(actionId) ? bankAmount :
            game.Sim.TradeFor(actionId).HasValue ? quantity : 1;

        void SetAction(int index, string actionId)
        {
            var row = rows[index];
            row.Action = actionId;
            row.Title.text = HotoText.ActionName(actionId);
            row.Description.text = ActionDetail(actionId);
            row.Description.alignment = TextAlignmentOptions.TopLeft;
            row.Button.GetComponentInChildren<TextMeshProUGUI>().text = ActionVerb(actionId);
            bool validAmount = !BankAction(actionId) || bankAmount > 0;
            bool available = validAmount && game.CanPerform(actionId, Quantity(actionId));
            if (!validAmount) row.Description.text = "Enter a positive coin amount.";
            else if (!available && game.Sim != null)
            {
                game.Sim.CanPerform(actionId, Quantity(actionId), out string reason);
                if (!string.IsNullOrEmpty(reason)) row.Description.text = reason;
            }
            row.Description.color = available ? Muted : Gold;
            row.Button.interactable = available;
        }

        StatBar Bar(RectTransform parent, string name, float top, string icon, Color accent)
        {
            var row = Rect(name + "Meter", parent); TopRect(row, 11, top, 238, 28); StretchX(row, 11, 11);
            Icon(name + "Icon", row, icon, 0, 1, 26, 26);
            var label = Label(name + "Label", row, name, 12, Ink, TextAlignmentOptions.MidlineLeft, 31, 0, 150, 18); StretchX(label.rectTransform, 31, 40);
            var value = Label(name + "Value", row, "", 14, Ink, TextAlignmentOptions.MidlineRight, 215, 0, 50, 21);
            SetRect(value.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(40, 18));
            var track = Box(name + "Track", row, new Color(Card.r, Card.g, Card.b, .4f)); TopRect(track, 31, 20, 207, 6); StretchX(track, 31, 0); Round(track); track.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = 5;
            var fill = Box(name + "Fill", track, accent); Stretch(fill); Round(fill);
            var image = fill.GetComponent<UnityEngine.UI.Image>(); image.type = UnityEngine.UI.Image.Type.Sliced; image.pixelsPerUnitMultiplier = 5;
            return new StatBar { Fill = image, Label = label, Value = value, Normal = accent };
        }

        // The browser fills a screen the first time it is shown. It keeps its place in the
        // interface from the start. The desktop game fills every screen right away.
        readonly Dictionary<RectTransform, Action> unfilled = new();
        void WhenShown(RectTransform screen, Action fill)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            screen.gameObject.SetActive(false);
            unfilled.Add(screen, fill);
#else
            fill();
#endif
        }

        void Fill(RectTransform screen)
        {
            if (!unfilled.Remove(screen, out var fill)) return;
            fill();
            TranslateLabels();
        }

        void Show(RectTransform screen, bool visible)
        {
            if (visible) Fill(screen);
            screen.gameObject.SetActive(visible);
        }

        RectTransform Screen(string name, float alpha)
        {
            var screen = Box(name, root, new Color(.025f, .07f, .09f, alpha), true); Stretch(screen); return screen;
        }

        RectTransform CenterCard(RectTransform parent, string name, float width, float height)
        {
            var card = Box(name, parent, Color.white);
            Frame(card, false);
            SetRect(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(width, height));

            return card;
        }

        void Stripe(RectTransform card)
        {
            var stripe = Box("GoldAccent", card, Gold); SetRect(stripe, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(0, 4));
        }

        static RectTransform Rect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return go.GetComponent<RectTransform>();
        }

        RectTransform Box(string name, RectTransform parent, Color color, bool raycast = false)
        {
            var rect = Rect(name, parent); var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.sprite = whiteSprite; image.color = color; image.raycastTarget = raycast; return rect;
        }

        TextMeshProUGUI Label(string name, RectTransform parent, string value, float size, Color color, TextAlignmentOptions align, float left, float top, float width, float height)
        {
            var rect = Rect(name, parent); TopRect(rect, left, top, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = font; label.text = value; label.fontSize = size; label.color = color; label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal; label.overflowMode = TextOverflowModes.Truncate; label.raycastTarget = false; label.margin = Vector4.zero;
            label.textPreprocessor = game.Language;
            return label;
        }

        UnityEngine.UI.Button Button(string name, RectTransform parent, string title, Vector2 offset, Vector2 size, Action click, bool primary = false, Vector2? anchor = null)
        {
            Vector2 a = anchor ?? new Vector2(.5f, 1);
            var rect = Box(name, parent, primary ? Mint : Card, true);
            SetRect(rect, a, a, a, offset, size);
            Round(rect);
            var border = rect.gameObject.AddComponent<UnityEngine.UI.Outline>(); border.effectColor = primary ? new Color32(48, 72, 42, 255) : new Color32(159, 148, 110, 255); border.effectDistance = new Vector2(1, -1);
            var button = rect.gameObject.AddComponent<HotoButton>(); button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1.13f, 1.13f, 1.13f, 1); colors.pressedColor = new Color(.75f, .81f, .8f, 1); colors.selectedColor = colors.highlightedColor; colors.disabledColor = new Color(.52f, .58f, .58f, .5f); colors.fadeDuration = .08f; button.colors = colors;
            button.onClick.AddListener(() => click());
            var label = Label("Label", rect, title, 19, primary ? Pale : Cream, TextAlignmentOptions.Midline, 6, 0, size.x - 12, size.y);
            Stretch(label.rectTransform, 6, 0, 6, 0);
            label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = 19;
            return button;
        }

        static void TopRect(RectTransform rect, float left, float top, float width, float height) => SetRect(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, -top), new Vector2(width, height));
        static void Stretch(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f); rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
        }
        static void StretchX(RectTransform rect, float left = 0, float right = 0)
        {
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.offsetMin = new Vector2(left, rect.offsetMin.y); rect.offsetMax = new Vector2(-right, rect.offsetMax.y);
        }
        static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.anchoredPosition = position; rect.sizeDelta = size;
        }
    }
}
