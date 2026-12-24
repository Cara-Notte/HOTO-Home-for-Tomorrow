using UnityEngine;
using UnityEngine.Rendering;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    internal enum WildlifeRest { Sleep, Hide }
    internal enum WildlifeReaction { None, Flee, Greet, Scatter }
    internal enum WildlifeMotion { Ground, Air }

    internal sealed class Habitat
    {
        public readonly string Name;
        public readonly WildlifeSpecies Species;
        public readonly Rect Range, TravelRange;
        public readonly Vector2 Shelter;
        public readonly float Speed, WakeHour, RestHour, ReactionRadius, Scale;
        public readonly WildlifeRest Rest;
        public readonly WildlifeReaction Reaction;
        public readonly WildlifeMotion Motion;

        public Habitat(string name, WildlifeSpecies species, Rect range, Vector2 shelter, float speed,
            float wakeHour = 6, float restHour = 19, WildlifeRest rest = WildlifeRest.Sleep,
            WildlifeReaction reaction = WildlifeReaction.Flee, float reactionRadius = 1.25f,
            WildlifeMotion motion = WildlifeMotion.Ground, float scale = 1, Rect? travelRange = null)
        {
            Name = name;
            Species = species;
            Range = range;
            TravelRange = travelRange ?? range;
            Shelter = shelter;
            Speed = speed;
            WakeHour = wakeHour;
            RestHour = restHour;
            Rest = rest;
            Reaction = reaction;
            ReactionRadius = reactionRadius;
            Motion = motion;
            Scale = scale;
        }

        public bool IsAwake(float hour) => WakeHour < RestHour
            ? hour >= WakeHour && hour < RestHour : hour >= WakeHour || hour < RestHour;
    }

    /// <summary>Animals roam within authored patches and make room for the player.</summary>
    internal sealed class HotoWildlife
    {
        private readonly Animal[] animals;
        private GameState campaign;

        public HotoWildlife(Transform outdoor, float playerSpeed, HotoWildlifeAudio audio)
        {
            Transform root = A.Root("Wildlife", outdoor, Vector2.zero);
            Habitat[] habitats = HotoWildlifeHabitats.All;
            animals = new Animal[habitats.Length];
            for (int i = 0; i < habitats.Length; i++)
                animals[i] = new Animal(root, habitats[i], i, playerSpeed, audio);
        }

        public void ApplyState(GameState state, float hour)
        {
            bool reset = campaign != state;
            campaign = state;
            foreach (Animal animal in animals) animal.ApplySchedule(hour, reset);
        }

        public void Animate(float hour, float delta, Vector2 player, bool canReact)
        {
            foreach (Animal animal in animals) animal.Animate(hour, delta, player, canReact);
        }

        private sealed class Animal
        {
            private enum Activity { Wandering, Waiting, Fleeing, Hiding, Greeting, Flying, Returning, Resting }

            private static readonly Vector2[] EscapeDirections =
            {
                Vector2.right, Vector2.left, Vector2.up, Vector2.down,
                new Vector2(.8f, .6f), new Vector2(-.8f, .6f), new Vector2(.8f, -.6f), new Vector2(-.8f, -.6f)
            };

            private readonly Habitat habitat;
            private readonly HotoWildlifeAudio audio;
            private readonly System.Random random;
            private readonly Transform root;
            private readonly SortingGroup sort;
            private readonly SpriteRenderer art, shadow;
            private readonly int seed;
            private readonly float fleeSpeed;
            private Vector2 position, goal, flightStart;
            private Rect roamingRange;
            private Activity activity;
            private bool awake, greeted, facingLeft, running;
            private float clock, elapsed, wait, flightTime, lift, opacity = 1;

            public Animal(Transform parent, Habitat habitat, int index, float playerSpeed, HotoWildlifeAudio audio)
            {
                this.habitat = habitat;
                this.audio = audio;
                seed = 1037 + index * 293;
                random = new System.Random(seed);
                roamingRange = habitat.Range;
                fleeSpeed = habitat.Species == WildlifeSpecies.Crab ? 2.65f : Mathf.Max(habitat.Speed * 2.8f, playerSpeed * 1.14f);
                root = A.Root(habitat.Name, parent, habitat.Shelter);
                sort = root.gameObject.AddComponent<SortingGroup>();
                art = A.Shape("Animal Sprite", root, Vector2.zero, Vector2.one * habitat.Scale, 0xffffff);
                if (habitat.Motion == WildlifeMotion.Ground)
                {
                    float width = HotoWildlifeArt.Frame(habitat.Species, WildlifePose.Idle, 0).bounds.size.x;
                    shadow = A.Shape("Contact Shadow", root, Vector2.zero,
                        new Vector2(width * .63f, .12f) * habitat.Scale, 0x3d3b2b, -1, "Circle", .26f);
                }
            }

            public void ApplySchedule(float hour, bool reset)
            {
                bool scheduled = habitat.IsAwake(hour);
                if (!reset && scheduled == awake) return;
                awake = scheduled;
                roamingRange = habitat.Range;
                if (reset)
                {
                    clock = seed * .017f;
                    position = awake ? RandomPoint() : habitat.Shelter;
                    facingLeft = false;
                }
                greeted = false;
                lift = 0;
                opacity = 1;
                if (awake) Wander();
                else
                {
                    position = habitat.Shelter;
                    activity = Activity.Resting;
                    elapsed = 1;
                }
                Render();
            }

            public void Animate(float hour, float delta, Vector2 player, bool canReact)
            {
                bool scheduled = habitat.IsAwake(hour);
                if (scheduled != awake)
                {
                    awake = scheduled;
                    greeted = false;
                    if (awake) Wander();
                    else if (activity != Activity.Flying) ReturnHome();
                }

                clock += delta;
                elapsed += delta;
                opacity = Mathf.MoveTowards(opacity, activity == Activity.Hiding ? 0 : 1, delta * 5f);
                if (awake && canReact)
                {
                    var previous = activity;
                    CheckProximity(player);
                    if (activity != previous) SoundReaction();
                    else if (activity is Activity.Waiting or Activity.Wandering) SoundIdle();
                }
                switch (activity)
                {
                    case Activity.Waiting:
                        if (elapsed >= wait) Wander();
                        break;
                    case Activity.Wandering:
                        if (Move(delta, habitat.Speed)) Wait(habitat.Motion == WildlifeMotion.Ground ? 1f + Unit() * 2f : .25f);
                        break;
                    case Activity.Returning:
                        if (Move(delta, habitat.Speed * 1.35f))
                        {
                            elapsed = 0;
                            activity = Activity.Resting;
                        }
                        break;
                    case Activity.Fleeing:
                        Escape(delta, player);
                        break;
                    case Activity.Greeting:
                        Move(delta, habitat.Speed * 1.25f);
                        Face(player);
                        if (elapsed > 2.1f) Wait(1);
                        break;
                    case Activity.Flying:
                        Fly();
                        break;
                }
                Render();
            }

            private void SoundReaction()
            {
                switch (activity)
                {
                    case Activity.Greeting: audio.Play(AnimalSound.Cat, root, 5); break;
                    case Activity.Flying: audio.Play(AnimalSound.Wings, root, 6); break;
                    case Activity.Fleeing:
                        var cue = habitat.Species switch
                        {
                            WildlifeSpecies.Deer => AnimalSound.Deer,
                            WildlifeSpecies.Squirrel => AnimalSound.Squirrel,
                            WildlifeSpecies.Crab => AnimalSound.Crab,
                            _ => AnimalSound.Rabbit
                        };
                        audio.Play(cue, root, 5);
                        break;
                }
            }

            private void SoundIdle()
            {
                switch (habitat.Species)
                {
                    case WildlifeSpecies.Chicken: audio.Play(AnimalSound.Chicken, root, 5.8f, idle: true); break;
                    case WildlifeSpecies.Pigeon: audio.Play(AnimalSound.Pigeon, root, 4, idle: true); break;
                    case WildlifeSpecies.Firefly: audio.Play(AnimalSound.Firefly, art.transform, 1.9f, idle: true); break;
                }
            }

            private void CheckProximity(Vector2 player)
            {
                Vector2 separation = position - player;
                float distanceSquared = separation.sqrMagnitude;
                float radiusSquared = habitat.ReactionRadius * habitat.ReactionRadius;
                switch (habitat.Reaction)
                {
                    case WildlifeReaction.Flee:
                        if (activity == Activity.Hiding)
                        {
                            if (elapsed > .65f && distanceSquared > radiusSquared * 2.56f) Wait(.45f);
                        }
                        else if (distanceSquared <= radiusSquared && activity != Activity.Fleeing)
                        {
                            activity = Activity.Fleeing;
                            elapsed = 0;
                        }
                        break;
                    case WildlifeReaction.Scatter:
                        if (activity != Activity.Flying && distanceSquared <= radiusSquared) TakeFlight(player);
                        break;
                    case WildlifeReaction.Greet:
                        if (distanceSquared > radiusSquared * 1.82f) greeted = false;
                        if (greeted || activity == Activity.Greeting || distanceSquared > radiusSquared) break;
                        greeted = true;
                        elapsed = 0;
                        activity = Activity.Greeting;
                        Vector2 beside = distanceSquared > .001f ? separation.normalized : Vector2.right;
                        goal = Clamp(player + beside * .65f, habitat.Range);
                        break;
                }
            }

            private void Escape(float delta, Vector2 player)
            {
                Vector2 separation = position - player;
                float radius = habitat.ReactionRadius;
                float distanceSquared = separation.sqrMagnitude;
                if (elapsed > .35f && distanceSquared > radius * radius * 2.56f)
                {
                    Wait(.7f);
                    return;
                }

                Rect limits = habitat.TravelRange;
                Vector2 best = Clamp(position + separation.normalized * 1.45f, limits);
                float bestDistance = (best - player).sqrMagnitude;
                foreach (Vector2 heading in EscapeDirections)
                {
                    Vector2 trial = Clamp(position + heading * 1.45f, limits);
                    // Reject a step that would send the animal back through the pursuer.
                    if (Vector2.Dot(trial - position, separation) < -.015f) continue;
                    float distance = (trial - player).sqrMagnitude;
                    if (distance <= bestDistance) continue;
                    best = trial;
                    bestDistance = distance;
                }
                running = bestDistance > distanceSquared + .018f;
                if (running)
                {
                    goal = best;
                    Move(delta, fleeSpeed);
                }
                else if (distanceSquared < radius * radius)
                {
                    // At the edge of its habitat, a cornered animal stays in cover until the player backs off.
                    activity = Activity.Hiding;
                    elapsed = 0;
                }
                else Face(player);
            }

            private void TakeFlight(Vector2 player)
            {
                Rect limits = habitat.TravelRange;
                float direction = position.x < player.x ? -1 : 1;
                float distance = 5.75f + Unit() * 1.2f;
                float available = direction < 0 ? position.x - limits.xMin : limits.xMax - position.x;
                if (available < 4.5f) direction *= -1;

                flightStart = position;
                goal = Clamp(position + new Vector2(direction * distance, -.2f + Unit() * .4f), limits);
                flightTime = 2.45f + Unit() * .35f;
                Face(goal);
                elapsed = 0;
                activity = Activity.Flying;
            }

            private void Fly()
            {
                float t = Mathf.Clamp01(elapsed / flightTime);
                position = Vector2.Lerp(flightStart, goal, Mathf.SmoothStep(0, 1, t));
                lift = Mathf.Sin(Mathf.PI * t) * 3.15f;
                if (t < 1) return;

                lift = 0;
                Rect limits = habitat.TravelRange;
                roamingRange = Rect.MinMaxRect(Mathf.Max(limits.xMin, position.x - 1.2f), limits.yMin,
                    Mathf.Min(limits.xMax, position.x + 1.2f), limits.yMax);
                if (awake) Wait(1.35f);
                else ReturnHome();
            }

            private void ReturnHome()
            {
                roamingRange = habitat.Range;
                goal = habitat.Shelter;
                activity = Activity.Returning;
            }

            private void Wander()
            {
                goal = RandomPoint();
                activity = Activity.Wandering;
            }

            private void Wait(float duration)
            {
                activity = Activity.Waiting;
                elapsed = 0;
                wait = duration;
            }

            private void Face(Vector2 target)
            {
                float horizontal = target.x - position.x;
                if (Mathf.Abs(horizontal) > .015f) facingLeft = horizontal < 0;
            }

            private bool Move(float delta, float speed)
            {
                Face(goal);
                position = Vector2.MoveTowards(position, goal, speed * delta);
                return position == goal;
            }

            private Vector2 RandomPoint() => new Vector2(
                Mathf.Lerp(roamingRange.xMin, roamingRange.xMax, Unit()),
                Mathf.Lerp(roamingRange.yMin, roamingRange.yMax, Unit()));

            private float Unit() => (float)random.NextDouble();

            private static Vector2 Clamp(Vector2 point, Rect area) => new Vector2(
                Mathf.Clamp(point.x, area.xMin, area.xMax), Mathf.Clamp(point.y, area.yMin, area.yMax));

            private void Render()
            {
                bool resting = activity == Activity.Resting;
                bool flying = activity == Activity.Flying;
                bool fleeing = activity == Activity.Fleeing;
                bool moving = activity == Activity.Wandering || activity == Activity.Returning || (fleeing && running);
                float visible = opacity;
                if (resting && habitat.Rest == WildlifeRest.Hide) visible *= 1 - Mathf.Clamp01(elapsed * 3);

                root.localPosition = position;
                sort.sortingOrder = HotoWorld.DepthOrder(habitat.Motion == WildlifeMotion.Air ? Mathf.Min(position.y, -.18f) : position.y);
                WildlifePose pose = moving ? WildlifePose.Moving : WildlifePose.Idle;
                if (resting || activity == Activity.Hiding) pose = WildlifePose.Sleeping;
                else if (flying || (fleeing && !running) || activity == Activity.Greeting) pose = WildlifePose.Alert;

                float height = lift;
                if (!resting && habitat.Motion == WildlifeMotion.Air) height += Mathf.Sin(clock * 4.2f) * .08f;
                art.enabled = visible > .01f;
                art.transform.localPosition = Vector3.up * height;
                art.flipX = facingLeft;
                if (art.enabled)
                {
                    float framesPerSecond = resting ? 2 : flying || fleeing && running ? 14 : moving ? 8 : 4;
                    int frame = Mathf.FloorToInt(clock * framesPerSecond) % HotoWildlifeArt.FrameCount;
                    art.sprite = HotoWildlifeArt.Frame(habitat.Species, pose, frame);
                    art.color = new Color(1, 1, 1, visible);
                }
                if (shadow != null)
                {
                    shadow.enabled = art.enabled;
                    shadow.color = A.Hex(0x3d3b2b, visible * Mathf.Lerp(.26f, .03f, height / 3.15f));
                }
            }
        }
    }
}
