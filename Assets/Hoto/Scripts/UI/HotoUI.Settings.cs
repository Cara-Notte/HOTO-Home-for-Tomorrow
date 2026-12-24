using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        const float SettingsWidth = 468, SettingsHeight = 442, SettingsInset = 28;
        const float SettingsInnerWidth = SettingsWidth - 2 * SettingsInset;
        static readonly Color SettingsOlive = new Color32(65, 82, 50, 255);
        static readonly Color SettingsWell = new Color32(235, 219, 177, 255);
        HotoButton languageButton;
        RectTransform languageMenu, languageBackdrop;
        readonly HotoButton[] languageOptions = new HotoButton[HotoLanguage.Names.Length];

        RectTransform settingsScreen, settingsCard;
        CanvasGroup settingsTitleBackground, settingsPauseBackground;
        UnityEngine.UI.Button pausedSettings, settingsBack, settingsReturnButton;
        UnityEngine.UI.Slider musicSlider, sfxSlider;
        float nextSfxPreview;
        Sprite settingsGear;
        bool volumeChanged;

        internal bool SettingsOpen => settingsMotion != null && settingsMotion.Open;

        void BuildSettings()
        {
            settingsTitleBackground = mainMenu.gameObject.AddComponent<CanvasGroup>();
            settingsPauseBackground = pause.gameObject.AddComponent<CanvasGroup>();
            settingsScreen = Screen("SettingsScreen", .78f);
            settingsScreen.gameObject.SetActive(false);
            settingsCard = DiaryPicture("SettingsCard", settingsScreen, journalPage);
            Vector2 center = Vector2.one * .5f;
            SetRect(settingsCard, center, center, center, Vector2.zero, new Vector2(SettingsWidth, SettingsHeight));
            var shadow = settingsCard.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(.05f, .04f, .02f, .64f);
            shadow.effectDistance = new Vector2(4, -6);

            var seal = SettingsFrame("SettingsSeal", settingsCard, SettingsWell, SettingsInset, 25, 36, 36);
            AddSettingsGear(seal, 21);
            Label("SettingsTitle", settingsCard, HotoText.Settings, 32, JournalInk, TextAlignmentOptions.MidlineLeft,
                78, 20, SettingsInnerWidth - 50, 46).fontStyle = FontStyles.Bold;
            TopRect(Box("HeaderRule", settingsCard, JournalRule), SettingsInset, 77, SettingsInnerWidth, 1);

            musicSlider = BuildVolumeSlider("Music", HotoText.MusicVolume, 90, game.Sounds.Music, level =>
            {
                game.Sounds.Music = level;
                PlayerPrefs.SetFloat(HotoSounds.MusicKey, level);
            });
            sfxSlider = BuildVolumeSlider("SFX", HotoText.SfxVolume, 178, game.Sounds.Sfx, level =>
            {
                game.Sounds.Sfx = level;
                PlayerPrefs.SetFloat(HotoSounds.SfxKey, level);
                // Give a sample while dragging without clicking at every percentage point.
                if (level > 0 && Time.unscaledTime >= nextSfxPreview)
                {
                    game.Sounds.Play(Sound.Click);
                    nextSfxPreview = Time.unscaledTime + .14f;
                }
            });
            Label("LanguageTitle", settingsCard, HotoText.Language, 19, JournalInk, TextAlignmentOptions.MidlineLeft,
                SettingsInset, 273, SettingsInnerWidth, 30).fontStyle = FontStyles.Bold;

            var back = JournalButton("SettingsBackButton", settingsCard, HotoText.Back, CloseSettings);
            TopRect(back.Rect, SettingsWidth - SettingsInset - 112, 377, 112, 39);
            StyleJournalButton(back, true);
            var backLabel = back.GetComponentInChildren<TextMeshProUGUI>();
            backLabel.alignment = TextAlignmentOptions.Midline;
            backLabel.fontSize = 18;
            settingsBack = back;
            BuildLanguagePicker();
            musicSlider.navigation = SettingsNavigation(settingsBack, sfxSlider);
            sfxSlider.navigation = SettingsNavigation(musicSlider, languageButton);
            languageButton.navigation = SettingsNavigation(sfxSlider, settingsBack);
            settingsBack.navigation = SettingsNavigation(languageButton, musicSlider);
        }

        UnityEngine.UI.Slider BuildVolumeSlider(string channel, string title, float top, float initial, System.Action<float> apply)
        {
            var volume = SettingsFrame(channel + "VolumeCard", settingsCard, SettingsWell, SettingsInset, top, SettingsInnerWidth, 80);
            Label("VolumeTitle", volume, title, 19, JournalInk, TextAlignmentOptions.MidlineLeft,
                15, 6, 240, 29).fontStyle = FontStyles.Bold;
            var volumeValue = Label("VolumeValue", volume, "", 19, SettingsOlive, TextAlignmentOptions.MidlineRight,
                SettingsInnerWidth - 84, 6, 69, 29);
            volumeValue.fontStyle = FontStyles.Bold;

            const float sliderInset = 15, sliderHeight = 40, thumbInset = 12;
            float sliderWidth = SettingsInnerWidth - 2 * sliderInset;
            var slider = Box(channel + "VolumeSlider", volume, Color.clear, true);
            TopRect(slider, sliderInset, 34, sliderWidth, sliderHeight);
            var rail = Box("VolumeRail", slider, new Color32(161, 143, 101, 255));
            TopRect(rail, thumbInset, 15, sliderWidth - 2 * thumbInset, 10);
            var fill = Box("VolumeFill", rail, SettingsOlive);
            Stretch(fill);
            var handleArea = Rect("HandleArea", slider);
            SetRect(handleArea, new Vector2(0, .5f), new Vector2(1, .5f), Vector2.one * .5f,
                Vector2.zero, new Vector2(-2 * thumbInset, 0));
            var handle = SettingsFrame("VolumeHandle", handleArea, Color.white, 0, 0, 24, 26);
            SetRect(handle, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(24, 26));
            TopRect(Box("LeftGrip", handle, JournalMuted), 8, 8, 2, 10);
            TopRect(Box("RightGrip", handle, JournalMuted), 14, 8, 2, 10);

            var volumeSlider = slider.gameObject.AddComponent<UnityEngine.UI.Slider>();
            volumeSlider.maxValue = 100;
            volumeSlider.wholeNumbers = true;
            volumeSlider.fillRect = fill;
            volumeSlider.handleRect = handle;
            volumeSlider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            volumeSlider.colors = new UnityEngine.UI.ColorBlock
            {
                colorMultiplier = 1, fadeDuration = .07f,
                normalColor = new Color32(247, 230, 183, 255),
                highlightedColor = new Color32(255, 244, 209, 255),
                selectedColor = new Color32(255, 241, 189, 255),
                pressedColor = new Color32(228, 196, 126, 255),
                disabledColor = SettingsWell
            };

            volumeSlider.SetValueWithoutNotify(initial * 100);
            volumeValue.SetText("{0:0}%", volumeSlider.value);
            volumeSlider.onValueChanged.AddListener(percent =>
            {
                volumeValue.SetText("{0:0}%", percent);
                apply(percent / 100f);
                volumeChanged = true;
            });
            return volumeSlider;
        }

        void BuildLanguagePicker()
        {
            languageButton = JournalButton("LanguageDropdown", settingsCard, "", () => ShowLanguages(true));
            TopRect(languageButton.Rect, SettingsInset, 307, SettingsInnerWidth, 50);
            StyleJournalButton(languageButton, false);
            var arrow = Icon("Expand", languageButton.Rect, "icon_expand", SettingsInnerWidth - 40, 13, 24, 24);
            arrow.color = SettingsOlive;
            languageMenu = Rect("LanguageMenu", settingsCard);
            Stretch(languageMenu);
            languageBackdrop = Box("LanguageBackdrop", languageMenu, new Color(0, 0, 0, .15f), true);
            Stretch(languageBackdrop);
            var blocker = languageBackdrop.gameObject.AddComponent<UnityEngine.UI.Button>();
            blocker.transition = UnityEngine.UI.Selectable.Transition.None;
            blocker.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            blocker.onClick.AddListener(() => ShowLanguages(false));
            var menu = SettingsFrame("Languages", languageMenu, Panel, SettingsInset, 13, SettingsInnerWidth, 346);
            var shadow = menu.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .24f);
            shadow.effectDistance = new Vector2(2, -3);
            for (int i = 0; i < languageOptions.Length; i++)
            {
                int index = i;
                var option = JournalButton("Language_" + HotoLanguage.Codes[i], menu, HotoLanguage.Names[i], () =>
                {
                    game.Language.Select(index);
                    TranslateLabels();
                    game.World.TranslateSigns();
                    ShowLanguages(false);
                    Refresh();
                });
                option.AnimateArtwork = false;
                TopRect(option.Rect, 8, 7 + 42 * i, SettingsInnerWidth - 16, 39);
                languageOptions[i] = option;
                var label = option.GetComponentInChildren<TextMeshProUGUI>();
                label.textPreprocessor = null;
                label.fontSize = 18;
                if (game.Language.Glyphs != null) label.font = game.Language.Glyphs;
            }
            for (int i = 0, n = languageOptions.Length; i < n; i++)
                languageOptions[i].navigation = SettingsNavigation(languageOptions[(i + n - 1) % n], languageOptions[(i + 1) % n]);
            languageMenu.gameObject.SetActive(false);
#if UNITY_WEBGL && !UNITY_EDITOR
            languageButton.interactable = game.Language.Glyphs != null;
#endif
        }

        void ShowLanguages(bool open)
        {
            languageMenu.gameObject.SetActive(open);
            if (open) languageOptions[game.Language.Index].Select();
            else languageButton.Select();
        }

        void ConfigureLanguages()
        {
            foreach (var face in new[] { font, bookTitleFont })
            {
                if (face == null || game.Language.Glyphs == null) continue;
                face.fallbackFontAssetTable ??= new System.Collections.Generic.List<TMP_FontAsset>();
                face.fallbackFontAssetTable.Add(game.Language.Glyphs);
            }
            TranslateLabels();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        internal void AttachLanguages()
        {
            foreach (var option in languageOptions)
                option.GetComponentInChildren<TextMeshProUGUI>(true).font = game.Language.Glyphs;
            languageButton.interactable = true;
            ConfigureLanguages();
        }
#endif

        void TranslateLabels()
        {
            int selected = game.Language.Index;
            var current = languageButton.GetComponentInChildren<TextMeshProUGUI>(true);
            current.textPreprocessor = null;
            if (game.Language.Glyphs != null) current.font = game.Language.Glyphs;
            current.fontSize = 19;
            current.text = HotoLanguage.Names[selected];
            for (int i = 0; i < languageOptions.Length; i++)
            {
                var button = languageOptions[i];
                button.targetGraphic.color = i == selected ? SettingsOlive : SettingsWell;
                button.GetComponentInChildren<TextMeshProUGUI>(true).color = i == selected ? Pale : JournalInk;
            }
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.textPreprocessor != game.Language) continue;
                if (!label.enableAutoSizing && label.fontSize > 12)
                {
                    label.fontSizeMax = label.fontSize;
                    label.fontSizeMin = Mathf.Max(11, label.fontSize * .62f);
                    label.enableAutoSizing = true;
                }
                // Invalidate TMP's parsed buffer even for inactive pages and unchanged source text.
                string source = label.text;
                label.text = "";
                label.text = source;
            }
        }

        RectTransform SettingsFrame(string name, RectTransform parent, Color color, float left, float top, float width, float height)
        {
            var frame = DiaryPicture(name, parent, journalEdge);
            var image = frame.GetComponent<UnityEngine.UI.Image>();
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = color;
            TopRect(frame, left, top, width, height);
            return frame;
        }

        void AddSettingsGear(RectTransform parent, float size)
        {
            if (settingsGear == null)
            {
                settingsGear = CreateTitlePixelSprite(new[]
                {
                    "       ###       ", "       ###       ", "  ##   ###   ##  ", "  ### ##### ###  ",
                    "   ###########   ", "    #########    ", "   ####   ####   ", "######     ######",
                    "######     ######", "######     ######", "   ####   ####   ", "    #########    ",
                    "   ###########   ", "  ### ##### ###  ", "  ##   ###   ##  ", "       ###       ",
                    "       ###       "
                });
            }
            var gear = DiaryPicture("SettingsGear", parent, settingsGear);
            gear.GetComponent<UnityEngine.UI.Image>().color = SettingsOlive;
            Vector2 center = Vector2.one * .5f;
            SetRect(gear, center, center, center, Vector2.zero, new Vector2(size, size));
        }

        internal void OpenSettings()
        {
            if (SettingsOpen) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (game.Defer(OpenSettings)) return;
            // Bring the language list forward if someone looks for it straight away.
            if (game.Language.Glyphs == null) SaverBridge.HotoPartNeeded("fonts");
#endif
            UnityEngine.UI.Button source = game.Mode switch
            {
                GameMode.MainMenu => journalSettings,
                GameMode.Paused => pausedSettings,
                _ => null
            };
            if (source == null || !source.IsActive() || !source.IsInteractable()) return;

            settingsReturnButton = source;
            settingsTitleBackground.interactable = settingsPauseBackground.interactable = false;
            settingsMotion.Show(true);
            musicSlider.Select();
        }

        internal void CloseSettings()
        {
            if (!SettingsOpen) return;
            if (languageMenu.gameObject.activeSelf)
            {
                ShowLanguages(false);
                if (game.Mode is GameMode.MainMenu or GameMode.Paused) return;
            }
            if (volumeChanged)
            {
                PlayerPrefs.Save();
                volumeChanged = false;
            }
            settingsMotion.Show(false, true);
            settingsTitleBackground.interactable = settingsPauseBackground.interactable = true;
            if (settingsReturnButton.IsActive() && settingsReturnButton.IsInteractable()) settingsReturnButton.Select();
        }

        void UpdateSettingsNavigation()
        {
            if (!SettingsOpen || Keyboard.current?.tabKey.wasPressedThisFrame != true || EventSystem.current == null) return;
            var current = EventSystem.current.currentSelectedGameObject;
            bool reverse = Keyboard.current.shiftKey.isPressed;
            var selected = current != null ? current.GetComponent<UnityEngine.UI.Selectable>() : null;
            if (selected == null) musicSlider.Select();
            else (reverse ? selected.navigation.selectOnUp : selected.navigation.selectOnDown)?.Select();
        }

        static UnityEngine.UI.Navigation SettingsNavigation(UnityEngine.UI.Selectable up, UnityEngine.UI.Selectable down) => new UnityEngine.UI.Navigation
        {
            mode = UnityEngine.UI.Navigation.Mode.Explicit,
            selectOnUp = up,
            selectOnDown = down
        };

        void LayoutSettingsScreen()
        {
            Vector2 area = ScreenArea;
            float scale = Mathf.Min(1, (area.x - 28) / SettingsWidth, (area.y - 28) / SettingsHeight);
            scale = Mathf.Max(.01f, scale);
            HotoPopup.Fit(settingsCard, ScreenUIScale * scale);
            // The list follows the card, while its click-away target covers even ultrawide screens.
            languageBackdrop.sizeDelta = area / scale;
        }
    }
}
