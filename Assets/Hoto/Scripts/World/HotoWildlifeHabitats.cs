using UnityEngine;

namespace Hoto
{
    internal static class HotoWildlifeHabitats
    {
        internal static readonly Habitat[] All =
        {
            // Keep woodland walkers in front of the trunks and clear of the log pile.
            new Habitat("Woodland Deer", WildlifeSpecies.Deer,
                new Rect(-19.75f, -1.87f, 3.77f, 1.23f), new Vector2(-19.25f, -.65f), .65f,
                wakeHour: 5.75f, restHour: 18.5f, rest: WildlifeRest.Hide, reactionRadius: 1.9f,
                travelRange: Rect.MinMaxRect(-20.64f, -2.52f, -15.92f, -.63f)),
            new Habitat("Woodland Rabbit", WildlifeSpecies.Rabbit,
                new Rect(-15.8f, -2.30f, 2.46f, 1.31f), new Vector2(-14.38f, -1.04f), .76f,
                wakeHour: 5.5f, restHour: 20f, reactionRadius: 1.32f,
                travelRange: Rect.MinMaxRect(-16.58f, -2.62f, -12.22f, -.94f)),
            new Habitat("Woodland Squirrel", WildlifeSpecies.Squirrel,
                new Rect(-12.42f, -1.55f, 2.15f, .94f), new Vector2(-11.43f, -.70f), .87f,
                wakeHour: 7.25f, restHour: 18f, rest: WildlifeRest.Hide, reactionRadius: 1.24f,
                travelRange: Rect.MinMaxRect(-12.93f, -2.42f, -8.81f, -.61f)),

            // The hens stay on either side of the front door path.
            new Habitat("West Garden Chicken", WildlifeSpecies.Chicken,
                new Rect(-4.92f, -1.74f, 2.48f, .92f), new Vector2(-4.24f, -.88f), .62f,
                restHour: 19f, reaction: WildlifeReaction.None),
            new Habitat("East Garden Chicken", WildlifeSpecies.Chicken,
                new Rect(4.56f, -1.90f, 2.30f, 1.10f), new Vector2(6.27f, -.86f), .56f,
                restHour: 19.5f, reaction: WildlifeReaction.None, scale: .88f),
            new Habitat("West Garden Firefly", WildlifeSpecies.Firefly,
                new Rect(-5.24f, -.57f, 1.73f, 1.68f), new Vector2(-4.6f, -.42f), .47f,
                wakeHour: 19.25f, restHour: 5.25f, rest: WildlifeRest.Hide,
                reaction: WildlifeReaction.None, motion: WildlifeMotion.Air),
            new Habitat("East Garden Firefly", WildlifeSpecies.Firefly,
                new Rect(6.24f, -.61f, 1.91f, 1.46f), new Vector2(7.61f, -.53f), .54f,
                wakeHour: 19.5f, restHour: 5.5f, rest: WildlifeRest.Hide,
                reaction: WildlifeReaction.None, motion: WildlifeMotion.Air, scale: .85f),

            // The crabs stay south of the tide and clear of the pier and catch hamper.
            new Habitat("West Strand Crab", WildlifeSpecies.Crab,
                new Rect(-31.88f, -2.40f, 1.91f, 1.46f), new Vector2(-31.49f, -1.1f), .56f,
                wakeHour: 5f, restHour: 20.5f, rest: WildlifeRest.Hide, reactionRadius: .98f),
            new Habitat("East Strand Crab", WildlifeSpecies.Crab,
                new Rect(-24.04f, -2.26f, 1.10f, 1.16f), new Vector2(-23.06f, -1.22f), .68f,
                wakeHour: 5f, restHour: 20f, rest: WildlifeRest.Hide, reactionRadius: .88f, scale: .9f),

            // Town wildlife uses the cobbled lane in front of the counter footprints and signs.
            new Habitat("Market Cat", WildlifeSpecies.Cat,
                new Rect(12.67f, -2.11f, 3.43f, 1.06f), new Vector2(13.02f, -1.10f), .72f,
                wakeHour: 6f, restHour: 20.25f, reaction: WildlifeReaction.Greet, reactionRadius: 1.8f),
            new Habitat("Clinic Pigeon", WildlifeSpecies.Pigeon,
                new Rect(16.35f, -1.97f, 2.45f, 1.07f), new Vector2(17.03f, -.96f), .48f,
                rest: WildlifeRest.Hide, reaction: WildlifeReaction.Scatter, reactionRadius: 1.24f,
                travelRange: Rect.MinMaxRect(9.42f, -2.45f, 25.64f, -1.20f)),
            new Habitat("Workshop Pigeon", WildlifeSpecies.Pigeon,
                new Rect(21.12f, -2.18f, 3.62f, 1.22f), new Vector2(23.18f, -1.01f), .52f,
                wakeHour: 6.25f, restHour: 19.25f, rest: WildlifeRest.Hide,
                reaction: WildlifeReaction.Scatter, reactionRadius: 1.38f, scale: .89f,
                travelRange: Rect.MinMaxRect(14.20f, -2.49f, 29.27f, -1.23f))
        };
    }
}
