# Refactor audit: generic core vs specific quirks

Date: 2026-12-12. **List only: no code was changed.** Not committed.

## How to read this

- Source: six read-only audits (menus, run screen, simulation, economy and server, tests, tools). Nothing was built or run.
- Spot-checked in the source: bugs B1, B2, B4, B5, B9 and part of the dead code (`LevelGridFit`, `BesideWallet`, `AddRewardsButton`, `AddCurrencyBar`, `AddMedallion`, `MakeCoin`, `LatchHeroPower`, `FreeCool`, `PlatformMetricFor`). Everything else is as reported by the audit; re-check each item when it is started.
- Lines saved and minutes are rough estimates. Minutes exclude Unity test runs. Use them to compare items, not as a schedule.
- Path shorthand: `G/` = `Assets/_Game/Gameplay/`, `Sim/` = `Assets/_Game/Simulation/`, `E/` = `Assets/_Game/Economy/`, `LB/` = `Assets/_Game/Leaderboard/`, `Srv/` = `Tools/leaderboard_service/`, `A/` = `Tools/art_pipeline/`, `T/` = `Tools/`. `MC` = `MetaController`.

## Your decisions

| Topic | Decision |
|---|---|
| Outcome | List only |
| Scope | Game code, leaderboard server, tests, tools and scripts |
| Differences between copies | Unify, ask per case |
| Goals | Fix once; easier new content; faster and wider testing; smaller readable code |
| Endless / Time Attack rows | Follow the level rules (layouts change) |
| Too few gems | Jump to the Gems tab, everywhere |
| Pop-ups | All close with back, respect safe area, cap height, follow Reduced motion |
| Short numbers | Shorten from 10,000, cut off (never show more than you have) |
| Sounds | Every (i) clicks; every successful purchase plays the success sound |
| Hardcoded tables | Listed as their own group; **JSON is the source** |
| Retired features | Remove all, **including old-save converters** |
| Regions 6-30 | Clean them: no retired goals, no chunk support |
| Bug-sweep test campaigns | Delete |
| Art scripts | Delete dead ones, merge and keep the bakers |
| Order | Safe first |

**Consequence you accepted:** with the old-save converters removed, tester saves (local and cloud) from earlier builds may load wrongly. Testers must clear data or reinstall. A v1.0.160 release build exists, so tell them before the build that removes it.

## The pattern: generic core, specific hooks

| Generic core (change once) | Specific hook (per case) | Items |
|---|---|---|
| Pop-up shell, scroll list, text and rect helpers | content, frame art, dim level | UI-2..6 |
| Hero page header and hero tile | tile body, merge compaction | UI-7 |
| Platform view definition per kind | pose and animation of odd kinds | RUN-1 |
| Special-level HUD interface | rings, rival, shelter, keep-moving text | RUN-3 |
| Platform kind definition per kind (rules) | level-dependent widths, config widths | SIM-2 |
| One row placer for levels, Endless, Time Attack | row source, gem, shelter, chunk | SIM-1 |
| Grant {gems, coins, power-ups, cards} | how each product builds it | ECO-1 |
| Catalog loader over JSON | per-type parser and validator | ECO-2 |
| Test kit, region theory, UX case table | per-region quirk rows | TST-2..5 |
| Bake harness and sheet cleanup | per-region thresholds and colours | TOOL-1..3 |

## Phase 0: safety net (do first)

| ID | Task | Min |
|---|---|---|
| SIM-0 | Today only the 125 base layouts are pinned (`Content/golden/level_hashes_r1-5.txt`). Add temporary goldens for several attempt seeds, Endless and Time Attack fingerprints per region, and a few per-tick replay traces. "Byte-identical" below means all of these stay equal. | 40 |

## Phase 1: delete dead and retired code

| ID | Task | Where | Lines | Risk | Check | Min |
|---|---|---|---|---|---|---|
| DEL-1 | Dead menu code (grid fit, wallet rows, map pages, medallions, unused build paths, account button chain) | `G/MetaController.cs:119,230,240-278,422,435,736-950,1926`; `G/TreasureChestScreen.cs:185`; `G/SubscriptionScreen.cs:66-94,132-142`; `G/MetaController.Account.cs:25` and `AccountPopup` (only tests reach it) | ~450 | Low-Med | compile, CriticalUX (some tests open AccountPopup) | 30 |
| DEL-2 | Dead run code (kill zone, always-off magnet/boost effects, unused helpers) | `G/RunView.cs:47,83,568,1248,1346-1373,1790`; `G/PowerUpBar.cs:281`; `G/RunInput.cs:172`; `TouchControlLogic.Update` | ~100 | Low | compile, PlayMode | 30 |
| DEL-3 | Dead simulation code (edge coins, unused dwell clocks, test-only generator) | `Sim/LevelBuilder.cs:1125-1147`; `Sim/Sim.cs:493,510,717-727`; `LevelGenerator.Generate` + `GeneratorParams` | ~200 | Low-Med | goldens; rewrite tests that call Generate | 45 |
| DEL-4 | Retired features: special types Combo Climb, Chase, Combo Gates and Boss Rise (ids, enum names, icons, texts, reward cases), retired goal types, authored chunks | `Sim/SpecialLevels.cs:18-189`; `Sim/LevelSpec.cs:19,175-181`; `Sim/Goals.cs:53`; `Sim/Chunks.cs`; `Sim/LevelBuilder.cs:155-196,273-326`; `E/RewardTables.cs:220-224`; `G/SpecialIcons.cs:21` | ~350 | Med. Old replays stop working: redeploy. Keep every number that is stored or serialised in its place | goldens, SpecialLevelTests (drop retired decode tests) | 90 |
| DEL-5 | Regenerate regions 6-30 without retired goals and chunk references | `Tools/content_cli/`, `Content/levels` | - | Low (not playable) | `content.py validate`, content tests | 45 |
| DEL-6 | Old-save converters: hero re-roll, crown formula reset, PlayerPrefs selection migration, old-hero fallbacks, "old save counts as Relaxed" | `E/ProgressService.HeroRolls.cs:163-213`; `E/ProgressService.WeekCrowns.cs:133-147`; `E/ProgressService.cs:57-58`; `E/ProgressService.Account.cs:15-16`; search the rest when started | ~150 | **High for tester saves (accepted)**. Do not remove or renumber SaveData fields still in use | save tests; clean install on the phone | 60 |
| DEL-7 | Delete the four `[Explicit]` bug-sweep campaigns; check then delete `Tests/FinalBugsSim`, `Tests/FinalBugsModesSim` | `Tests/PlayMode/FinalBugs{Autoplay,Flow,Modes,Shop}Tests.cs` | ~4,500 (+650) | Low. Move shared helpers out first (TST-6) | EditMode + PlayMode compile and pass | 20 |
| DEL-8 | Dead tools: stale hero band report, second emulator manager, finished art one-offs | `T/hero_band_report.py`; `T/android_test/emulators.ps1`; `A/cut_gameplay_icons, finish_gameplay_icons_b, key_flight_wings, split_lb_frame, process_leaderboard_ui, process_close_icon, process_popup_frame, make_generic_mannequin, make_polygon_templates, prepare_character_canvas, font_samples, slice_powerup_icons, remove_markers, make_help_frame_tall`; `T/android_test/alttester/`. Check first: `tier_rows.py`, `compose_menu_themes.py` v1, `store_*.py`, `make_music.py` | ~2,500 | Low. Do TOOL-4 first; never delete a script that is the only source of a shipped picture | git status of outputs; import search | 45 |
| TST-11 | Stale test guards and names ("Levels1To15", "All75Levels", ComboChain guards) | region platform tests, `StackRuleTests:40`, `Region2AuditTests:63` | ~40 | Low | dotnet test | 15 |

## Phase 2: bugs found from copy-paste drift

Fix each with a failing test first. Only B9 needs a simulation version bump.

| ID | Bug | Where | Fixed by | Min |
|---|---|---|---|---|
| B1 | Collecting a ring does not trigger the pickup effect or sound on time (rings are left out of the count) | `G/RunController.cs:262` | RUN-9 | 15 |
| B2 | Endless re-base does not shift the second animation frame: a platform can take another's picture | `G/SpecialPlatformFx.cs:209-222` | RUN-4 | 20 |
| B3 | New textures are made on every retry and never destroyed | `G/RunView.cs:103,271,1222` | RUN-8 | 20 |
| B4 | A chest open saves once per hero card; a kill in between keeps the gems spent with heroes missing | `E/Chests.cs:165-195` (also subscription, prize grants) | ECO-1 | 20 |
| B5 | Cloud sync compares only the total number of power-ups, so a swap of types looks unchanged | `E/SaveSync.cs:176-195` | small fix | 15 |
| B6 | A paid gem pack can be rejected if the content amount differs from the hardcoded product amount | `E/ProgressService.StorePurchases.cs:56` | ECO-4 | 15 |
| B7 | A screen rebuild during a pending store purchase allows a second tap (`storeBusy` is per screen) | `G/ShopScreen.cs:661`, `SubscriptionScreen.cs:616` | UI-9 | 15 |
| B8 | Some text line heights are too small and can cut the last wrapped line | factors 1.2 to 1.5 across screens | UI-4 | with UI-4 |
| B9 | Endless and Time Attack skip the Kelp reach limit, Moon Jelly chain spacing and gong clash checks | `Sim/EndlessTower.cs:417-640,740-764` | SIM-15 (phase 5, needs a version bump) | - |
| B10 | Moon Jelly launch plays the jump sound, not the bounce sound (check intent) | `G/RunView.cs:1481` | RUN-1 | 10 |

## Phase 3: merge copies, behaviour unchanged

### Menus and screens

| ID | Generic piece and specific hooks | Where | Lines | Risk | Tests | Min |
|---|---|---|---|---|---|---|
| UI-2 | One pop-up shell (title, close, stack, safe area, height cap, back key). Hooks: content, dim, art frame | `G/MC.cs:2276,2309`, `MC.Crown.cs:247`, `AccountPopup.cs:171`, `LeaderboardConsentPopup.cs:18-117`, `HelpPopup.cs:91`, Merge/AllHeroes/Powers/Rewards cards | ~220 | Med | CriticalUx, HelpUx | 150 |
| UI-3 | `UiKit.ScrollList` with Reduced motion in one place | 15 screens (ShopChrome:359, ToyKit:340, Subscription:500, Leaderboard:962, others) | ~250 | Med | CriticalUx | 90 |
| UI-4 | `UiText.Plain/Shrink/LineH/WrappedHeight` | outline-off x5 + ~25 inline; best-fit ~23; line height x10; measuring x7 | ~250 | Low-Med | TextOnArt, CUX layout | 90 |
| UI-5 | `UiKit.TopStretch/TopCentre/Anchors` | AllHeroes:73, Powers:65, Merge:344, BundlesScreen:317, others | ~200 | Low | CUX layout | 60 |
| UI-6 | One (i) button, framed chip, price strip | Shop:267,306; Bundles:181,297; TreasureChest:110,163; Subscription:267; HeroCards:64 | ~150 | Low | ShopTabs | 45 |
| UI-7 | `HeroPage.Header` and `HeroTile` | AllHeroes:98-186, Powers:101-176, Merge:319-585, Characters:364 | ~100 | Low-Med | HeroScreens | 40 |
| UI-8 | One hero reveal and one odds/info pop-up (rows, joke, footer as hooks) | HeroCards:295 = BundlesScreen:787; TreasureChest:313-384; Bundles:838-935; Subscription:490 | ~200 | Med | Shop, bundle tests | 90 |
| UI-9 | `Purchases.Confirm/NotEnough/Store` (message and grant as hooks) | Shop:383,635,667,700; RemoveAds:85; Subscription:625; HeroCards:214; Bundles:737; TreasureChest:410,438; BundleTimerButton:220 | ~100 | Med-High (money) | PurchaseLedger, HeroPurchase | 75 |
| UI-10 | One wallet bar (which pills, height) | MC.cs:286; ShopChrome:211; RewardsScreen:126; Characters:256 | ~60 | Low | CUX layout | 30 |
| UI-11 | Settings/Admin switch, input box, icon+label button | MC.Settings:239-303; MC.Admin:58-345; MC.DisplayName:38 | ~90 | Low | AdminSettings | 45 |
| UI-12 | Resize watcher, clear-children, cover background, number format, slices.json loader | Leaderboard:1094; HeroSheet:182,103; Merge:203; Bundles:955; RewardArt:105 | ~120 | Low | CriticalUx | 45 |
| UI-13 | Split `MC.cs` (2,338 lines): `WorldMapScreen`, `LevelScreen` | MC.cs ~950-1450, ~1475-2270 | 0 | Med | CriticalUx | 90 |

Keep screen-specific: map tag planner, level snake path, leaderboard pooled rows, Rewards region strip, Help carousel, hero sheet `Plan`, chest reveal animation, Characters stage.
Note: tests find objects by GameObject name, so keep the names.

### Run screen

| ID | Generic piece and specific hooks | Where | Lines | Risk | Tests | Min |
|---|---|---|---|---|---|---|
| RUN-1 | One `PlatformViewDef` per kind (tint, art family, posed, overlays, sorting, cloud). Hooks: `Pose`, `PoseWidth`, `Animate` | `G/RunView.cs:445-612,689-700,1622-1656`; `SpecialPlatformFx.cs:80-197,286-424,469-592` | ~175 | Med (sorting, pose order). Add a pose-selection test first | NoPlatformCue, FinalBugs6Size | 240 |
| RUN-2 | One HUD icon+value pill | `RunHud.cs:139-160,348-414,572-599`; `.Timing.cs:39-62`; `.Popup.cs:141-170` | ~60 | Med | CriticalUx | 90 |
| RUN-3 | `ILevelHud` per special type (Build, Refresh, intro, result, fail text) | `RunHud.cs:417-544,663,928,1285`; `RunSession.cs:53-91,590-606` | ~30 | Med | UX suites (partial) | 150 |
| RUN-4 | One platform slot struct with Resize, Shift, Release | `RunView.cs:620-641,837-877`; `SpecialPlatformFx.cs:201-304` | ~35 | Low-Med | none yet: add one (B2) | 60 |
| RUN-5 | One run start path `Start(RunTarget)` | `RunController.cs:65-143,432`; `GameSession.cs:117,129` | ~35 | Med (tickets) | flow tests | 60 |
| RUN-6 | One gauge marker (hero, rival, ghost) | `RunHud.cs:244-254,471-518,905`; `.Timing.cs:139-210` | ~30 | Low | RunUx | 40 |
| RUN-7 | `PlacePiece` and `FitUniform` (protects no-stretch) | `RunView.cs:690-787,1023-1074,1554-1675` | ~30 | Low | WidePlatformPiece | 40 |
| RUN-8 | One cached procedural sprite bake | `RunView.cs:103-404,1222`; `PowerGearArt.cs:54` | ~40 | Low | none | 40 |
| RUN-9 | Pickup style table (size, sprite, tint, sound, effect) | `RunView.cs:923-1041,1494-1524` | ~20 | Low | flow tests | 40 |
| RUN-10 | One "attached part" anchor rule (do with RUN-1) | `SpecialPlatformFx.cs:104-123,542-589`; `RunView.cs:1736-1783` | ~40 | Low | none | 45 |
| RUN-12 | Small repeats and literal "3 seconds"/"30 seconds" texts | `RunView.cs:462,1622`; `RunSession.cs:88`; `RunHud.Popup.cs:39,96` | ~10 | Low | - | 20 |

Keep specific: painted motion per kind (daisy, seesaw, turtle, ladybug, pinwheel, pier, clouds, log), sim-clock poses, results vs run pop-up, portal, rival ghost, still background.

### Simulation and content (all byte-identical; SIM-0 first)

| ID | Generic piece and specific hooks | Where | Lines | Risk | Tests | Min |
|---|---|---|---|---|---|---|
| SIM-12 | Shared math helpers (Mix/Hash, Ease, PercentLerp, window count). Do not merge the triangle waves: rounding differs | `Sim.cs:593,676`; `Movers.cs:225`; builders | ~50 | Low | goldens | 20 |
| SIM-2 | One `KindDef` table (category, traits, widths, limits, bot waits) | `Platform.cs:167-305`; `Movers.cs:23-147`; `SpecialPlatforms.cs`; `LevelBuilder.cs:643-748`; `LevelBot.cs:358-405` | ~180 | Med (category order) | region, motion, goldens | 150 |
| SIM-9 | One goal and special-type table | `SpecialLevels.cs:75-194`; `Goals.cs:47-72`; `LevelSpec.cs:439-470` | ~60 | Low | SpecialLevel | 45 |
| SIM-10 | One region table (keep set order, it feeds the RNG) | `LevelSpec.cs:35-164`; `Platform.cs:234-271` | ~50 | Low | region | 40 |
| SIM-4 | One `Launch` and one `TryKnockOff` | `Sim.cs:1606-1703,2192-2580` | ~60 | Med (priority) | power, region | 45 |
| SIM-5 | One "kind clock" shared by sim and bot | `Sim.cs:860-1112,2471`; `LevelBot.cs:575-598` | ~30 | Med (bot proofs) | bot tests | 60 |
| SIM-6 | `PickLeastUsed` and `FitsContext` (keep slack +1/+1/0) | `SpecialPlatforms.cs:229-590` | ~35 | Med (RNG) | LayoutRamp | 60 |
| SIM-7 | Air zone table | `Sim.cs:340-394,763-783,2404-2531` | ~50 | Med (order) | region 2,4,5 | 75 |
| SIM-8 | One gong factory (conflict filter as parameter) | `LevelBuilder.cs:1313`; `EndlessTower.cs:740-764`; `Sim.cs:549` | ~30 | Low | goldens | 30 |
| SIM-11 | Tests link the real content mapping instead of a copy | `Tests/Simulation/ContentLoader.cs` vs `LevelSpecFactory.cs` | ~120 | Low-Med (rounding) | goldens | 45 |
| SIM-1 | **One row placer** for levels and Endless; differences as flags for now | `LevelBuilder.cs:328-545`; `EndlessTower.cs:417-640` | ~170 | **High** (RNG order, two streams) | goldens, Endless, StackRule | 240 |

Keep specific: motion formulas, surface and footing physics, placement rules found by solvability, region 5 widths, Time Attack floor offset, revive rewind.

### Economy, services, server

| ID | Generic piece and specific hooks | Where | Lines | Risk | Tests | Min |
|---|---|---|---|---|---|---|
| ECO-1 | One `Grant` + `ApplyGrant`, one save per grant. Keep roll order | `Chests.cs:165`; `PS.Bundles.cs:229`; `PS.Subscription.cs:245`; `PS.Rewards.cs:652`; `PS.Leaderboard.cs:246` | ~70 | Med | chest, bundle, ledger | 75 |
| ECO-3 | Shared `LeaderboardContract.cs` for client and server (prizes, board names, week, sim version, slot ids, save gzip/hash) | `LB/LeaderboardModels.cs:12-70` = `Srv/Logic/LeaderboardRules.cs:6-125`; `E/WeekKey.cs`; `LB/LeaderboardTime.cs` | ~80 | Low-Med (redeploy) | service, WeekKey | 45 |
| ECO-4 | Derive products from the gem and plan catalogs. Product ids never change | `Services/Payments/ProductCatalog.cs:78-130`; `ShopCatalog.cs:44` | ~40 | Med | StorePurchase | 30 |
| ECO-5 | One weighted card draw and one gem value table | `ChestCards.cs:101-150`; `BundleCards.cs:51-141`; `HeroPurchase.cs:33` | ~45 | Low-Med (seeded order) | card tests | 25 |
| ECO-6 | One price and spend step | `PS.cs:106-288`; `PS.HeroPurchase.cs:18`; `Chests.cs:165` | ~25 | Med | shop | 45 |
| ECO-7 | Per-setting array and top-3 helpers | `PS.cs:549-619`; `PS.WeekCrowns.cs`; `Srv/Logic/SlotMath.cs:56-160` | ~35 | Med | week, breakdown | 40 |
| ECO-8 | Run setup shared by game and replay server | `Srv/Replay/RunReplayer.cs:114,259`; `G/GameSession.cs:57-83`; `RunSession.cs:391` | ~25 | Med (replay) | replay tests | 30 |
| ECO-9 | Authorised call with refresh, SplitMix64, day keys, claim-all, config loader. Keep hash constants | `LB/LeaderboardClient.cs:66`, `SaveBackupClient.cs:38`; `PS.Bundles.cs:68`; `HeroPurchase.cs:71` | ~65 | Low | bundle, rewards | 30 |

Keep specific: subscription schedule, bundle offers and timer, first-purchase double, per-chest contents, region goals, `SaveSync.Decide`, generated hero tables.

### Tests

| ID | Generic piece and specific hooks | Where | Lines | Risk | Min |
|---|---|---|---|---|---|
| TST-3 | `SimTestKit` world builder and level queries (before TST-2) | 9-16 copies in `Tests/Simulation` | ~650 | Low | 60 |
| TST-4 | One region hero test with rows per region | `Tests/EditMode/Region1-5HeroTests.cs` | ~700 | Low | 45 |
| TST-2 | One region platform theory with a `RegionQuirks` row | `Tests/Simulation/Region1-5PlatformTests.cs` | ~1,400 | Med (quirks must survive as data) | 150 |
| TST-6 | Public `UxHarness` instead of reflection into private methods | `CriticalUxLayoutTests.Audit` callers, `TextOnArtTests` | ~150 | Low | 40 |
| TST-5 | UX case table over aspect, safe area, text scale, handedness; split the 3,886-line file | `CriticalUxTests.cs` | ~500 | Med (blocks commits) | 150 |
| TST-7 | `TestSave` and `Runs` builders | 23 `NewService` copies, ~160 `new ProgressService(` | ~350 | Low | 75 |
| TST-10 | One server test rig | 7 `Rig` copies in `Tests/LeaderboardService` | ~120 | Low | 25 |

### Wider coverage once tests are generic

| ID | Gap today | Min |
|---|---|---|
| TST-8 | Allocation, determinism, no-kill and safe-revive checks cover only some kinds: run over every `PlatformKind` | 60 |
| TST-9 | Drift sweep only region 3, gong sweep only region 5, no region 4 audit: run invariants over all 125 levels | 75 |
| TST-12 | Meta, shop, merge, powers, VIP, bundle screens get no left-handed pass (with TST-5) | 20 |

### Tools and scripts

| ID | Generic piece and per-case config | Where | Lines | Risk | Min |
|---|---|---|---|---|---|
| TOOL-4 | Bake manifest: which script owns each picture; refuse the others (rerunning old bakers can undo shipped art) | `A/bake_fc9_platforms.py:171`, `patch_clam_widths.py`, fc6 bakers | few | Low, **do before any art work** | 45 |
| TOOL-1 | One bake harness (contact sheet, QA, main); per-region config | `A/bake_region1-5_new_platforms.py`, fc6 bakers | ~350 | Low (hash PNGs before and after) | 60 |
| TOOL-2 | One piece writer; fix `region_00%d` names that break at region 10 | `A/fc6_common.py:42,299`, emitters | ~140 | Low-Med | 40 |
| TOOL-3 | `clean_sheet` and `split_rows` with per-region thresholds | `A/bake_region2-5...` | ~180 | Med-High (pixels) | 90 |
| TOOL-5 | Shared key-colour removal and cutting | `A/process_art.py`, `cut_icon.py`, `bake_fc9_icons.py` | ~150 | Med | 75 |
| TOOL-6 | One Android device module; serial from the environment | `T/android_test/bt.py`, `autoplay_r1.py`, `store_capture.py`, `emulator_matrix.py` | ~90 | Low-Med | 50 |
| TOOL-8 | Shared paths, pylibs, pixels-per-unit, region registry | ~46 files | ~150 | Low | 45 |
| TOOL-10 | One Unity runner script | `T/unity_tests.ps1`, `ui_shots.ps1`, `final_bugs/` | ~30 | Low | 20 |

## Group: hardcoded tables to JSON (JSON is the source)

| ID | Task | Where | Risk | Min |
|---|---|---|---|---|
| ECO-2a | One `Catalog<T>` loader (load, validate, by id, ordered, cached); model: `E/Bundles.cs:174` | `E/` | Med | 30 |
| ECO-2b | Make `powerups.json`, `subscriptions.json`, `rewards.json` the real source (today the game ignores them). Compare with the C# tables first; they must match | `PowerUpCatalog.cs:83`, `SubscriptionCatalog.cs:135`, `RewardTables.cs` | Med (ids permanent) | 45 |
| ECO-2c | Move chest prices, odds and coins, hero prices, bundle card odds, shop packs, prizes, region goals to content | `ChestCards.cs:20-42`, `HeroPurchase.cs:32`, `BundleCards.cs`, `ShopCatalog.cs:44`, `RegionGoals.cs` | Med. Prizes are shared with the server (ECO-3) | 120 |

## Phase 4: your behaviour decisions

| ID | Change | With | Min |
|---|---|---|---|
| DEC-1 | Every pop-up: back key, safe area, height cap, Reduced motion | UI-2, UI-3 | 45 |
| DEC-2 | Too few gems always jumps to the Gems tab | UI-9 | 30 |
| DEC-3 | Short numbers from 10,000, cut off | UI-12 | 15 |
| DEC-4 | (i) tap sound; success sound on every purchase | UI-6, UI-9 | 20 |

## Phase 5: changes layouts (one batch, one redeploy)

| ID | Change | Effect | Min |
|---|---|---|---|
| SIM-15 | Endless and Time Attack follow the level rules (flip the SIM-1 flags) | New simulation version, service redeploy, Firestore `simVersions`, re-measure goldens and prize limits. Bundle with DEL-4 | 90 |

## Suggested order

SIM-0, TOOL-4, Phase 1, Phase 2, UI-4/5/6/10/12, TST-3/4, SIM-12/2/9/10, ECO-1/3/4/5, UI-2/3/7/8/9, RUN-4/8/9/1, TST-2/5/6, SIM-1, hardcoded tables, Phase 4, Phase 5.

## Size

- Deletions: about 8,000 to 9,000 lines.
- Merges: about 9,000 lines of duplication removed or replaced.
- Effort: roughly 70 to 80 hours of focused work by the audit estimates, before test runs.

## Also noticed

`CLAUDE.md` still says simulation version 11 in places; the code says 12.
