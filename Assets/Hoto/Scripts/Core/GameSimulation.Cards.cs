using System;

namespace Hoto
{
    public sealed partial class GameSimulation
    {
        public readonly struct CardOffer
        {
            public readonly int RequiredCoins, Limit, DrawRate, Days, OverdueRate, OnTimeGain, LateLoss;

            public CardOffer(int requiredCoins, int limit, int drawRate, int days, int overdueRate, int onTimeGain, int lateLoss)
            {
                RequiredCoins = requiredCoins;
                Limit = limit;
                DrawRate = drawRate;
                Days = days;
                OverdueRate = overdueRate;
                OnTimeGain = onTimeGain;
                LateLoss = lateLoss;
            }
        }

        public CardOffer Offer(CreditCard card) => card switch
        {
            CreditCard.Blue => new CardOffer(Config.blueThreshold, Config.loanLimit, Config.loanInterestPercent, Config.loanTermDays, Config.blueLate, Config.blueGain, Config.blueLoss),
            CreditCard.Gold => new CardOffer(Config.goldThreshold, Config.goldLimit, Config.goldRate, Config.goldDays, Config.goldLate, Config.goldGain, Config.goldLoss),
            CreditCard.Black => new CardOffer(Config.blackThreshold, Config.blackLimit, Config.blackRate, Config.blackDays, Config.blackLate, Config.blackGain, Config.blackLoss),
            _ => default
        };
        public CardOffer CardTerms => Offer(State.creditCard);

        public bool OpenSavings()
        {
            if (State.terminal || !ShopOpen("Banker") || State.savingsOpen) return false;
            State.savingsOpen = true;
            return true;
        }

        public bool EligibleFor(CreditCard card)
        {
            return card > State.creditCard && card <= CreditCard.Black && State.loanBalance == 0 &&
                State.money >= Offer(card).RequiredCoins && (card != CreditCard.Black || State.mortgageBalance == 0);
        }

        public bool IssueCard(CreditCard card, bool confirmedAdult)
        {
            if (!confirmedAdult || State.terminal || !ShopOpen("Banker") || !EligibleFor(card)) return false;
            // Upgrading never removes a higher credit limit earned through repayment.
            State.loanCreditLimit = Math.Max(CreditLimit, Offer(card).Limit);
            State.adultConfirmed = true;
            State.creditCard = card;
            return true;
        }
    }
}
