using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    /// <summary>
    /// One persistent world: shallow side-view ground plane, organized zone roots and separate interior.
    /// Save coordinates are actor feet. All art is generated once and kept under replaceable Visual children.
    /// </summary>
    public sealed partial class HotoWorld : MonoBehaviour
    {
        public const float OutdoorMinX = -32f, OutdoorMaxX = 38.1f;
        public const float GroundMinY = -2.85f, GroundMaxY = .65f;
        private const float InteriorMinX = -7f, InteriorMaxX = 7f;
        public string Prompt { get; private set; } = "";
        public string NearestKind => nearest != null ? nearest.Kind : "";
        public Transform PlayerTransform => player;
        public Camera WorldCamera => worldCamera;
        internal HotoDolphins Dolphins { get; private set; }

        private GameController game;
        private Transform outdoor, interior, player, playerVisual, body, head, leftLeg, rightLeg, leftArm, rightArm;
        private Transform motherChest, motherHead, fishingRod, actionSpark;
        private Rigidbody2D playerBody;
        private SortingGroup playerSort;
        private Camera worldCamera;
        private HotoTarget nearest;
        private readonly List<HotoTarget> targets = new List<HotoTarget>();
        private readonly List<SpriteRenderer> houseWalls = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> houseRoofs = new List<SpriteRenderer>();
        private readonly List<(SpriteRenderer renderer, string key)> homeArt = new();
        private Transform roofDrop, pailRipple;
        private SpriteRenderer nightWindow;
        private Transform restoredFurnishings, wallHour, wallMinute, wallPendulum;
        private BoxCollider2D flowerpotBase, tableBase, pailBase;
        private readonly List<BoxCollider2D> homeFootprints = new();
        private SpriteRenderer hearthFire;
        private Sprite[] fireFrames;
        private readonly List<Transform> healthyPlants = new List<Transform>();
        private readonly List<SpriteRenderer> sky = new List<SpriteRenderer>();
        private SpriteRenderer sun, moon, worldTint;
        private HotoWeatherVisuals weatherVisuals;
        private readonly List<SpriteRenderer> stars = new List<SpriteRenderer>();
        private TextMesh houseLabel, interiorLabel;
        readonly Dictionary<TextMesh, string> signSources = new();

        internal void TranslateSigns()
        {
            if (signSources.Count == 0)
                foreach (var label in GetComponentsInChildren<TextMesh>(true)) signSources[label] = label.text;
            foreach (var pair in signSources)
            {
                var label = pair.Key;
                label.font = game.Language.Index == 0 ? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") : game.Language.UnicodeFont;
                label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
                label.text = game.Language.PreprocessText(pair.Value);
            }
            RefreshHomeSigns();
            shownAvailability = -1;
        }

        void RefreshHomeSigns()
        {
            int level = game.State.houseLevel;
            houseLabel.text = game.Language.PreprocessText(HotoWorldText.HomeCondition(level, true));
            interiorLabel.text = game.Language.PreprocessText(HotoWorldText.HomeCondition(level, false));
        }
        private SpriteRenderer shirt, skirt, childHead, leftSleeve, rightSleeve, houseFacade, houseShadow;
        private BoxCollider2D houseFootprint, cottageRoofClearance;
        private readonly List<BoxCollider2D> outdoorBuildingFootprints = new List<BoxCollider2D>();
        private static readonly Vector2 PlayerFootprint = new Vector2(.4f, .25f);
        // Measured against each roof's eaves and the tallest idle, walk, and reach poses.
        private static readonly (float halfWidth, float lowestBlockedFeet)[] CottageRoofFootprints =
        {
            (3.54f, -.14f), (3.42f, .30f), (4.13f, -.27f)
        };
        private readonly List<Transform> chimneySmoke = new List<Transform>();
        private readonly List<(SpriteRenderer renderer, string art, string kind, int frameCount)> villagers =
            new List<(SpriteRenderer, string, string, int)>();
        private readonly List<(TextMesh label, string kind)> shopHours = new List<(TextMesh, string)>();
        private GameState shownShopCampaign;
        private SpriteRenderer motherFace;
        private Vector3 motherHeadRest;
        private HotoTarget bedsideMotherTarget, healthyMotherTarget;
        private Transform healthyMother;
        private SpriteRenderer healthyMotherArt;
        private Sprite[] motherIdleFrames;
        private static readonly float[] MotherIdleEnds = { .8f, 1.05f, 1.17f, 1.29f, 1.5f, 2.4f };
        // Seven source pixels of neck overlap, with the fabric rendered in front.
        private const float MotherBlanketLeft = -.75f + (115f / 124f - .5f) * 1.12f;
        private HotoShore shore;
        private HotoActionEffects effects;
        private HotoFireflies fireflies;
        private GameState effectCampaign;
        private HotoWildlife wildlife;
        private HotoWildlifeAudio animalAudio;
        private HotoOwl owl;
        private HotoClickPath clickPath;
        private Transform clickRipple;
        private SpriteRenderer rippleRing, rippleShadow, rippleEcho;
        private float rippleStartedAt;
        private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        private Vector2 move, keyboardMove;
        private float walkClock, animationClock;
        private Transform activeInterior;
        private bool inside => activeInterior != null;
        private bool built;
        private int shownLevel = -1;
        private int shownAvailability = int.MinValue;
        private float facing = 1f;
        private string actionKind;
        private HotoCharacterFrames characterFrames;

        public void Initialize(GameController controller)
        {
            game = controller;
            if (built) return;
            built = true;
            name = "HOTO World";
            outdoor = A.Root("Outdoor", transform, Vector2.zero);
            interior = A.Root("House Interior", transform, Vector2.zero);
            bankInterior = A.Root("Bank Interior", transform, Vector2.zero);
            BuildOutdoor();
            BuildInterior();
            BuildBankInterior();
            BuildHealthyMother();
            BuildPlayer();
            effects = new HotoActionEffects(transform);
            fireflies = new HotoFireflies(outdoor);
            BuildCamera();
            BuildClickRipple();
            ApplyState();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // World units on screen, with room for the walk while nearby pictures arrive.
        bool reportedMove;
        internal (float, float) ViewRange
        {
            get
            {
                float half = worldCamera.orthographicSize * worldCamera.aspect + .5f;
                float x = inside ? 0 : Mathf.Clamp(player.position.x, OutdoorMinX + half, OutdoorMaxX - half);
                float now = inside ? 0 : worldCamera.transform.position.x;
                return (Mathf.Min(x, now) - half, Mathf.Max(x, now) + half);
            }
        }

        internal System.Collections.IEnumerator LoadAmbience()
        {
            var bundle = HotoWebArt.Part("ambience");
            weatherVisuals.LoadClips(bundle.LoadAsset<AudioClip>);
            yield return null;
            foreach (AnimalSound cue in System.Enum.GetValues(typeof(AnimalSound)))
            {
                animalAudio.LoadClips(cue, bundle.LoadAsset<AudioClip>);
                yield return null;
            }
        }
#endif

        public void ApplyState()
        {
            if (game == null || game.State == null || !built) return;
            var room = ResolveInterior();
            if (room != activeInterior || game.State != effectCampaign || !game.AnimationRunning && game.Mode != GameMode.Modal)
                effects.Clear();
            effectCampaign = game.State;
            activeInterior = room;
            outdoor.gameObject.SetActive(!inside);
            interior.gameObject.SetActive(activeInterior == interior);
            bankInterior.gameObject.SetActive(activeInterior == bankInterior);
            Vector2 position = new Vector2(game.State.playerX, game.State.playerY);
            position.x = Mathf.Clamp(position.x, (inside ? InteriorMinX : OutdoorMinX) + .3f,
                (inside ? InteriorMaxX : OutdoorMaxX) - .3f);
            position.y = Mathf.Clamp(position.y, GroundMinY + .2f, GroundMaxY - .2f);
            UpdateHouse();
            if (activeInterior == interior)
            {
                // Reopen older saves on the accessible side of any newly solid furniture.
                foreach (var obstacle in homeFootprints)
                {
                    if (!obstacle.gameObject.activeInHierarchy) continue;
                    Vector2 foot = obstacle.transform.position;
                    if (Mathf.Abs(position.x - foot.x) < (obstacle.size.x + PlayerFootprint.x) * .5f &&
                        position.y + PlayerFootprint.y > foot.y && position.y < foot.y + obstacle.size.y)
                        game.State.playerY = position.y = foot.y - PlayerFootprint.y - .04f;
                }
            }
            if (!inside)
            {
                // Older saves can load inside a building or its roof clearance.
                foreach (BoxCollider2D footprint in outdoorBuildingFootprints)
                {
                    Bounds bounds = footprint.bounds;
                    if (position.x + PlayerFootprint.x * .5f <= bounds.min.x ||
                        position.x - PlayerFootprint.x * .5f >= bounds.max.x ||
                        position.y + PlayerFootprint.y <= bounds.min.y || position.y >= bounds.max.y) continue;
                    position.y = -1.05f;
                    game.State.playerY = position.y;
                    break;
                }
            }
            player.position = position;
            playerBody.position = position;
            ResetFootsteps(position);
            playerBody.linearVelocity = Vector2.zero;
            move = keyboardMove = Vector2.zero;
            clickPath.Cancel();
            clickRipple.gameObject.SetActive(false);
            bool girl = game.State.character == "Girl";
            A.Paint(shirt, girl ? "body_girl" : "body_boy", new Vector2(.56f, .64f));
            A.Paint(childHead, girl ? "head_girl" : "head_boy", new Vector2(.96f, 1.08f));
            A.Paint(leftSleeve, girl ? "arm_girl" : "arm_boy", new Vector2(.20f, .56f));
            A.Paint(rightSleeve, girl ? "arm_girl" : "arm_boy", new Vector2(.20f, .56f));
            skirt.enabled = girl;
            if (characterFrames != null && characterFrames.Ready)
            {
                characterFrames.SelectCharacter(girl);
                skirt.enabled = false;
            }
            UpdateMother();
            UpdateAvailability();
            float hour = Mathf.Repeat(game.State.totalMinutes / 60f, 24);
            wildlife.ApplyState(game.State, hour);
            owl.ApplyState(game.State, hour);
            ResetPose();
            UpdateNearest();
            UpdateCamera(true);
            UpdateDaylight();
        }

        private void Update()
        {
            if (game == null || game.State == null || !built) return;
            if (ResolveInterior() != activeInterior) ApplyState();
            UpdateHouse();
            UpdateMother();
            UpdateAvailability(game.Mode == GameMode.Paused ? 0 : Time.unscaledDeltaTime);
            Keyboard keyboard = Keyboard.current;
            if (game.WorldRunning)
            {
                actionKind = null;
                keyboardMove = Vector2.zero;
                if (keyboard != null)
                {
                    keyboardMove.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                                     (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                    keyboardMove.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                                     (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f);
                    keyboardMove = Vector2.ClampMagnitude(keyboardMove, 1f);
                }
                if (keyboardMove != Vector2.zero) clickPath.Cancel();
                else ReadGroundClick();
                UpdateNearest();
                if (keyboard != null && keyboard.eKey.wasPressedThisFrame) TriggerNearest();
            }
            else
            {
                move = keyboardMove = Vector2.zero;
                clickPath.Cancel();
                playerBody.linearVelocity = Vector2.zero;
            }
            if (game.AnimationRunning || game.Mode == GameMode.Modal) effects.Tick(Time.unscaledDeltaTime);
            animalAudio.Update(playerBody.position, !inside && game.AnimationRunning);
            if (game.AnimationRunning)
            {
                animationClock += Time.unscaledDeltaTime;
                AnimateLiving();
                if (game.WorldRunning) AnimateWalk();
            }
            else if (game.Mode == GameMode.Modal && (GameSimulation.IsShop(game.ActivePanel) ||
                game.ActivePanel is "LoanShark" or "LoanSharkReply" || (game.State.cured && game.ActivePanel == "Mom")))
            {
                animationClock += Time.unscaledDeltaTime;
                AnimateVillagers();
                AnimateHealthyMother();
            }
            UpdateClickRipple();
            playerSort.sortingOrder = DepthOrder(player.position.y);
            UpdateCamera(false);
            UpdateDaylight(game.AnimationRunning || game.DebugPanelOpen ? Time.unscaledDeltaTime : 0);
        }

        private void OnDestroy()
        {
            if (fireFrames != null)
                foreach (var frame in fireFrames) Destroy(frame);
            weatherVisuals?.Dispose();
        }

        private void ReadGroundClick()
        {
            Vector2 screenPoint;
            var touch = Touchscreen.current?.primaryTouch;
            if (touch != null && touch.press.wasPressedThisFrame)
                screenPoint = touch.position.ReadValue();
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                screenPoint = Mouse.current.position.ReadValue();
            else return;

            if (!worldCamera.pixelRect.Contains(screenPoint)) return;
            Vector2 destination = worldCamera.ScreenToWorldPoint(screenPoint);
            var ground = Rect.MinMaxRect(inside ? InteriorMinX : OutdoorMinX, GroundMinY,
                inside ? InteriorMaxX : OutdoorMaxX, GroundMaxY);
            if (!ground.Contains(destination) || PointerHitsUi(screenPoint)) return;
            clickPath.SetDestination(destination, ground);
            clickRipple.position = destination;
            rippleStartedAt = Time.unscaledTime;
            clickRipple.gameObject.SetActive(true);
        }

        private void BuildClickRipple()
        {
            clickRipple = A.Root("Ground Click Ripple", transform, Vector2.zero);
            int order = worldTint.sortingOrder + 1;
            rippleShadow = A.Shape("Ripple Shadow", clickRipple, new Vector2(0, -.018f),
                Vector2.one, 0x34443a, order, "Ring");
            rippleRing = A.Shape("Ripple Ring", clickRipple, Vector2.zero,
                Vector2.one, 0xffe9c3, order + 1, "Ring");
            rippleEcho = A.Shape("Ripple Echo", clickRipple, Vector2.zero,
                Vector2.one, 0xb9e1ce, order + 2, "Ring");
            clickRipple.gameObject.SetActive(false);
        }

        private void UpdateClickRipple()
        {
            if (!clickRipple.gameObject.activeSelf) return;
            const float duration = .42f, echoDelay = .10f;
            float elapsed = Time.unscaledTime - rippleStartedAt;
            if (!game.WorldRunning || elapsed >= duration + echoDelay)
            {
                clickRipple.gameObject.SetActive(false);
                return;
            }

            float progress = Mathf.Clamp01(elapsed / duration);
            float echoProgress = Mathf.Clamp01((elapsed - echoDelay) / duration);
            float opacity = (1f - progress) * (1f - progress);
            AnimateRippleRing(rippleShadow, progress, 1.22f, .75f * opacity);
            AnimateRippleRing(rippleRing, progress, 1.16f, .98f * opacity);
            AnimateRippleRing(rippleEcho, echoProgress, .87f,
                .72f * Mathf.Clamp01(echoProgress * 10f) * (1f - echoProgress));
        }

        private static void AnimateRippleRing(SpriteRenderer ring, float progress, float diameter, float opacity)
        {
            float expansion = 1f - (1f - progress) * (1f - progress);
            float width = Mathf.Lerp(.26f, diameter, expansion);
            ring.transform.localScale = new Vector3(width, width * .51f, 1f);
            Color color = ring.color;
            color.a = opacity;
            ring.color = color;
        }

        private bool PointerHitsUi(Vector2 screenPoint)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return false;
            // Raycast at the new pointer position regardless of EventSystem update order.
            events.RaycastAll(new PointerEventData(events) { position = screenPoint }, pointerHits);
            foreach (RaycastResult hit in pointerHits)
                if (hit.module is GraphicRaycaster) return true;
            return false;
        }

        private void FixedUpdate()
        {
            if (playerBody == null) return;
            if (game == null || !game.WorldRunning)
            {
                playerBody.linearVelocity = Vector2.zero;
                return;
            }

            float speed = game.Sim.MovementSpeed;
            float deltaTime = Time.fixedDeltaTime;
            Vector2 velocity = keyboardMove != Vector2.zero
                ? keyboardMove * speed
                : clickPath.Step(speed * deltaTime, deltaTime) / deltaTime;
            move = velocity / speed;
            if (Mathf.Abs(move.x) > .01f) facing = Mathf.Sign(move.x);
            playerBody.linearVelocity = velocity;
        }

        private void LateUpdate()
        {
            if (game == null || game.State == null || !built || !game.WorldRunning) return;
            UpdateFootsteps();
#if UNITY_WEBGL && !UNITY_EDITOR
            // Lets the load test time real input from outside. Recorded once per visit.
            if (!reportedMove && move.sqrMagnitude > .01f && Mathf.Abs(game.State.playerX - playerBody.position.x) > .001f)
            {
                reportedMove = true;
                SaverBridge.HotoStage("moved");
            }
#endif
            game.State.playerX = playerBody.position.x;
            game.State.playerY = playerBody.position.y;
        }

        public void TriggerNearest()
        {
            if (game == null || !game.WorldRunning) return;
            UpdateNearest();
            if (nearest != null)
            {
                clickPath.Cancel();
                if (characterFrames != null && characterFrames.Ready) characterFrames.Reach();
                game.Interact(nearest.Kind);
            }
        }

        private void UpdateNearest()
        {
            HotoTarget found = null;
            float range = game.Config.interactionRange;
            float best = range * range;
            foreach (HotoTarget target in targets)
            {
                if (!target.isActiveAndEnabled || (game.InTutorial && target.Kind != game.TutorialTarget)) continue;
                float distance = ((Vector2)player.position - target.WorldAnchor).sqrMagnitude;
                if (distance <= best) { best = distance; found = target; }
            }
            if (nearest != found)
            {
                if (nearest != null) nearest.Select(false);
                nearest = found;
                if (nearest != null) nearest.Select(true);
            }
            Prompt = nearest != null ? HotoWorldText.InteractPrefix + nearest.DisplayName : HotoWorldText.Explore;
            if (nearest != null && game.Sim.EventCloses(nearest.Kind))
                Prompt = "Closed / " + game.Sim.EventInfo.Title;
            else if (nearest?.Kind == "Wood" && game.Sim.ChoppingBanned)
                Prompt = "Woodcutting banned";
            else if (nearest?.Kind == "Rest" && game.State.benchRestUsed)
                Prompt = "Sleep in bed to rest here again";
            else if (nearest != null && GameSimulation.IsShop(nearest.Kind) && !game.Sim.ShopOpen(nearest.Kind))
                Prompt = "Closed / Opens at " + GameSimulation.ClockLabel(GameSimulation.HoursFor(nearest.Kind).Opens);
        }

        public void PlayAction(string kind, float progress)
        {
            if (!built) return;
            // The fishing spot is on the open-water side of the pier, opposite the boat.
            float direction = kind == "Fish" ? 1 : facing;
            playerVisual.localScale = new Vector3(direction, 1, 1);
            bool girl = game.State.character == "Girl";
            if (characterFrames != null && characterFrames.Ready)
            {
                actionKind = kind;
                playerVisual.localRotation = Quaternion.identity;
                playerVisual.localPosition = Vector3.zero;
                characterFrames.Action(kind, progress);
                effects.Pose(kind, progress, player.position, direction, girl, characterFrames.RodTip);
                return;
            }
            actionKind = kind;
            progress = Mathf.Clamp01(progress);
            float beat = kind == "Wood"
                ? -Mathf.Cos(progress * Mathf.PI * 2 * HotoCharacterFrames.ChopsPerAction)
                : Mathf.Sin(progress * Mathf.PI * 8f);
            playerVisual.localRotation = Quaternion.Euler(0, 0, kind == "Sleep" || kind == "Rest" ? -9f : beat * 7f);
            rightArm.localRotation = Quaternion.Euler(0, 0, -35f - beat * 55f);
            leftArm.localRotation = Quaternion.Euler(0, 0, 15f + beat * 15f);
            fishingRod.gameObject.SetActive(kind == "Fish");
            fishingRod.localRotation = Quaternion.Euler(0, 0, -30f + beat * 5f);
            effects.Pose(kind, progress, player.position, direction, girl, fishingRod.TransformPoint(Vector3.up * .5f));
            actionSpark.gameObject.SetActive(kind == "Wood" || kind == "Cook" || kind == "Job");
            actionSpark.localScale = Vector3.one * (.16f + Mathf.Abs(beat) * .16f);
            if (kind == "Wood")
            {
                HotoTarget tree = FindTarget("Wood");
                if (tree != null && tree.AnimatedVisual != null)
                    tree.AnimatedVisual.localRotation = Quaternion.Euler(0, 0, beat * 2.8f * (1f - progress * .5f));
            }
        }

        private void ResetPose()
        {
            actionKind = null;
            playerVisual.localPosition = Vector3.zero;
            playerVisual.localRotation = Quaternion.identity;
            leftLeg.localRotation = rightLeg.localRotation = Quaternion.identity;
            leftArm.localRotation = rightArm.localRotation = Quaternion.identity;
            fishingRod.gameObject.SetActive(false);
            actionSpark.gameObject.SetActive(false);
            HotoTarget tree = FindTarget("Wood");
            if (tree != null && tree.AnimatedVisual != null) tree.AnimatedVisual.localRotation = Quaternion.identity;
        }

        internal HotoTarget FindTarget(string kind)
        {
            foreach (HotoTarget target in targets) if (target.Kind == kind) return target;
            return null;
        }

        private void AnimateWalk()
        {
            if (characterFrames != null && characterFrames.Ready)
            {
                playerVisual.localRotation = Quaternion.identity;
                playerVisual.localPosition = Vector3.zero;
                playerVisual.localScale = new Vector3(facing, 1, 1);
                characterFrames.Tick(move.sqrMagnitude > .0025f, Time.unscaledDeltaTime);
                return;
            }
            if (fishingRod.gameObject.activeSelf || actionSpark.gameObject.activeSelf || Mathf.Abs(playerVisual.localEulerAngles.z) > .01f)
                ResetPose();
            float speed = move.magnitude;
            if (speed > .05f) walkClock += Time.unscaledDeltaTime * 10f;
            float stride = speed > .05f ? Mathf.Sin(walkClock) : 0;
            playerVisual.localScale = new Vector3(facing, 1, 1);
            playerVisual.localPosition = new Vector3(0, Mathf.Abs(stride) * .055f, 0);
            leftLeg.localRotation = Quaternion.Euler(0, 0, stride * 20);
            rightLeg.localRotation = Quaternion.Euler(0, 0, -stride * 20);
            leftArm.localRotation = Quaternion.Euler(0, 0, -stride * 15);
            rightArm.localRotation = Quaternion.Euler(0, 0, stride * 15);
        }

        private void AnimateLiving()
        {
            float breath = Mathf.Sin(animationClock * 1.8f);
            motherChest.localScale = new Vector3(1.40f, .60f * 114f / 48f + breath * .025f, 1);
            if (activeInterior == interior)
                hearthFire.sprite = fireFrames[Mathf.FloorToInt(animationClock * 10f) % fireFrames.Length];
            if (activeInterior == interior && shownLevel == 0)
            {
                // From the stained beam to the surface of the pail at source pixel (56, 260).
                float phase = weatherVisuals.RainStrength > .1f ? Mathf.Repeat(animationClock, 2.6f) : 2.6f;
                float fall = Mathf.Clamp01(phase / .86f);
                roofDrop.localPosition = new Vector2(-6.56f, Mathf.Lerp(4.64f, .90f, fall * fall));
                roofDrop.localScale = fall < 1 ? new Vector3(.054f, .06f + .065f * fall, 1) : Vector3.zero;
                float splash = Mathf.Clamp01((phase - .86f) / .34f);
                pailRipple.localScale = splash < 1 ? new Vector3(.38f, .091f, 1) * splash : Vector3.zero;
            }
            motherHead.localPosition = motherHeadRest + new Vector3(0, breath * .007f, 0);
            motherFace.sprite = A.Art("mom_bed_" + (Mathf.FloorToInt(animationClock / .18f) % 8).ToString("00"));
            AnimateHealthyMother();
            if (!inside) AnimateChimneySmoke();
            AnimateVillagers();
            if (!inside)
            {
                float hour = Mathf.Repeat(game.State.totalMinutes / 60f, 24);
                shore.Animate(animationClock);
                var gull = shore.Gulls[Mathf.FloorToInt(animationClock / 4) % shore.Gulls.Count];
                animalAudio.Play(AnimalSound.Gull, gull.transform, 8.6f, idle: true);
                Dolphins.Animate(animationClock, animalAudio);
                wildlife.Animate(hour, Time.unscaledDeltaTime, playerBody.position, game.WorldRunning);
                owl.Animate(hour, Time.unscaledDeltaTime, animalAudio);
            }
        }

        private void AnimateChimneySmoke()
        {
            for (int i = 0; i < chimneySmoke.Count; i++)
            {
                float t = Mathf.Repeat(animationClock * .12f + i * .24f, 1);
                Transform puff = chimneySmoke[i];
                float chimneyTop = shownLevel == 0 ? 3.70f : shownLevel == 1 ? 4.24f : 4.54f;
                puff.localPosition = new Vector3(1.72f + Mathf.Sin(t * 3 + i) * .12f, chimneyTop + t * 1.25f, 0);
                puff.localScale = new Vector3(.16f + t * .35f, .10f + t * .23f, 1);
                var renderer = puff.GetComponent<SpriteRenderer>();
                renderer.color = A.Hex(0xe4dfc5, (1 - t) * .25f);
            }
        }

        private void AnimateVillagers()
        {
            for (int i = 0; i < villagers.Count; i++)
            {
                var resident = villagers[i];
                if (!resident.renderer.enabled || !resident.renderer.gameObject.activeInHierarchy) continue;
                bool talking = game.ActivePanel == resident.kind &&
                    (game.Mode == GameMode.Modal || game.Mode == GameMode.Action);
                int frame = Mathf.FloorToInt((animationClock + i * .37f) / (talking ? .14f : .22f)) % resident.frameCount;
                resident.renderer.sprite = A.Art(resident.art + (talking ? "_talk_" : "_idle_") + frame.ToString("00"));
            }
        }

        private void RegisterVillager(SpriteRenderer resident, string role, string kind, int frameCount)
        {
            villagers.Add((resident, "npc_" + role, kind, frameCount));
        }

        private void AnimateHealthyMother()
        {
            float phase = Mathf.Repeat(animationClock, MotherIdleEnds[MotherIdleEnds.Length - 1]);
            for (int i = 0; i < MotherIdleEnds.Length; i++)
                if (phase < MotherIdleEnds[i]) { healthyMotherArt.sprite = motherIdleFrames[i]; break; }
        }

        private void UpdateMother()
        {
            bool cured = game.State.cured;
            motherFace.gameObject.SetActive(!cured);
            motherChest.gameObject.SetActive(!cured);
            bedsideMotherTarget.enabled = !cured;
            healthyMotherTarget.enabled = cured;
            bool outside = game.Sim.MotherOutside;
            Transform parent = outside ? outdoor : interior;
            if (healthyMother.parent != parent) healthyMother.SetParent(parent, false);
            healthyMother.localPosition = outside ? new Vector2(3.6f, -1.2f) : new Vector2(2.2f, -.6f);
            healthyMother.Find("Visual").GetComponent<SortingGroup>().sortingOrder = DepthOrder(healthyMother.localPosition.y);
            healthyMother.gameObject.SetActive(cured);
        }

        internal static int DepthOrder(float feetY) => 100 - Mathf.RoundToInt(feetY * 30f);

        private void BuildCamera()
        {
            Camera[] old = FindObjectsByType<Camera>();
            foreach (Camera camera in old) camera.gameObject.SetActive(false);
            Transform obj = A.Root("World Camera", transform, Vector2.zero);
            obj.tag = "MainCamera";
            worldCamera = obj.gameObject.AddComponent<Camera>();
            worldCamera.orthographic = true;
            worldCamera.orthographicSize = 5.4f;
            worldCamera.allowMSAA = false;
            worldCamera.allowHDR = false;
            worldCamera.clearFlags = CameraClearFlags.SolidColor;
            worldCamera.backgroundColor = A.Hex(0xdde9d7);
            worldCamera.nearClipPlane = .1f;
            worldCamera.farClipPlane = 100f;
            obj.gameObject.AddComponent<AudioListener>();
        }

        private void UpdateCamera(bool immediate)
        {
            float halfWidth = worldCamera.orthographicSize * worldCamera.aspect;
            float x = inside
                ? (halfWidth >= 7.68f ? 0 : Mathf.Clamp(player.position.x, -7.68f + halfWidth, 7.68f - halfWidth))
                : Mathf.Clamp(player.position.x, OutdoorMinX + halfWidth, OutdoorMaxX - halfWidth);
            Vector3 target = new Vector3(x, .95f, -10);
            worldCamera.transform.position = immediate ? target : Vector3.Lerp(worldCamera.transform.position, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 7f));
        }

        public static Color SkyTint(float hour)
        {
            float[] hours = { 0, 5, 7, 11, 16, 18, 20, 24 };
            Color[] colors = { A.Hex(0x7887ae), A.Hex(0x8995b4), A.Hex(0xf5dcb5), Color.white,
                A.Hex(0xfff1d6), A.Hex(0xe5b9a9), A.Hex(0x7887ae), A.Hex(0x7887ae) };
            hour = Mathf.Repeat(hour, 24);
            for (int i = 0; i < hours.Length - 1; i++)
                if (hour <= hours[i + 1])
                    return Color.Lerp(colors[i], colors[i + 1], Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hours[i], hours[i + 1], hour)));
            return colors[0];
        }

        private void BuildCelestialSky((SpriteRenderer west, SpriteRenderer east) clouds)
        {
            const float discToSprite = 64f / 42f;
            sun = A.Illustration("Moving Sun", outdoor, Vector2.zero, Vector2.one * (.72f * discToSprite), "sky_sun", -1050);
            moon = A.Illustration("Night Moon", outdoor, Vector2.zero, Vector2.one * (.55f * discToSprite), "sky_moon", -1050);
            weatherVisuals = new HotoWeatherVisuals(outdoor, interior, bankInterior, clouds);
            for (int i = 0; i < 22; i++)
            {
                var star = A.Shape("Night Star " + i, outdoor, Vector2.zero, Vector2.one * (i % 3 == 0 ? .035f : .022f), 0xe2e5de, -1051, "Diamond");
                stars.Add(star);
            }
            worldTint = A.Shape("Atmosphere", transform, Vector2.zero, Vector2.one, 0x253756, 900, "Square", 0);
        }

        private static float SmoothRange(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        internal float RestFade { get; set; }

        private void UpdateDaylight(float delta = 0)
        {
            float hour = Mathf.Repeat(game.State.totalMinutes / 60f, 24);
            weatherVisuals.Advance(game.State, delta);
            float rain = weatherVisuals.RainStrength;
            Color tint = SkyTint(hour) * Color.Lerp(Color.white, A.Hex(0xb0c4cd), rain);
            foreach (SpriteRenderer renderer in sky) renderer.color = tint;
            float night = 1 - SmoothRange(5, 8, hour) + SmoothRange(17, 21, hour);
            night = Mathf.Clamp01(night);
            float sunset = Mathf.Exp(-Mathf.Pow((hour - 18f) / 1.7f, 2));
            Color atmosphere = Color.Lerp(A.Hex(0x273a64), A.Hex(0xc58665), sunset);
            atmosphere.a = inside ? .07f * night : .25f * night + .06f * sunset;
            if (!inside) atmosphere = Color.Lerp(atmosphere, A.Hex(0x405d72, .24f), .68f * rain);
            if (activeInterior == bankInterior)
            {
                bool open = game.Sim.ShopOpen("Banker");
                bankLobby.sprite = open ? litLobby : unlitLobby;
                if (!open) atmosphere = A.Hex(0x101a33, Mathf.Lerp(.26f, .56f, night));
            }
            worldTint.color = Color.Lerp(atmosphere, A.Hex(0x040815, .92f), RestFade);
            worldTint.transform.position = new Vector3(worldCamera.transform.position.x, worldCamera.transform.position.y, 0);
            worldTint.transform.localScale = new Vector3(worldCamera.orthographicSize * worldCamera.aspect * 2.1f, worldCamera.orthographicSize * 2.1f, 1);
            worldCamera.backgroundColor = Color.Lerp(A.Hex(0xdde9d7), A.Hex(0x738198), night);
            bool day = hour >= 6 && hour < 19;
            sun.enabled = day;
            float arc = Mathf.InverseLerp(6, 19, hour);
            float halfWidth = worldCamera.orthographicSize * worldCamera.aspect;
            float sunTravel = Mathf.Min(6, halfWidth * .77f);
            sun.transform.position = new Vector3(worldCamera.transform.position.x + Mathf.Lerp(-sunTravel, sunTravel, arc), 3.1f + Mathf.Sin(arc * Mathf.PI) * 2.4f, 0);
            Color sunlight = Color.Lerp(A.Hex(0xfdb782), Color.white, Mathf.Sin(arc * Mathf.PI));
            sunlight.a = SmoothRange(6, 6.75f, hour) * (1 - SmoothRange(18, 19, hour));
            float discVisibility = Mathf.Lerp(1, .16f, rain);
            sunlight.a = Mathf.Lerp(.22f, 1, sunlight.a) * discVisibility;
            sun.color = sunlight;
            moon.enabled = !day;
            float moonFade = hour < 6 ? 1 - SmoothRange(4.5f, 6, hour) : SmoothRange(19, 20, hour);
            moon.color = new Color(1, 1, 1, Mathf.Lerp(.18f, 1, moonFade) * discVisibility);
            float moonArc = Mathf.Repeat(hour - 19, 24) / 11f;
            float moonTravel = Mathf.Min(5, halfWidth * .72f);
            moon.transform.position = new Vector3(worldCamera.transform.position.x + Mathf.Lerp(-moonTravel, moonTravel, moonArc), 3.1f + Mathf.Sin(moonArc * Mathf.PI) * 2.3f, 0);
            float daylight = SmoothRange(5.5f, 6.5f, hour) * (1 - SmoothRange(18.5f, 19.5f, hour));
            if (activeInterior == interior)
            {
                nightWindow.color = new Color(1, 1, 1, 1 - daylight * (1 - .32f * rain));
                if (shownLevel == 2)
                {
                    wallHour.localRotation = Quaternion.Euler(0, 0, -30f * hour);
                    wallMinute.localRotation = Quaternion.Euler(0, 0, -360f * hour);
                    wallPendulum.localRotation = Quaternion.Euler(0, 0, 12f * Mathf.Sin(animationClock * Mathf.PI));
                }
            }
            weatherVisuals.Render(game, worldCamera, inside, daylight, delta);
            if (!inside) fireflies.Render(hour, animationClock, rain);
            for (int i = 0; i < stars.Count; i++)
            {
                SpriteRenderer star = stars[i];
                star.transform.position = new Vector3(worldCamera.transform.position.x - 8 + (i * 3.71f % 16), 3.8f + (i * .73f % 2.1f), 0);
                star.color = new Color(.88f, .9f, .88f, SmoothRange(.6f, 1, night) * .65f * discVisibility);
            }
        }

        private Transform Entity(string name, Transform zone, Vector2 foot, bool collision = false, Vector2 size = default)
        {
            Transform entity = A.Root(name, zone, foot);
            Transform visual = A.Root("Visual", entity, Vector2.zero);
            SortingGroup group = visual.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = DepthOrder(foot.y);
            if (collision) AddFootCollider(entity, size == Vector2.zero ? new Vector2(.5f, .35f) : size);
            return entity;
        }

        private static BoxCollider2D AddFootCollider(Transform root, Vector2 size)
        {
            BoxCollider2D collider = root.gameObject.AddComponent<BoxCollider2D>();
            collider.size = size;
            collider.offset = new Vector2(0, size.y * .5f);
            return collider;
        }

        private HotoTarget Target(string kind, string display, Transform root, Vector2 anchor, float labelHeight = 1.9f, bool automaticHighlight = true)
        {
            HotoTarget target = root.gameObject.AddComponent<HotoTarget>();
            target.Kind = kind;
            target.DisplayName = HotoWorldText.Interaction(kind);
            target.Anchor = anchor;
            target.AnimatedVisual = root.Find("Visual");
            if (automaticHighlight && target.AnimatedVisual != null)
                target.ConfigureHighlight(target.AnimatedVisual.GetComponentsInChildren<SpriteRenderer>());
            target.Label = A.Label(target.DisplayName, root, new Vector2(0, labelHeight), .15f);
            // Context is shown once in the HUD, instead of text floating over every object.
            target.Label.gameObject.SetActive(false);
            targets.Add(target);
            return target;
        }

        private void GroundBoundaries(Transform zone, float minX, float maxX)
        {
            Transform root = A.Root("Ground Collision Bounds", zone, Vector2.zero);
            Wall(root, new Vector2((minX + maxX) / 2, GroundMinY - .35f), new Vector2(maxX - minX + 2, .5f));
            Wall(root, new Vector2((minX + maxX) / 2, GroundMaxY + .35f), new Vector2(maxX - minX + 2, .5f));
            Wall(root, new Vector2(minX - .35f, -1), new Vector2(.5f, 6));
            Wall(root, new Vector2(maxX + .35f, -1), new Vector2(.5f, 6));
        }

        private static void Wall(Transform parent, Vector2 position, Vector2 size)
        {
            Transform wall = A.Root("Boundary", parent, position);
            BoxCollider2D collider = wall.gameObject.AddComponent<BoxCollider2D>();
            collider.size = size;
        }

        private void BuildOutdoor()
        {
            Transform scenery = A.Root("Distant Landscape", outdoor, Vector2.zero);
            OutdoorIllustration("Coastal Skyscape", scenery, 4, 9, "landscape_sky_clear", -1100, true);
            var clouds = OutdoorIllustration("Coastal Clouds", scenery, 4, 9, "landscape_clouds", -1025, true);
            OutdoorIllustration("Coast, Forest & Mountain Panorama", scenery, 3, 7, "world_landscape", -1000, true);
            OutdoorIllustration("Meadow & Worn Footpath", outdoor, -2.375f, 6.25f, "ground", -880, false);
            GroundBoundaries(outdoor, OutdoorMinX, OutdoorMaxX);
            var beachZone = A.Root("Beach", outdoor, Vector2.zero);
            var forestZone = A.Root("Forest", outdoor, Vector2.zero);
            var homeZone = A.Root("Home Exterior", outdoor, Vector2.zero);
            var townZone = A.Root("Town", outdoor, Vector2.zero);
            BuildBeach(beachZone);
            BuildForest(forestZone);
            BuildHome(homeZone);
            BuildTown(townZone);
            animalAudio = new HotoWildlifeAudio(outdoor, game.Sounds);
            wildlife = new HotoWildlife(outdoor, game.Config.movementSpeed, animalAudio);
            float[] meadowPatches = { -20.2f, -18.4f, -15.1f, -12.8f, -9.2f, -7.15f, -3.4f, -.8f,
                2.4f, 4.8f, 7.8f, 10.2f, 13.9f, 16.2f, 20.7f, 23.4f, 27.5f, 29.2f };
            string[] meadowPlants = { "fern", "wild_daisies", "coastal_heather", "wild_daisies", "fern" };
            for (int i = 0; i < meadowPatches.Length; i++)
            {
                float groundY = -2.90f - i % 3 * .26f;
                GroundPlant(outdoor, new Vector2(meadowPatches[i], groundY), meadowPlants[i % meadowPlants.Length], .76f + i % 4 * .10f);
            }
            BuildCelestialSky(clouds);
        }

        private (SpriteRenderer, SpriteRenderer) OutdoorIllustration(string name, Transform parent, float y, float height, string art, int order, bool tint)
        {
            const float span = 64;
            const float centerX = -1;
            var size = new Vector2(span, height);
            var original = A.Illustration(name, parent, new Vector2(centerX, y), size, art, order);
            // The east bank lane continues past the original texture edge at x=31.
            // Reflect the edge texels to keep the join continuous at the original pixel scale.
            var extension = A.Illustration(name + " / East Extension", parent, new Vector2(centerX + span, y), size, art, order);
            extension.flipX = true;
            if (tint)
            {
                sky.Add(original);
                sky.Add(extension);
            }
            return (original, extension);
        }

        private static void GroundPlant(Transform zone, Vector2 foot, string art, float width)
        {
            float height = width * 40f / 64f;
            Vector2 centre = foot + Vector2.up * (height * (36f / 40f - .5f));
            A.Illustration("Ground plant / " + art, zone, centre, new Vector2(width, height), art, -740);
        }

        private static SpriteRenderer GroundShadow(string name, Transform visual, Vector2 contact, Vector2 size,
            int order, float opacity = .25f)
        {
            return A.Shape(name, visual, contact - Vector2.up * (.5f * size.y), size,
                0x34432f, order, "ContactShadow", opacity);
        }

        private void BuildBeach(Transform zone)
        {
            A.Illustration("Shell Sand & Dune Edge", zone, new Vector2(-26.6f, -2.1f), new Vector2(12.8f, 6f), "beach_sand", -875);
            shore = new HotoShore(zone);
            Dolphins = new HotoDolphins(zone);
            sky.Add(shore.Surf);
            sky.AddRange(shore.Gulls);
            SolidProp(zone, "Headland Rocks", new Vector2(-21.95f, -.05f), new Vector2(2.56f, 1.56f), "shore_rocks");
            Transform pier = Entity("Fishing Pier", zone, new Vector2(-27.5f, -.6f));
            pier.Find("Visual").GetComponent<SortingGroup>().sortingOrder = -850;
            A.Illustration("Pier Water Pilings", pier.Find("Visual"), new Vector2(0, .65f), new Vector2(4.48f, 3.2f), "pier_front", 0);
            A.Illustration("Timber Pier Deck", pier.Find("Visual"), new Vector2(0, .65f), new Vector2(4.48f, 3.2f), "pier", 1);
            for (int side = -1; side <= 1; side += 2)
            {
                var rail = A.Root("Pier Side Rail", pier, Vector2.zero).gameObject.AddComponent<PolygonCollider2D>();
                rail.points = new[] { new Vector2(side * 1.87f, -.38f), new Vector2(side * .99f, 1.8f), new Vector2(side * 1.12f, 1.8f), new Vector2(side * 2f, -.38f) };
                Wall(pier, new Vector2(side * 1.82f, -.43f), new Vector2(.18f, .22f));
            }
            Target("Fish", "Fishing spot", pier, new Vector2(0, .05f), 1.05f);
            Transform basket = Entity("Fishing Basket", zone, new Vector2(-24.65f, -.9f), true, new Vector2(.87f, .46f));
            A.Illustration("Woven Catch Hamper", basket.Find("Visual"), new Vector2(0, .4752f), new Vector2(1.32f, 1.08f), "fishbasket", 1);
            GroundShadow("Ground Contact Shadow", basket.Find("Visual"), Vector2.zero, new Vector2(.88f, .12f), -1);
            SolidProp(zone, "Beach Supply Crate", new Vector2(-24f, -.16f), new Vector2(1.32f, 1.11f), "crate");
            SolidProp(zone, "Salt Worn Cask", new Vector2(-25f, .04f), new Vector2(.96f, 1.32f), "barrel");
            GroundPlant(zone, new Vector2(-20.62f, -.75f), "coastal_heather", .95f);
            A.Illustration("Foreground Shore Stones", zone, new Vector2(-30.8f, -3.65f), new Vector2(2.3f, 1.40f), "shore_rocks", 240);
        }

        private void BuildForest(Transform zone)
        {
            A.Illustration("Woodland Grass Verge", zone, new Vector2(-14f, .75f), new Vector2(15f, 1f), "forest_verge", -870);
            var perches = new Transform[2];
            for (int i = 0; i < 7; i++)
            {
                float x = -19.5f + i * 1.85f;
                Transform tree = Tree(zone, new Vector2(x, .40f + i % 3 * .03f), .9f + i % 3 * .14f);
                if (i == 1) perches[0] = BuildOwlPerch(tree, 1);
                if (i == 4) perches[1] = BuildOwlPerch(tree, -1);
            }
            owl = new HotoOwl(zone, perches);
            Transform mainTree = Tree(zone, new Vector2(-13.7f, -.4f), 1.2f);
            Target("Wood", "Chop wood", mainTree, new Vector2(0, -.75f), 2.9f);
            Transform logs = Entity("Gathered Wood", zone, new Vector2(-11.5f, -.15f), true, new Vector2(1.3944f, .42f));
            Transform logVisual = logs.Find("Visual");
            GroundShadow("Ground Contact Shadow", logVisual, Vector2.zero, new Vector2(1.26f, .12f), -1);
            // Source y=72.5 is the common contact line of all three bottom logs.
            A.Illustration("Gathered Wood Art", logVisual, new Vector2(0, .4875f), new Vector2(1.68f, 1.2f), "forest_logs", 1);
        }

        private Transform BuildOwlPerch(Transform tree, int side)
        {
            Transform visual = tree.Find("Visual");
            var branch = A.Illustration("Owl Perch Branch", visual, new Vector2(side * .46f, 1.06f),
                new Vector2(50, 32) / 48f, "oak_owl_perch", 2);
            branch.flipX = side < 0;
            // The branch's top rim is at source row 9, around x=31.
            return A.Root("Owl Perch", visual, new Vector2(side * (.46f + 6f / 48f), 1.06f + 7f / 48f));
        }

        private Transform Tree(Transform parent, Vector2 position, float scale)
        {
            Transform root = Entity("Woodland Tree", parent, position);
            // The root flare is right of the sprite centre and reaches past its anchor.
            var footprint = root.gameObject.AddComponent<BoxCollider2D>();
            footprint.size = new Vector2(.91f, .29f) * scale;
            footprint.offset = new Vector2(.10f, .055f) * scale;
            Transform v = root.Find("Visual");
            v.localScale = new Vector3(scale, scale, 1);
            v.GetComponent<SortingGroup>().sortingOrder = DepthOrder(position.y - .09f * scale);
            int variant = Mathf.RoundToInt(Mathf.Abs(position.x) * 10f) % 2;
            A.Illustration("Oak / Original Pixel Illustration", v, new Vector2(0, 2.09f), new Vector2(3.33f, 4.58f), "tree" + variant, 1);
            return root;
        }

        private void BuildHome(Transform zone)
        {
            Transform home = Entity("Family Home", zone, new Vector2(.1f, -.12f));
            houseFootprint = home.gameObject.AddComponent<BoxCollider2D>();
            houseFootprint.offset = new Vector2(0, .40f);
            houseFootprint.size = new Vector2(4.88f, .90f);
            outdoorBuildingFootprints.Add(houseFootprint);
            Transform roofClearance = A.Root("Cottage Roof Clearance", home, Vector2.zero);
            cottageRoofClearance = roofClearance.gameObject.AddComponent<BoxCollider2D>();
            outdoorBuildingFootprints.Add(cottageRoofClearance);
            Transform v = home.Find("Visual");
            v.GetComponent<SortingGroup>().sortingOrder = -500;
            houseShadow = GroundShadow("Cottage Ground Shadow", v, Vector2.zero, new Vector2(4.72f, .18f), -5, .29f);
            // The lowest course of foundation meets the lawn at source row 245.
            houseFacade = A.Illustration("Cedar Cottage / Condition", v, new Vector2(0, 2.34f), new Vector2(7.68f, 5.12f), "house0", 0);
            for (int i = 0; i < 4; i++)
                chimneySmoke.Add(A.Shape("Chimney Smoke", v, new Vector2(1.72f, 4.2f), new Vector2(.2f, .12f), 0xe4dfc5, -1, "Circle", .2f).transform);
            Transform door = Entity("Front Door Interaction", zone, new Vector2(0, -.1f));
            Target("DoorEnter", "Enter home", door, new Vector2(0, -.45f), .3f).ConfigureHighlight(new[] { houseFacade });
            houseLabel = A.Label("OUR HOME", zone, new Vector2(.1f, 4.7f), .26f, 0x53604b);
            houseLabel.gameObject.SetActive(false);
            for (int side = -1; side <= 1; side += 2)
            {
                string fenceSide = side < 0 ? "Left" : "Right";
                Vector2 treeFoot = side < 0 ? new Vector2(-5.95f, -.37f) : new Vector2(7.5f, -.46f);
                Transform gardenTree = Tree(zone, treeFoot, side < 0 ? 1.12f : 1.18f);
                gardenTree.name = "Cottage Garden Tree " + fenceSide;
                Transform fence = A.Root("Cottage Garden Fence " + fenceSide, zone, new Vector2(side * 5.15f, .42f));
                // Match the buried post contact line, not the transparent image edge.
                A.Illustration("Joined Cedar Rails", fence, new Vector2(0, .6975f), new Vector2(3.6f, 1.62f),
                    side < 0 ? "garden_fence_left" : "garden_fence_right", -540);
                Wall(fence, new Vector2(-.03f, .04f), new Vector2(3.36f, .18f));
                Transform pot = Entity("Home Flowerpot", zone, new Vector2(side * 2.8f, -.40f), true, new Vector2(.58f, .26f));
                Transform potVisual = pot.Find("Visual");
                GroundShadow("Ground Contact Shadow", potVisual, Vector2.zero, new Vector2(.48f, .09f), -1);
                A.Illustration("Potted Wildflowers", potVisual, new Vector2(0, .5f), new Vector2(.85f, 1.13f), "pot", 1);
                healthyPlants.Add(pot);
            }
            GroundPlant(zone, new Vector2(-6.65f, -.28f), "wild_daisies", 1.12f);
            BuildLoanShark(zone);
            GroundPlant(zone, new Vector2(-4.2f, -.63f), "fern", .86f);
            GroundPlant(zone, new Vector2(8.63f, -.59f), "coastal_heather", 1.07f);
            Transform bench = Entity("Free Rest Bench", zone, new Vector2(5.5f, -.1f), true, new Vector2(1.7f, .32f));
            GroundShadow("Ground Contact Shadow", bench.Find("Visual"), Vector2.zero, new Vector2(1.7f, .11f), -1);
            A.Illustration("Timber Garden Bench", bench.Find("Visual"), new Vector2(0, .776f), new Vector2(2.304f, 1.664f), "bench", 1);
            Target("Rest", "Rest", bench, new Vector2(0, -.7f), 1.3f);
        }

        private void BuildLoanShark(Transform zone)
        {
            // Match the supplied screenshot's foot position against the garden fence and player sprite.
            var actor = Entity("Loan Shark", zone, new Vector2(-7.24f, -.043f), true, new Vector2(.54f, .29f));
            var visual = actor.Find("Visual");
            GroundShadow("Ground Contact Shadow", visual, Vector2.zero, new Vector2(.88f, .14f), -1);
            const float scale = 1.92f / 208;
            // Every supplied pose shares the same (88, 200) sole anchor in the 176Ã—208 frame.
            var sprite = A.Illustration("Loan Shark Sprite", visual, new Vector2(0, 96) * scale,
                new Vector2(176, 208) * scale, "npc_loan_shark_idle_00", 1);
            RegisterVillager(sprite, "loan_shark", "LoanShark", 6);
            Target("LoanShark", "Talk to Loan Shark", actor, new Vector2(0, -.60f));
        }

        private void BuildTown(Transform zone)
        {
            A.Illustration("Village Worn Cobbles", zone, new Vector2(23.56f, -1.4f), new Vector2(29.60f, 3.6f), "village_cobbles", -865);
            Stall(zone, new Vector2(12, .15f), "Merchant", "market", "merchant", "MARKET");
            Stall(zone, new Vector2(19, .15f), "Clinic", "clinic", "healer", "CLINIC");
            Stall(zone, new Vector2(26, .15f), "Job", "workshop", "carpenter", "WORKSHOP");
            BuildBankExterior(zone);
            ClinicGroundProp(zone, "Clinic Herb Planter", new Vector2(16.92f, -.28f), new Vector2(.96f, 1.28f), "clinic_herb_pot");
            ClinicGroundProp(zone, "Clinic Medical Chest", new Vector2(20.94f, -.28f), new Vector2(.96f, .96f), "clinic_medical_chest");
            BuildBunting(zone, 0, new Vector2(13.98f, 2.59f), new Vector2(16.94f, 3.32f));
            BuildBunting(zone, 1, new Vector2(21.20f, 3.32f), new Vector2(24.12f, 2.62f));
            for (int i = 0; i < 2; i++)
            {
                float x = 15.5f + i * 7;
                SolidProp(zone, "Village Garden Pot", new Vector2(x, .35f), new Vector2(.96f, 1.28f), "pot");
            }
        }

        private void ClinicGroundProp(Transform zone, string name, Vector2 foot, Vector2 size, string art)
        {
            Transform prop = Entity(name, zone, foot, true, new Vector2(.72f, .28f));
            Transform visual = prop.Find("Visual");
            GroundShadow("Ground Contact Shadow", visual, Vector2.zero, new Vector2(.68f, .10f), -1);
            A.Illustration(name + " Art", visual, new Vector2(0, size.y * .5f), size, art, 1);
        }

        private void BuildBunting(Transform zone, int index, Vector2 left, Vector2 right)
        {
            // Each upright sprite has endpoint texels in columns 0 and 191,
            // on rows 5 and 52. Their midpoint is 29 pixels from the top.
            float width = (right.x - left.x) * 192f / 191f;
            float height = Mathf.Abs(right.y - left.y) * 84f / 47f;
            Vector2 centre = (left + right) * .5f - Vector2.up * (height * (.5f - 29f / 84f));
            A.Illustration("Village Bunting " + index, zone, centre, new Vector2(width, height), index == 0 ? "bunting" : "bunting_east", -550);
            var fastenerSize = new Vector2(.145f, .145f);
            A.Illustration("Bunting Attachment " + index + " Left", zone, left, fastenerSize, "bunting_fastener", 20);
            A.Illustration("Bunting Attachment " + index + " Right", zone, right, fastenerSize, "bunting_fastener", 20);
        }

        private void Stall(Transform zone, Vector2 position, string kind, string building, string role, string sign)
        {
            Transform stall = Entity(kind + " Counter", zone, position);
            Transform v = stall.Find("Visual");
            float counterFoot = building == "market" ? -.06f : building == "clinic" ? -.10f : -.12f;
            float footprintLeft = building == "clinic" ? -2.16f : -2.48f;
            float footprintRight = building == "market" ? 2.51f : building == "clinic" ? 2.16f : 1.74f;
            var footprint = stall.gameObject.AddComponent<BoxCollider2D>();
            footprint.offset = new Vector2((footprintLeft + footprintRight) * .5f, (counterFoot + .56f) * .5f);
            footprint.size = new Vector2(footprintRight - footprintLeft, .56f - counterFoot);
            outdoorBuildingFootprints.Add(footprint);
            if (building == "workshop")
                Wall(stall, new Vector2(1.98f, .40f), new Vector2(.48f, .32f));
            GroundShadow("Building Ground Shadow", v, new Vector2(0, counterFoot), new Vector2(3.56f, .09f), -5, .20f);
            A.Illustration(kind + " Timber Building", v, new Vector2(0, 2.35f), new Vector2(5.12f, 4.96f), "town_" + building + "_back", 0);
            // Fit each supplied owner to its service opening. The market owner
            // sits beneath the actual cloth edge with her full hair and upper
            // body visible above the lower counter.
            bool workshopOwner = role == "carpenter";
            float ownerHeight = workshopOwner ? 1.49f : role == "merchant" ? 1.30f : 1.42f;
            var resident = A.Illustration(kind + " Villager", v, new Vector2(role == "healer" ? 0 : .18f, ownerHeight),
                workshopOwner ? new Vector2(1.735f, 2.05f) : new Vector2(1.63f, 1.92f), "npc_" + role, 1);
            RegisterVillager(resident, role, kind, 8);
            A.Illustration(kind + " Foreground Roof", v, new Vector2(0, 2.35f), new Vector2(5.12f, 4.96f), "town_" + building + "_roof", 2);
            A.Illustration(kind + " Handcrafted Counter", v, new Vector2(0, .70f), new Vector2(5.12f, 1.68f), "town_" + building + "_front", 2);
            // A physical plaque replaces the former floating caption.
            TextMesh plaque = A.Label(sign, v, new Vector2(building == "clinic" ? 0 : .02f, building == "market" ? 2.56f : building == "clinic" ? 2.65f : 2.67f), .10f, 0x4b573a, 3);
            plaque.gameObject.name = kind + " Shop Plaque";
            // Business-specific produce, herbs/medical bag or lumber/trestle stock
            // is authored into the foreground layer rather than reused crates/casks.
            Target(kind, sign, stall, new Vector2(0, -.8f), 3.4f);
            BuildShopHours(zone, position + new Vector2(3.25f, -.60f), kind);
        }

        private void BuildShopHours(Transform zone, Vector2 foot, string kind)
        {
            Transform sign = Entity(kind + " Hours Sign", zone, foot, true, new Vector2(.95f, .24f));
            Transform notice = A.Root(kind + " Hours Plaque", sign.Find("Visual"), Vector2.zero);
            GroundShadow("Sign Ground Shadow", notice, Vector2.zero, new Vector2(1.08f, .10f), -2);
            uint ink;
            if (kind == "Merchant")
            {
                // Textured wood, chalk and fabric, with the produce emblem
                // centred in the upper panel and clear of the striped cap.
                A.Illustration("Timber Frame", notice, new Vector2(0, 1), new Vector2(1.44f, 2), "market_hours", 1);
                ink = 0xeee0b9;
            }
            else if (kind == "Clinic")
            {
                // Painted frame, enamel face and centred ceramic emblem; the
                // lower panel remains clear for the live operating-hours text.
                A.Illustration("Timber Frame", notice, new Vector2(0, 1), new Vector2(1.44f, 2), "clinic_hours", 1);
                ink = 0x425c4c;
            }
            else if (kind == "Banker")
            {
                A.Illustration("Timber Frame", notice, new Vector2(0, 1), new Vector2(1.44f, 2), "bank_hours", 1);
                ink = 0x4e5444;
            }
            else
            {
                // The wooden board hangs from two iron links on a grounded
                // timber frame; its lower panel stays clear for live hours.
                A.Illustration("Timber Frame", notice, new Vector2(0, 1), new Vector2(1.44f, 2), "workshop_hours", 1);
                ink = 0x4e432f;
            }
            foreach (float x in new[] { -.49f, .49f })
                A.Shape("Iron Nail", notice, new Vector2(x, 1.05f), new Vector2(.035f, .035f), 0x545447, 8, "Circle");
            float hoursHeight = kind == "Merchant" ? .64f : kind == "Banker" ? .68f : kind == "Job" ? .72f : .77f;
            TextMesh hours = A.Label(GameSimulation.HoursFor(kind).OpenNotice, notice, new Vector2(0, hoursHeight), .06f, ink, 9);
            hours.transform.localScale = Vector3.one * .64f;
            hours.lineSpacing = 1.1f;
            hours.gameObject.name = kind + " Opening Hours";
            shopHours.Add((hours, kind));
        }

        private void SolidProp(Transform zone, string name, Vector2 foot, Vector2 size, string art)
        {
            Transform prop = Entity(name, zone, foot, true, new Vector2(size.x * .83f, .42f));
            A.Illustration(name + " Art", prop.Find("Visual"), new Vector2(0, size.y * .44f), size, art, 1);
            GroundShadow("Ground Contact Shadow", prop.Find("Visual"), Vector2.down * (size.y * .04f),
                new Vector2(size.x * .72f, .11f), -1);
        }

        // All three versions of a piece share a canvas and pivot. Swapping only the
        // sprite keeps the breathing transform, highlights and interaction roots intact.
        private SpriteRenderer HomeArt(string name, Transform parent, Vector2 position, Vector2 size, string key, int order)
        {
            var renderer = A.Illustration(name, parent, position, size, key, order);
            homeArt.Add((renderer, key));
            return renderer;
        }

        private void BuildInterior()
        {
            A.Shape("Interior Backdrop", interior, new Vector2(0, 1), new Vector2(40, 20), 0x27382e, -1000);
            HomeArt("Timber Room & Woven Rug", interior, new Vector2(0, 1.62f), new Vector2(15.36f, 8.96f), "room", -900);
            nightWindow = HomeArt("Moonlit Coast", interior, new Vector2(-1.08f, 3.10f), new Vector2(2.64f, 2.24f), "home_night", -899);
            roofDrop = A.Shape("Roof Drip", interior, Vector2.zero, Vector2.zero, 0xbddbd1, -895, "Circle", .85f).transform;
            pailRipple = A.Shape("Pail Ripple", interior, new Vector2(-6.56f, .90f), Vector2.zero, 0xd3ece0, -894, "Ring").transform;
            GroundBoundaries(interior, InteriorMinX, InteriorMaxX);
            // The pail is painted into the damaged room at pixel (56, 288).
            pailBase = AddFootCollider(A.Root("Water Bucket", interior, new Vector2(-6.56f, .34f)),
                new Vector2(.66f, .52f));
            BuildRestoredFurnishings();
            homeFootprints.AddRange(new[] { pailBase, flowerpotBase, tableBase });
            BuildMom();
            BuildCooking();
            BuildSleep();
            BuildStorage();
            BuildHouseBoard();
            Transform door = Entity("Interior Exit", interior, new Vector2(0, -2.6f));
            door.Find("Visual").GetComponent<SortingGroup>().sortingOrder = -870; // A floor mat stays below actors at every depth.
            HomeArt("Door Mat", door.Find("Visual"), new Vector2(0, .05f), new Vector2(1.76f, .60f), "home_mat", -1);
            Target("DoorExit", "Go outside", door, Vector2.zero, .5f);
            interiorLabel = A.Label("HOME / INADEQUATE", interior, new Vector2(1.8f, 3.5f), .22f, 0x56604c);
            interiorLabel.gameObject.SetActive(false);
        }

        private void BuildRestoredFurnishings()
        {
            // The first repair puts the flowers on the floor at pixel (503, 291).
            // After the second repair their only footprint is the table itself.
            flowerpotBase = AddFootCollider(A.Root("Floor Flowerpot", interior, new Vector2(2.38f, .28f)),
                new Vector2(.58f, .42f));
            restoredFurnishings = A.Root("Restored Furnishings", interior, Vector2.zero);
            Transform table = A.Root("Walnut Table", restoredFurnishings, new Vector2(-.52f, .12f));
            tableBase = AddFootCollider(table, new Vector2(2.68f, .58f));
            A.Illustration("Walnut Table and Flowers", table, new Vector2(0, 1.02f),
                new Vector2(3.04f, 2.32f), "home_table", -850);

            // Dial centre (692, 124) on the 50 px/unit wall. The bob swings inside the case.
            var dial = A.Root("Walnut Wall Clock", restoredFurnishings, new Vector2(6.16f, 3.62f));
            wallHour = A.Root("Cottage Hour Hand", dial, Vector2.zero);
            wallMinute = A.Root("Cottage Minute Hand", dial, Vector2.zero);
            A.Shape("Hour", wallHour, new Vector2(0, .085f), new Vector2(.052f, .21f), 0x493121, -894);
            A.Shape("Minute", wallMinute, new Vector2(0, .12f), new Vector2(.033f, .30f), 0x433428, -893);
            A.Shape("Pin", dial, Vector2.zero, Vector2.one * .094f, 0x9e592b, -892, "Circle");
            wallPendulum = A.Root("Cottage Pendulum", dial, new Vector2(0, -.60f));
            A.Shape("Rod", wallPendulum, Vector2.down * .14f, new Vector2(.035f, .30f), 0xe2b66b, -894);
            Vector2 bob = Vector2.down * .315f;
            A.Shape("Bob Rim", wallPendulum, bob, Vector2.one * .25f, 0x9e612c, -893, "Circle");
            A.Shape("Brass Bob", wallPendulum, bob, Vector2.one * .20f, 0xe9b960, -892, "Circle");
            A.Shape("Reflection", wallPendulum, bob + new Vector2(-.035f, .04f), Vector2.one * .075f, 0xffedac, -891, "Circle");
        }

        private Transform WallFurniture(string label, Vector2 front, float width)
        {
            var item = Entity(label, interior, front);
            // Meet the back boundary so there is no walkable strip above the sprite.
            homeFootprints.Add(AddFootCollider(item, new Vector2(width, GroundMaxY + .2f - front.y)));
            return item;
        }

        private void BuildMom()
        {
            Transform mom = WallFurniture("Mom and Bed", new Vector2(-4.3f, -.25f), 3.80f);
            Transform v = mom.Find("Visual");
            v.localScale = Vector3.one * 1.35f;
            GroundShadow("Bed Contact Shadow", v, new Vector2(0, .14f), new Vector2(3.02f, .36f), -1, .55f);
            HomeArt("Mom's Headboard", v, new Vector2(-1.31f, .84f), new Vector2(.40f, 1.44f), "headboard", 0);
            HomeArt("Handmade Bed Frame", v, new Vector2(0, .65f), new Vector2(2.88f, 1.6f), "bed", 1);
            motherFace = A.Illustration("Mom Head", v, new Vector2(-.75f, 1.10f), new Vector2(1.12f, .831f), "mom_bed_00", 7);
            motherHead = motherFace.transform;
            motherHeadRest = motherHead.localPosition;
            motherChest = HomeArt("Breathing Blanket", v, new Vector2(MotherBlanketLeft + .70f, .93f), new Vector2(1.40f, .60f), "blanket", 8).transform;
            bedsideMotherTarget = Target("Mom", "Care for Mom", mom, new Vector2(0, -1.05f), 1.65f);
        }

        private void BuildHealthyMother()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            motherIdleFrames = HotoWebArt.Sheet("Characters/mom-idle");
#else
            motherIdleFrames = Resources.LoadAll<Sprite>("Characters/mom-idle");
#endif
            System.Array.Sort(motherIdleFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (motherIdleFrames.Length != 6) throw new System.InvalidOperationException("Mom's supplied idle sheet requires six imported poses.");
            healthyMother = Entity("Healthy Mom", outdoor, new Vector2(3.6f, -1.2f), true, new Vector2(.65f, .30f));
            Transform visual = healthyMother.Find("Visual");
            // The idle sheet has 513 visible pixels at 224 pixels/unit. Match the
            // stall owners' visible height (~1.72 units) without moving the foot pivot.
            visual.localScale = Vector3.one * .75f;
            A.Shape("Mom Foot Shadow", visual, new Vector2(0, .025f), new Vector2(.72f, .15f), 0x304d3a, -1, "Circle", .28f);
            healthyMotherArt = visual.gameObject.AddComponent<SpriteRenderer>();
            healthyMotherArt.sprite = motherIdleFrames[0];
            healthyMotherArt.sortingOrder = 1;
            healthyMotherTarget = Target("Mom", "Talk to Mom", healthyMother, new Vector2(0, -.55f), 2.5f);
            healthyMotherTarget.DisplayName = "Talk to Mom";
        }

        private void BuildCooking()
        {
            Transform cook = WallFurniture("Cooking Point", new Vector2(4, -.1f), 1.98f);
            Transform v = cook.Find("Visual");
            GroundShadow("Hearth Contact Shadow", v, Vector2.up * .12f, new Vector2(2.28f, .32f), -1, .54f);
            HomeArt("Stone Hearth & Pot", v, new Vector2(0, 1.22f), new Vector2(2.16f, 2.44f), "stove", 1);
            // Only the 44 x 39 firebox changes. All hearth finishes share this opening.
            var strip = A.Art("home_fire").texture;
            fireFrames = new Sprite[strip.width / 44];
            for (int i = 0; i < fireFrames.Length; i++)
                fireFrames[i] = Sprite.Create(strip, new Rect(i * 44, 0, 44, 39), Vector2.one * .5f,
                    50, 0, SpriteMeshType.FullRect);
            hearthFire = A.Shape("Firebox", v, new Vector2(0, .59f), Vector2.one, 0xffffff, 2);
            hearthFire.sprite = fireFrames[0];
            Target("Cook", "Cook a meal", cook, new Vector2(0, -.8f), 1.9f);
        }

        private void BuildSleep()
        {
            Transform bed = Entity("Child Sleeping Point", interior, new Vector2(5.45f, -2.15f), true, new Vector2(2f, .36f));
            Transform v = bed.Find("Visual");
            GroundShadow("Cot Contact Shadow", v, Vector2.up * .16f, new Vector2(2.7f, .34f), -1, .54f);
            HomeArt("Child's Headboard", v, new Vector2(1.12f, .82f), new Vector2(.40f, 1.34f), "headboard", 0).flipX = true;
            var cot = HomeArt("Child's Handmade Cot", v, new Vector2(0, .68f), new Vector2(2.50f, 1.60f), "sleepbed", 1);
            cot.flipX = true; // Pillow against the right wall; the foot points toward the exit.
            Target("Sleep", "Sleep", bed, new Vector2(-1.15f, -.35f), .95f);
        }

        private void BuildStorage()
        {
            Transform chest = Entity("Household Storage", interior, new Vector2(-3.1f, -2.15f), true, new Vector2(1.15f, .3f));
            Transform v = chest.Find("Visual");
            GroundShadow("Chest Contact Shadow", v, Vector2.up * .11f, new Vector2(1.69f, .28f), -1, .56f);
            HomeArt("Woven Supply Chest", v, new Vector2(0, .46f), new Vector2(1.56f, 1.04f), "chest", 1);
            Target("Storage", "Open Chest", chest, new Vector2(0, -.4f), 1.15f);
        }

        private void BuildHouseBoard()
        {
            Transform board = WallFurniture("Household Improvement Board", new Vector2(6.1f, -.8f), 1.48f);
            Transform v = board.Find("Visual");
            GroundShadow("Sign Contact Shadow", v, Vector2.up * .28f, new Vector2(1.30f, .24f), -1, .54f);
            HomeArt("Cottage Improvement Plan", v, new Vector2(0, .84f), new Vector2(1.52f, 1.80f), "board", 1);
            Target("House", "Improve our home", board, new Vector2(0, -.75f), 2f);
        }

        private void BuildPlayer()
        {
            player = A.Root("Child", transform, new Vector2(0, -1));
            playerBody = player.gameObject.AddComponent<Rigidbody2D>();
            playerBody.gravityScale = 0;
            playerBody.constraints = RigidbodyConstraints2D.FreezeRotation;
            playerBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            playerBody.interpolation = RigidbodyInterpolation2D.Interpolate;
            playerBody.sleepMode = RigidbodySleepMode2D.NeverSleep;
            clickPath = new HotoClickPath(playerBody, AddFootCollider(player, PlayerFootprint));
            playerVisual = A.Root("Visual", player, Vector2.zero);
            playerSort = playerVisual.gameObject.AddComponent<SortingGroup>();
            A.Shape("Foot Shadow", playerVisual, new Vector2(0, .025f), new Vector2(.65f, .18f), 0x304d3a, -3, "Circle", .3f);
            leftLeg = A.Root("Left Leg Pivot", playerVisual, new Vector2(-.13f, .36f));
            rightLeg = A.Root("Right Leg Pivot", playerVisual, new Vector2(.13f, .36f));
            A.Illustration("Left Boot & Trousers", leftLeg, new Vector2(0, -.16f), new Vector2(.28f, .40f), "leg", 0);
            A.Illustration("Right Boot & Trousers", rightLeg, new Vector2(0, -.16f), new Vector2(.28f, .40f), "leg", 1);
            body = A.Root("Body", playerVisual, new Vector2(0, .62f));
            shirt = A.Illustration("Shirt & Satchel", body, Vector2.zero, new Vector2(.56f, .64f), "body_boy", 3);
            skirt = A.Illustration("Skirt", body, new Vector2(0, -.20f), new Vector2(.64f, .36f), "skirt", 4);
            leftArm = A.Root("Left Arm Pivot", playerVisual, new Vector2(-.25f, .82f));
            rightArm = A.Root("Right Arm Pivot", playerVisual, new Vector2(.25f, .82f));
            leftSleeve = A.Illustration("Left Sleeve & Hand", leftArm, new Vector2(0, -.23f), new Vector2(.20f, .56f), "arm_boy", 2);
            rightSleeve = A.Illustration("Right Sleeve & Hand", rightArm, new Vector2(0, -.23f), new Vector2(.20f, .56f), "arm_boy", 5);
            childHead = A.Illustration("Head", playerVisual, new Vector2(0, 1.16f), new Vector2(.96f, 1.08f), "head_boy", 7);
            head = childHead.transform;
            fishingRod = A.Shape("Fishing Rod", playerVisual, new Vector2(.75f, 1.25f), new Vector2(.055f, 1.8f), 0x84724b, 9, "Round", 1, -30).transform;
            actionSpark = A.Shape("Action Spark", playerVisual, new Vector2(.7f, .9f), new Vector2(.2f, .2f), 0xf4d48b, 10, "Diamond").transform;
            fishingRod.gameObject.SetActive(false);
            actionSpark.gameObject.SetActive(false);
            var authored = A.Root("Authored Character", playerVisual, Vector2.zero);
            authored.localScale = Vector3.one * .87f;
            characterFrames = authored.gameObject.AddComponent<HotoCharacterFrames>();
            if (characterFrames.Initialize())
            {
                // Preserve physics, sorting, and the legacy rig as a missing-asset fallback.
                body.gameObject.SetActive(false);
                head.gameObject.SetActive(false);
                leftArm.gameObject.SetActive(false);
                rightArm.gameObject.SetActive(false);
                leftLeg.gameObject.SetActive(false);
                rightLeg.gameObject.SetActive(false);
            }
            else authored.gameObject.SetActive(false);
        }

        private void UpdateHouse()
        {
            int level = Mathf.Clamp(game.State.houseLevel, 0, 2);
            if (shownLevel == level) return;
            shownLevel = level;
            uint[] wallColors = { 0xac9b7a, 0xd3bd91, 0xe4d4aa };
            uint[] roofColors = { 0x80685d, 0xa47559, 0xaf7150 };
            if (houseFacade != null) A.Paint(houseFacade, "house" + level, new Vector2(7.68f, 5.12f));
            var shadowScale = houseShadow.transform.localScale;
            shadowScale.x = level == 0 ? 4.72f : level == 1 ? 5.8f : 6.5f;
            houseShadow.transform.localScale = shadowScale;
            houseFootprint.size = new Vector2(level == 0 ? 4.88f : level == 1 ? 5.96f : 6.64f, houseFootprint.size.y);
            var (halfWidth, lowestBlockedFeet) = CottageRoofFootprints[level];
            // The player's collider extends upward from their feet.
            float bottom = lowestBlockedFeet + PlayerFootprint.y;
            float top = GroundMaxY + PlayerFootprint.y;
            cottageRoofClearance.size = new Vector2(halfWidth * 2, top - bottom);
            cottageRoofClearance.offset = new Vector2(0, (bottom + top) * .5f - cottageRoofClearance.transform.position.y);
            foreach (SpriteRenderer wall in houseWalls) wall.color = A.Hex(wallColors[level]);
            foreach (SpriteRenderer roof in houseRoofs) roof.color = A.Hex(roofColors[level]);
            foreach (var (renderer, key) in homeArt)
                renderer.sprite = A.Art(level == 0 ? key : key + level);
            roofDrop.gameObject.SetActive(level == 0);
            pailRipple.gameObject.SetActive(level == 0);
            pailBase.gameObject.SetActive(level == 0);
            restoredFurnishings.gameObject.SetActive(level == 2);
            flowerpotBase.gameObject.SetActive(level == 1);
            foreach (Transform plant in healthyPlants) plant.gameObject.SetActive(level == 2);
            RefreshHomeSigns();
        }

        private void UpdateAvailability(float delta = 0)
        {
            const float fadeSeconds = .45f;
            bool initialize = shownShopCampaign != game.State;
            shownShopCampaign = game.State;
            foreach (var resident in villagers)
            {
                if (!GameSimulation.IsShop(resident.kind)) continue;
                float target = game.Sim.ShopOpen(resident.kind) ? 1 : 0;
                Color tint = resident.renderer.color;
                tint.a = initialize ? target : Mathf.MoveTowards(tint.a, target, delta / fadeSeconds);
                resident.renderer.color = tint;
                resident.renderer.enabled = tint.a > 0;
            }
            foreach (var (label, kind) in shopHours)
            {
                var schedule = GameSimulation.HoursFor(kind);
                string notice = game.Sim.EventCloses(kind) ? (kind == "Job" ? "CLOSED\nNo shifts" : "CLOSED\nHoliday") :
                    game.Sim.ShopOpen(kind) ? schedule.OpenNotice : schedule.ClosedNotice;
                notice = game.Language.PreprocessText(notice);
                if (label.text != notice) label.text = notice;
            }
            int stamp = (int)game.State.difficulty * 10 + game.State.woodActions + game.State.fishActions * 100 + game.Sim.ShiftsLeft * 10000 + game.State.Day * 1000000;
            stamp = unchecked(stamp * 31 + (int)game.State.dailyEvent);
            if (stamp == shownAvailability) return;
            shownAvailability = stamp;
            HotoTarget wood = FindTarget("Wood"), fish = FindTarget("Fish"), job = FindTarget("Job");
            if (wood != null) wood.Label.text = game.Language.PreprocessText(wood.DisplayName + "\n" + (game.Sim.ChoppingBanned ? "Banned" : HotoWorldText.Remaining(Mathf.Max(0, game.Config.woodQuota - game.State.woodActions))));
            if (fish != null) fish.Label.text = game.Language.PreprocessText(fish.DisplayName + "\n" + HotoWorldText.Remaining(Mathf.Max(0, game.Config.fishQuota - game.State.fishActions)));
            if (job != null) job.Label.text = game.Language.PreprocessText(job.DisplayName + "\n" + (game.Sim.EventCloses("Job") ? "Closed" : HotoWorldText.JobAvailability(game.Sim.ShiftsLeft)));
        }
    }
}
