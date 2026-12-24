using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        sealed class RectPose
        {
            public RectTransform Rect;
            public Vector2 Min, Max, Pivot, Position, Size;
            public Vector3 Scale;
            public Quaternion Rotation;
            public RectPose(RectTransform rect)
            {
                Rect = rect; Min = rect.anchorMin; Max = rect.anchorMax; Pivot = rect.pivot;
                Position = rect.anchoredPosition; Size = rect.sizeDelta; Scale = rect.localScale; Rotation = rect.localRotation;
            }
            public void Restore()
            {
                Rect.anchorMin = Min; Rect.anchorMax = Max; Rect.pivot = Pivot; Rect.anchoredPosition = Position;
                Rect.sizeDelta = Size; Rect.localScale = Scale; Rect.localRotation = Rotation;
            }
        }
        sealed class ResponsivePanel
        {
            public RectTransform Card, Header, Content, Viewport;
            public UnityEngine.UI.ScrollRect Scroll;
            public UnityEngine.UI.Scrollbar Scrollbar;
            public Vector2 Design;
            public readonly List<RectPose> Poses = new List<RectPose>();
            public void Restore() { foreach (var pose in Poses) pose.Restore(); }
        }
        ResponsivePanel modalPanel, actionPanel;
        bool responsiveReady;
        string responsiveModalKey;
        Vector2 lastResponsiveSize;
        float lastResponsiveScale;
        float ScreenUIScale => Mathf.Max(1, .85f * PixelDensity / Mathf.Max(.1f, root.GetComponent<Canvas>().scaleFactor));
        Vector2 ScreenArea
        {
            get { Vector2 size = root.rect.size; if (size.x < 1 || size.y < 1) size = new Vector2(1280, 720); return size / ScreenUIScale; }
        }
        bool NarrowScreens => ScreenArea.x < 1000;

        void InitializeResponsiveScreens()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            modalPanel = ScrollablePanel(modal.Find("InteractionCard").GetComponent<RectTransform>(), modalHeader);
#endif
            actionPanel = ScrollablePanel(action.Find("ActionProgressCard").GetComponent<RectTransform>());
            GoldHudFrame(actionPanel.Card);
            responsiveReady = true;
            LayoutResponsiveScreens();
        }

        ResponsivePanel ScrollablePanel(RectTransform card, RectTransform header = null)
        {
            var panel = new ResponsivePanel { Card = card, Header = header, Design = card.sizeDelta };
            var children = new List<Transform>();
            foreach (Transform child in card) children.Add(child);
            foreach (var rect in card.GetComponentsInChildren<RectTransform>(true))
                if (rect != card && (itemDisplay == null || !rect.IsChildOf(itemDisplay) || rect == itemDisplay))
                    panel.Poses.Add(new RectPose(rect));
            panel.Viewport = Box("ResponsiveViewport", card, Color.white, true); Stretch(panel.Viewport); Round(panel.Viewport);
            panel.Viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            panel.Content = Rect("ResponsiveContent", panel.Viewport);
            SetRect(panel.Content, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(0, panel.Design.y));
            foreach (var child in children) if (child != header) child.SetParent(panel.Content, false);
            panel.Scroll = card.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            panel.Scroll.content = panel.Content; panel.Scroll.viewport = panel.Viewport;
            panel.Scroll.horizontal = false; panel.Scroll.vertical = true;
            panel.Scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped; panel.Scroll.scrollSensitivity = 36;
            var rail = Box("ResponsiveScrollbar", card, new Color(Gold.r, Gold.g, Gold.b, .17f), true); Round(rail);
            SetRect(rail, new Vector2(1, 0), Vector2.one, new Vector2(1, .5f), new Vector2(-4, 0), new Vector2(6, -24));
            var handle = Box("Handle", rail, new Color(Gold.r, Gold.g, Gold.b, .7f), true); Stretch(handle); Round(handle);
            handle.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = 6;
            panel.Scrollbar = rail.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
            panel.Scrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            panel.Scrollbar.handleRect = handle; panel.Scrollbar.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            panel.Scroll.verticalScrollbar = panel.Scrollbar;
            return panel;
        }

        void SizePanel(ResponsivePanel panel, float width, float naturalHeight)
        {
            float guidance = game.InTutorial && panel == modalPanel ? TutorialHeight + 12 : 0;
            float height = Mathf.Min(naturalHeight, Mathf.Max(140, ScreenArea.y - 28 - guidance));
            SetRect(panel.Card, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.down * (guidance * ScreenUIScale * .5f), new Vector2(width, height));
            HotoPopup.Fit(panel.Card, ScreenUIScale);
            panel.Content.sizeDelta = new Vector2(0, naturalHeight);
            panel.Scroll.vertical = naturalHeight > height + 1;
            // ScrollRect only attaches its scrollbar listener while vertical scrolling is enabled.
            // Rebind after a resize or after reopening a previously non-scrolling panel.
            panel.Scroll.verticalScrollbar = panel.Scrollbar;
            panel.Scrollbar.gameObject.SetActive(panel.Scroll.vertical);
            panel.Content.anchoredPosition = new Vector2(0, Mathf.Clamp(panel.Content.anchoredPosition.y, 0, naturalHeight - height));
            if (panel.Header != null)
            {
                // Keep the header outside the clipped, scrolling body. Layout coordinates below
                // retain their existing card-relative values, then shift into the body viewport.
                const float headerHeight = 80;
                panel.Viewport.offsetMax = new Vector2(0, -headerHeight);
                panel.Content.sizeDelta = new Vector2(0, Mathf.Max(0, naturalHeight - headerHeight));
                foreach (RectTransform child in panel.Content)
                    child.anchoredPosition += new Vector2(0, headerHeight);
                TopRect(panel.Header, 0, 0, width, headerHeight);
                panel.Header.SetAsLastSibling();
            }
            if (panel == modalPanel)
            {
                TopRect(modalTitle.rectTransform, 33, 20, width - 116, 40);
                TopRect(modalHeader.Find("CloseModalButton").GetComponent<RectTransform>(), width - 68, 20, 42, 40);
            }
        }

        RectTransform Node(ResponsivePanel panel, string path) => (panel.Content.Find(path) ?? panel.Card.Find(path) ?? panel.Header?.Find(path)).GetComponent<RectTransform>();
        void Place(ResponsivePanel panel, string path, float x, float y, float width, float height)
        {
            var node = Node(panel, path); TopRect(node, x, y, width, height);
            var image = node.GetComponent<UnityEngine.UI.Image>();
            if (image != null && image.preserveAspect)
                SetRect(node, new Vector2(0, 1), new Vector2(0, 1), Vector2.one * .5f,
                    new Vector2(x + width * .5f, -y - height * .5f), new Vector2(width, height));
        }
        void LayoutResponsiveScreens()
        {
            if (!responsiveReady) return;
            lastResponsiveSize = root.rect.size; lastResponsiveScale = root.GetComponent<Canvas>().scaleFactor;
            LayoutTitleScreen();
            LayoutOpening();
            foreach (var book in books) LayoutBook(book);
            if (agePopup != null) agePopup.localScale = Vector3.one * (ScreenUIScale * Mathf.Min(1, (ScreenArea.x - 20) / 446, (ScreenArea.y - 20) / 246));
            LayoutSettingsScreen();
            if (ModalOpen) LayoutResponsiveModal();
            LayoutDebugPanel();
            actionPanel.Restore();
            float width = Mathf.Min(actionPanel.Design.x, ScreenArea.x - 28);
            SizePanel(actionPanel, width, 90);
            Place(actionPanel, "ActionLabel", 80, 14, width - 153, 35);
            Place(actionPanel, "ActionPercent", width - 68, 14, 51, 35);
            Place(actionPanel, "ProgressTrack", 80, 55, width - 97, 17);
            SetRect(actionPanel.Card, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 82), new Vector2(width, 90));
        }

        void LayoutResponsiveModal()
        {
            if (!responsiveReady) return;
            var p = modalPanel; p.Restore();
            if (responsiveModalKey != game.ActivePanel) { responsiveModalKey = game.ActivePanel; p.Scroll.StopMovement(); p.Content.anchoredPosition = Vector2.zero; }
            string key = game.ActivePanel;
            bool confirmation = cancelConfirmation.gameObject.activeSelf;
            bool care = key == "Mom" && !game.State.cured;
            var npcOption = SelectedNpcOption(key);
            float designWidth = npcOption != null ? (key == "Banker" ? 480 : 420) : key switch
            {
                "Merchant" or "Clinic" or "Job" or "Banker" or "LoanShark" or GameSimulation.WorkshopUpgrades => 600,
                "LoanSharkReply" => 420,
                "Inventory" or "Cook" or "House" => 500,
                _ => confirmation || care ? 420 : 620
            };
            float width = Mathf.Min(designWidth, ScreenArea.x - 28), inner = width - 48;
            Place(p, "ModalTitle", 24, 22, width - 100, 52);
            Place(p, "CloseModalButton", width - 62, 20, 42, 40);
            if (NpcOptions(key) != null || key == "LoanShark")
            {
                if (npcOption == null) LayoutNpcModal(p, width, inner);
                else LayoutNpcConfirmation(p, npcOption, width, inner);
                return;
            }
            float y = 102;
            if (key == GameSimulation.EventPanel)
            {
                const float border = 6;
                float artWidth = inner - 2 * border;
                float artHeight = artWidth / 3;
                Place(p, "InteractionArt", 24, y, inner, artHeight + 2 * border);
                Place(p, "InteractionArt/EventFrame", border, border, artWidth, artHeight);
                y += artHeight + 2 * border + 16;
            }
            if (itemDisplay.gameObject.activeSelf)
            {
                bool chest = key == "Chest";
                int columns = chest ? (inner < 500 ? 5 : 10) : GameState.BagSlots;
                int gridRows = chest ? ChestSlots / columns : 1;
                float padding = itemGrid.padding.horizontal, gap = itemGrid.spacing.x;
                float cell = Mathf.Min(52, Mathf.Floor((inner - padding - gap * (columns - 1)) / columns));
                float gridWidth = padding + columns * cell + (columns - 1) * gap;
                float gridHeight = padding + gridRows * cell + (gridRows - 1) * gap;
                itemGrid.constraintCount = columns;
                itemGrid.cellSize = Vector2.one * cell;
                TopRect(itemDisplay, (width - gridWidth) / 2, y, gridWidth, gridHeight);
                y += gridHeight + (chest ? 12 : 0);
            }
            if (mealEffects.gameObject.activeSelf)
            {
                TopRect(mealEffects, (width - 154) / 2, y, 154, 40);
                y += 46;
            }
            if (recipe.gameObject.activeSelf)
            {
                TopRect(recipe, (width - 208) / 2, y, 208, 48);
                y += 60;
            }
            if (modalBody.gameObject.activeSelf)
            {
                float height = Mathf.Max(32, modalBody.GetPreferredValues(modalBody.text, inner, Mathf.Infinity).y + 8);
                Place(p, "ModalBody", 24, y, inner, height); y += height + 12;
            }
            if (!string.IsNullOrEmpty(modalStatus.text))
            {
                float height = Mathf.Max(30, modalStatus.GetPreferredValues(modalStatus.text, inner, Mathf.Infinity).y + 8);
                Place(p, "ModalStatus", 24, y, inner, height); y += height + 14;
            }
            if (quantityRow.gameObject.activeSelf)
            {
                Place(p, "QuantitySelector", 24, y, inner, 44);
                Place(p, "QuantitySelector/QuantityLabel", 0, 0, 100, 40);
                Node(p, "QuantitySelector/QuantityLabel").GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.MidlineLeft;
                Place(p, "QuantitySelector/DecreaseQuantityButton", 104, 0, 42, 40);
                Place(p, "QuantitySelector/QuantityValue", 150, 0, 52, 40);
                Place(p, "QuantitySelector/IncreaseQuantityButton", 206, 0, 42, 40);
                Node(p, "QuantitySelector/TransactionHelp").gameObject.SetActive(false);
                y += 60;
            }
            if (chestActions.gameObject.activeSelf)
            {
                TopRect(chestActions, 24, y, inner, 42);
                TopRect(depositItem.GetComponent<RectTransform>(), 0, 0, (inner - 12) / 2, 42);
                TopRect(withdrawItem.GetComponent<RectTransform>(), (inner + 12) / 2, 0, (inner - 12) / 2, 42);
                y += 50;
            }
            if (key == "House")
            {
                var row = rows[0];
                float buttonWidth = Mathf.Min(154, (inner - 14) * .42f);
                float previewWidth = inner - buttonWidth - 14;
                float height = Mathf.Clamp(previewWidth * .64f, 118, 174);
                const float buttonHeight = 100;
                TopRect(row.Root, 24, y + (height - buttonHeight) / 2, buttonWidth, buttonHeight);
                row.Root.GetComponent<UnityEngine.UI.Image>().enabled = false;
                var button = row.Button.GetComponent<RectTransform>();
                TopRect(button, 0, 0, buttonWidth, buttonHeight);
                var label = row.Button.GetComponentInChildren<TextMeshProUGUI>().rectTransform;
                if (repairCost.gameObject.activeSelf)
                {
                    TopRect(label, 4, 13, buttonWidth - 8, 36);
                    TopRect(repairCost, (buttonWidth - 84) / 2, 47, 84, 40);
                    TopRect(repairCostValue.rectTransform, 0, 0, 55, 40);
                    TopRect((RectTransform)repairCost.Find("Icon"), 58, 7, 26, 26);
                }
                Place(p, "InteractionArt", 38 + buttonWidth, y, previewWidth, height);
                Place(p, "InteractionArt/Scene", 5, 24, previewWidth - 10, height - 28);
                y = LayoutPayments(24, y + height + 6, inner);
            }
            else if (key == "Cook")
            {
                var row = rows[0];
                bool inline = inner >= 315;
                float contentHeight = inline ? 54 : 94;
                float descriptionHeight = row.Description.text.Length == 0 ? 0 :
                    Mathf.Max(22, row.Description.GetPreferredValues(row.Description.text, inner - 28, Mathf.Infinity).y + 6);
                TopRect(row.Root, 24, y, inner, contentHeight + descriptionHeight);
                row.Root.GetComponent<UnityEngine.UI.Image>().enabled = true;
                Round(row.Root);
                TopRect(cookEffects, inline ? 8 : (inner - 170) / 2, 7, 170, 40);
                TopRect(row.Button.GetComponent<RectTransform>(), inline ? inner - 132 : 14, inline ? 8 : 49, inline ? 118 : inner - 28, 38);
                row.Description.gameObject.SetActive(descriptionHeight > 0);
                TopRect(row.Description.rectTransform, 14, contentHeight - 3, inner - 28, descriptionHeight);
                y += contentHeight + descriptionHeight + 6;
            }
            else if (confirmation)
            {
                float buttonWidth = (inner - 12) / 2;
                TopRect(rows[0].Root, 24, y, buttonWidth, 44);
                rows[0].Root.GetComponent<UnityEngine.UI.Image>().enabled = false;
                rows[0].Title.gameObject.SetActive(false);
                rows[0].Description.gameObject.SetActive(false);
                TopRect(rows[0].Button.GetComponent<RectTransform>(), 0, 0, buttonWidth, 44);
                TopRect(cancelConfirmation.GetComponent<RectTransform>(), 36 + buttonWidth, y, buttonWidth, 44);
                y += 52;
            }
            else if (care)
            {
                float side = Mathf.Min(158, (inner - 12) / 2);
                float left = (width - 2 * side - 12) / 2;
                for (int i = 0; i < 2; i++)
                {
                    var row = rows[i];
                    TopRect(row.Root, left + i * (side + 12), y, side, side);
                    row.Root.GetComponent<UnityEngine.UI.Image>().enabled = false;
                    var button = row.Button.GetComponent<RectTransform>();
                    TopRect(button, 0, 0, side, side);
                    float iconSize = side * .42f;
                    TopRect(row.CareIcon.rectTransform, (side - iconSize) / 2, side * .15f, iconSize, iconSize);
                    TopRect(row.Button.GetComponentInChildren<TextMeshProUGUI>().rectTransform,
                        5, side * .63f, side - 10, side * .28f);
                }
                y += side + 10;
            }
            else for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                if (!row.Root.gameObject.activeSelf) continue;
                row.Root.GetComponent<UnityEngine.UI.Image>().enabled = true;
                float rowWidth = inner;
                bool stacked = rowWidth < 420;
                float rowHeight = stacked ? 140 : 92;
                TopRect(row.Root, 24, y, rowWidth, rowHeight);
                Round(row.Root);
                TopRect(row.Title.rectTransform, 14, 10, stacked ? rowWidth - 28 : rowWidth - 150, 28);
                TopRect(row.Description.rectTransform, 14, 40, stacked ? rowWidth - 28 : rowWidth - 150, stacked ? 42 : 44);
                TopRect(row.Button.GetComponent<RectTransform>(), stacked ? 14 : rowWidth - 132,
                    stacked ? 92 : 26, stacked ? rowWidth - 28 : 118, 38);
                y += rowHeight + 12;
            }
            if (!string.IsNullOrEmpty(modalMessage.text))
            {
                float height = Mathf.Max(32, modalMessage.GetPreferredValues(modalMessage.text, inner, Mathf.Infinity).y + 8);
                Place(p, "ModalFeedback", 24, y, inner, height); y += height + 12;
            }
            SizePanel(p, width, y + 23);
        }


    }
}
