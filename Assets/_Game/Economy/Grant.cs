using System.Collections.Generic;

namespace FluffyClimbers.Economy
{
    /// <summary>
    /// ONE description of what a purchase, chest, subscription claim or prize gives (audit ECO-1): gems, coins, power-ups and hero cards. Plain data, no engine types, so another game with
    /// a different skin reuses it: <c>ProgressService.ApplyGrant</c> applies it in one step and saves ONCE, so a kill can never keep the payment but lose a card.
    /// </summary>
    public sealed class Grant
    {
        /// <summary>Gems added (saturating).</summary>
        public int Gems;
        /// <summary>Coins added (saturating).</summary>
        public int Coins;
        /// <summary>Power-up ids; each entry is one unit (a repeated id adds up).</summary>
        public readonly List<string> PowerUps = new List<string>();
        /// <summary>Hero ids, one copy each, in the order they are dealt their rolls.</summary>
        public readonly List<string> Cards = new List<string>();
        /// <summary>True for a SHOP purchase: coins, power-ups and cards are also written to the purchase ledger (kept through Reset progress).</summary>
        public bool Bought;

        public bool IsEmpty { get { return Gems <= 0 && Coins <= 0 && PowerUps.Count == 0 && Cards.Count == 0; } }

        public Grant AddPowerUp(string id, int count = 1)
        {
            if (!string.IsNullOrEmpty(id)) for (int i = 0; i < count; i++) PowerUps.Add(id);
            return this;
        }

        public Grant AddCard(string heroId)
        {
            if (!string.IsNullOrEmpty(heroId)) Cards.Add(heroId);
            return this;
        }
    }
}
