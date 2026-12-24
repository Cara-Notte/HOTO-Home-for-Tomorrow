using UnityEngine;

namespace Hoto
{
    public sealed partial class HotoUI
    {
        HotoPopup pauseMotion, modalMotion, debugMotion, settingsMotion;
        GameState balanceOwner;
        int lastBalance, paintedBalance;
        float toastBase;
        bool toastLeaving;
        UnityEngine.UI.Image purchaseIcon;
        RectTransform bagGraphic;

        void ShowBalance(GameState state)
        {
            int gold = state.money;
            if (balanceOwner != state || !hud.gameObject.activeInHierarchy)
            {
                balanceOwner = state;
                lastBalance = paintedBalance = gold;
                moneyText.text = gold.ToString();
                return;
            }
            if (gold == lastBalance) return;
            int start = paintedBalance;
            lastBalance = gold;
            HotoTween.Play(moneyText, .43f, iTween.EaseType.easeOutCubic, t =>
            {
                paintedBalance = t >= 1 ? gold : (int)System.Math.Round(start + (gold - (double)start) * t);
                moneyText.text = paintedBalance.ToString();
                moneyText.transform.localScale = Vector3.one * (1 + .13f * Mathf.Sin(Mathf.PI * t));
            });
        }

        void ShowToast(string text)
        {
            if (lastToast == text) return;
            lastToast = toastText.text = text;
            toastUntil = Time.unscaledTime + 4.5f;
            toastLeaving = false;
            HotoTween.Play(toastText, .3f, iTween.EaseType.easeOutCubic, t => PaintToast(t, 21));
        }

        void AnimateToast()
        {
            if (toastLeaving || string.IsNullOrEmpty(lastToast) || Time.unscaledTime < toastUntil) return;
            toastLeaving = true;
            HotoTween.Play(toastText, .26f, iTween.EaseType.easeInQuad, t => PaintToast(1 - t, -10),
                () => toastText.text = "");
        }

        void PaintToast(float visibility, float travel)
        {
            toastText.alpha = visibility;
            toastText.rectTransform.anchoredPosition = Vector2.up * (toastBase + travel * (1 - visibility));
        }

        void AnimatePanelContents(string panel, bool returning)
        {
            if (panel is "Inventory" or "Chest")
            {
                int order = 0;
                foreach (var slot in itemSlots)
                {
                    if (!slot.Icon.isActiveAndEnabled) continue;
                    float delay = Mathf.Min(5, order++) * .042f;
                    HotoTween.Play(slot.Icon, .32f + delay, iTween.EaseType.linear, t =>
                    {
                        float u = Mathf.Clamp01((t * (.32f + delay) - delay) / .32f);
                        slot.Icon.transform.localScale = Vector3.one *
                            (.45f + .55f * u + .42f * Mathf.Sin(Mathf.PI * u));
                        slot.Icon.color = new Color(1, 1, 1, Mathf.Clamp01(u * 3));
                    });
                }
            }
            if (!returning) return;
            if (game.ActionKind == "Upgrade")
            {
                HotoTween.Play(interactionPicture, .44f, iTween.EaseType.easeOutBack,
                    t => interactionPicture.transform.localScale = Vector3.one * (.69f + .31f * t));
            }
            if (game.Sim.TradeFor(game.ActionKind) is not GameSimulation.TradeOffer trade || !trade.IsPurchase) return;
            if (purchaseIcon == null)
            {
                purchaseIcon = Icon("PurchaseReceipt", root, ItemIcons[0], 0, 0, 42, 42);
                purchaseIcon.rectTransform.pivot = Vector2.one * .5f;
            }
            purchaseIcon.sprite = ProceduralArt.Art(ItemIcons[(int)trade.Item]);
            purchaseIcon.gameObject.SetActive(true);
            HotoTween.Play(purchaseIcon, .84f, iTween.EaseType.linear, t =>
            {
                // Track both HUD anchors through resizes. Let the item pop before it arcs into the bag.
                var gold = moneyText.rectTransform;
                Vector3 start = gold.TransformPoint(gold.rect.center + Vector2.left * 65);
                float flight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.17f, 1, t));
                float arc = Mathf.Sin(Mathf.PI * flight);
                float pop = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 3));
                var rect = purchaseIcon.rectTransform;
                rect.position = Vector3.Lerp(start, bagGraphic.position, flight)
                    + root.TransformVector(new Vector3(-64 * arc, 16 * pop, 0));
                rect.localScale = Vector3.one * (1 + .2f * pop - .68f * flight * flight);
                purchaseIcon.color = new Color(1, 1, 1, hud.gameObject.activeInHierarchy ? Mathf.Clamp01((1 - t) * 12) : 0);
            }, () =>
            {
                purchaseIcon.gameObject.SetActive(false);
                HotoTween.Play(bagGraphic, .22f, iTween.EaseType.linear,
                    t => bagGraphic.localScale = Vector3.one * (1 + .16f * Mathf.Sin(Mathf.PI * t)));
            });
        }
    }
}
