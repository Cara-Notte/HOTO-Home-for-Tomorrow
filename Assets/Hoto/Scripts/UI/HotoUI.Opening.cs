using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        // The inner gold line takes up 18 units on each edge. Reserve clear paper beyond it.
        const float PanelInset = 30;
        const float TutorialHeight = 124;
        RectTransform opening, mount, storyBand, tutorialCard, guidance, marker, pagePointer, sprig;
        HotoPopup tutorialPopup;
        Image illustration, markerImage, lessonIcon;
        UnityEngine.UI.Button storyTap, tutorialStart, tutorialSkip, finishPractice, pauseShortcut;
        TextMeshProUGUI caption, tutorialTitle, tutorialBody, stepTitle, instruction;
        Sprite storyFrame;

        // Fade the very edge into the same ink colour as the letterbox on unusual aspect ratios.
        void BuildStoryVignette(Color ink)
        {
            const int side = 128;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
                { name = "PageVignette", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float d = Mathf.Min(Mathf.Min(x, side - 1 - x), Mathf.Min(y, side - 1 - y));
                    ink.a = Mathf.SmoothStep(1, 0, d / 60);
                    texture.SetPixel(x, y, ink);
                }
            texture.Apply(false, true);
            var rim = Box("PageVignette", mount, Color.white).GetComponent<Image>();
            rim.sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, side, side), Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect, Vector4.one * 60);
            rim.type = Image.Type.Sliced;
            Stretch(rim.rectTransform);
        }

        RectTransform StoryPanel(string name, RectTransform parent, bool blocksInput)
        {
            var card = Box(name, parent, Color.white, blocksInput);
            var image = card.GetComponent<Image>();
            image.sprite = storyFrame;
            image.type = Image.Type.Sliced;
            return card;
        }

        void BuildOpening()
        {
            var paper = ProceduralArt.Art("story_frame").texture;
            storyFrame = Sprite.Create(paper, new UnityEngine.Rect(0, 0, paper.width, paper.height),
                Vector2.one * .5f, 50, 0, SpriteMeshType.FullRect, Vector4.one * 18);
            opening = Screen("OpeningStory", 1);
            opening.GetComponent<Image>().color = new Color32(38, 25, 34, 255);
            storyTap = opening.gameObject.AddComponent<UnityEngine.UI.Button>();
            storyTap.targetGraphic = opening.GetComponent<Image>();
            storyTap.transition = Selectable.Transition.None;
            storyTap.onClick.AddListener(game.NextPage);
            pauseShortcut = shortcuts.Find("PauseButton").GetComponent<UnityEngine.UI.Button>();
            mount = Rect("PhotoMount", opening);
            illustration = Box("Illustration", mount, Color.white).GetComponent<Image>();
            Stretch(illustration.rectTransform);
            BuildStoryVignette(opening.GetComponent<Image>().color);
            storyBand = StoryPanel("NarrationFrame", opening, false);
            sprig = Icon("Wildflowers", storyBand, "story_sprig", 22, 27, 60, 66).rectTransform;
            var writing = new Color32(78, 43, 37, 255);
            caption = Label("Narration", storyBand, "", 25, writing, TextAlignmentOptions.MidlineLeft, 0, 0, 1, 1);
            if (bookTitleFont != null) caption.font = bookTitleFont;
            caption.enableAutoSizing = true; caption.fontSizeMin = 15; caption.fontSizeMax = 25;
            var hint = Rect("ContinueHint", storyBand);
            var right = new Vector2(1, .5f);
            SetRect(hint, right, right, right, new Vector2(-18, 1), new Vector2(100, 70));
            pagePointer = Icon("BouncingPointer", hint, "story_pointer", 27, 2, 46, 40).rectTransform;
            Label("TapHint", hint, Hint("Tap / Click"), 16, writing, TextAlignmentOptions.Midline, 0, 44, 100, 23);

            var tutorialDialog = Screen("TutorialDialog", .65f);
            tutorialCard = CenterCard(tutorialDialog, "PracticeCard", 446, 246);
            var surface = tutorialCard.GetComponent<Image>();
            surface.sprite = popupSurface;
            surface.color = Color.white;
            tutorialTitle = Label("PracticeTitle", tutorialCard, "", 26, Pale, TextAlignmentOptions.Midline, 0, 0, 446, 80);
            tutorialBody = Label("PracticeDetails", tutorialCard, "", 21, Ink, TextAlignmentOptions.Midline, 16, 84, 414, 74);
            var buttonSize = new Vector2(174, 48);
            tutorialSkip = Button("SkipTutorialButton", tutorialCard, "Skip", new Vector2(-96, -166), buttonSize, game.BeginDayOne);
            tutorialStart = Button("StartTutorialButton", tutorialCard, "Proceed", new Vector2(96, -166), buttonSize, game.StartTutorial, true);
            finishPractice = Button("BeginDayButton", tutorialCard, "Start Day 1", new Vector2(0, -166), buttonSize, game.BeginDayOne, true);
            tutorialPopup = HotoPopup.Bind(tutorialCard);

            guidance = StoryPanel("PracticeGuide", root, true);
            lessonIcon = Icon("LessonIcon", guidance, "icon_food", 25, 36, 48, 48);
            stepTitle = Label("PracticeStep", guidance, "", 20, new Color32(50, 92, 61, 255), TextAlignmentOptions.MidlineLeft, 82, 26, 1, 26);
            if (bookTitleFont != null) stepTitle.font = bookTitleFont;
            stepTitle.enableAutoSizing = true; stepTitle.fontSizeMin = 14; stepTitle.fontSizeMax = 20;
            instruction = Label("Instruction", guidance, "", 18, writing, TextAlignmentOptions.MidlineLeft, 82, 50, 1, 44);
            instruction.enableAutoSizing = true; instruction.fontSizeMin = 13; instruction.fontSizeMax = 18;
            Button("LeaveTutorialButton", guidance, "Skip", new Vector2(-24, -40), new Vector2(80, 40), game.BeginDayOne, false, Vector2.one);
            markerImage = Icon("PracticeMarker", root, "story_pointer", 0, 0, 62, 54);
            marker = markerImage.rectTransform;
            SetRect(marker, Vector2.zero, Vector2.zero, Vector2.one * .5f, Vector2.zero, new Vector2(62,54));
        }

        void LayoutOpening()
        {
            Vector2 area = ScreenArea;
            float scale = ScreenUIScale;
            HotoPopup.Fit(tutorialCard, scale * Mathf.Min(1, (area.x - 28) / 446, (area.y - 28) / 246));
            bool compact = area.x < 620;
            float bandHeight = compact ? 152 : 124;
            float width = Mathf.Min(1080, area.x - 24);
            var bottom = new Vector2(.5f, 0);
            float y = 18;
            if (illustration.sprite != null)
            {
                // Float the caption over the lower margin, keeping faces and the contract clear.
                float aspect = illustration.sprite.rect.width / illustration.sprite.rect.height;
                float height = Mathf.Min(area.x / aspect, (area.y - bandHeight - y) / .85f);
                float overlap = .10f * height;
                float baseY = Mathf.Max(bandHeight + y - overlap, (area.y - height + bandHeight - overlap) * .5f);
                y = baseY + overlap - bandHeight;
                SetRect(mount, bottom, bottom, bottom, Vector2.up * (baseY * scale), new Vector2(height * aspect, height) * scale);
            }
            SetRect(storyBand, bottom, bottom, bottom, Vector2.up * (y * scale), new Vector2(width, bandHeight));
            storyBand.localScale = Vector3.one * scale;
            sprig.gameObject.SetActive(!compact);
            // Four extra units below the text account for the frame's drop shadow.
            Stretch(caption.rectTransform, compact ? 28 : 94, PanelInset + 4, 118, PanelInset);
            var top = new Vector2(.5f, 1);
            SetRect(guidance, top, top, top, Vector2.down * (10 * scale), new Vector2(Mathf.Min(670, area.x - 24), TutorialHeight));
            guidance.localScale = Vector3.one * scale;
            lessonIcon.gameObject.SetActive(!compact);
            StretchX(stepTitle.rectTransform, compact ? 22 : 82, 110);
            StretchX(instruction.rectTransform, compact ? 22 : 82, 110);
            marker.localScale = Vector3.one * scale;
        }

        void RefreshOpening()
        {
            bool story = game.EndingPage || game.Mode is GameMode.Opening or GameMode.TutorialChoice;
            bool offer = game.Mode == GameMode.TutorialChoice;
            bool complete = game.Mode == GameMode.TutorialComplete;
            opening.gameObject.SetActive(story);
            storyTap.interactable = story && !offer;
            storyBand.gameObject.SetActive(!offer);
            if (story)
            {
                var art = ProceduralArt.Art(game.EndingPage ? game.EndingArt : "Opening/" + game.StoryPage.Art);
                if (illustration.sprite != art)
                {
                    illustration.sprite = art;
                    HotoTween.Play(illustration, .32f, iTween.EaseType.easeOutQuad,
                        t => illustration.color = new Color(1, 1, 1, t));
                }
                caption.text = game.EndingPage ? game.EndingLine : game.StoryPage.Caption;
            }
            else illustration.sprite = null;
            tutorialPopup.Show(offer || complete, gentle: true);
            tutorialStart.gameObject.SetActive(offer);
            tutorialSkip.gameObject.SetActive(offer);
            finishPractice.gameObject.SetActive(complete);
            if (offer || complete)
            {
                tutorialTitle.text = offer ? "Tutorial" : "Ready for Day 1";
                tutorialBody.fontSize = offer ? 21 : 18;
                tutorialBody.text = offer ? "Learn the basics before you get started!" :
                    "To win, cure Mom, repair the house twice and clear every debt. Repay any bank loans at the teller.";
            }

            bool practice = game.InTutorial && !complete;
            guidance.gameObject.SetActive(practice && game.Mode != GameMode.Action);
            marker.gameObject.SetActive(false);
            shortcuts.gameObject.SetActive(!practice || game.Lesson == TutorialStep.Bag);
            pauseShortcut.gameObject.SetActive(!practice);
            todoCard.gameObject.SetActive(!practice);
            if (practice) RefreshInstruction();
            if (practice || game.WorldRunning) LayoutHud();
        }

        UnityEngine.UI.Button PracticeFocus() => game.ActivePanel switch
        {
            "Mom" => rows[game.Lesson == TutorialStep.Feed ? 0 : 1].Button,
            "Merchant" => npcSelection < 0 ? npcButtons[0] : rows[1].Button,
            "Clinic" => npcSelection < 0 ? npcButtons[0] : rows[0].Button,
            "House" when game.Lesson == TutorialStep.Repair => rows[0].Button,
            "House" or "LoanShark" => payoff,
            _ => null
        };

        void RefreshInstruction()
        {
            bool near = game.World.NearestKind == game.TutorialTarget;
            bool inside = game.ActivePanel == game.TutorialTarget && game.ActivePanel != "";
            var state = game.State;
            (string title, string icon, string text) tip = game.Lesson switch
            {
                TutorialStep.Feed => ("Breakfast for Mom", "icon_food", inside ? "Choose Feed Mom to give her a meal." :
                    near ? "Press E or tap Care for Mom." : "Walk left to Mom's bed. Use WASD, the arrow keys or tap the floor."),
                TutorialStep.Medicine => ("Daily care", "icon_medicine", inside ?
                    "Choose Medicate Mom. Keep her fed and medicated until you can afford a cure." : "Return to Mom and open Care for Mom."),
                TutorialStep.Door => ("Into the village", "icon_home", near ? "Press E or tap Go outside." :
                    "Walk down to the mat by the front door."),
                TutorialStep.Wood => ("Gather wood", "icon_axe", near ? "Press E or tap Chop wood. Rest in your bed to recover energy." :
                    "Follow the arrow left to the big tree in the woods."),
                TutorialStep.Bag => ("Check your supplies", "icon_bag", game.ActivePanel == "Inventory" ?
                    $"You gathered {state.wood} wood. Use it to cook fish or sell it. Close the bag to continue." :
                    "Open your bag with I, Tab or the bag button."),
                TutorialStep.Market => ("Earn coins", "icon_coin", inside ? (npcSelection < 0 ?
                    "Choose Wood to trade with the merchant." : "Choose Sell. Save your earnings for Mom's treatment and home repairs.") :
                    near ? "Press E or tap the market prompt." : "Walk right past the cottage to the market."),
                TutorialStep.Clinic => ("Cure Mom", "icon_health", inside ? (npcSelection < 0 ?
                    "Choose Treat Mom. The cure ends her need for daily care." :
                    $"Confirm treatment for {game.Config.cureCost:N0} coins.") :
                    near ? $"Press E or tap the clinic prompt. It normally opens at {GameSimulation.ClockLabel(GameSimulation.HoursFor("Clinic").Opens)}." :
                    "Take these practice coins to the clinic, just right of the market."),
                TutorialStep.Collector => ("Clear the loan shark's debt", "icon_coin", inside ?
                    "Choose Pay off. The loan shark adds interest each day until you clear the debt." :
                    near ? "Press E or tap Talk to Loan Shark." : "Walk left past home to the loan shark by the fence."),
                TutorialStep.Home => ("Head home", "icon_home", near ? "Press E or tap the door prompt to go inside." :
                    "Follow the arrow back to the cottage. Two repairs will make it safe for Mom."),
                TutorialStep.Repair => ("Repair your home", "icon_hammer", inside ?
                    (state.houseLevel == 0 ? $"Choose Repair to spend {game.Sim.UpgradeCost:N0} coins on the first upgrade." :
                    $"Choose Repair again for {game.Sim.UpgradeCost:N0} coins to finish the house.") :
                    near ? "Press E or tap the house prompt." : "Walk to the house plan on the right of the stove."),
                _ => ("Pay the mortgage", "icon_home", inside ?
                    "Choose Pay off to own your home. You can also pay in smaller amounts." : "Open the house plan again to pay the mortgage.")
            };
            stepTitle.text = tip.title;
            lessonIcon.sprite = ProceduralArt.Art(tip.icon);
            instruction.text = Hint(tip.text);
        }

        void UpdateTutorialMarker()
        {
            float bounce = HotoTween.Reduced ? 0 : 5 * Mathf.Sin(Time.unscaledTime * 4);
            if (game.Mode == GameMode.Opening || game.EndingPage) pagePointer.anchoredPosition = new Vector2(27, -3 + bounce);
            if (!game.InTutorial || !game.WorldRunning || game.Lesson == TutorialStep.Bag) return;
            var target = game.World.FindTarget(game.TutorialTarget);
            if (target == null) return;
            var camera = game.World.WorldCamera;
            var point = camera.WorldToViewportPoint(target.WorldAnchor);
            var player = camera.WorldToViewportPoint(game.World.PlayerTransform.position);
            var size = ScreenArea;
            float x = Mathf.Clamp(point.x * size.x, 38, size.x - 38);
            bool nearby = Mathf.Abs(x - player.x * size.x) < 72;
            float lift = game.Lesson switch
            {
                TutorialStep.Repair or TutorialStep.Mortgage => 198,
                TutorialStep.Feed or TutorialStep.Medicine => 224,
                TutorialStep.Door => 84,
                _ => 144
            };
            float y = Mathf.Max(point.y * size.y + lift, nearby ? player.y * size.y + 164 : 0);
            y = Mathf.Clamp(y, 104, size.y - TutorialHeight - 48);
            markerImage.color = new Color(1, 1, 1, nearby ? .48f : .78f);
            marker.anchoredPosition = new Vector2(x, y + bounce) * ScreenUIScale;
            marker.localEulerAngles = new Vector3(0, 0, point.x < .03f ? -90 : point.x > .97f ? 90 : 0);
            marker.gameObject.SetActive(true);
        }
    }
}
