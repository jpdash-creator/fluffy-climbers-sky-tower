using System.Collections;
using System.Collections.Generic;
using System.Text;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Monetization;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static FluffyClimbers.Tests.UxHarness;

namespace FluffyClimbers.Tests
{
    /// <summary>Critical UX: the bundles page, the bundle reveal, the name/info row, the buy frames and the timer offer.</summary>
    public partial class CriticalUxLayoutTests
    {
        // ---- bundles page and timer offer (docs/26 section 3) ----

        [UnityTest]
        public IEnumerator BundlesPageAndTimerOfferHaveNoOverlapAndFitEveryAspect() { return BundlesAudit(100); }

        /// <summary>CUX-5: the bundles page, its popups and the timer offer survive the 130 percent text size too.</summary>
        [UnityTest]
        public IEnumerator BundlesPageAndTimerOfferSurvive130PercentText() { return BundlesAudit(130); }

        /// <summary>Final Bugs 1 item 9: the yellow "Worth x4.2" pill on the purchase-result card is wide enough for its text (one line) at 100 and 130 percent on every aspect.</summary>
        [UnityTest]
        public IEnumerator BundleRevealWorthPillTextIsOneLineAt100And130Percent()
        {
            int prevPct = GameSettings.TextPercent;
            var problems = new List<string>();
            yield return Load("Meta");
            foreach (int pct in new[] { 100, 130 })
            {
                GameSettings.TextPercent = pct;
                var holder = new RenderTexture[1];
                foreach (UxAspect a in Aspects)
                {
                    UiKit.SafeAreaNormalized = () => FullSafe;
                    ShopScreen.Host h = ShowBundlesPage(5000, 0);
                    BundleDef def = GameSession.Progress.Bundles.All[0];
                    BundlesScreen.ShowReveal(h, def, CharacterDefs.Get("candygirl_u"), def.PriceGems);
                    yield return ApplyAspect(a, holder);
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    RectTransform pill = FindRt("WorthPill");
                    if (pill == null) { problems.Add("worth-pill@" + a.Name + "/" + pct + ": no worth pill on the reveal card"); continue; }
                    Text t = pill.GetComponentInChildren<Text>();
                    string tag = "worth-pill@" + a.Name + "/" + pct;
                    if (t == null) { problems.Add(tag + ": no worth text"); continue; }
                    if (t.cachedTextGenerator.lineCount > 1) problems.Add(tag + ": the worth text wraps onto " + t.cachedTextGenerator.lineCount + " lines");
                    if (t.fontSize < Mathf.RoundToInt(UiKit.MinBodyTextPx) - 1) problems.Add(tag + ": the worth text is below 16 sp");
                    Rect pb = CanvasBox(pill), tb = CanvasBox(t.rectTransform);
                    if (tb.xMin < pb.xMin - 0.5f || tb.xMax > pb.xMax + 0.5f) problems.Add(tag + ": the worth text leaves the pill");
                    RectTransform card = FindRt("CardReveal");
                    if (card != null) { Rect cb = CanvasBox(card); if (pb.xMin < cb.xMin - 0.5f || pb.xMax > cb.xMax + 0.5f) problems.Add(tag + ": the pill leaves the card"); }
                }
                Restore(holder);
            }
            DropBundlesCanvas();
            MetaUiActive(true);
            GameSettings.TextPercent = prevPct;
            Report(problems);
        }

        static GameObject bundlesTestCanvas;

        static void MetaUiActive(bool on)
        {
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c.name == "MetaUi") c.gameObject.SetActive(on);
        }

        static void DropBundlesCanvas()
        {
            if (bundlesTestCanvas != null) Object.DestroyImmediate(bundlesTestCanvas);
            bundlesTestCanvas = null;
        }

        /// <summary>A popup host for the page when it is drawn on its own canvas: the same modal "Popup" panel the Meta scene uses.</summary>
        static ShopScreen.Host BundlesTestHost(Canvas canvas, ArtCatalog art)
        {
            RectTransform popup = null;
            var host = new ShopScreen.Host();
            host.ClosePopup = () => { if (popup != null) Object.DestroyImmediate(popup.gameObject); popup = null; };
            host.CloseOverlay = host.ClosePopup;
            host.NewOverlay = () =>
            {
                host.ClosePopup();
                popup = UiKit.Rect(canvas.transform, "Popup");
                UiKit.Stretch(popup);
                popup.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
                return popup;
            };
            host.OpenPopup = (title, body, height) =>
            {
                RectTransform panel = UiKit.BuildPopupFrame(host.NewOverlay(), title, art, new Vector2(860f, height), host.ClosePopup);
                Text b = UiKit.AddText(panel, "Body", body, 44, Color.white);
                UiKit.OnPanel(b);
                UiKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(740f, Mathf.Min(520f, height - 214f - 200f)));
                b.alignment = TextAnchor.MiddleCenter;
            };
            host.PopupButton = (label, primary, y, action) => ToyKit.PopupAction(popup.Find("Panel"), label, ToyKit.Button(primary ? 1 : 0), Color.white, y, action);
            return host;
        }

        /// <summary>Draws the Bundles page the way the shop does (scene, ribbon, body, tab bar) on its own canvas, with the Meta canvas hidden so only the page is audited.</summary>
        static ShopScreen.Host ShowBundlesPage(int gems, int coins)
        {
            DropBundlesCanvas();
            MetaUiActive(false);
            GameSession.Progress.ResetAll();
            GameSession.Progress.AddGems(gems);
            GameSession.Progress.AddCoins(coins);
            Canvas canvas = UiKit.CreateCanvas("BundlesTestUi", 20);
            bundlesTestCanvas = canvas.gameObject;
            RectTransform screen = UiKit.SafeArea(canvas.transform);
            Text c, g, s;
            ShopChrome.BuildScene(screen, GameSession.Art, GameSession.Progress, out c, out g, out s);
            RectTransform body = ShopChrome.BuildBody(screen, "Bundles", ShopChrome.RibbonColor.Yellow, false);   // no fixed banner: it is the first scroll item (C2.a)
            ShopChrome.SetScrollBanner(body, "Bundles");
            ShopScreen.Host host = BundlesTestHost(canvas, GameSession.Art);
            BundlesScreen.Build(body, GameSession.Progress, GameSession.Art, host, null);
            ShopChrome.BuildTabBar(screen, ShopChrome.TabBundles, null, null);
            return host;
        }

        static void ClickByName(string name)
        {
            foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                if (b.gameObject.activeInHierarchy && b.name.StartsWith(name)) { b.onClick.Invoke(); return; }
        }

        /// <summary>Clean wallet with a running daily offer: the clock stands one minute after today's scheduled start.</summary>
        static void TimerOfferState()
        {
            DropBundlesCanvas();
            MetaUiActive(true);
            ProgressService p = GameSession.Progress;
            p.ResetAll();
            p.BundleOfferEnabled = true;
            p.BundleLocalOffset = System.TimeSpan.Zero;
            System.DateTime at = BundleSchedule.StartLocal(p.BundleScheduleSeed, System.DateTime.UtcNow.Date).AddMinutes(1);
            p.BundleClock = () => at;
        }

        [UnityTest]
        public IEnumerator BundleNameSharesTheRowWithTheInfoButton() { return BundleNameRowAudit(100); }

        [UnityTest]
        public IEnumerator BundleNameSharesTheRowWithTheInfoButtonAt130PercentText() { return BundleNameRowAudit(130); }

        /// <summary>Bug List 3 D3: on every bundle card the name is right of the "i", on the same centre line, and ends before the Worth text; the name font stays at least 16 sp.</summary>
        IEnumerator BundleNameRowAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            yield return Load("Meta");
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                foreach (Rect safe in new[] { FullSafe, NotchSafe })
                {
                    Rect s = safe;
                    UiKit.SafeAreaNormalized = () => s;
                    ShowBundlesPage(5000, 0);
                    yield return ApplyAspect(a, holder);
                    yield return null;
                    string tag = "bundle-name-row@" + a.Name + (safe == NotchSafe ? "+notch" : "") + "/" + textPercent;
                    int cards = 0;
                    foreach (var card in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                    {
                        if (!card.gameObject.activeInHierarchy || !card.name.StartsWith("Bundle_")) continue;
                        RectTransform info = card.Find("BundleInfo") as RectTransform, name = card.Find("Name") as RectTransform, worth = card.Find("Worth") as RectTransform;
                        if (info == null || name == null || worth == null) { problems.Add(tag + ": " + card.name + " lacks BundleInfo/Name/Worth"); continue; }
                        cards++;
                        Rect ib = CanvasBox(info), nb = CanvasBox(name), wb = CanvasBox(worth);
                        if (nb.xMin < ib.xMax - 0.5f) problems.Add(tag + ": " + card.name + " name starts left of the end of the i button");
                        if (nb.xMax > wb.xMin + 0.5f) problems.Add(tag + ": " + card.name + " name runs into the Worth text");
                        if (Mathf.Abs(nb.center.y - ib.center.y) > 2f) problems.Add(tag + ": " + card.name + " name is not on the i button's centre line (" + nb.center.y + " vs " + ib.center.y + ")");
                        var txt = name.GetComponent<UnityEngine.UI.Text>();
                        if (txt != null && txt.resizeTextMinSize < Mathf.RoundToInt(UiKit.MinBodyTextPx)) problems.Add(tag + ": name min font below 16 sp");
                        if (txt != null)
                        {
                            // the wrapped name must fit its row (so it cannot reach the chips below), in canvas pixels like the layout audit.
                            // Text.preferredHeight is already in rect units (it divides by pixelsPerUnit itself), so only the rect-to-canvas ratio is applied.
                            float needed = txt.preferredHeight * (nb.height / Mathf.Max(0.01f, name.rect.height));
                            if (needed > nb.height * 1.15f + 1f) problems.Add(tag + ": " + card.name + " name text (" + needed + " px) is taller than its row (" + nb.height + " px)");   // 15 percent tolerance: the real overlap audit is the authority, this is a sanity check
                        }
                    }
                    if (cards == 0) problems.Add(tag + ": no bundle cards found");
                }
            }
            Report(problems);
        }

        [UnityTest]
        public IEnumerator BundleBuyButtonsSitInABrownFrame() { return BundleBuyFrameAudit(100); }

        [UnityTest]
        public IEnumerator BundleBuyButtonsSitInABrownFrameAt130PercentText() { return BundleBuyFrameAudit(130); }

        /// <summary>Bug List 4 E1: on every bundle card the green Buy button is a child of the brown BuyFrame plate (same brown as the Coins strip), at least 48 dp, with at least 8 dp of frame around it, inside the card and clear of the "i", name, Worth text and chips. The Refresh buttons have no frame.</summary>
        IEnumerator BundleBuyFrameAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            yield return Load("Meta");
            var problems = new List<string>();
            var holder = new RenderTexture[1];
            foreach (UxAspect a in Aspects)
            {
                foreach (Rect safe in new[] { FullSafe, NotchSafe })
                {
                    Rect s = safe;
                    UiKit.SafeAreaNormalized = () => s;
                    ShowBundlesPage(5000, 0);
                    yield return ApplyAspect(a, holder);
                    yield return null;
                    string tag = "bundle-buy-frame@" + a.Name + (safe == NotchSafe ? "+notch" : "") + "/" + textPercent;
                    int cards = 0;
                    float minPx = UiKit.MinTouchPx;
                    foreach (var card in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                    {
                        if (!card.gameObject.activeInHierarchy || !card.name.StartsWith("Bundle_")) continue;
                        RectTransform frame = card.Find("BuyFrame") as RectTransform;
                        RectTransform buy = frame != null ? frame.Find("Buy") as RectTransform : null;
                        if (frame == null || buy == null) { problems.Add(tag + ": " + card.name + " has no BuyFrame/Buy"); continue; }
                        cards++;
                        Rect cb = CanvasBox(card), fb = CanvasBox(frame), bb = CanvasBox(buy);
                        var fi = frame.GetComponent<UnityEngine.UI.Image>();
                        if (fi == null || (Vector4)fi.color != (Vector4)BundlesScreen.BuyFrameColor) problems.Add(tag + ": " + card.name + " frame is not the Coins brown");
                        if (bb.width < minPx - 0.5f || bb.height < minPx - 0.5f) problems.Add(tag + ": " + card.name + " buy button below 48 dp");
                        if (bb.xMin - fb.xMin < 8f - 0.5f || fb.xMax - bb.xMax < 8f - 0.5f || bb.yMin - fb.yMin < 8f - 0.5f || fb.yMax - bb.yMax < 8f - 0.5f)
                            problems.Add(tag + ": " + card.name + " frame padding below 8 dp");
                        if (fb.xMin < cb.xMin - 0.5f || fb.xMax > cb.xMax + 0.5f || fb.yMin < cb.yMin - 0.5f || fb.yMax > cb.yMax + 0.5f) problems.Add(tag + ": " + card.name + " frame leaves the card");
                        foreach (string other in new[] { "BundleInfo", "Name", "Worth" })
                        {
                            RectTransform o = card.Find(other) as RectTransform;
                            if (o != null && CanvasBox(o).Overlaps(fb)) problems.Add(tag + ": " + card.name + " frame overlaps " + other);
                        }
                        foreach (Transform ch in card)
                            if (ch.name == "Chip" && ch.gameObject.activeInHierarchy && CanvasBox((RectTransform)ch).Overlaps(fb)) problems.Add(tag + ": " + card.name + " frame overlaps a chip");
                    }
                    if (cards == 0) problems.Add(tag + ": no bundle cards found");
                    foreach (string refresh in new[] { "RefreshGems" })
                    {
                        RectTransform rb = FindRt(refresh);
                        if (rb != null && rb.parent.name == "BuyFrame") problems.Add(tag + ": " + refresh + " must not have the brown frame");
                    }
                }
            }
            DropBundlesCanvas();
            Report(problems);
        }

        IEnumerator BundlesAudit(int textPercent)
        {
            GameSettings.TextPercent = textPercent;
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();

            yield return CheckScreen("bundles-page-empty-wallet", () => ShowBundlesPage(0, 0), problems);
            yield return CheckScreen("bundles-page-rich", () => ShowBundlesPage(5000, 500), problems);
            yield return CheckScreen("bundles-info", () => { ShowBundlesPage(5000, 0); ClickByName("BundleInfo"); }, problems);   // the "i" popup of one bundle: icons, hero chance, x worth
            yield return CheckScreen("bundles-not-enough-gems-popup", () => { ShowBundlesPage(0, 0); ClickByName("Buy"); }, problems);
            yield return CheckScreen("bundles-confirm-popup", () => { ShowBundlesPage(5000, 0); ClickByName("Buy"); }, problems);
            yield return CheckScreen("bundles-card-reveal", () => { ShowBundlesPage(5000, 0); ClickByName("Buy"); ClickByName("Buy for"); }, problems);   // "You got: name (rarity)" with the hero portrait
            yield return CheckScreen("bundles-card-reveal-long-name", () =>
            {
                ShopScreen.Host h = ShowBundlesPage(5000, 0);
                BundleDef four = null;
                foreach (BundleDef d in GameSession.Progress.Bundles.All) if (d.PowerUps.Count == 4) { four = d; break; }   // the longest "also in" line
                BundlesScreen.ShowReveal(h, four ?? GameSession.Progress.Bundles.All[0], CharacterDefs.Get("candygirl_u"));
            }, problems);
            yield return CheckScreen("bundles-card-reveal-no-hero-fallback", () => { ShopScreen.Host h = ShowBundlesPage(5000, 0); BundlesScreen.ShowReveal(h, GameSession.Progress.Bundles.All[0], null); }, problems);
            yield return CheckScreen("bundles-refreshed-with-gems", () => { ShowBundlesPage(5000, 500); ClickByName("RefreshGems"); }, problems);
            yield return CheckScreen("bundles-refresh-toast-broke", () => { ShowBundlesPage(0, 0); ClickByName("RefreshGems"); }, problems);
            DropBundlesCanvas();
            MetaUiActive(true);

            // Timer offer: the corner button on the home and map screens, and its popup.
            yield return CheckScreen("timer-offer-home", () => { TimerOfferState(); meta.ShowMenu(); }, problems);
            yield return CheckScreen("timer-offer-map", () => { TimerOfferState(); meta.ShowMap(); }, problems);
            yield return CheckScreen("timer-offer-popup", () => { TimerOfferState(); meta.ShowMenu(); ClickByName("BundleOffer"); }, problems);
            yield return CheckScreen("timer-offer-info", () => { TimerOfferState(); meta.ShowMenu(); ClickByName("BundleOffer"); ClickByName("BundleInfo"); }, problems);
            Report(problems);
        }
    }
}
