using System;
using System.Collections.Generic;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Meta scene: main menu, world map, level select (25 levels per region in regions 1 to 5, 15 in the others for now; stars, locks), level info popup,
    /// region gem-skip popup and settings. Built in code from the sliced art (no prefabs yet).
    /// </summary>
    public sealed partial class MetaController : MonoBehaviour
    {
        ContentRepository repo;
        ProgressService progress;
        ArtCatalog art;
        Canvas canvas;
        RectTransform screenRoot; // full-bleed root (backgrounds)
        RectTransform screen;     // safe-area content of the current screen: all text and buttons live under here
        RectTransform popup;
        RectTransform momo;
        Vector2 momoBase;
        Text coinText, gemText;
        string currentRegionId;

        public string CurrentScreen { get; private set; }

        void Start()
        {
            GameSession.EnsureInit();
            GameSettings.ApplyTextScale();
            AudioManager.SetMusic(MusicTrack.Meta);
            repo = GameSession.Repo;
            progress = GameSession.Progress;
            art = GameSession.Art;
            canvas = UiKit.CreateCanvas("MetaUi", 0);
            canvas.transform.SetParent(transform, false);
            progress.Changed += RefreshWallet;
            if (LoginFlow.Gate(canvas.transform, EnterGame))
            {
                CurrentScreen = LoginFlow.ScreenName;   // no screen of the game exists until the sign-in passed
                MaybeRequireUpdate();   // the forced update must be able to show on the Play screen too
            }
            else EnterGame();
        }

        /// <summary>Everything the Meta scene does once the player may play: at once, or after the launch sign-in.</summary>
        void EnterGame()
        {
            if (this == null || canvas == null) return;
            progress.RecordLogin();   // reward statistics: today's login (saves only the first time each day); after the sign-in, so it cannot look like a change against the account save

            if (!string.IsNullOrEmpty(GameSession.PendingRegionId))
            {
                string id = GameSession.PendingRegionId;
                GameSession.PendingRegionId = null;
                ShowLevels(repo.GetRegion(id));
            }
            else ShowMenu();
            LoginFlow.Begin(canvas.transform, ShowMenu);   // a linked player whose saves were not compared yet syncs in the background
            progress.NoteReviewFirstDay(System.DateTime.UtcNow);
            StartCoroutine(ReviewService.ShowWhenIdle(() => popup == null));   // Google's review card after a won level, once no pop-up is open
            StartLeaderboard();   // MetaController.Leaderboard.cs: remote config switch (default OFF), silent sign-in of a returning player, a pending consent popup
        }

        void OnDestroy()
        {
            if (progress != null) progress.Changed -= RefreshWallet;
        }

        void Update()
        {
            // Play time counts only while a run is live (RunController.Tick); menus, shop and idle time do not count.
            if (mapContent != null && mapViewport != null && (Mathf.Abs(mapViewport.rect.width - mapWidthSeen) > 0.5f || Mathf.Abs(mapViewport.rect.height - mapHeightSeen) > 0.5f) && mapViewport.rect.width > 2f)
            {
                float norm = mapScroll.verticalNormalizedPosition;
                SizeMap();
                mapScroll.verticalNormalizedPosition = norm;   // the window changed shape: keep looking at the same part of the map
            }
            KeepUpdateOnTop();   // MetaController.Update.cs: forced update card
            UpdateBack();   // MetaController.Back.cs: the phone's Back button
            if (CurrentScreen != LoginFlow.ScreenName) UpdateHelp();   // MetaController.Help.cs: first-time help, polled four times a second
            if (momo != null && !GameSettings.ReducedMotion) momo.anchoredPosition = momoBase + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 2.2f) * 22f);
        }

        // ---------------- helpers ----------------

        RectTransform NewScreen(string name)
        {
            if (screenRoot != null) Destroy(screenRoot.gameObject);
            ClosePopup();
            CloseHelp();   // MetaController.Help.cs
            momo = null;
            coinText = null;
            gemText = null;
            starText = null;
            levelsText = null;
            regionStarsText = null;
            gameplayRow = null;   // MetaController.Gameplay.cs: the five setting buttons of the level screen
            levelPath = null;     // the level path of the level screen (a pending LayoutPath of the old screen stops when it sees this)
            screenRoot = UiKit.Rect(canvas.transform, name);
            UiKit.Stretch(screenRoot);
            screen = UiKit.SafeArea(screenRoot);
            CurrentScreen = name;
            return screen;
        }

        Sprite Btn(int i) { return ToyKit.Button(i == 1 ? 1 : 0) ?? (art != null ? ArtCatalog.Pick(art.Buttons, i) : null); }

        void SkyBackground() { Theme.SkyBackground(screenRoot); }

        /// <summary>The level screen shows the painted background of ITS region (owner, 2026-10-24), calmed with a blue veil so the path and nodes read.</summary>
        void LevelBackground(RegionArt ra)
        {
            if (ra == null || ra.BgFar == null) { SkyBackground(); return; }
            Background(ra.BgFar, Color.white);
            Image veil = UiKit.AddImage(screenRoot, "BgVeil", null, new Color(0.08f, 0.2f, 0.42f, 0.30f));
            veil.preserveAspect = false;
            UiKit.Stretch(veil.rectTransform);
            veil.transform.SetSiblingIndex(1);
        }

        void Background(Sprite sprite, Color fallback)
        {
            UiKit.AddCoverBackground(screenRoot, "Bg", sprite, fallback);   // cover-fit: fills any aspect without stretching the art
        }

        Text starText;

        Text levelsText, regionStarsText;

        /// <summary>
        /// Currency pills (coins, gems, total stars) in one row to the right of the back button (owner issue 15.4: nothing leaves its pill). Used by
        /// the world map and the level screen.
        /// </summary>
        void AddPillRow()
        {
            WalletBar bar = WalletBar.Build(screen, "CurrencyBar", art, 16f, 112f, true);
            coinText = bar.Coins;
            gemText = bar.Gems;
            starText = bar.Stars;
            RefreshWallet();
        }

        /// <summary>
        /// Level screen header: the three currency pills, then two region progress pills. Since Final Change 1 (owner 2026-11-22) the two progress pills show the
        /// SELECTED Gameplay setting: levels cleared on it (of 25) and stars earned on it (of 75); <see cref="RefreshRegionPills"/> redraws them when the setting changes.
        /// </summary>
        void AddLevelsWallet(RegionDef region)
        {
            AddPillRow();
            RectTransform row = WalletBar.AddRow(screen, "RegionBar", 140f, 96f);
            levelsText = ToyKit.WalletPillFlex(row, "LevelsPill", ToyKit.Get("icon_flag"), WalletBar.CoinInk, 96f);
            regionStarsText = ToyKit.WalletPillFlex(row, "RegionStarsPill", art != null ? art.StarFilled : null, WalletBar.StarInk, 96f);
            levelsText.transform.parent.gameObject.AddComponent<A11yLabel>();
            regionStarsText.transform.parent.gameObject.AddComponent<A11yLabel>();
            RefreshRegionPills(region);
        }

        /// <summary>The flag pill (levels cleared) and the star pill (stars earned) of a region for the SELECTED Gameplay setting, with their accessibility text.</summary>
        void RefreshRegionPills(RegionDef region)
        {
            if (region == null) return;
            int mode = GameSettings.Difficulty;
            string setting = GameSettings.DifficultyNames[Mathf.Clamp(mode, 0, GameSettings.DifficultyNames.Length - 1)];
            int levels = region.Levels.Count;
            if (levelsText != null)
            {
                int cleared = progress.LevelsClearedInRegion(region, mode);
                UiKit.SetText(levelsText, cleared + "/" + levels);
                var a11y = levelsText.transform.parent.GetComponent<A11yLabel>();
                if (a11y != null) a11y.Text = cleared + " of " + levels + " levels cleared on " + setting;
            }
            if (regionStarsText != null)
            {
                int stars = progress.StarsInRegion(region, mode);
                UiKit.SetText(regionStarsText, stars + "/" + levels * 3);
                var a11y = regionStarsText.transform.parent.GetComponent<A11yLabel>();
                if (a11y != null) a11y.Text = stars + " of " + levels * 3 + " stars on " + setting;
            }
        }

        void RefreshWallet()
        {
            if (coinText != null) UiKit.SetText(coinText, progress.Coins.ToString());
            if (gemText != null) UiKit.SetText(gemText, progress.Gems.ToString());
            if (starText != null)
            {
                // Wallet star pill: the stars of ALL five Gameplay settings and all playable regions added up (StarsInRegion without a setting sums the settings).
                int stars = 0;
                for (int i = 1; i <= GameSession.PlayableRegions; i++)
                {
                    RegionDef r = repo.TryGetRegionByIndex(i);
                    if (r != null) stars += progress.StarsInRegion(r);
                }
                UiKit.SetText(starText, stars.ToString());
            }
        }

        /// <summary>Round icon button at the top-left (home or back arrow): no text, with an accessibility label.</summary>
        void AddBack(string label, Action action)
        {
            Button b = ToyKit.GlyphButton(screen, "Back", label, 2, Glyphs.Left, new Vector2(150f, 150f), action);
            UiKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(150f, 150f));
        }

        // ---------------- main menu ----------------

        public void ShowMenu()
        {
            NewScreen("Menu");
            lastMapOffset = -1f;   // the map opens on the current region again after a visit to the menu
            int latest = progress != null ? Mathf.Clamp(progress.HighestUnlockedRegionIndex(), 1, Mathf.Max(1, GameSession.PlayableRegions)) : 1;   // the latest UNLOCKED region (docs/23)
            RegionArt meadow = art != null ? (art.ForRegion(latest) ?? art.ForRegion(1)) : null;
            Background(meadow != null ? meadow.BgFar : null, new Color(0.08f, 0.09f, 0.16f, 1f));
            // Bug List 1 B1.c/B1.d: no wallet pills, no round account button and no gear in the top row of Home any more.
            // owner 2026-11-12: the title banner (with its small Momo) sits at the centre, at the same rect as on the login screen; no big hero and no version label on Home
            LoginScreen.AddHomeLogo(screen);
            AddHomeButtons();   // Bug List 1 B1.a/B1.b: one end-to-end Play button with the Settings button above it (MetaController.Home.cs)
            BundleTimerButton.Attach(screen, progress, art, BundleHost(), RefreshWallet, true, 0f, true, HomeSettingsTop() + HomeGap);   // timer bundle offer, bottom right above Settings (docs/26, owner 2026-12-20)
            MaybeShowHeroReveal();
            MaybeRequireUpdate();   // forced update when Play has a newer version (MetaController.Update.cs)
            MaybeAskNotifications();   // Android 13+ permission asks, only when nothing else is open (MetaController.Notifications.cs)
        }

        // ---------------- new hero reveal (docs/21) ----------------

        /// <summary>Shows the one-time "New hero joins you!" pop-up for the first unlocked hero not revealed yet (home and map). The next one follows after OK.</summary>
        void MaybeShowHeroReveal()
        {
            if (progress == null) return;
            System.Collections.Generic.List<string> pending = progress.PendingHeroReveals();
            if (pending.Count == 0) return;
            ShowHeroReveal(CharacterCatalog.Get(pending[0]));
        }

        /// <summary>The reveal card for one hero with its single OK button. OK saves the reveal (so it shows once) and moves on to the next pending hero.</summary>
        public void ShowHeroReveal(CharacterDef who)
        {
            if (who == null) return;
            RectTransform card = HeroRevealCard.Build(NewOverlay(), who, art);
            string id = who.Id;
            HeroRevealCard.AddOk(card, () =>
            {
                if (progress != null) progress.MarkHeroRevealed(id);
                ClosePopup();
                MaybeShowHeroReveal();
            });
        }

        /// <summary>
        /// The persistent bottom tab bar (docs/16 section C). World Map and Level screen (<paramref name="withPlay"/> false, owner Bug List 1 B5.d, leaderboard 2026-11-12): four equal
        /// items, Shop | Leaderboard (crown) | Character | Daily Rewards (gift, red dot when claimable); the VIP crown lives in the Shop. Home: Shop | PLAY (two slots) | Heroes.
        /// Heroes screen: Shop | PLAY | Character.
        /// </summary>
        void AddTabBar(int selected, bool withPlay = true, bool home = false)
        {
            var items = new System.Collections.Generic.List<ToyKit.BarItem>();
            var tabOf = new System.Collections.Generic.List<int>();
            items.Add(new ToyKit.BarItem { Icon = "icon_shop", Caption = "Shop", A11y = "Shop" }); tabOf.Add(ToyKit.TabShop);
            if (!withPlay) { items.Add(new ToyKit.BarItem { Icon = "icon_crown", Caption = "Leaderboard", A11y = "Leaderboard" }); tabOf.Add(ToyKit.TabLeaderboard); }
            if (withPlay) { items.Add(new ToyKit.BarItem { Icon = "icon_play", Caption = "PLAY", A11y = "Play", Raised = true, Span = home ? 2 : 1 }); tabOf.Add(ToyKit.TabPlay); }
            if (home) items.Add(new ToyKit.BarItem { Icon = "icon_heroes", Caption = "Heroes", A11y = "Characters" });
            else items.Add(new ToyKit.BarItem { Icon = "icon_heroes", IconSprite = ShopIcons.CharacterPower, Caption = "Character", A11y = "Characters" });
            tabOf.Add(ToyKit.TabHeroes);
            if (!withPlay)
            {
                bool claim = progress != null && progress.HasClaimable();
                items.Add(new ToyKit.BarItem { Icon = "icon_daily", Caption = "Rewards", A11y = "Daily rewards", Badge = claim });
                tabOf.Add(ToyKit.TabDaily);
            }
            int[] map = tabOf.ToArray();
            ToyKit.BuildIconBar(screen, items.ToArray(), selected < 0 ? -1 : System.Array.IndexOf(map, selected), i => OnTab(map[i]));
        }

        void OnTab(int tab)
        {
            switch (tab)
            {
                case ToyKit.TabShop: if (CurrentScreen != "Shop") ShowShop(); break;
                case ToyKit.TabPlay: ShowMap(); break;
                case ToyKit.TabSubscription: if (CurrentScreen != "Shop" || shop == null || shop.Tab != ShopScreen.TabVip) ShowSubscription(); break;   // VIP = the shop's crown tab
                case ToyKit.TabHeroes: if (CurrentScreen != "Characters") ShowCharacters(); break;
                case ToyKit.TabDaily: ShowRewards(); break;
                case ToyKit.TabLeaderboard: if (CurrentScreen != LeaderboardScreen.ScreenName) ShowLeaderboard(); break;   // a signed-out player sees the sign-in card there
            }
        }

        // ---------------- treasure chests ----------------

        Action treasureReturn;
        bool treasureWithPlay = true;

        /// <summary>The Treasure Chest screen while it is showing (null on every other screen). Tests drive purchases through it.</summary>
        public TreasureChestScreen CurrentTreasure { get { return CurrentScreen == "Shop" && shop != null ? shop.Treasure : null; } }

        /// <summary>Where Back goes from the chests: the screen that opened them. The bar keeps PLAY only where the caller had it (home, shop).</summary>
        Action TreasureReturnFor(string from)
        {
            switch (from)
            {
                case "Map": treasureWithPlay = false; return ShowMap;
                case "Levels":
                    {
                        treasureWithPlay = false;
                        RegionDef r = currentRegionId != null ? repo.GetRegion(currentRegionId) : null;
                        if (r == null) return ShowMenu;
                        return () => ShowLevels(r);
                    }
                case "Shop": treasureWithPlay = true; return () => ShowShop();
                default: treasureWithPlay = true; return ShowMenu;
            }
        }

        // ---------------- navigation origin (Bug List 8 item 1e) ----------------

        /// <summary>Where Back goes from the Heroes screen: the screen that opened it (World map, Level screen, otherwise home). Set only when the Heroes screen is entered from OUTSIDE its own family of screens.</summary>
        Action heroesReturn;
        /// <summary>Where Back goes from the Rewards screen (World map, Level screen, otherwise home).</summary>
        Action rewardsReturn;

        static bool InHeroesFamily(string screen) { return screen == "Characters" || screen == AllHeroesScreen.ScreenName || screen == MergeScreen.ScreenName || screen == PowersScreen.ScreenName || screen == HeroSheetScreen.ScreenName; }

        /// <summary>The action that returns to <paramref name="from"/> when it is the World map or a Level screen (the screen's region), else home. Shared by the Heroes and Rewards screens.</summary>
        Action OriginReturnFor(string from)
        {
            switch (from)
            {
                case "Map": return ShowMap;
                case "Levels":
                    {
                        RegionDef r = currentRegionId != null && repo != null ? repo.GetRegion(currentRegionId) : null;
                        if (r == null) return ShowMenu;
                        return () => ShowLevels(r);
                    }
                default: return ShowMenu;
            }
        }

        /// <summary>Treasure Chest screen (docs/22 point 3): opened from the bottom bar Chests tab and the shop's first section; Back returns to the caller.</summary>
        public void ShowTreasureChests()
        {
            // docs/26: the Treasure Shop is the Chests tab of the shop (ShopChrome look); Back goes home like every shop page.
            ShowShop(ShopScreen.TabVip, ShopScreen.VipChestsSection);   // owner issue 35: chests are the second section of the VIP tab
        }

        // ---------------- shop ----------------

        ShopScreen shop;

        /// <summary>The shop while its screen is showing (null on every other screen). Tests drive purchases through it.</summary>
        public ShopScreen CurrentShop { get { return CurrentScreen == "Shop" ? shop : null; } }

        /// <summary>Shop (docs/14, docs/26 section 8b): four tabs. A normal entry (no arguments) always opens the Gems / Coins tab at the top; deep links pass a tab and section.</summary>
        public void ShowShop(int tab = ShopScreen.DefaultTab, int section = ShopScreen.AutoSection)
        {
            if (CurrentScreen != "Shop") treasureReturn = TreasureReturnFor(CurrentScreen);   // Back returns to the caller (home, map, levels)
            NewScreen("Shop");
            SkyBackground();
            progress.LaunchPromoActive = GameSettings.LaunchPromo;
            var host = new ShopScreen.Host
            {
                OpenPopup = (title, body, height) => OpenPopup(title, body, height),
                PopupButton = (label, primary, y, action) => PopupButton(label, Btn(primary ? 1 : 0), Color.white, y, action),
                ClosePopup = ClosePopup,
                NewOverlay = NewOverlay,
                CloseOverlay = ClosePopup,
                OpenTreasureChests = ShowTreasureChests,
            };
            shop = new ShopScreen(screen, progress, ShopCatalog.FromRepository(repo), art, host);
            shop.Build(tab, section);
            Action shopBack = treasureReturn;
            AddBack("Back", () => { if (shopBack != null) shopBack(); else ShowMenu(); });
            coinText = shop.CoinText;     // RefreshWallet keeps these two current after every purchase
            gemText = shop.GemText;
            RefreshWallet();
        }

        // ---------------- subscription (docs/26 section 2) ----------------

        /// <summary>The Subscription section of the shop's VIP tab while it is showing (null on every other screen). Tests drive purchases through it.</summary>
        public SubscriptionScreen CurrentSubscription { get { return CurrentScreen == "Shop" && shop != null ? shop.Subscription : null; } }

        /// <summary>
        /// VIP (owner issue 35): the Subscription section is the first part of the shop's VIP tab (crown), above the Chests section. Opened from the bottom bar's
        /// crown and the old callers; Back returns to the screen that opened it (home, map, levels), like the rest of the shop.
        /// </summary>
        public void ShowSubscription()
        {
            ShowShop(ShopScreen.TabVip, ShopScreen.VipSubscriptionSection);
        }

        // ---------------- rewards (docs/26 section 4) ----------------

        RewardsScreen rewards;

        /// <summary>The Rewards screen while it is showing (null on every other screen). Tests drive claims through it.</summary>
        public RewardsScreen CurrentRewards { get { return CurrentScreen == "Rewards" ? rewards : null; } }

        public void ShowRewards() { ShowRewards(RewardTab.Main); }

        /// <summary>Rewards: tabs Main | Daily | Weekly, opened from the home button; Back returns to the home screen.</summary>
        public void ShowRewards(RewardTab tab)
        {
            if (CurrentScreen != "Rewards") rewardsReturn = OriginReturnFor(CurrentScreen);   // a tab switch inside Rewards keeps the first caller
            NewScreen("Rewards");
            Background(null, new Color(0.30f, 0.34f, 0.64f, 1f));   // the blue-purple quest look
            progress.RecordLogin();
            var host = new RewardsScreen.Host { NewOverlay = NewOverlay, CloseOverlay = ClosePopup, Back = () => { if (rewardsReturn != null) rewardsReturn(); else ShowMenu(); } };
            rewards = new RewardsScreen(screen, progress, repo, art, host);
            rewards.Build(tab);   // its own Back arrow sits bottom left
            coinText = rewards.CoinText;
            gemText = rewards.GemText;
            RefreshWallet();
        }

        // ---------------- characters ----------------

        CharactersScreen characters;

        public CharactersScreen CurrentCharacters { get { return CurrentScreen == "Characters" ? characters : null; } }

        /// <summary>Characters: the chosen character on the land stage (the current region's backdrop, grass and the dirt oval) and the list of characters below.</summary>
        public void ShowCharacters()
        {
            if (!InHeroesFamily(CurrentScreen)) heroesReturn = OriginReturnFor(CurrentScreen);   // remember the caller (map, levels, home)
            NewScreen("Characters");
            Stage stage = StageScene.Build(screenRoot, art, progress, StageScene.CharacterLayout());
            characters = new CharactersScreen(screen, progress, art, new CharactersScreen.Host { Stage = stage, OpenHero = who => ShowHeroSheet(who, ShowCharacters), OpenMerge = ShowMerge, OpenAllHeroes = ShowAllHeroes, OpenPowers = ShowPowers });
            characters.Build();
            AddBack("Back", () => { if (heroesReturn != null) heroesReturn(); else ShowMenu(); });   // no bottom tab bar on the Heroes screen (Bug List 6 item 3b): the three tabs are the row under the stage
            coinText = characters.CoinText;
            gemText = characters.GemText;
            RefreshWallet();
        }

        // ---------------- all heroes (docs/34 section 10) ----------------

        AllHeroesScreen allHeroes;

        public AllHeroesScreen CurrentAllHeroes { get { return CurrentScreen == AllHeroesScreen.ScreenName ? allHeroes : null; } }

        /// <summary>All Heroes: every character of the game, grouped by region, locked ones greyed with a padlock. Opened from the All Heroes button on the Heroes screen; Back returns there.</summary>
        public void ShowAllHeroes()
        {
            NewScreen(AllHeroesScreen.ScreenName);
            allHeroes = new AllHeroesScreen(screen, screenRoot, progress, art, new AllHeroesScreen.Host
            {
                NewOverlay = NewOverlay,
                CloseOverlay = ClosePopup,
                Back = ShowCharacters,
                OpenHeroSheet = id => ShowHeroSheet(CharacterCatalog.Get(id), ShowAllHeroes),   // Bug List 8 item 1c: the existing stat sheet; Back returns to All Heroes
                OpenMerge = ShowMerge,
                OpenPowers = ShowPowers,
                RegionName = i => { RegionDef r = repo != null ? repo.TryGetRegionByIndex(i) : null; return r != null ? r.Name : null; },
            });
            allHeroes.Build();
        }

        // ---------------- powers (Bug List 6 item 3a: the third tab of the Heroes screen) ----------------

        PowersScreen powers;

        public PowersScreen CurrentPowers { get { return CurrentScreen == PowersScreen.ScreenName ? powers : null; } }

        /// <summary>Powers: the 7 power-ups with the number the player owns at the bottom right of each card; nothing to buy. Opened from the Powers tab; Back returns to the Heroes screen.</summary>
        public void ShowPowers()
        {
            NewScreen(PowersScreen.ScreenName);
            powers = new PowersScreen(screen, screenRoot, progress, new PowersScreen.Host { NewOverlay = NewOverlay, CloseOverlay = ClosePopup, Back = ShowCharacters, OpenAllHeroes = ShowAllHeroes, OpenMerge = ShowMerge });
            powers.Build();
        }

        // ---------------- character merge (docs/34) ----------------

        MergeScreen merge;

        public MergeScreen CurrentMerge { get { return CurrentScreen == MergeScreen.ScreenName ? merge : null; } }

        public void ShowMerge() { ShowMerge(null); }

        /// <summary>Merge: 3 copies of a hero become 1 of its next tier. Opened from the Merge icon on the Heroes screen; Back returns to the Heroes screen.</summary>
        public void ShowMerge(string preselectId)
        {
            NewScreen(MergeScreen.ScreenName);
            merge = new MergeScreen(screen, screenRoot, progress, art, new MergeScreen.Host { NewOverlay = NewOverlay, CloseOverlay = ClosePopup, Back = ShowCharacters, OpenAllHeroes = ShowAllHeroes, OpenPowers = ShowPowers });
            merge.Build(preselectId);
        }

        // ---------------- hero sheet ----------------

        HeroSheetScreen heroSheet;

        public HeroSheetScreen CurrentHeroSheet { get { return CurrentScreen == HeroSheetScreen.ScreenName ? heroSheet : null; } }

        /// <summary>
        /// The hero sheet of one hero (docs/21, 29): opened by tapping the hero or the (i) next to it on the home screen, and by a hero tile on the Heroes screen.
        /// Back AND the red X return to <paramref name="back"/> (home when null): the screen it was opened from (owner 2026-11-25; the X used to go home). <paramref name="dataOverride"/> lets tests show a fake hero (for example a Legendary).
        /// </summary>
        public void ShowHeroSheet(CharacterDef who, Action back = null, HeroSheetData dataOverride = null)
        {
            who = who ?? CharacterCatalog.Selected;
            Action goBack = back ?? ShowMenu;
            NewScreen(HeroSheetScreen.ScreenName);
            SkyBackground();
            CharacterDef pick = who;
            string lockedHow = progress != null && dataOverride == null && !CharacterCatalog.Owns(progress, who) ? LockedHeroHow(who.Id) : null;   // Final Bugs 2 #19: a hero that is not owned can be looked at, never chosen
            heroSheet = new HeroSheetScreen(screen, who, art, dataOverride ?? HeroSheetData.For(who), CharacterCatalog.Selected == who, goBack, goBack,
                () =>
                {
                    if (progress != null && dataOverride == null && !CharacterCatalog.Owns(progress, pick)) return;
                    CharacterCatalog.Selected = pick; ShowHeroSheet(pick, goBack, dataOverride);
                },
                other => ShowHeroSheet(other, goBack),   // the green arrows step to the previous / next owned hero
                lockedHow);
        }

        /// <summary>"How to get: ..." for a hero the player does not own (the same words as the All Heroes screen).</summary>
        string LockedHeroHow(string heroId)
        {
            var groups = AllHeroes.Build(i => { RegionDef r = repo != null ? repo.TryGetRegionByIndex(i) : null; return r != null ? r.Name : null; }, null);
            foreach (AllHeroEntry e in AllHeroes.Flatten(groups)) if (e.Id == heroId) return "How to get: " + e.HowToGet;
            return "How to get: Bundles / Chests / Rewards";
        }

        // ---------------- settings ----------------

        // ShowSettings and its rows live in MetaController.Settings.cs

        // The difficulty list popup was removed (Bug List 6 item 6): the Gameplay row on the level screen replaced it (MetaController.Gameplay.cs).

        // ---------------- popups ----------------

        void OpenPopup(string title, string body, float height = 1180f, int bodyFont = 44, float bodyMax = 520f)
        {
            ClosePopup();
            PopupShell.Card card = PopupShell.Open(canvas.transform, title, art, new Vector2(860f, height), ClosePopup);
            popup = card.Root;
            RectTransform panel = card.Panel;
            Text b = UiKit.AddText(panel, "Body", body, bodyFont, Color.white);
            UiKit.OnPanel(b);
            UiKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(740f, Mathf.Min(bodyMax, height - 214f - 200f)));   // centred in the space between the title and the buttons
            b.alignment = TextAnchor.MiddleCenter;
            PopupShell.Size(panel, 860f, height);   // width and height only: the level pop-up that is built on this card sizes itself to its content afterwards (FitPopupHeight / ScrollPopupMiddle) and looks up "Body" here
        }

        Button PopupButton(string label, Sprite sprite, Color tint, float y, Action action)
        {
            return ToyKit.PopupAction(popup.Find("Panel"), label, sprite, tint, y, action);
        }

        /// <summary>The full region penalty message (tap on the penalty icon); OK goes back to the popup it came from.</summary>
        void ShowPenaltyInfo(CharacterSpec hero, Action back)
        {
            OpenPopup("Away from home", PenaltyUi.FullText(hero, repo), 860f, 40);
            PopupButton("OK", Btn(0), Color.white, 60f, back);
        }

        void ShowMessage(string title, string body)
        {
            OpenPopup(title, body, 860f);
            PopupButton("OK", Btn(0), Color.white, 60f, ClosePopup);
        }

        /// <summary>A fresh full-screen dim layer for chest overlays (they build their own card on it); ClosePopup removes it.</summary>
        RectTransform NewOverlay()
        {
            ClosePopup();
            popup = PopupShell.NewLayer(canvas.transform);
            return popup;
        }

        /// <summary>The popup services the bundle timer offer needs (docs/26): the shared modal popup and the full-screen overlay.</summary>
        ShopScreen.Host BundleHost()
        {
            return new ShopScreen.Host
            {
                OpenPopup = (title, body, height) => OpenPopup(title, body, height),
                PopupButton = (label, primary, y, action) => PopupButton(label, Btn(primary ? 1 : 0), Color.white, y, action),
                ClosePopup = ClosePopup,
                NewOverlay = NewOverlay,
                CloseOverlay = ClosePopup,
            };
        }

        void ClosePopup()
        {
            if (popup != null) Destroy(popup.gameObject);
            popup = null;
        }
    }
}
