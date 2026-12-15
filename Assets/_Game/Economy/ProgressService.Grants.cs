using System;

namespace FluffyClimbers.Economy
{
    public sealed partial class ProgressService
    {
        /// <summary>
        /// Applies a <see cref="Grant"/> to the save and saves ONCE (audit ECO-1, B4): wallet, power-ups, every hero card with its own roll, the purchase ledger when <see cref="Grant.Bought"/>.
        /// A caller that also took a payment (gems spent, counters moved) does that in memory BEFORE this call, so payment and content are one save and a kill in between cannot keep the
        /// payment but lose a card. Unknown hero ids are skipped. The cards are dealt in list order, so the roll order of the caller is kept.
        /// </summary>
        public void ApplyGrant(Grant g)
        {
            if (g != null)
            {
                Data.Gems = SaturatingAdd(Data.Gems, g.Gems);
                Data.Coins = SaturatingAdd(Data.Coins, g.Coins);
                if (g.Bought) LedgerAddCoins(g.Coins);
                for (int i = 0; i < g.PowerUps.Count; i++)
                {
                    string pid = g.PowerUps[i];
                    Data.Inventory.Powerups[pid] = SaturatingAdd(PowerUpCount(pid), 1);   // no stock cap: a grant always gives its power-ups
                    if (g.Bought) LedgerAddPowerUp(pid, 1);
                }
                for (int i = 0; i < g.Cards.Count; i++)
                    if (CharacterInventory.Exists(g.Cards[i])) AddCopiesUnsaved(g.Cards[i], 1, g.Bought);
            }
            Commit();
        }
    }
}
