#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Hoto
{
    public sealed partial class HotoRuntimeVerification
    {
        IEnumerator VerifyUpgradeAndTradeMotion()
        {
            yield return Resolution(new Vector2Int(1280, 720));
            yield return BeginCampaign("Girl");
            game.State.money = game.Sim.UpgradeCost;
            yield return OpenAt("House");
            Click("ConfirmActionButton0");
            Assert(game.Mode == GameMode.Action && GameObject.Find("ActionIcon").GetComponent<Image>().sprite.name == "HOTO_Coastal_icon_home",
                "The house icon appears during the repair.");
            while (game.Mode == GameMode.Action) yield return null;
            var picture = GameObject.Find("InteractionArt").transform.Find("Scene");
            Assert(game.State.houseLevel == 1 && picture.GetComponent<iTween>() != null, "Completing a repair animates the preview.");
            yield return new WaitForSecondsRealtime(.58f);
            Assert(Mathf.Approximately(picture.localScale.x, 1), "The preview settles after the repair.");
            yield return Capture("repair_complete");
            game.State.totalMinutes = 720;
            game.State.money = 0;
            yield return OpenAt("Merchant");
            SelectNpcOption(2);
            var buy = (HotoButton)FindButton("ConfirmActionButton0", false);
            Assert(!buy.interactable, "An unaffordable meal is disabled.");
            buy.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
            Assert(buy.GetComponent<iTween>() != null && game.State.money == 0, "Unavailable purchase gives movement feedback without spending.");
            yield return new WaitForSecondsRealtime(.45f);
            game.State.money = 500;
            game.UI.Refresh();
            Click("ConfirmActionButton0");
            while (game.Mode == GameMode.Action) yield return null;
            yield return new WaitForSecondsRealtime(.2f);
            var receipt = GameObject.Find("PurchaseReceipt").transform;
            var bag = GameObject.Find("BagGraphic").transform;
            float initialDistance = Vector3.Distance(receipt.position, bag.position);
            Assert(initialDistance > 100 && game.State.money < 500, "Purchase starts away from the bag after payment.");
            yield return Capture("trade_confirmed", false);
            yield return new WaitForSecondsRealtime(.32f);
            Assert(Vector3.Distance(receipt.position, bag.position) < initialDistance * .75f, "The item flies toward the bag.");
            yield return Capture("trade_in_flight", false);
            yield return new WaitForSecondsRealtime(.74f);
            Assert(!receipt.gameObject.activeSelf && Vector3.Distance(receipt.position, bag.position) < 1 &&
                Mathf.Approximately(bag.localScale.x, 1), "The item lands in the bag and the bag settles.");
        }

        IEnumerator MotionAndWeather()
        {
            HotoTween.Reduced = false;
            game.Sounds.Sfx = 1;
            yield return BeginCampaign("Boy");
            game.PauseGame();
            var card = GameObject.Find("PauseCard").transform;
            float start = card.localScale.x;
            Assert(card.GetComponent<iTween>() != null, "Pause uses the iTween component.");
            yield return new WaitForSecondsRealtime(.11f);
            Assert(card.localScale.x > start, "Pause grows on unscaled time.");
            yield return Capture("pause_enter", false);
            yield return new WaitForSecondsRealtime(.4f);
            Assert(Mathf.Abs(card.localScale.x - 1) < .001f, "Pause settles at its responsive fit.");
            yield return Capture("pause_open");
            game.ResumeGame();
            Assert(!card.parent.GetComponent<CanvasGroup>().blocksRaycasts, "Closing pause releases input immediately.");
            yield return new WaitForSecondsRealtime(.35f);
            Assert(!card.gameObject.activeInHierarchy, "Closing animation releases the panel.");

            var energy = GameObject.Find("EnergyFill").GetComponent<Image>();
            float full = energy.fillAmount;
            game.State.energy = 40;
            game.State.money = 500;
            game.UI.Refresh();
            yield return new WaitForSecondsRealtime(.13f);
            Assert(energy.fillAmount < full && energy.fillAmount > .4f, "Energy animates through an intermediate value.");
            yield return new WaitForSecondsRealtime(.5f);
            Assert(FindText("Money").text == "500", "Gold settles at the true balance.");
            game.State.energy = 100;
            game.State.meals = 1;
            game.State.wood = 2;
            game.OpenInventory();
            yield return new WaitForSecondsRealtime(.1f);
            var first = GameObject.Find("InventorySlot0").transform.Find("InsetWell/ItemIcon");
            Assert(first != null && first.localScale.x != 1, "Occupied slots pop in.");
            yield return new WaitForSecondsRealtime(.5f);
            Assert(Mathf.Approximately(first.localScale.x, 1), "Inventory icons return to their fitted size.");
            game.CloseModal();
            yield return new WaitForSecondsRealtime(.3f);
            game.State.totalMinutes = 12 * 60;
            var insects = FindTransform("Evening fireflies");
            Assert(!insects.gameObject.activeSelf, "Extra fireflies are hidden during the day.");
            var effects = FindTransform("Action effects");
            var line = effects.Find("Cast line");
            var cork = effects.Find("Fishing float");
            var frames = game.World.GetComponentInChildren<HotoCharacterFrames>(true);
            Vector2 landing = default;
            foreach (var who in new[] { "Girl", "Boy" })
            {
                game.State.character = who;
                game.SetLocation("Exterior", who == "Girl" ? -28.35f : -26.65f, -.55f);
                game.Interact("Fish");
                Assert(game.Mode == GameMode.Action, who + " starts a cast from the pier.");
                foreach (float t in new[] { .56f, .75f, .89f })
                {
                    while (game.Mode == GameMode.Action && game.ActionProgress < t) yield return null;
                    int frame = Mathf.FloorToInt(t * 6);
                    Assert(frames.GetComponent<SpriteRenderer>().sprite.name == who.ToLowerInvariant() + "_fish_0" + frame,
                        who + " holds the rod in fishing frame " + frame);
                    Assert(line.GetComponent<SpriteRenderer>().enabled &&
                        Vector2.Distance(line.TransformPoint(Vector3.left * .5f), frames.RodTip) < .001f &&
                        Vector2.Distance(line.TransformPoint(Vector3.right * .5f), cork.position) < .001f,
                        who + " line connects the rod to the float at " + t);
                    if (t < .71f) continue;
                    if (landing == default) landing = cork.position;
                    Assert(HotoShore.IsRainWater(cork.position) && cork.position.x > -27 &&
                        Vector2.Distance(cork.position, landing) < .001f, "Both casts land in the same open water clear of the boat.");
                }
                yield return Capture("cast_" + who, false);
                while (game.Mode == GameMode.Action) yield return null;
                Assert(!line.GetComponent<SpriteRenderer>().enabled && !cork.gameObject.activeSelf, "Reeling in clears the line and float.");
            }
            yield return new WaitForSecondsRealtime(1);
            int pool = effects.childCount;
            int Live() => Array.FindAll(effects.GetComponentsInChildren<SpriteRenderer>(), r => r.enabled && r.name == "Fleck").Length;
            foreach (string kind in new[] { "Wood", "Fish", "Cook" })
            {
                yield return PositionAt(kind);
                game.Interact(kind);
                if (kind == "Cook") game.Perform("Cook");
                Assert(game.Mode == GameMode.Action, kind + " starts.");
                float moment = kind == "Wood" ? .31f : .81f;
                while (game.Mode == GameMode.Action && game.ActionProgress < moment) yield return null;
                Assert(Live() >= 4, kind + " emits a visible burst.");
                yield return Capture("action_" + kind, false);
                while (game.Mode == GameMode.Action) yield return null;
                yield return new WaitForSecondsRealtime(1);
                Assert(Live() == 0 && effects.childCount == pool, kind + " fades out and retains its pool.");
            }
            game.CloseModal();
            game.State.totalMinutes = 22 * 60;
            foreach (int x in new[] { -28, -15, 0, 20, 33 })
            {
                game.SetLocation("Exterior", x, -1.4f);
                yield return Frames(3);
                int visible = 0;
                foreach (Transform fly in insects)
                    if (Mathf.Abs(fly.position.x - x) < 6 && fly.GetComponent<SpriteRenderer>().color.a > .24f) visible++;
                Assert(insects.gameObject.activeInHierarchy && visible >= 3, "Night insects reach " + x);
                yield return Capture("night_" + x);
            }

            var host = FindTransform("Weather sounds");
            var voices = host.GetComponents<AudioSource>();
            bool Heard(string name) => Array.Exists(voices, v => v.isPlaying && v.volume > 0 && v.clip.name.StartsWith(name, StringComparison.Ordinal));
            game.Sim.SetWeather(Weather.Windy);
            yield return new WaitForSecondsRealtime(2.6f);
            Assert(Heard("Wind"), "Wind follows gusts.");
            game.Sim.SetWeather(Weather.Rainy);
            yield return new WaitForSecondsRealtime(1);
            Assert(Heard("Wind") && Heard("Rain"), "Rain and wind crossfade.");
            float limit = Time.unscaledTime + 9;
            while (!Heard("Thunder") && Time.unscaledTime < limit) yield return null;
            Assert(Heard("Rain") && Heard("Thunder") && !Heard("Wind"), "Rain includes delayed thunder.");
            game.SetLocation("Interior", 0, -1.4f);
            yield return new WaitForSecondsRealtime(.6f);
            Assert(Heard("Rain") && host.GetComponent<AudioLowPassFilter>().cutoffFrequency < 1500, "The roof muffles rain.");
            game.Sounds.Sfx = 0;
            yield return Frames(2);
            Assert(Array.TrueForAll(voices, v => !v.isPlaying), "Effects mute stops every weather voice.");
            game.Sounds.Sfx = 1;
            game.Sim.SetWeather(Weather.Sunny);
            yield return Frames(3);
            Assert(Heard("Clear"), "Clearing weather has a short cue.");
            yield return new WaitForSecondsRealtime(2.8f);
            Assert(Array.TrueForAll(voices, v => !v.isPlaying), "Clear skies have no looping sound.");
            Assert(iTween.tweens.Count == 0, "No stale UI tweens remain.");
        }
    }
}
#endif
