using System;
using UnityEngine;
using UnityEngine.UI;
using FluffyClimbers.Economy;
using FluffyClimbers.Simulation;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The Heroes section of the Shop "Character / Power-ups" page (Bug List 4 E2, docs/26 section 8b): a grid of five hero cards, 2 per row: Common and Uncommon, Rare and Elite
    /// (code tier Epic), Legendary alone and centred (Common added 2026-11-13). Each card has the same build as a Power-up card (the (i) at the top left, an icon, a brown strip with the price buttons) but its plate is a
    /// light tint of the tier colour (<see cref="BundlesScreen.RarityInk"/>), the icon is the bundle's "?" hero card and the prices are those of
    /// <see cref="HeroPurchase"/>: coins (green button, on top) or gems (yellow button, below), the shop's two-button pattern. The (i) opens the tier popup; a price button asks to confirm, pays and gives ONE random hero of that rarity from the player's open regions
    /// (<see cref="ProgressService.TryBuyHero"/>), then shows the hero reveal. A tier with no hero in an open region charges nothing and says "No Rare heroes yet".
    /// Only the (i) and the two price buttons are tappable, never the card as a whole. Menu screen only: no per-frame code.
    /// </summary>
    public sealed partial class ShopScreen
    {
        const float HeroIconSize = 150f;
        /// <summary>Height of each of the two price buttons: the card button height, or 48 dp on the real screen density when that is more (CUX-4).</summary>
        static float HeroButtonH { get { return Mathf.Max(ButtonH, UiKit.MinTouchRef); } }
        /// <summary>Space between the two price buttons: at least 8 dp (a sixth of the 48 dp touch size) on the real density (CUX-4).</summary>
        static float HeroButtonGap { get { return Mathf.Max(24f, Mathf.Ceil(UiKit.MinTouchRef / 6f)); } }
        static float HeroStripH { get { return 20f + 2f * HeroButtonH + HeroButtonGap + 12f; } }
        static readonly Color HeroStripBrown = new Color(0.66f, 0.36f, 0.08f, 1f);   // the Power-up card strip

        /// <summary>The card plate of a tier: a light tint of its colour, dark text on it stays above 4.5:1.</summary>
        public static Color HeroPlateColor(CharacterRarity r) { return Color.Lerp(BundlesScreen.RarityInk(r), Color.white, 0.84f); }

        /// <summary>The card border of a tier: the tier colour, a little lightened.</summary>
        public static Color HeroEdgeColor(CharacterRarity r) { return Color.Lerp(BundlesScreen.RarityInk(r), Color.white, 0.20f); }

        /// <summary>Height of one hero card: (i) row, icon, rarity name (grows with the text size), then the strip with the two price buttons. Measured by content, never clipped.</summary>
        static float HeroCardH { get { return 12f + HeroIconSize + 10f + (60f + TextK * 100f) + 14f + HeroStripH; } }

        /// <summary>Builds the 2 x 2 grid as one layout child of the page list.</summary>
        void BuildHeroCards(RectTransform pageList)
        {
            RectTransform grid = UiKit.Rect(pageList, "HeroGrid");
            var le = grid.gameObject.AddComponent<LayoutElement>();
            int n = HeroPurchase.Tiers.Length;
            int rows = (n + 1) / 2;   // five cards: Common, Uncommon / Rare, Elite / Legendary alone and centred
            le.minHeight = le.preferredHeight = rows * HeroCardH + (rows - 1) * CardGap;
            for (int i = 0; i < n; i++)
            {
                bool lone = i == n - 1 && n % 2 == 1;
                BuildHeroCard(grid, (i / 2) * (HeroCardH + CardGap), lone ? 0 : i % 2, HeroPurchase.Tiers[i], lone ? 0.5f : 0f);
            }
        }

        void BuildHeroCard(RectTransform grid, float y, int col, CharacterRarity rarity, float offsetCols)
        {
            string rname = HeroPurchase.RarityName(rarity);
            int coinPrice = HeroPurchase.CoinPrice(rarity), gemPrice = HeroPurchase.GemPrice(rarity);
            bool canCoins = progress.Coins >= coinPrice, canGems = progress.Gems >= gemPrice;
            RectTransform crt = ShopChrome.Card(grid, "HeroCard_" + rname, ShopChrome.FrameColor.Gold);
            PlaceCell(crt, y, col, 2, HeroCardH, offsetCols);
            // the tier's own plate: tint the card's border and fill (children 0 and 1 of the shared card builder)
            crt.GetChild(0).GetComponent<Image>().color = HeroEdgeColor(rarity);
            crt.GetChild(1).GetComponent<Image>().color = HeroPlateColor(rarity);
            crt.gameObject.AddComponent<A11yLabel>().Text = rname + " hero card, " + Num(coinPrice) + " coins or " + Num(gemPrice) + " gems";

            Image strip = ToyKit.Sliced(crt, "Strip", Theme.RoundSprite, 26f);
            strip.color = HeroStripBrown;
            strip.rectTransform.anchorMin = new Vector2(0f, 0f);
            strip.rectTransform.anchorMax = new Vector2(1f, 0f);
            strip.rectTransform.pivot = new Vector2(0.5f, 0f);
            strip.rectTransform.offsetMin = new Vector2(9f, 9f);
            strip.rectTransform.offsetMax = new Vector2(-9f, 9f + HeroStripH);

            BundlesScreen.AddHeroCardIcon(crt, new Vector2(0.5f, 1f), new Vector2(0f, -12f), HeroIconSize);   // the "?" hero card, icon and mark only

            AddInfoButton(crt, rname + " heroes", () => TapHeroInfo(rarity));

            Text name = UiKit.AddText(crt, "Rarity", rname, 44, BundlesScreen.RarityInk(rarity), TextAnchor.MiddleCenter, true);
            DropOutline(name);
            name.fontStyle = FontStyle.Bold;
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            float top = 12f + HeroIconSize + 10f;
            name.rectTransform.anchorMin = new Vector2(0f, 1f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.pivot = new Vector2(0.5f, 1f);
            name.rectTransform.offsetMin = new Vector2(6f, -(top + 60f + TextK * 100f));
            name.rectTransform.offsetMax = new Vector2(-6f, -top);

            // Two ways to pay, like the shop's two-currency cards: coins on top (green), gems below (yellow). Too little of a currency dims its button; a tap still leads to the matching shop section.
            Button coinsBuy = BottomButton(crt, "BuyHeroCoins", 1, art != null ? art.CoinIcon : null, Num(coinPrice),
                "Buy a random " + rname + " hero for " + Num(coinPrice) + " coins" + (canCoins ? "" : ", not enough coins"), () => TapHeroBuy(rarity, PowerUpCurrency.Coins), 20f, 22f);
            coinsBuy.name = "BuyHeroCoins";
            DimIf(coinsBuy, !canCoins);
            Button gemsBuy = BottomButton(crt, "BuyHeroGems", 0, art != null ? art.GemIcon : null, Num(gemPrice),
                "Buy a random " + rname + " hero for " + Num(gemPrice) + " gems" + (canGems ? "" : ", not enough gems, opens the Gems tab"), () => TapHeroBuy(rarity, PowerUpCurrency.Gems), 20f, 22f);
            gemsBuy.name = "BuyHeroGems";
            DimIf(gemsBuy, !canGems);
            PlaceHeroButton(gemsBuy, 20f);
            PlaceHeroButton(coinsBuy, 20f + HeroButtonH + HeroButtonGap);
        }

        static void PlaceHeroButton(Button b, float bottom)
        {
            var rt = (RectTransform)b.transform;
            rt.offsetMin = new Vector2(rt.offsetMin.x, bottom);
            rt.offsetMax = new Vector2(rt.offsetMax.x, bottom + HeroButtonH);
        }

        // ---------------- the (i) popup ----------------

        /// <summary>The (i) of a tier: its properties from the tier rules, and how many heroes of this tier the player's open regions offer now.</summary>
        public void TapHeroInfo(CharacterRarity rarity)
        {
            string rname = HeroPurchase.RarityName(rarity);
            int now = progress.HeroBuyPool(rarity).Count;
            var lines = HeroPurchase.InfoLines(rarity);
            string region = "Only heroes from your open regions are offered.";
            // the odds are shown before the purchase (paid random item): every hero of the pool is equally likely
            string avail = "Offered now: " + now + (now == 1 ? " hero" : " heroes") + "."
                + (now > 0 ? "\nEach is equally likely: 1 in " + now + "." : "");
            string away = AwayLine(rarity);   // the home region rule, one short line (empty for Common)
            if (away.Length > 0) lines.Add(away);
            if (host.NewOverlay == null)
            {
                host.OpenPopup(rname + " heroes", string.Join("\n", lines.ToArray()) + "\n" + region + "\n" + avail, 1180f);
                host.PopupButton("OK", false, 60f, host.ClosePopup);
                return;
            }
            RectTransform overlay = host.NewOverlay();
            const float panelW = 860f, W = 740f, gap = 14f;
            // below the title box: it is 130 px tall at -52 and grows with the text scale (the old layout put the icon at 228 and was clear at 130 percent), so keep a gap
            float bodyTop = 240f + Mathf.Max(0f, UiKit.TextScale - 1f) * 60f;
            // content (hero icon, lines, region, offered) is laid out from y = 0 inside a scroll viewport
            float y = 140f + gap;
            float[] h = new float[lines.Count];
            float linesY = y;
            for (int i = 0; i < lines.Count; i++) { h[i] = BundlesScreen.TextHeight(lines[i], 40f, W); y += h[i] + gap; }
            float regionH = BundlesScreen.TextHeight(region, 40f, W);
            float regionY = y;
            y += regionH + gap;
            float availH = BundlesScreen.TextHeight(avail, 40f, W);
            float availY = y;
            y += availH + gap;
            float buttonReserve = 50f + Mathf.Max(170f, UiKit.MinTouchRef) + gap;
            // The panel is as tall as its content, at most what fits the safe area with its title and X (ToyKit.FitPopupHeight, again whenever the screen changes);
            // a taller content scrolls inside the panel (the title, the X and OK stay put).
            float panelH = Mathf.Max(1000f, bodyTop + y + buttonReserve);
            RectTransform panel = UiKit.BuildPopupFrame(overlay, rname + " heroes", art, new Vector2(panelW, panelH), host.CloseOverlay);
            panel.name = "HeroTierInfo";
            RectTransform vp = UiKit.Rect(panel, "Viewport");
            vp.anchorMin = Vector2.zero;
            vp.anchorMax = Vector2.one;
            vp.offsetMin = new Vector2(30f, buttonReserve);
            vp.offsetMax = new Vector2(-30f, -bodyTop);
            vp.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Rect(vp, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, y);
            Image catcher = vp.gameObject.AddComponent<Image>();   // a transparent surface so a drag anywhere in the viewport scrolls
            catcher.color = new Color(0f, 0f, 0f, 0f);
            var sr = vp.gameObject.AddComponent<ScrollRect>();
            sr.viewport = vp;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;   // content that fits does not move
            sr.scrollSensitivity = 40f;
            ToyKit.FitPopupHeight(overlay, panel, panelH);
            BundlesScreen.AddHeroCardIcon(content, new Vector2(0.5f, 1f), new Vector2(0f, 0f), 140f);
            float cy = linesY;
            for (int i = 0; i < lines.Count; i++)
            {
                HeroInfoText(content, "Line" + i, lines[i], cy, h[i], W, false, UiKit.PanelInk);
                cy += h[i] + gap;
            }
            HeroInfoText(content, "Regions", region, regionY, regionH, W, false, UiKit.PanelInk);
            HeroInfoText(content, "Offered", avail, availY, availH, W, true, BundlesScreen.RarityInk(rarity));
            ToyKit.PopupAction(panel, "OK", ToyKit.Button(1), Color.white, 50f, host.CloseOverlay);
        }

        /// <summary>The home region rule of a tier in one line (docs/44 section 12): points off the stat gain away from the home region, and the power that goes off. Empty for Common.</summary>
        static string AwayLine(CharacterRarity rarity)
        {
            int pts = HeroRegionPenalty.Points(rarity);
            if (pts <= 0) return "";
            string s = "Away from its home region: stat gain -" + pts + " points";
            TierRule rule = TierRules.RuleFor(rarity);
            int powers = rule == null ? 0 : rule.PowerCount;
            if (powers == 1) s += ", hero power off";
            else if (powers >= 2) s += ", one of the two powers off";
            return s;
        }

        static Text HeroInfoText(RectTransform panel, string name, string text, float y, float h, float w, bool bold, Color color)
        {
            Text t = UiKit.AddText(panel, name, text, 40, color, TextAnchor.MiddleCenter);
            UiKit.OnPanel(t);
            t.color = color;
            if (bold) t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.resizeTextForBestFit = true;   // shrinks (never below 16 sp) rather than leaving its measured box
            t.resizeTextMinSize = Mathf.RoundToInt(UiKit.MinBodyTextPx);
            t.resizeTextMaxSize = t.fontSize;
            BundlesScreen.PlaceTop((RectTransform)t.transform, y, w, h);
            return t;
        }

        // ---------------- buying ----------------

        /// <summary>
        /// Tap on a price button of a tier: no hero in an open region says so (nothing charged); too few coins explains it and offers the coin packs, too few gems goes to the Gems tab
        /// (as for a coin pack); otherwise asks to confirm.
        /// </summary>
        public void TapHeroBuy(CharacterRarity rarity, PowerUpCurrency currency)
        {
            string rname = HeroPurchase.RarityName(rarity);
            bool coins = currency == PowerUpCurrency.Coins;
            int price = coins ? HeroPurchase.CoinPrice(rarity) : HeroPurchase.GemPrice(rarity);
            if (price <= 0) return;
            if (progress.HeroBuyPool(rarity).Count == 0)
            {
                ShowNoHeroes(rarity);
                return;
            }
            if ((coins ? progress.Coins : progress.Gems) < price)
            {
                ShowHeroShort(currency, price);
                return;
            }
            string unit = coins ? " coins" : " gems";
            host.OpenPopup("Confirm purchase", "Buy a " + rname + " hero for " + Num(price) + unit + "?\nYou get a random hero of this rarity from your open regions.\nYou have " + Num(coins ? progress.Coins : progress.Gems) + unit + ".", 1180f);
            host.PopupButton("Buy for " + Num(price) + unit, true, 230f, () => CompleteHeroBuy(rarity, currency));
            host.PopupButton("Cancel", false, 60f, host.ClosePopup);
        }

        /// <summary>Too little of the chosen currency: coins open the "Not enough coins" popup with the coin packs, gems go straight to the Gems banner.</summary>
        void ShowHeroShort(PowerUpCurrency currency, int price)
        {
            if (currency == PowerUpCurrency.Coins) ShowNotEnoughCoins(price);
            else SelectTab(TabGems, GemsSection);
        }

        void CompleteHeroBuy(CharacterRarity rarity, PowerUpCurrency currency)
        {
            host.ClosePopup();
            bool coins = currency == PowerUpCurrency.Coins;
            int price = coins ? HeroPurchase.CoinPrice(rarity) : HeroPurchase.GemPrice(rarity);
            CharacterSpec hero;
            HeroBuyResult result = progress.TryBuyHero(rarity, currency, out hero);
            switch (result)
            {
                case HeroBuyResult.Ok:
                    AudioManager.Play(Sfx.PowerUp);
                    RebuildKeepScroll();   // the wallet follows
                    ShowHeroReveal(hero, price, coins ? " coins" : " gems");
                    break;
                case HeroBuyResult.NoHeroes:
                    ShowNoHeroes(rarity);
                    break;
                case HeroBuyResult.NotEnoughCoins:
                case HeroBuyResult.NotEnoughGems:
                    ShowHeroShort(currency, price);
                    break;
                default:
                    Info("Not available", "This hero card cannot be bought right now.");
                    break;
            }
        }

        /// <summary>"No Rare heroes yet": the hero card icon, one short line and OK. Nothing is charged.</summary>
        void ShowNoHeroes(CharacterRarity rarity)
        {
            string rname = HeroPurchase.RarityName(rarity);
            string line = "No " + rname + " heroes yet";
            if (host.NewOverlay == null)
            {
                Info("Not yet", line);
                return;
            }
            RectTransform overlay = host.NewOverlay();
            float lineH = BundlesScreen.TextHeight(line, 48f, 740f);
            float buttonReserve = 50f + Mathf.Max(170f, UiKit.MinTouchRef) + 14f;
            float panelH = Mathf.Max(760f, 200f + 170f + 14f + lineH + buttonReserve);
            RectTransform panel = UiKit.BuildPopupFrame(overlay, "Not yet", art, new Vector2(860f, panelH), host.CloseOverlay);
            panel.name = "NoHeroesYet";
            BundlesScreen.AddHeroCardIcon(panel, new Vector2(0.5f, 1f), new Vector2(0f, -200f), 170f);
            Text t = HeroInfoText(panel, "Line", line, 200f + 170f + 14f, lineH, 740f, true, BundlesScreen.RarityInk(rarity));
            t.fontSize = Mathf.RoundToInt(Mathf.Max(48f, UiKit.MinBodyTextPx) * UiKit.TextScale);
            t.resizeTextMaxSize = t.fontSize;
            panel.gameObject.AddComponent<A11yLabel>().Text = line;
            ToyKit.PopupAction(panel, "OK", ToyKit.Button(1), Color.white, 50f, host.CloseOverlay);
        }

        /// <summary>The same reveal as a bundle's hidden card: the hero, "You got: name (rarity)" in the tier colour, OK. The copy is already saved.</summary>
        void ShowHeroReveal(CharacterSpec hero, int paid, string unit)
        {
            if (hero == null) return;
            string rarity = BundleCards.RarityName(hero.Rarity);
            string plain = "You got: " + hero.Name + " (" + rarity + ")";
            if (host.NewOverlay == null)
            {
                Info("Hero bought!", plain);
                return;
            }
            const float dollH = 480f, dollTop = 190f, gap = 12f, panelW = 860f;
            float nameY = dollTop + dollH + gap, nameH = BundlesScreen.TextHeight(plain, 50f, 780f);
            float paidY = nameY + nameH + gap, paidH = BundlesScreen.TextHeight("Paid 500,000 coins", 40f, 780f);
            float buttonReserve = 50f + Mathf.Max(170f, UiKit.MinTouchRef) + gap;
            float panelH = Mathf.Max(1300f, paidY + paidH + buttonReserve);
            RectTransform overlay = host.NewOverlay();
            RectTransform panel = UiKit.BuildPopupFrame(overlay, "You got!", art, new Vector2(panelW, panelH), host.CloseOverlay);
            panel.name = "HeroReveal";
            CharacterDef who = CharacterCatalog.Get(hero.Id);
            if (who != null)
            {
                RectTransform doll = MomoDoll.Build(panel, "Hero", dollH, who, art);
                BundlesScreen.PlaceTop(doll, dollTop, doll.sizeDelta.x, dollH);
            }
            string rich = "You got: " + hero.Name + " (<color=#" + ColorUtility.ToHtmlStringRGB(BundlesScreen.RarityInk(hero.Rarity)) + ">" + rarity + "</color>)";
            Text nm = UiKit.AddText(panel, "HeroName", rich, 50, UiKit.PanelInk, TextAnchor.MiddleCenter, true);
            UiKit.OnPanel(nm);
            nm.fontStyle = FontStyle.Bold;
            nm.horizontalOverflow = HorizontalWrapMode.Wrap;
            BundlesScreen.PlaceTop((RectTransform)nm.transform, nameY, 780f, nameH);
            HeroInfoText(panel, "Paid", "Paid " + Num(paid) + unit, paidY, paidH, 780f, false, UiKit.PanelInk);
            ToyKit.PopupAction(panel, "OK", ToyKit.Button(1), Color.white, 50f, host.CloseOverlay);
        }
    }
}
