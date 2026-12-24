using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        static readonly int[] DebugGoldAmounts = { 100, 500, 1000 };
        static readonly string[] DebugTimeFormats = { "HH':'mm", "H':'mm" };
        const string DebugTimeHint = "24-hour time on the current day";
        RectTransform debugScreen;
        ResponsivePanel debugPanel;
        TextMeshProUGUI debugBalance, debugTimeHint;
        (Button Button, Image Dot, TextMeshProUGUI Label) debugFreeze;
        static readonly Weather[] DebugWeatherTypes = { Weather.Sunny, Weather.Windy, Weather.Rainy };
        readonly Button[] debugWeatherButtons = new Button[DebugWeatherTypes.Length];
        TMP_InputField debugTimeInput;

        void BuildDebugPanel()
        {
            debugScreen = Screen("DebugScreen", .67f);
            WhenShown(debugScreen, FillDebugPanel);
        }

        void FillDebugPanel()
        {
            var card = CenterCard(debugScreen, "DebugCard", 520, 454);
            card.GetComponent<Image>().sprite = popupSurface;
            card.GetComponent<Image>().color = Color.white;
            var header = Rect("DebugHeader", card);
            Label("DebugTitle", header, "Debug tools", 30, Pale, TextAlignmentOptions.MidlineLeft, 24, 20, 300, 40);
            var close = Button("CloseDebugButton", header, "", Vector2.zero, new Vector2(42, 40), game.CloseModal);
            ButtonIcon(close, "icon_close", 22);

            var gold = DebugSection(card, "DebugGoldPanel", "Gold", "icon_coin");
            var balance = Box("BalanceChip", gold, Pale);
            Round(balance);
            debugBalance = Label("GoldBalance", balance, "", 14, Ink, TextAlignmentOptions.Midline, 0, 0, 144, 28);
            Stretch(debugBalance.rectTransform, 8, 0, 8, 0);
            debugBalance.enableAutoSizing = true;
            debugBalance.fontSizeMin = 11;
            debugBalance.fontSizeMax = 14;
            foreach (int amount in DebugGoldAmounts)
                Button("DebugGold" + amount, gold, "+" + amount.ToString("N0"), Vector2.zero, new Vector2(110, 42),
                    () => game.GrantDebugGold(amount), true);

            var clock = DebugSection(card, "DebugClockPanel", "Time of day", "icon_clock");
            BuildDebugTimeInput(clock);
            Button("DebugSetTime", clock, "Set", Vector2.zero, new Vector2(60, 42), ApplyDebugTime, true);
            Button("DebugSubtractHour", clock, "−1 hour", Vector2.zero, new Vector2(96, 42), () => ShiftDebugTime(-60));
            Button("DebugAddHour", clock, "+1 hour", Vector2.zero, new Vector2(96, 42), () => ShiftDebugTime(60));
            debugTimeHint = Label("TimeHint", clock, DebugTimeHint, 14, Muted, TextAlignmentOptions.MidlineLeft, 0, 0, 240, 24);
            Box("FreezeRule", clock, new Color(Gold.r, Gold.g, Gold.b, .26f));
            Label("FreezeHeading", clock, "Freeze time", 17, Ink, TextAlignmentOptions.MidlineLeft, 0, 0, 160, 34);
            debugFreeze = BuildDebugSwitch("DebugFreezeTime", clock, game.ToggleDebugTimeFreeze);

            var weather = DebugSection(card, "DebugWeatherPanel", "Weather", "sky_sun");
            for (int i = 0; i < DebugWeatherTypes.Length; i++)
            {
                Weather choice = DebugWeatherTypes[i];
                debugWeatherButtons[i] = Button("Debug" + choice, weather, choice.ToString(), Vector2.zero,
                    new Vector2(110, 42), () => game.SetDebugWeather(choice), true);
            }

            debugPanel = ScrollablePanel(card, header);
#if UNITY_WEBGL && !UNITY_EDITOR
            debugMotion = HotoPopup.Bind(debugPanel.Card);
#endif
            debugScreen.gameObject.SetActive(false);
        }

        RectTransform DebugSection(RectTransform card, string name, string title, string icon)
        {
            var section = Box(name, card, Card);
            Round(section);
            Icon("SectionIcon", section, icon, 14, 12, 28, 28);
            var heading = Label("SectionHeading", section, title, 18, Ink, TextAlignmentOptions.MidlineLeft, 52, 12, 190, 28);
            heading.fontStyle = FontStyles.Bold;
            return section;
        }

        (Button Button, Image Dot, TextMeshProUGUI Label) BuildDebugSwitch(string name, RectTransform parent, Action toggle)
        {
            var button = Button(name, parent, "", Vector2.zero, new Vector2(84, 34), toggle);
            var rect = (RectTransform)button.transform;
            var dot = Box("Indicator", rect, Pale);
            TopRect(dot, 11, 10, 14, 14);
            Round(dot);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            Stretch(label.rectTransform, 28, 0, 7, 0);
            label.fontSizeMax = 16;
            label.fontStyle = FontStyles.Bold;
            return (button, dot.GetComponent<Image>(), label);
        }

        void RefreshDebugSwitch((Button Button, Image Dot, TextMeshProUGUI Label) toggle, bool on)
        {
            toggle.Button.targetGraphic.color = on ? Mint : Pale;
            toggle.Dot.color = on ? Pale : Muted;
            toggle.Label.color = on ? Pale : Ink;
            toggle.Label.text = on ? "On" : "Off";
        }

        void BuildDebugTimeInput(RectTransform card)
        {
            var field = Box("DebugTimeInput", card, Pale, true);
            TopRect(field, 24, 274, 82, 40);
            Round(field);
            var outline = field.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(.75f, -.75f);
            var viewport = Rect("TextArea", field);
            Stretch(viewport, 7, 2, 7, 2);
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var value = Label("TimeValue", viewport, "", 17, Ink, TextAlignmentOptions.Midline, 0, 0, 68, 36);
            Stretch(value.rectTransform);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.richText = false;
            debugTimeInput = field.gameObject.AddComponent<TMP_InputField>();
            debugTimeInput.targetGraphic = field.GetComponent<UnityEngine.UI.Image>();
            debugTimeInput.textViewport = viewport;
            debugTimeInput.textComponent = value;
            debugTimeInput.characterLimit = 5;
            debugTimeInput.onSubmit.AddListener(_ => ApplyDebugTime());
        }

        void LayoutDebugPanel()
        {
            var panel = debugPanel;
            if (panel == null) return;
            panel.Restore();
            float width = Mathf.Min(panel.Design.x, ScreenArea.x - 28);
            float inner = width - 40, controls = inner - 28;
            const float gap = 8, left = 14;
            const string gold = "DebugGoldPanel", clock = "DebugClockPanel";
            Place(panel, "DebugTitle", 24, 20, width - 104, 40);
            Place(panel, "CloseDebugButton", width - 62, 20, 42, 40);
            Place(panel, gold, 20, 96, inner, 108);
            Place(panel, gold + "/SectionHeading", 52, 12, inner - 200, 28);
            Place(panel, gold + "/BalanceChip", inner - 158, 12, 144, 28);
            float goldWidth = (controls - gap * (DebugGoldAmounts.Length - 1)) / DebugGoldAmounts.Length;
            for (int i = 0; i < DebugGoldAmounts.Length; i++)
                Place(panel, gold + "/DebugGold" + DebugGoldAmounts[i], left + i * (goldWidth + gap), 52, goldWidth, 42);

            bool stack = controls < 316;
            float added = stack ? 50 : 0;
            const float entryWidth = 86, setWidth = 66;
            float stepWidth = stack ? (controls - gap) / 2 : (controls - entryWidth - setWidth - 3 * gap) / 2;
            float stepStart = stack ? left : left + entryWidth + setWidth + 2 * gap;
            const float clockTop = 216;
            Place(panel, clock, 20, clockTop, inner, 176 + added);
            Place(panel, clock + "/DebugTimeInput", left, 50, stack ? controls - setWidth - gap : entryWidth, 42);
            Place(panel, clock + "/DebugSetTime", stack ? inner - left - setWidth : left + entryWidth + gap, 50, setWidth, 42);
            Place(panel, clock + "/DebugSubtractHour", stepStart, 50 + added, stepWidth, 42);
            Place(panel, clock + "/DebugAddHour", stepStart + stepWidth + gap, 50 + added, stepWidth, 42);
            Place(panel, clock + "/TimeHint", left, 97 + added, controls, 24);
            Place(panel, clock + "/FreezeRule", left, 128 + added, controls, 1);
            Place(panel, clock + "/FreezeHeading", left, 135 + added, controls - 96, 32);
            Place(panel, clock + "/DebugFreezeTime", inner - left - 84, 134 + added, 84, 34);

            float weatherTop = clockTop + 188 + added;
            Place(panel, "DebugWeatherPanel", 20, weatherTop, inner, 108);
            float weatherWidth = (controls - gap * (DebugWeatherTypes.Length - 1)) / DebugWeatherTypes.Length;
            for (int i = 0; i < DebugWeatherTypes.Length; i++)
                Place(panel, "DebugWeatherPanel/Debug" + DebugWeatherTypes[i], left + i * (weatherWidth + gap), 52, weatherWidth, 42);
            SizePanel(panel, width, weatherTop + 124);
        }

        void RefreshDebugPanel(bool opening = false)
        {
            debugBalance.text = $"Balance {game.State.money:N0}";
            RefreshDebugSwitch(debugFreeze, game.DebugTimeFrozen);
            for (int i = 0; i < debugWeatherButtons.Length; i++)
            {
                bool selected = game.State.CurrentWeather == DebugWeatherTypes[i];
                debugWeatherButtons[i].interactable = game.State.dailyEvent is not (DailyEvent.Downpour or DailyEvent.OvernightHurricane);
                debugWeatherButtons[i].targetGraphic.color = selected ? Mint : Pale;
                debugWeatherButtons[i].GetComponentInChildren<TextMeshProUGUI>().color = selected ? Pale : Ink;
            }
            if (opening) SyncDebugTimeInput();
        }

        void ApplyDebugTime()
        {
            if (!game.DebugPanelOpen) return;
            if (!DateTime.TryParseExact(debugTimeInput.text, DebugTimeFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.NoCurrentDateDefault, out var time))
            {
                debugTimeHint.text = "Enter a time from 00:00 to 23:59.";
                debugTimeHint.color = Coral;
                return;
            }
            game.SetDebugTimeOfDay(time.Hour * 60 + time.Minute);
            SyncDebugTimeInput();
        }

        void ShiftDebugTime(int minutes)
        {
            game.SetDebugTimeOfDay(game.MinuteOfDay + minutes);
            SyncDebugTimeInput();
        }

        void SyncDebugTimeInput()
        {
            int minute = game.MinuteOfDay;
            debugTimeInput.SetTextWithoutNotify($"{minute / 60:00}:{minute % 60:00}");
            debugTimeHint.text = DebugTimeHint;
            debugTimeHint.color = Muted;
        }
    }
}
