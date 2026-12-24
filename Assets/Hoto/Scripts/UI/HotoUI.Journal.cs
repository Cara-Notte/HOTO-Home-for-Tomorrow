using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        static readonly Color JournalInk = new Color32(56, 60, 38, 255);
        static readonly Color JournalMuted = new Color32(102, 87, 53, 255);
        static readonly Color JournalRule = new Color32(190, 166, 117, 255);
        static readonly Color JournalLight = new Color32(255, 241, 199, 255);

        const float CoverWidth = 352, CoverHeight = 502, DiaryHeight = 532;
        const float PageStackLeft = -24, PageStackWidth = 384;
        const float ClosedBookCenter = PageStackLeft + PageStackWidth / 2;
        const float DiaryOpenAngle = 178, CoverContactProgress = .16f;
        const float StrapHingeX = 355, StrapHingeY = 302;
        const float DiaryOpeningSeconds = 1.14f, DiaryClosingSeconds = 1.02f;
        const float JournalMargin = 34, JournalRowWidth = CoverWidth - 2 * JournalMargin;

        RectTransform titleComposition, titleForest, titleShade, titleJournal;
        RectTransform diaryStrap, diaryClasp, diaryGroundShadow, diaryPaperShadow;
        UnityEngine.UI.Image diaryGlint;
        HotoDiaryLeaf diaryCover, diaryOpenLabel;
        readonly HotoDiaryLeaf[] diaryLeaves = new HotoDiaryLeaf[3];
        CanvasGroup titleActions;
        HotoButton continueButton, journalNew, journalHelp, journalQuit, journalSettings;
        UnityEngine.UI.Button diaryCloseButton;
        UnityEngine.UI.Button[] journalActions;
        HotoDiaryCoverInput diaryCoverInput;
        HotoDiarySounds diarySounds;

        enum DiaryPhase { Closed, Opening, Open, Closing }
        DiaryPhase diaryPhase;
        int lastCloseFrame = -1;
        Texture2D diaryArt;
        Sprite diaryFront, diaryLining, journalEdge, journalPage;
        bool compactDiary, focusAfterOpening, reduceTitleMotion;
        GameObject lastJournalFocus;

        internal System.Func<bool> DiaryPrefersReducedMotion { get; set; } = SystemReducesMotion;
        internal float DiaryOpeningProgress { get; private set; }
        internal bool IsDiaryOpen => diaryPhase == DiaryPhase.Open;

        void BuildMainMenu()
        {
            mainMenu = Screen("MainMenu", 1);
#if UNITY_WEBGL && !UNITY_EDITOR
            diaryArt = HotoWebArt.Texture("Coastal/title_diary");
#else
            diaryArt = Resources.Load<Texture2D>("Coastal/title_diary");
#endif
            reduceTitleMotion = DiaryPrefersReducedMotion();
            titleBackdrop = BuildTitleScene("IllustratedBackdrop", mainMenu);
            titleShade = Box("IllustrationShade", mainMenu, new Color(.13f, .19f, .12f, .08f));
            Stretch(titleShade);
            titleForest = DiaryPicture("ForestGreenBackdrop", mainMenu, DiarySprite("Forest", 328, 270, 128, 192));
            Stretch(titleForest);
            titleComposition = Rect("MainMenuComposition", mainMenu);
            diarySounds = new HotoDiarySounds(Rect("DiarySounds", mainMenu).gameObject, game.Sounds, DiaryClosingSeconds, CoverContactProgress);

            journalEdge = CreateJournalEdge();
            diaryFront = DiarySprite("FrontCloth", 0, 0, 176, 251);
            diaryLining = DiarySprite("InsideCloth", 178, 0, 176, 251);
            var groundShadow = DiarySprite("SoftShadow", 460, 270, 72, 72, Vector4.one * 25);
            diaryGroundShadow = DiaryPicture("GroundShadow", titleComposition, groundShadow);
            var shadowImage = diaryGroundShadow.GetComponent<UnityEngine.UI.Image>();
            shadowImage.type = UnityEngine.UI.Image.Type.Sliced;
            shadowImage.color = new Color(1, 1, 1, .88f);
            TopRect(DiaryPicture("PageStack", titleComposition, DiarySprite("PageStack", 356, 0, 192, 266)),
                PageStackLeft, 0, PageStackWidth, DiaryHeight);

            titleJournal = Rect("MainMenuCard", titleComposition);
            TopRect(titleJournal, 0, 0, CoverWidth, CoverHeight);
            journalPage = DiarySprite("RightPage", 550, 0, 176, 249);
            TopRect(DiaryPicture("RightPage", titleJournal, journalPage), 0, 4, CoverWidth, 498);
            BuildDiaryActions();

            diaryPaperShadow = DiaryPicture("TurningCoverShadow", titleJournal, DiarySprite("PaperShadow", 460, 346, 72, 4));
            diaryCover = DiaryLeaf("FrontCover", diaryFront, 0, CoverHeight);
            diaryOpenLabel = DiaryLeaf("OpenJournalLabel", DiarySprite("OpenJournal", 242, 294, 84, 14), 0, CoverHeight);
            diaryOpenLabel.ArtworkRegion = new Rect(92 / CoverWidth, 425 / CoverHeight, 168 / CoverWidth, 28 / CoverHeight);

            var facingPaper = DiarySprite("FacingPaper", 0, 270, 172, 249);
            for (int i = 0; i < diaryLeaves.Length; i++)
            {
                diaryLeaves[i] = DiaryLeaf("FacingLeaf" + i, facingPaper, 7 + i, 501 - 3 * i);
                diaryLeaves[i].color = i == 2 ? Color.white : i == 1 ? new Color(.92f, .88f, .77f) : new Color(.81f, .72f, .57f);
            }

            diaryStrap = DiaryPicture("WraparoundStrap", titleComposition, DiarySprite("ClothStrap", 202, 270, 72, 20));
            SetRect(diaryStrap, Vector2.up, Vector2.up, new Vector2(1, .5f), new Vector2(StrapHingeX, -StrapHingeY), new Vector2(144, 40));
            diaryClasp = DiaryPicture("BrassCloverClasp", diaryStrap, DiarySprite("CloverClasp", 202, 292, 36, 38));
            var claspImage = diaryClasp.GetComponent<UnityEngine.UI.Image>();
            diaryCloseButton = diaryClasp.gameObject.AddComponent<UnityEngine.UI.Button>();
            diaryCloseButton.targetGraphic = claspImage;
            diaryCloseButton.colors = new UnityEngine.UI.ColorBlock
            {
                normalColor = Color.white, disabledColor = Color.white, colorMultiplier = 1, fadeDuration = .09f,
                highlightedColor = new Color(1, .98f, .78f), selectedColor = new Color(1, .97f, .73f),
                pressedColor = new Color(.85f, .73f, .50f)
            };
            var claspOutline = diaryClasp.gameObject.AddComponent<UnityEngine.UI.Outline>();
            claspOutline.effectDistance = new Vector2(2, -2);
            claspOutline.effectColor = JournalLight;
            claspOutline.enabled = false;
            diaryCloseButton.onClick.AddListener(CloseDiary);
            diaryGlint = DiaryPicture("ClaspGlint", diaryClasp, CreateTitlePixelSprite(new[]
            {
                "   #   ",
                "   #   ",
                "   #   ",
                "#######",
                "   #   ",
                "   #   ",
                "   #   "
            })).GetComponent<UnityEngine.UI.Image>();
            TopRect(diaryGlint.rectTransform, 11, 11, 11, 11);

            diaryCoverInput = diaryCover.gameObject.AddComponent<HotoDiaryCoverInput>();
            diaryCoverInput.Open = () => RequestOpenDiary(false);
            ResetDiary();
        }

        void BuildDiaryActions()
        {
            var print = Rect("PrintedMenu", titleJournal);
            Stretch(print);
            titleActions = print.gameObject.AddComponent<CanvasGroup>();
            var heading = DiaryPicture("GameTitle", print, DiarySprite("HotoWordmark", 202, 337, 74, 17));
            TopRect(heading, JournalMargin - 3, 36, 148, 34);
            var subtitle = Label("Subtitle", print, HotoText.Subtitle, 14, JournalMuted, TextAlignmentOptions.MidlineLeft,
                JournalMargin, 80, JournalRowWidth, 25);
            subtitle.fontStyle = FontStyles.Bold;
            subtitle.characterSpacing = 1.25f;
            journalSettings = JournalButton("TitleSettingsButton", print, "", OpenSettings);
            TopRect(journalSettings.Rect, CoverWidth - JournalMargin - 42, 32, 42, 42);
            AddSettingsGear(journalSettings.Rect, 24);
            TopRect(Box("TitleRule", print, JournalRule), JournalMargin, 118, JournalRowWidth, 1);
            TopRect(Box("FooterRule", print, JournalRule), JournalMargin, 403, JournalRowWidth, 1);

            continueButton = JournalButton("ContinueButton", print, HotoText.Continue, () => game.ContinueGame());
            menuSaveHint = Label("SaveHint", print, "", 17, JournalMuted, TextAlignmentOptions.MidlineLeft,
                JournalMargin + 14, 209, JournalRowWidth - 14, 28);
            journalNew = JournalButton("NewGameButton", print, HotoText.NewGame, () => game.NewGame());
            journalHelp = JournalButton("HowToPlayButton", print, HotoText.HowToPlay, () => game.OpenHowToPlay());
            journalQuit = JournalButton("QuitButton", print, HotoText.Quit, () => game.QuitGame());

            var arrow = CreateTitlePixelSprite(new[]
            {
                "   ##   ",
                "    ##  ",
                "     ## ",
                "########",
                "     ## ",
                "    ##  ",
                "   ##   "
            });
            AddJournalArrow(continueButton, arrow);
            AddJournalArrow(journalNew, arrow);
            var book = Icon("GuideBook", journalHelp.Rect, "icon_help", 0, 0, 25, 25);
            Vector2 left = new Vector2(0, .5f);
            SetRect(book.rectTransform, left, left, Vector2.one * .5f, new Vector2(26, 0), new Vector2(25, 25));
            Stretch(journalHelp.transform.Find("Label").GetComponent<RectTransform>(), 48, 0, 12, 0);
            journalQuit.GetComponentInChildren<TextMeshProUGUI>().fontSize = 19;
        }

        void AddJournalArrow(HotoButton button, Sprite sprite)
        {
            var arrow = DiaryPicture("ForwardArrow", button.Rect, sprite);
            arrow.GetComponent<UnityEngine.UI.Image>().color = JournalLight;
            Vector2 right = new Vector2(1, .5f);
            SetRect(arrow, right, right, Vector2.one * .5f, new Vector2(-25, 0), new Vector2(16, 14));
        }

        HotoButton JournalButton(string name, RectTransform parent, string caption, System.Action activate)
        {
            var rect = DiaryPicture(name, parent, journalEdge);
            var image = rect.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = true;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<HotoButton>();
            button.AnimateArtwork = titleActions == null || parent != titleActions.transform;
            button.targetGraphic = image;
            button.onClick.AddListener(() => activate());

            var label = Label("Label", rect, caption, 22, JournalInk, TextAlignmentOptions.MidlineLeft, 0, 0, 0, 0);
            label.fontStyle = FontStyles.Bold;
            Stretch(label.rectTransform, 15, 0, 12, 0);
            var outline = rect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectDistance = new Vector2(2, -2);
            outline.useGraphicAlpha = false;
            outline.enabled = false;
            return button;
        }

        void RefreshTitleActions()
        {
            bool saved = game.HasContinue;
            continueButton.interactable = saved;
            continueButton.gameObject.SetActive(saved);
            menuSaveHint.gameObject.SetActive(saved);
            menuSaveHint.text = saved ? game.ContinueDetail : "";
            journalActions = saved
                ? new UnityEngine.UI.Button[] { continueButton, journalNew, journalHelp, journalQuit, journalSettings, diaryCloseButton }
                : new UnityEngine.UI.Button[] { journalNew, journalHelp, journalQuit, journalSettings, diaryCloseButton };

            StyleJournalButton(continueButton, true);
            StyleJournalButton(journalNew, !saved);
            StyleJournalButton(journalHelp, false, true);
            StyleJournalButton(journalQuit, false, true);
            StyleJournalButton(journalSettings, false);
            for (int i = 0; i < journalActions.Length; i++)
            {
                journalActions[i].navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnUp = journalActions[(i + journalActions.Length - 1) % journalActions.Length],
                    selectOnDown = journalActions[(i + 1) % journalActions.Length]
                };
            }
        }

        void LayoutDiaryActions(bool shortWindow)
        {
            bool saved = game.HasContinue;
            int target = shortWindow ? 64 : 57;
            TopRect(continueButton.Rect, JournalMargin, 146, JournalRowWidth, Mathf.Max(61, target));
            TopRect(menuSaveHint.rectTransform, JournalMargin + 14, shortWindow ? 213 : 209, JournalRowWidth - 14, 28);
            TopRect(journalNew.Rect, JournalMargin, saved ? 243 : 154, JournalRowWidth, Mathf.Max(saved ? 57 : 61, target));
            TopRect(journalHelp.Rect, JournalMargin, saved ? 315 : 239, JournalRowWidth, Mathf.Max(59, target));
            TopRect(journalQuit.Rect, JournalMargin, 419, JournalRowWidth, target);
        }

        void StyleJournalButton(HotoButton button, bool primary, bool quiet = false)
        {
            var image = (UnityEngine.UI.Image)button.targetGraphic;
            image.sprite = quiet ? whiteSprite : journalEdge;
            image.type = quiet ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
            button.GetComponentInChildren<TextMeshProUGUI>().color = primary ? JournalLight : JournalInk;
            var arrow = button.transform.Find("ForwardArrow");
            if (arrow != null) arrow.gameObject.SetActive(primary);

            Color normal = primary ? new Color32(65, 82, 50, 255) : quiet ? new Color32(0, 0, 0, 0) : new Color32(237, 216, 168, 255);
            button.colors = new UnityEngine.UI.ColorBlock
            {
                colorMultiplier = 1,
                fadeDuration = .07f,
                normalColor = normal,
                highlightedColor = primary ? new Color32(86, 101, 60, 255) : new Color32(233, 211, 162, 255),
                selectedColor = primary ? new Color32(72, 84, 46, 255) : new Color32(226, 197, 138, 255),
                pressedColor = primary ? new Color32(46, 59, 35, 255) : new Color32(201, 171, 119, 255),
                // The ink and the page stay visible while the cover still blocks interaction.
                disabledColor = normal
            };
            button.GetComponent<UnityEngine.UI.Outline>().effectColor =
                primary ? new Color32(161, 115, 53, 255) : new Color32(128, 94, 48, 255);
        }

        void OnDestroy()
        {
            diarySounds?.Dispose();
            if (game == null || game.Language == null) return;
            if (font != null) font.fallbackFontAssetTable?.Remove(game.Language.Glyphs);
            if (bookTitleFont != null) bookTitleFont.fallbackFontAssetTable?.Remove(game.Language.Glyphs);
        }

        internal void ResetDiary()
        {
            diarySounds.Stop();
            diaryPhase = DiaryPhase.Closed;
            focusAfterOpening = false;
            lastCloseFrame = -1;
            DiaryOpeningProgress = 0;
            SetDiaryControls(false);
            diaryCover.raycastTarget = true;
            ApplyDiaryPose();
        }

        void SetDiaryControls(bool enabled)
        {
            titleActions.interactable = enabled;
            titleActions.blocksRaycasts = enabled;
            diaryCloseButton.interactable = enabled;
            diaryCloseButton.targetGraphic.raycastTarget = enabled;
            if (enabled || journalActions == null) return;

            foreach (var action in journalActions)
                action.GetComponent<UnityEngine.UI.Outline>().enabled = false;
            lastJournalFocus = null;
        }

        void RequestOpenDiary(bool fromKeyboard)
        {
            reduceTitleMotion = DiaryPrefersReducedMotion();
            OpenDiary(fromKeyboard, reduceTitleMotion);
        }

        internal void OpenDiary(bool fromKeyboard, bool reducedMotion)
        {
            if (!mainMenu.gameObject.activeSelf || diaryPhase == DiaryPhase.Open || diaryPhase == DiaryPhase.Closing) return;
            focusAfterOpening |= fromKeyboard;
            if (diaryPhase == DiaryPhase.Closed)
            {
                diaryPhase = DiaryPhase.Opening;
                diaryCover.raycastTarget = false;
                diarySounds.Play(opening: true, reducedMotion: reducedMotion);
            }
            if (reducedMotion) AdvanceDiary(0, finish: true);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // The back button closes an open or moving journal first. False means it was closed.
        internal bool BackFromDiary()
        {
            if (diaryPhase == DiaryPhase.Closed) return false;
            CloseDiary();
            return true;
        }
#endif
        void CloseDiary()
        {
            if (!IsDiaryOpen) return;
            reduceTitleMotion = DiaryPrefersReducedMotion();
            diaryPhase = DiaryPhase.Closing;
            lastCloseFrame = Time.frameCount;
            SetDiaryControls(false);
            EventSystem.current?.SetSelectedGameObject(null);
            diarySounds.Play(opening: false, reducedMotion: reduceTitleMotion);
            if (reduceTitleMotion) AdvanceDiary(0, finish: true);
        }

        void AdvanceDiary(float delta, bool finish)
        {
            bool opening = diaryPhase == DiaryPhase.Opening;
            float target = opening ? 1 : 0;
            float duration = opening ? DiaryOpeningSeconds : DiaryClosingSeconds;
            DiaryOpeningProgress = finish ? target : Mathf.MoveTowards(DiaryOpeningProgress, target, delta / duration);
            ApplyDiaryPose();
            if (DiaryOpeningProgress != target) return;

            diaryPhase = opening ? DiaryPhase.Open : DiaryPhase.Closed;
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.HotoStage(opening?"diaryOpen":"diaryClosed");
#endif
            if (opening)
            {
                SetDiaryControls(true);
                if (focusAfterOpening && journalActions != null && EventSystem.current != null)
                    journalActions[0].Select();
                focusAfterOpening = false;
            }
            else
            {
                // A stationary pointer over the reappearing cover must leave before hover opens it again.
                diaryCoverInput.SuppressHoverUnderPointer();
                diaryCover.raycastTarget = true;
            }
        }

        void LateUpdate()
        {
            if (!initialized || !mainMenu.gameObject.activeSelf || SettingsOpen) return;
            var keyboard = Keyboard.current;
            if (!IsDiaryOpen)
            {
                if (diaryPhase != DiaryPhase.Closing && Time.frameCount != lastCloseFrame &&
                    keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                    RequestOpenDiary(true);
                if (diaryPhase == DiaryPhase.Opening || diaryPhase == DiaryPhase.Closing)
                    AdvanceDiary(Time.unscaledDeltaTime, finish: reduceTitleMotion);
                else if (diaryPhase == DiaryPhase.Closed) PaintDiaryGlint();
                return;
            }

            if (journalActions == null || EventSystem.current == null) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            int focus = System.Array.FindIndex(journalActions, button => button.gameObject == selected);
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                bool backwards = keyboard.shiftKey.isPressed;
                focus = focus < 0 ? (backwards ? journalActions.Length - 1 : 0)
                    : (focus + (backwards ? -1 : 1) + journalActions.Length) % journalActions.Length;
                journalActions[focus].Select();
            }
            else if (focus < 0 && keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame))
            {
                focus = 0;
                journalActions[focus].Select();
            }
            var current = EventSystem.current.currentSelectedGameObject;
            if (current != lastJournalFocus)
                foreach (var button in journalActions)
                    button.GetComponent<UnityEngine.UI.Outline>().enabled = current == button.gameObject;
            lastJournalFocus = current;
        }

        void LayoutTitleScreen()
        {
            Vector2 area = ScreenArea;
            compactDiary = area.x / area.y < 1.48f || area.x < 790 || area.y < 505;
            titleBackdrop.Root.gameObject.SetActive(!compactDiary);
            titleShade.gameObject.SetActive(!compactDiary);
            titleForest.gameObject.SetActive(compactDiary);

            // Keep the shut book centered on compact screens and let the open cover extend past the viewport.
            const float foreEdge = 400;
            const float inset = 17;
            float ui = ScreenUIScale;
            float pixelScale = ui * root.GetComponent<Canvas>().scaleFactor;
            float usableWidth = compactDiary ? area.x - 2 * inset : area.x * .56f - 2 * inset;
            float usableHeight = area.y - (compactDiary ? 32 : 88);
            float widthScale = usableWidth / (foreEdge + CoverWidth);
            if (compactDiary)
            {
                float fullSpreadScale = usableWidth / (2 * (CoverWidth + ClosedBookCenter));
                float controlsScale = usableWidth / (2 * (foreEdge - ClosedBookCenter));
                widthScale = Mathf.Min(Mathf.Max(fullSpreadScale, .71f * PixelDensity / pixelScale), controlsScale);
            }
            float scale = Mathf.Max(.01f, Mathf.Min(compactDiary ? 1.16f : 1.08f,
                Mathf.Min(widthScale, usableHeight / DiaryHeight)));

            float hingeX = compactDiary ? area.x / 2 - ClosedBookCenter * scale
                : area.x * .038f + CoverWidth * scale;
            float top = (area.y - DiaryHeight * scale) / 2;
            TopRect(titleComposition, hingeX * ui, top * ui, CoverWidth, DiaryHeight);
            titleComposition.localScale = Vector3.one * (ui * scale);
            LayoutDiaryActions(pixelScale * scale < .79f * PixelDensity);

            if (!compactDiary)
            {
                // Preserve the character's feet when very wide windows crop the background vertically.
                float overhang = Mathf.Max(0, area.x / (TitleSize.x / TitleSize.y) - area.y);
                titleBackdrop.Root.anchoredPosition = new Vector2(0, overhang * .32f * ui);
            }
            ApplyDiaryPose();
        }

        void ApplyDiaryPose()
        {
            float progress = DiaryOpeningProgress;
            float sweep = Mathf.InverseLerp(CoverContactProgress, 1, progress);
            float angle = DiaryOpenAngle * Fade(0, 1, Mathf.Pow(sweep, .84f));
            float radians = angle * Mathf.Deg2Rad;
            float tilt = Mathf.Sin(radians) * (1 - Fade(.73f, 1, progress));
            float depth = .104f * tilt;
            float rise = 10 * tilt;
            float extent = CoverWidth * Mathf.Cos(radians) / (1 - depth);
            diaryCover.sprite = angle <= 90 ? diaryFront : diaryLining;
            diaryCover.SetPose(extent, depth, rise);
            diaryOpenLabel.gameObject.SetActive(compactDiary && angle < 90);
            if (diaryOpenLabel.gameObject.activeSelf) diaryOpenLabel.SetPose(extent, depth, rise);

            float spread = Mathf.Max(0, -extent);
            float flutter = Mathf.Sin(Mathf.PI * Fade(90, DiaryOpenAngle, angle));
            for (int i = 0; i < diaryLeaves.Length; i++)
            {
                float pageWidth = spread - Mathf.Lerp(2, 7 + i * 2, Fade(0, 70, spread));
                diaryLeaves[i].gameObject.SetActive(pageWidth > 1);
                if (pageWidth > 1)
                    diaryLeaves[i].SetPose(-pageWidth, depth * (.9f - i * .08f),
                        rise + flutter * (3 + i * 5), 6);
            }

            float shadowLine = Mathf.Clamp(extent - 10, 0, CoverWidth - 2);
            float shadowWidth = Mathf.Min(CoverWidth - shadowLine, 49 + tilt * 78 + flutter * 13);
            TopRect(diaryPaperShadow, shadowLine, 5, shadowWidth, 493);
            var shadow = diaryPaperShadow.GetComponent<UnityEngine.UI.Image>();
            shadow.color = new Color(1, 1, 1, Fade(.15f, .34f, progress) * (1 - Fade(.68f, 1, progress)));
            shadow.enabled = progress > 0 && progress < 1;

            float strapFall = Fade(.06f, .76f, progress);
            float settle = Mathf.Sin(Mathf.PI * Fade(.36f, 1, progress)) * 7;
            diaryStrap.localRotation = Quaternion.Euler(0, 0, strapFall * 92 + settle);
            float release = Mathf.Sin(Mathf.PI * Fade(0, .35f, progress));
            SetRect(diaryClasp, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.one * .5f,
                new Vector2(15 - release * 5, release * 5), new Vector2(72, 76));
            diaryClasp.localRotation = Quaternion.Euler(0, 0, -release * 14 + strapFall * 9);
            PaintDiaryGlint();

            TopRect(diaryGroundShadow, -spread - 38, 8, spread + CoverWidth + 77, DiaryHeight + 28);
        }

        void PaintDiaryGlint()
        {
            float pulse = reduceTitleMotion ? 0 : Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.unscaledTime * 2.5f)), 20);
            float brightness = (.43f + pulse * .50f) * (1 - .74f * Fade(0, .55f, DiaryOpeningProgress));
            diaryGlint.color = new Color(1, .95f, .72f, brightness);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) HotoTween.Reduced = reduceTitleMotion = DiaryPrefersReducedMotion();
        }

        static bool SystemReducesMotion()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            const uint getClientAreaAnimation = 0x1042;
            return ReadWindowsAnimationSetting(getClientAreaAnimation, 0, out int animationEnabled, 0) != 0 &&
                animationEnabled == 0;
#elif UNITY_WEBGL
            return SaverBridge.HotoReducedMotion() != 0;
#else
            return false;
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
        static extern int ReadWindowsAnimationSetting(uint action, uint parameter, out int value, uint flags);
#endif

        HotoDiaryLeaf DiaryLeaf(string name, Sprite sprite, float y, float height)
        {
            var rect = Rect(name, titleComposition);
            TopRect(rect, 0, y, CoverWidth, height);
            var leaf = rect.gameObject.AddComponent<HotoDiaryLeaf>();
            leaf.sprite = sprite;
            leaf.raycastTarget = false;
            return leaf;
        }

        RectTransform DiaryPicture(string name, RectTransform parent, Sprite sprite)
        {
            var rect = Box(name, parent, Color.white);
            rect.GetComponent<UnityEngine.UI.Image>().sprite = sprite;
            return rect;
        }

        Sprite DiarySprite(string name, int x, int y, int width, int height, Vector4 border = default)
        {
            var sprite = Sprite.Create(diaryArt, new Rect(x, diaryArt.height - y - height, width, height), Vector2.one * .5f,
                50, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            return sprite;
        }

        static Sprite CreateJournalEdge()
        {
            const int size = 12;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int fromSide = Mathf.Min(x, size - 1 - x);
                int fromEnd = Mathf.Min(y, size - 1 - y);
                if (fromSide + fromEnd < 1) continue;
                byte tone = fromSide == 0 || fromEnd == 0 ? (byte)172 : y == 1 ? (byte)225 : (byte)255;
                pixels[x + y * size] = new Color32(tone, tone, tone, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 50, 0,
                SpriteMeshType.FullRect, new Vector4(3, 3, 3, 3));
        }
    }
}
