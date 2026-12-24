using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        const float PageWidth = 396;
        readonly List<ResponsivePanel> books = new List<ResponsivePanel>();
        RectTransform difficultyScreen;
        TMP_FontAsset bookTitleFont;
        Sprite mountCorner;
        UnityEngine.UI.Button firstDifficulty;
        readonly HotoButton[] levelButtons = new HotoButton[3];
        TextMeshProUGUI choiceDifficulty, pauseDebt, pauseEvent;

        (RectTransform left, RectTransform right) OpenBook(RectTransform screen, string name)
        {
            var card = Rect(name, screen);
            card.sizeDelta = new Vector2(1100, 664);
            var paper = Box("BookBinding", card, Color.white, true);
            Stretch(paper);
            // The artwork and both pages scroll together. Only the viewport clips the spread.
            var panel = ScrollablePanel(card);
            books.Add(panel);
            return (Rect("LeftPage", panel.Content), Rect("RightPage", panel.Content));
        }

        void LayoutBook(ResponsivePanel book)
        {
            bool narrow = ScreenArea.x < 850;
            float width = narrow ? 572 : 1100, height = narrow ? 1190 : 664;
            float fit = Mathf.Clamp((ScreenArea.x - 12) / width, .1f, 1);
            // Fit all three choices in a portrait window when type remains legible.
            fit = Mathf.Min(fit, Mathf.Max(narrow ? .76f : .75f, (ScreenArea.y - 10) / height));
            float visible = Mathf.Min(height, (ScreenArea.y - 10) / fit);
            SetRect(book.Card, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(width, visible));
            HotoPopup.Fit(book.Card, fit * ScreenUIScale);
            book.Content.sizeDelta = new Vector2(0, height);
            book.Scroll.vertical = visible < height - 1;
            book.Scroll.verticalScrollbar = book.Scrollbar;
            book.Scrollbar.gameObject.SetActive(book.Scroll.vertical);
            float y = book.Card.gameObject.activeInHierarchy ? Mathf.Clamp(book.Content.anchoredPosition.y, 0, height - visible) : 0;
            book.Content.anchoredPosition = new Vector2(0, y);
            Node(book, "BookBinding").GetComponent<UnityEngine.UI.Image>().sprite = ProceduralArt.Art(narrow ? "diary_page" : "diary_spread");
            Place(book, "LeftPage", 94, narrow ? 104 : 76, PageWidth, 440);
            Place(book, "RightPage", narrow ? 94 : 610, narrow ? 558 : 76, PageWidth, 440);
        }

        TextMeshProUGUI PageLine(RectTransform page, string name, string text, float y, float h, float size, Color color)
        {
            var label = Label(name, page, text, size, color, TextAlignmentOptions.Midline, 0, y, PageWidth, h);
            if (size >= 26)
            {
                if (bookTitleFont != null) label.font = bookTitleFont;
                else label.fontStyle = FontStyles.Bold;
                label.enableAutoSizing = true;
                label.fontSizeMin = 24; label.fontSizeMax = size;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            return label;
        }

        TextMeshProUGUI Chapter(RectTransform page, string text)
        {
            var label = PageLine(page, "Chapter", text, 0, 26, 14, JournalMuted);
            label.characterSpacing = 2;
            return label;
        }

        HotoButton PageButton(RectTransform page, string name, string text, float y, System.Action click, bool primary = false, float width = 350)
        {
            var button = JournalButton(name, page, text, click);
            TopRect(button.Rect, (PageWidth - width) / 2, y, width, 48);
            StyleJournalButton(button, primary);
            var colors = button.colors;
            colors.selectedColor = primary ? new Color32(94, 111, 60, 255) : new Color32(213, 177, 112, 255);
            button.colors = colors;
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.Midline;
            label.fontSize = 19;
            return button;
        }

        UnityEngine.UI.Image AlbumPicture(RectTransform page, string name, string art, float top, float width, float height)
        {
            float x = (PageWidth - width) / 2;
            var mat = Box(name + "Mount", page, new Color32(255, 248, 220, 255));
            TopRect(mat, x - 6, top - 6, width + 12, height + 12);
            var shadow = mat.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectDistance = new Vector2(2, -4);
            shadow.effectColor = new Color(.22f, .12f, .04f, .28f);
            var image = RoundedPicture(name, page, art, x, top, width, height);
            for (int i = 0; i < 4; i++)
            {
                var corner = Box("PhotoCorner", page, new Color32(163, 119, 58, 255));
                corner.GetComponent<UnityEngine.UI.Image>().sprite = mountCorner;
                bool right = i % 2 == 1, bottom = i >= 2;
                TopRect(corner, right ? x + width + 6 : x - 6, bottom ? top + height + 6 : top - 6, 26, 26);
                corner.localScale = new Vector3(right ? -1 : 1, bottom ? -1 : 1, 1);
            }
            return image;
        }

        void UpdateBookFocus()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events == null || SettingsOpen) return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                var panel = books.Find(b => b.Card.gameObject.activeInHierarchy);
                if (panel == null) return;
                var buttons = System.Array.FindAll(panel.Content.GetComponentsInChildren<UnityEngine.UI.Button>(), button => button.IsInteractable());
                if (buttons.Length == 0) return;
                int index = System.Array.FindIndex(buttons, b => b.gameObject == events.currentSelectedGameObject);
                int step = keyboard.shiftKey.isPressed ? -1 : 1;
                buttons[(index + step + buttons.Length) % buttons.Length].Select();
            }
            if (events.currentSelectedGameObject == null || keyboard == null ||
                !(keyboard.tabKey.wasPressedThisFrame || keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed ||
                  keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed)) return;
            foreach (var panel in books)
            {
                if (!panel.Card.gameObject.activeInHierarchy || !panel.Scroll.vertical ||
                    !events.currentSelectedGameObject.transform.IsChildOf(panel.Content)) continue;
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(panel.Viewport, events.currentSelectedGameObject.transform);
                var rect = panel.Viewport.rect;
                float delta = bounds.min.y < rect.yMin ? rect.yMin - bounds.min.y + 8 :
                    bounds.max.y > rect.yMax ? rect.yMax - bounds.max.y - 8 : 0;
                if (delta != 0) panel.Content.anchoredPosition += Vector2.up * delta;
            }
        }

        void BuildDifficulty()
        {
            // Match the Georgia lettering on the title diary where available.
#if !UNITY_WEBGL || UNITY_EDITOR
            bookTitleFont = TMP_FontAsset.CreateFontAsset("Georgia", "Bold", 72);
#endif
            mountCorner = CreateTitlePixelSprite(new[]
            {
                "###########", "########## ", "#########  ", "########   ",
                "#######    ", "######     ", "#####      ", "####       ",
                "###        ", "##         ", "#          "
            });
            difficultyScreen = Screen("DifficultyChoice", 1);
            WhenShown(difficultyScreen, FillDifficulty);
        }

        void FillDifficulty()
        {
            MenuBackdrop(difficultyScreen, .62f);
            var (left, right) = OpenBook(difficultyScreen, "DifficultyBook");
            Chapter(left, "HOME FOR TOMORROW");
            PageLine(left, "Title", "A new beginning", 32, 48, 34, JournalInk);
            AlbumPicture(left, "Cottage", "event_sleepless_night", 139, 360, 120);
            PageLine(left, "Goals", "Help Mom recover and save your home.", 302, 48, 18, JournalInk);
            PageButton(left, "DifficultyBackButton", HotoText.Back, 396, game.MainMenu, width: 158);
            Chapter(right, "CHAPTER  I");
            PageLine(right, "Title", "Choose difficulty", 32, 48, 34, JournalInk);
            for (int i = 0; i < 3; i++)
            {
                var level = (Difficulty)i;
                var option = PageButton(right, level + "Button", level.ToString(), 110 + i * 78,
                    () => game.ChooseDifficulty(level), true, 332);
                levelButtons[i] = option;
                if (i == 0) firstDifficulty = option;
                TopRect(option.Rect, 32, 110 + i * 78, 332, 58);
                var colors = option.colors;
                Color ink = LevelColors[i];
                colors.normalColor = ink;
                colors.highlightedColor = colors.selectedColor = Color.Lerp(ink, Color.white, .12f);
                colors.pressedColor = Color.Lerp(ink, Color.black, .18f);
                option.colors = colors;
                option.GetComponentInChildren<TextMeshProUGUI>().fontSize = 22;
            }
            PageButton(right, "CompareButton", "Compare difficulties", 376, () => game.OpenGuide("CompareDifficulty"), width: 288);
        }

        void BuildChoice()
        {
            choice = Screen("CharacterChoice", 1);
            WhenShown(choice, FillChoice);
        }

        void FillChoice()
        {
            MenuBackdrop(choice, .62f);
            var (left, right) = OpenBook(choice, "CharacterChoiceCard");
            Chapter(left, "CHAPTER  II");
            choiceDifficulty = Chapter(right, "");
            PageLine(left, "Title", HotoText.Choose, 32, 48, 34, JournalInk);
            PageLine(right, "Title", "The first morning", 32, 48, 34, JournalInk);
            for (int i = 0; i < 2; i++)
            {
                bool girl = i == 1;
                var portrait = Rect(girl ? "GirlPortraitCard" : "BoyPortraitCard", girl ? right : left);
                TopRect(portrait, 0, 102, PageWidth, 270);
                AlbumPicture(portrait, "CharacterIllustration", girl ? "menu_choice_girl" : "menu_choice_boy", 0, 368, 200);
                PageButton(portrait, girl ? "ChooseGirlButton" : "ChooseBoyButton", girl ? HotoText.Girl : HotoText.Boy,
                    222, () => game.ChooseCharacter(girl ? "girl" : "boy"), true, 368);
            }
            PageButton(left, "BackButton", HotoText.Back, 396, game.NewGame, width: 158);
            PageLine(right, "ChoiceFairness", "Both children start with the same supplies\nand abilities.", 392, 52, 17, JournalMuted);
        }

        void BuildPause()
        {
            pause = Screen("PauseScreen", .72f);
            var (left, right) = OpenBook(pause, "PauseCard");
            pauseDay = Chapter(left, "");
            AlbumPicture(left, "PauseIllustration", "menu_pause", 52, 312, 218);
            var snapshot = Rect("HouseholdSnapshot", left);
            TopRect(snapshot, 38, 292, 320, 94);
            Label("SnapshotKeys", snapshot, "Coins\nScore\nHome\nMom", 18, JournalMuted, TextAlignmentOptions.TopLeft, 0, 0, 85, 94);
            pauseSummary = Label("SnapshotValues", snapshot, "", 18, Ink, TextAlignmentOptions.TopRight, 90, 0, 230, 94);
            pauseDebt = PageLine(left, "Debts", "", 394, 40, 17, HeaderBrown);
            Chapter(right, "HOUSEHOLD JOURNAL");
            PageLine(right, "Title", HotoText.Paused, 32, 48, 34, JournalInk);
            pauseEvent = PageLine(right, "Description", "", 82, 34, 18, JournalMuted);
            pauseEvent.enableAutoSizing = true;
            pauseEvent.fontSizeMin = 14;
            pauseEvent.fontSizeMax = 18;
            PageButton(right, "ResumeButton", HotoText.Resume, 135, game.ResumeGame, true);
            PageButton(right, "SaveAndMenuButton", HotoText.SaveAndMenu, 193, game.SaveAndMenu);
            pausedSettings = PageButton(right, "PausedSettingsButton", HotoText.Settings, 251, OpenSettings);
            PageButton(right, "PausedHowToPlayButton", HotoText.HowToPlay, 309, game.OpenHowToPlay);
            PageButton(right, "PausedQuitButton", HotoText.Quit, 367, game.QuitGame);
            pauseMessage = PageLine(right, "PauseFeedback", "", 415, 35, 14, Coral);
            pauseMessage.enableAutoSizing = true; pauseMessage.fontSizeMin = 11; pauseMessage.fontSizeMax = 14;
        }
    }
}
