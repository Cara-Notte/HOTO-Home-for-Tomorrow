using UnityEngine;
using UnityEngine.Rendering;
using A = Hoto.ProceduralArt;

namespace Hoto
{
    public sealed partial class HotoWorld
    {
        public const float BankDoorX = 33.05f;
        public const float BankDoorExitY = -1.05f;
        private Transform bankInterior;
        private SpriteRenderer bankLobby;
        private Sprite litLobby, unlitLobby;

        private Transform ResolveInterior()
        {
            switch (game.State.location)
            {
                case "Interior": return interior;
                case "BankInterior": return bankInterior;
                default: return null;
            }
        }

        private void BuildBankExterior(Transform zone)
        {
            Transform bank = Entity("Village Bank", zone, new Vector2(BankDoorX, .12f));
            Transform visual = bank.Find("Visual");
            // The steps set the front edge. Side clearance accounts for the
            // character sprite beyond its narrow foot collider.
            const float frontStep = .10f;
            float top = GroundMaxY + PlayerFootprint.y;
            var footprint = bank.gameObject.AddComponent<BoxCollider2D>();
            footprint.size = new Vector2(6.30f, top - frontStep);
            footprint.offset = new Vector2(0, (frontStep + top) * .5f - bank.localPosition.y);
            outdoorBuildingFootprints.Add(footprint);
            GroundShadow("Bank Foundation Shadow", visual, Vector2.zero, new Vector2(4.92f, .15f), -5, .28f);
            A.Illustration("Bank Masonry and Copper Roof", visual, new Vector2(0, 2.52f),
                new Vector2(5.76f, 5.28f), "town_bank", 0);
            var bankDoors = A.Illustration("Oak Bank Doors", visual, new Vector2(0, 1.63f),
                new Vector2(1.76f, 2.78f), "town_bank_door", 1);
            Target("BankEnter", "Enter bank", bank, new Vector2(0, -.70f)).ConfigureHighlight(new[] { bankDoors });
            BuildShopHours(zone, new Vector2(36.93f, -.35f), "Banker");
            GroundPlant(zone, new Vector2(BankDoorX - 2.00f, -.30f), "wild_daisies", .94f);
            GroundPlant(zone, new Vector2(BankDoorX + 2.14f, -.34f), "coastal_heather", 1.05f);
            GroundPlant(zone, new Vector2(BankDoorX + 2.72f, -.52f), "wild_daisies", .69f);
            GroundPlant(zone, new Vector2(BankDoorX - 1.65f, -2.72f), "coastal_heather", .80f);
            GroundPlant(zone, new Vector2(BankDoorX + 1.52f, -2.91f), "wild_daisies", .89f);
            GroundPlant(zone, new Vector2(37.75f, -.53f), "coastal_heather", .76f);
        }

        private void BuildBankInterior()
        {
            A.Shape("Bank Interior Backdrop", bankInterior, new Vector2(0, 1), new Vector2(40, 20), 0x2c3933, -1000);
            bankLobby = A.Illustration("Bank Lobby and Vault", bankInterior, new Vector2(0, 1.62f),
                new Vector2(15.36f, 8.96f), "bank_room", -900);
            litLobby = bankLobby.sprite;
            unlitLobby = A.Art("bank_room_unlit");
            GroundBoundaries(bankInterior, InteriorMinX, InteriorMaxX);
            Wall(bankInterior, new Vector2(0, .64f), new Vector2(14, .30f));

            Transform teller = Entity("Bank Teller", bankInterior, new Vector2(0, .40f));
            var portrait = A.Illustration("Bank Teller Sprite", teller.Find("Visual"), new Vector2(0, .96f),
                new Vector2(1.63f, 1.92f), "npc_banker_idle_00", 1);
            RegisterVillager(portrait, "banker", "Banker", 6);
            var tellerTarget = Target("Banker", "Talk to the bank teller", teller, new Vector2(0, -1.35f), automaticHighlight: false);

            Transform counter = Entity("Bank Teller Counter", bankInterior, new Vector2(0, -.36f), true, new Vector2(4.32f, .55f));
            Transform counterVisual = counter.Find("Visual");
            GroundShadow("Counter Contact Shadow", counterVisual, Vector2.zero, new Vector2(4.46f, .16f), -1);
            var counterArt = A.Illustration("Oak Counter with Ledger and Scales", counterVisual, new Vector2(0, .74f),
                new Vector2(4.56f, 1.48f), "bank_counter", 1);
            tellerTarget.ConfigureCompositeHighlight(new[] { portrait, counterArt }, .026f, .48f);

            for (int side = -1; side <= 1; side += 2)
            {
                Transform sofa = Entity(side < 0 ? "West Lobby Sofa" : "East Lobby Sofa", bankInterior,
                    new Vector2(side * 4.85f, -.28f), true, new Vector2(2.61f, .52f));
                Transform sofaVisual = sofa.Find("Visual");
                GroundShadow("Sofa Contact Shadow", sofaVisual, Vector2.zero, new Vector2(2.58f, .15f), -1);
                A.Illustration("Tufted Sofa", sofaVisual, new Vector2(0, .75f),
                    new Vector2(2.84f, 1.52f), "bank_lobby_sofa", 1).flipX = side > 0;
            }

            Transform exit = Entity("Bank Interior Exit", bankInterior, new Vector2(0, -2.6f));
            Transform mat = exit.Find("Visual");
            mat.GetComponent<SortingGroup>().sortingOrder = -870;
            A.Illustration("Woven Bank Exit Mat", mat, new Vector2(0, .08f), new Vector2(1.84f, .6f), "bank_exit_mat");
            Target("BankExit", "Leave bank", exit, Vector2.zero, .5f);
        }
    }
}
