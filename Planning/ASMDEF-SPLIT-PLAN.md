# Assembly split plan: reusable core vs Fluffy Climbers game layer

Date: 2026-12-16. **Analysis only. No file was moved, no asmdef was created or edited.** Basis: `main` at c0afd84d (wave 3 merged). All dependency numbers below come from a token-level scan of every non-test `.cs` under `Assets/_Game` (294 files) plus a manual read of every file named in the brief. The scan is a good guide, not a compiler: the compile check after each step (section 9) is the final word. Where the scan reported a "dependency" that was only a member name (for example `SaveData.Haptics`, `Grant.PowerUps`), it was discarded after reading the line.

Owner decision applied: separate asmdefs **in the same repo**; goal: a future different-skin game reuses the core.

## 1. Result in one page

* Only a smaller part of what the refactor labelled "GENERIC CORE" can leave the game layer **today**. The UI toolkit, the economy helper kit and the services abstractions are cleanly separable. The **simulation is not**: `Sim`, `LevelBuilder`, `SpecialPlatforms`, `Movers`, `RowEngine`, `EndlessTower`, `PlayerKick`, `PowerUps` and others form one 14-file dependency knot, and `Platform`, `Level` and `PlatformKindTable` form a second knot. All of it is typed on the `PlatformKind` enum (60 Fluffy values, 907 uses of `PlatformKind.X` in `Assets/_Game`, another 880 in `Tests/Simulation`). Only `Fx`, `Rng` and `SimMath` can leave without a rewrite.
* So the plan has two tiers. **Tier 1 (recommended now, mechanical, low risk): four core assemblies, 51 existing files plus 3 to 4 small new files.** **Tier 2 (not recommended before the owner decides): make the simulation kind-agnostic** (platform kind as an integer id or data row, instead of an enum). That is a rewrite of about 6,000 lines and 1,800 call sites, with the golden hashes as the only safety net; it is described in section 10 so the decision can be made with numbers.
* Moved files **keep their namespaces** (`FluffyClimbers.Simulation`, `.Economy`, `.Gameplay`, `.Monetization`). A namespace may span assemblies, so no `using` changes anywhere. Renaming namespaces to `FluffyCore.*` is a separate, optional mass edit (step 9).
* The three dotnet projects compile source files by path or glob, so every step also edits their `Compile Include` lines (section 7). The server and the leaderboard tests must keep compiling the same bytes.

### Proposed layering (arrows = "references")

```
                      +-------------------+  +----------------------+  +----------------------+
 core (no game names) | FluffyCore.Sim    |  | FluffyCore.Economy   |  | FluffyCore.Services  |
                      | no engine, no refs|  | Newtonsoft           |  | UnityEngine, no refs |
                      +---------^---------+  +-----------^----------+  +-----------^----------+
                                |                        |                         |
                      +---------+------+                 |            +------------+-----------+
                      |                |                 |            |                        |
                      |                |                 |       +----+-----------------+      |
                      |                |                 |       | FluffyCore.Ui        |------+ (Purchases uses PurchaseGate)
                      |                |                 |       | UnityEngine.UI,      |
                      |                |                 |       | Unity.InputSystem    |
                      |                |                 |       +----------^-----------+
 game layer           |                |                 |                  |
   FluffyClimbers.Simulation (-> Core.Sim)                |                  |
   FluffyClimbers.Content    (-> Simulation, Core.Sim)    |                  |
   FluffyClimbers.Services   (-> Core.Services)           |                  |   (game ad placements, product table, configs)
   FluffyClimbers.Economy    (-> Simulation, Content, Services, Core.Economy, Core.Sim)
   FluffyClimbers.Leaderboard(-> ... + Core.Services, Core.Economy)
   FluffyClimbers.Gameplay   (-> everything above + Core.Ui)
   Services.AdMob / GooglePlay / UnityIap / Firebase (-> + Core.Services)
```
No cycles: every core assembly depends only on lower core assemblies, never on a game assembly. `FluffyCore.Ui` is the only core assembly that references another core assembly (`FluffyCore.Services`, because `Purchases` uses `PurchaseGate`/`IPaymentService`).

Names: `FluffyCore.*` is a working name (the brief allows it). Folder: **`Assets/_Game/Core/<Name>/`** (the `Core` folder and its `.meta` already exist, empty, from the original layout). Reasons: no path pattern anywhere in the repo ignores `Assets/_Game/Core` (see `.gcloudignore`), and tests that read source files by path only read Gameplay/Economy files that stay. A later move to a package or a sibling repo is a pure folder move.

### Files per assembly after Tier 1

| Assembly | Existing files that move | New files | Total | Lines moved | Stays where |
|---|---|---|---|---|---|
| FluffyCore.Sim | 3 | 0 | 3 | 191 | `Assets/_Game/Core/Sim` |
| FluffyCore.Economy | 9 | 0 to 1 (`CrashSafeFile.cs`, optional step 3b) | 9 to 10 | 578 | `Core/Economy` |
| FluffyCore.Services | 12 | 1 (`ProductDef.cs`, split from `ProductCatalog.cs`) | 13 | about 700 | `Core/Services/{Account,Ads,Payments}` |
| FluffyCore.Ui | 27 | 2 (`Sfx.cs`, `UiHooks.cs`) | 29 | about 3,250 | `Core/Ui` |
| **Core total** | **51** | **3 to 4** | **54 to 55** | about 4,700 | |
| Game after the split | Simulation 32, Content 7, Economy 70, Services 10 (6 game files + 4 integration asmdef files), Leaderboard 16, Gameplay 108 | game-side hook files: `CoreHooks.cs`, `RegionArtKinds.cs`, `GameWarmup.cs` (3) | 243 + 3 = 246 | | unchanged folders |

(Counts: 294 non-test `.cs` files before; 51 leave for core, 243 remain in the game layer; 3 to 4 new core files and 3 new game files are added. Test files are listed in section 8.)

## 2. Inventory of what exists today

### 2.1 Game asmdefs (`Assets/_Game`, names are referenced by name, not GUID)

| asmdef | folder | references | files | engine / notes |
|---|---|---|---|---|
| FluffyClimbers.Simulation | `Simulation` | none | 35 | `noEngineReferences: true`, plain C# 9 |
| FluffyClimbers.Content | `Content` | Simulation, Newtonsoft | 7 | |
| FluffyClimbers.Services | `Services` (root files, `Account`, `Ads`, `Payments`) | none | 22 minus the four integration folders = 18 | rootNamespace `FluffyClimbers.Monetization` |
| FluffyClimbers.Economy | `Economy` | Simulation, Content, Services, Newtonsoft | 79 | has `#if UNITY_2017_1_OR_NEWER` in `Catalog.cs`, so engine refs on |
| FluffyClimbers.Leaderboard | `Leaderboard` | Simulation, Content, Economy, Services, Newtonsoft | 16 | |
| FluffyClimbers.Gameplay | `Gameplay` | Simulation, Content, Economy, Services, Leaderboard, Unity.InputSystem, UnityEngine.UI, Google.Play.Review/AppUpdate/Common, Unity.Notifications.Android | 135 | |
| FluffyClimbers.Services.AdMob | `Services/AdMob` | Services; define constraint `FLUFFY_ADMOB` | 1 | |
| FluffyClimbers.Services.GooglePlay | `Services/GooglePlay` | Services, Economy, Google.Play.Games; `FLUFFY_GPGS` | 1 | |
| FluffyClimbers.Services.UnityIap | `Services/UnityIap` | Services, Unity.Purchasing*; `FLUFFY_UNITY_IAP` | 1 | |
| FluffyClimbers.Services.Firebase | `Services/Firebase` | Leaderboard, Services, Google.Play.Games, 4 precompiled Firebase dlls; `FLUFFY_GPGS`, `FLUFFY_FIREBASE` | 1 | `overrideReferences: true` |

All use `autoReferenced: true`. Because `Assets/Editor/*` has no asmdef of its own (it is `Assembly-CSharp-Editor`), it sees every autoReferenced asmdef: **every new core asmdef must also stay autoReferenced** or `ArtCatalogBuilder`, `SceneBuilder`, `AndroidReleaseBuild` and the other Editor scripts stop compiling.

### 2.2 Test and Editor asmdefs

| asmdef | references (relevant) | files | notes |
|---|---|---|---|
| FluffyClimbers.Tests.EditMode | Simulation, Content, Economy, Gameplay, Services, Leaderboard, Newtonsoft, TestRunner; `overrideReferences` with nunit + Newtonsoft dll; Editor only | 89 `.cs` | 18 files use `Grant`, 7 use `Fx`, 1 `WeekKeys`, 1 `PurchaseGate`: **must gain every core asmdef** (explicit references are not transitive in Unity) |
| FluffyClimbers.Tests.PlayMode | Simulation, Content, Economy, Gameplay, Services, Leaderboard, Unity.InputSystem, TestRunner | 31 `.cs` | same: add every core asmdef |
| FluffyClimbers.Editor.ContentSync | Content, Editor only | few | unaffected |

### 2.3 The three dotnet projects (they constrain what may move and where)

| csproj | what it compiles | edit needed when files move |
|---|---|---|
| `Tests/Simulation/FluffyClimbers.Simulation.Tests.csproj` (net10, LangVersion 9, xunit; 102 test `.cs` incl. `Kit/`) | glob `Assets/_Game/Simulation/**/*.cs`; `Content/{LevelSpecFactory,Models,ContentException}.cs`; 29 single Economy files (HeroTable, HeroVariants, HeroRolls, TierRules, HeroRegionPenalty, MergeTierDefs, Characters, AdminGate, QuietUploadGate, BundleCards, **WeightedDraw, SplitMix64, PerSetting, DayKeys**, BundleSchedule, NotificationPlanner, HeroPurchase, ChestCards, CharacterInventory, RewardEntry, RegionGoals, RewardTables, MergeRules, HeroCards, AllHeroes, TimeRecords, TimeRecordData, MedalTargetFile, CrownScore, **WeekKey, Grant**, PowerUpCatalog, **Catalog**) | add `Core/Sim/**`; replace the six bold Economy lines by one glob over `Core/Economy` |
| `Tools/leaderboard_service/LeaderboardService.csproj` (Cloud Run, links with `Link="Linked/..."`) | `Simulation/**/*.cs`; 5 Content files; 16 Economy files incl. **`SplitMix64`, `WeekKey`, `PerSetting`** | add a `Core/Sim/**` glob with its own `Link` folder; change the two Economy paths; `.gcloudignore` already uploads `Assets/_Game/Core` (it only excludes Gameplay, UI, Audio, Tests, Editor, Art, Plugins) but update its comment line that names the linked folders |
| `Tests/LeaderboardService/LeaderboardService.Tests.csproj` | `Gameplay/{RunSession,RevivePolicy,LevelFailRules}.cs` (engine-free game logic, stay), `Economy/LeaderboardPlates.cs` (**moves to `Core/Economy`**), project reference to the server | change the `LeaderboardPlates` path |

Constraints these projects impose: every file that is linked must stay **engine-free** (no `UnityEngine` outside `#if UNITY_2017_1_OR_NEWER`), **C# 9**, and must keep working when compiled as part of a different assembly. `RunSession`, `RevivePolicy`, `LevelFailRules` live in Gameplay but are linked by the server tests, so they cannot move into a Unity-only assembly without a link edit; they are game logic and stay in the game layer.

### 2.4 Things outside C# that name assemblies or paths

* Scenes and assets reference scripts by **GUID** (`m_Script`). Only one core file is referenced by an asset: `Assets/Resources/ArtCatalog.asset` -> `ArtCatalog.cs`. Its `m_EditorClassIdentifier: FluffyClimbers.Gameplay::...` line becomes stale text after the move (harmless, Unity rewrites it on the next save). Scenes `Boot/Meta/Run.unity` reference only game classes (`BootLoader`, ...), which stay.
* No `InternalsVisibleTo`, no `Type.GetType("FluffyClimbers...")` for game types, no `link.xml` with Fluffy assemblies, no `[SerializeReference]`, no `TypeNameHandling`. Nothing of this kind blocks a move. (Two tests use `Type.GetType` for Editor-only types in `Assembly-CSharp-Editor`: unaffected.)
* Path-based source tests (`ReleaseBuildTests`, `BundleTests`, `RewardsTests`, `AndroidReleaseBuild`) read `Gameplay/{AdminAccess,GameSettings,ShopScreen,MetaController,BundlesScreen,BundleTimerButton}.cs` and Economy bundle files: **all stay**. `Tests/content/test_economy_tables.py` reads `Services/Payments/ProductCatalog.cs`: stays (only `ProductDef` is split out, step 4).
* Python generators write `Economy/HeroTable.cs` and `HeroVariants.cs`: stay.

## 3. Verdict for every piece named in the brief

"No change" = moves with its `.meta`, no edit inside. "Hook" = a small inversion first (section 6). "Stays" = game layer, with the reason.

| Piece | File(s) | Verdict | Evidence |
|---|---|---|---|
| UiText | `Gameplay/UiText.cs` | **core.Ui, no change** | no outside refs |
| UiNumber | `Gameplay/UiNumber.cs` | **core.Ui, no change** | plain C#, no refs |
| UiKit* | `UiKit.cs`, `UiKit.Common.cs`, `UiKit.Layout.cs` | **core.Ui, hook** | `UiKit.cs:361` calls `AudioManager.Play(Sfx.Tap)`; `UiKit.Common.cs:73` defaults `ReducedMotion` to `GameSettings.ReducedMotion` (already a delegate). Partial class, all three move together. Uses `Unity.InputSystem.UI` |
| WalletBar | `WalletBar.cs` | **core.Ui, no change** | only needs `ArtCatalog` and `ToyKit`, both move |
| HudPill, GaugeMarker | | **core.Ui, no change** | |
| PopupShell | | **core.Ui, no change** | needs `ArtCatalog`, `ToyKit` |
| HeroPage | | **core.Ui, no change** | only `ToyKit`, `Glyphs`; the word "hero" is just a name |
| ControlKit | | **core.Ui, no change** | |
| ShopKit | | **core.Ui, hook** | `ShopKit.cs:33` `AudioManager.Play(Sfx.Tap)` |
| Purchases | `Purchases.cs` | **core.Ui, hook** | `Purchases.cs:31` `AudioManager.Play(Sfx.PowerUp)`; uses `IPaymentService`, `PurchaseGate` (core.Services). Header already says "can move to a core assembly" |
| ShopPopups | `ShopPopups.cs` | **stays** | `CharacterSpec`, `BundleCards`, `CharacterCatalog`/`MomoDoll`, `BundlesScreen`. Only `OddsInfoPopup` and `Row/Spec` are generic; split later if wanted |
| ToyKit, Theme, Glyphs, ArtCatalog, SliceBorders, TagKit, RewardArt, RewardCardFit | | **core.Ui** (Theme and ArtCatalog need a hook) | they are the cluster the named pieces depend on (UiKit <-> ToyKit <-> Theme form one cycle, so they must move together). `Theme.Warmup` calls `TimedIcons.Warmup` and `PenaltyUi.Warmup` (game icons); `ArtCatalog.cs` has 3 methods typed on `PlatformKind` |
| PlatformViewDef / PlatformViewTable | `PlatformViewDef.cs` | **stays (Tier 2)** | delegates are typed `in Platform`, `Sim`, `in SimState`, keyed by `PlatformKind` |
| ViewSlots, SpriteFit, ProceduralSprites | | **core.Ui, no change** | only `ArtCatalog.PlatformMetric` (moves) |
| PickupStyle | `PickupStyle.cs` | **stays (Tier 2)** | `Pickup`, `PickupKind`, `SimConfig` (sim types); its `Sfx` field is fine once `Sfx` is core |
| LevelHud / ILevelHud | `LevelHud.cs` | **stays** | `RunSession`, `SimState`, `GoalType`, `RingRules`, `RivalRace`; the host interface `ILevelHudHost` is Unity-only but has no second consumer |
| RunTarget | `RunTarget.cs` | **stays** | no deps, but encodes Level/Endless/TimeAttack and the server ticket strings: game vocabulary |
| SimMath | `Simulation/SimMath.cs` | **core.Sim, no change** | needs only `Fx` |
| PlatformKindTable, KindDef, KindTable | `PlatformKindTable.cs` (225) | **stays (Tier 2)** | `KindDef` is typed on `PlatformKind`, `PlatformCategory`, `SimConfig` (lambdas `Func<SimConfig,...>`); `FluffyKindRows` is in the same file (63 `PlatformKind.` uses); file is in a 3-file cycle with `Platform.cs` and `Level.cs` |
| RowEngine | `RowEngine.cs` | **stays** | `LevelBuilder`, `SpecialPlatforms`, `LayoutSpec`, `SignatureKind`; 22 `PlatformKind.` uses; in the 14-file knot |
| GongFactory | `GongFactory.cs` | **stays (could move with a hook)** | needs `Hazard` (level data struct), `SimConfig`, `Rng`. A move needs `Hazard` to leave `Level.cs` first |
| PlayerKick | `PlayerKick.cs` | **stays** | takes `ref SimState`; `SimState` lives in `Sim.cs` (2,557 lines) |
| AirZoneTable | `AirZoneTable.cs` | **stays** | constructor lists five `PlatformKind` values from `SimConfig` |
| Sim core | `Sim.cs`, `SimConfig.cs` (961), `Movers.cs`, `SpecialPlatforms.cs` (1,032), `EndlessTower.cs`, `LevelBuilder.cs` (1,046), ... | **stays (Tier 2)** | one 14-file strongly connected group (EndlessTower, GemLevels, LevelBuilder, LevelSpec, Movers, PlayerKick, PowerUps, RingPlacement, RingRules, RivalRace, RowEngine, Sim, SpecialLevels, SpecialPlatforms) |
| Catalog | `Economy/Catalog.cs` | **core.Economy, no change** | `#if UNITY_2017_1_OR_NEWER` for the Resources fallback, Newtonsoft; the asmdef must keep engine refs on |
| WeightedDraw, SplitMix64, DayKeys, WeekKey | | **core.Economy, no change** | no outside refs |
| PerSetting | `PerSetting.cs` | **stays** | uses `TimeRecords.ModeCount` (=5 Gameplay settings). Core option: add an `int slots` parameter (15 call sites: 9 `OfKey`, 4 `Grow`, 2 `Resize`) |
| Grant | `Grant.cs` | **core.Economy, no change** | plain lists of ids. **`ProgressService.ApplyGrant` stays** (it is a method of the game's save service) |
| LeaderboardContract | `LeaderboardContract.cs` | **stays** | header says "GENERIC CORE" but holds this game's board ids, prize table and save-backup constants; linked by the server by path (unchanged) |
| RunSetup | `RunSetup.cs` | **stays** | `CharacterSpec`, `HeroRegionPenalty`, `CharacterStats`, `SimConfig`, `RivalRace`; linked by the server (unchanged) |
| PurchaseGate | `Services/Payments/PurchaseGate.cs` | **core.Services, no change** | only `IPaymentService` |
| ConfigFile | `Services/ConfigFile.cs` | **core.Services, no change** | UnityEngine only |
| AuthorizedCall | `Leaderboard/AuthorizedCall.cs` | **optional later (core.Net)** | needs `ILeaderboardAuth` (in `LeaderboardAuth.cs` with the game's `LeaderboardServices`) and `HttpReply`/`ILeaderboardTransport` (in `LeaderboardClient.cs`): two file splits first, and the names say "Leaderboard" |
| Test kit `Tests/Simulation/Kit` | `SimTestKit.cs` etc. | **stays; copy-template** | `Platform`, `PlatformKind`, `Sim`, `SimConfig`, `ContentLoader` |
| UxHarness | `Tests/PlayMode/Support/UxHarness.cs` (303) | **generic after 3 hooks (step 8)** | uses `UiKit.SafeAreaNormalized`, `UiKit.MinBodyTextPx`, `UiKit.MinTouchPx`, `Theme.IsSurfaceSprite` (all core.Ui) and three game things: `GameSettings.TextPercent`, `GameSettings.LeftHanded`, `MetaController.LockedShadeName` |
| TestSave | `Tests/EditMode/TestSave.cs` | **stays** | builds a `ProgressService` |

## 4. Core assemblies: exact contents

Path shorthand: `Sim/` = `Assets/_Game/Simulation/`, `E/` = `Assets/_Game/Economy/`, `S/` = `Assets/_Game/Services/`, `G/` = `Assets/_Game/Gameplay/`. Every moved `.cs` moves **together with its `.cs.meta`** (`git mv` both; same GUID).

### 4.1 FluffyCore.Sim (`Core/Sim`): 3 files, no change

* asmdef: `"name": "FluffyCore.Sim"`, `references: []`, `noEngineReferences: true`, `autoReferenced: true`, `rootNamespace: "FluffyClimbers.Simulation"` (namespace is kept).
* Files: `Sim/Fx.cs` (85), `Sim/Rng.cs` (64), `Sim/SimMath.cs` (42). They depend only on each other.
* Referenced by (new reference to add): `FluffyClimbers.Simulation`, `FluffyClimbers.Content` (uses `Fx`), `FluffyClimbers.Economy` (uses `Rng`), `FluffyClimbers.Gameplay`, both test asmdefs.
* Needs a hook: none. Stays in the game: everything else in `Simulation/`.
* `Gameplay/FxExt.cs` (Fx to float for rendering) only needs `Fx`; it **stays** in Gameplay in Tier 1 (it is render glue, and putting a `FluffyClimbers.Gameplay` namespace type in the folder the dotnet projects glob would pull it into the server build).

### 4.2 FluffyCore.Economy (`Core/Economy`): 9 files + 1 optional

* asmdef: `references: ["Unity.Nuget.Newtonsoft-Json"]`, **`noEngineReferences: false`** (because of the guarded `UnityEngine.Resources` branch at `Catalog.cs:173-187`; set it to true only if that 14-line branch is first moved to a game hook), `autoReferenced: true`.
* No change (all verified to reference no other game file):

| File | lines | what it is |
|---|---|---|
| `E/SplitMix64.cs` | 20 | seeded roll finaliser |
| `E/WeightedDraw.cs` | 59 | weighted draw + "nearest tier with content" |
| `E/DayKeys.cs` | 18 | day key text and day number |
| `E/WeekKey.cs` (type `WeekKeys`) | 77 | Monday-UTC week key (server shares it) |
| `E/Grant.cs` | 36 | gems / coins / power-up ids / card ids |
| `E/Catalog.cs` | 241 | `Catalog`, `ContentTable`, `ContentTexts`, `CatalogSource`, `CatalogException` |
| `E/QuietUploadGate.cs` | 37 | upload rate limit |
| `E/LeaderboardPlates.cs` | 56 | plate rule (gold/silver/bronze after the limit) |
| `E/RewardOrder.cs` | 34 | ready / in progress / claimed ordering |

* Needs a hook (optional step 3b): **`CrashSafeFile`**. `FileSaveStore` (`E/SaveStore.cs:28-92`) has a generic part: write `path.tmp`, keep `path.bak` only if the old file reads as valid, swap, and read in the order path, tmp, bak. Extract it as `CrashSafeFile<T>(path, Func<string,T> readAndValidate, Func<T,string> write)` in core; `FileSaveStore` calls it. `ISaveStore` itself is typed on `SaveData` and used by 54 files, so it stays; making it generic would touch all of them.
* Stays in the game (and why): `AdminGate` (holds this game's built-in admin code constant), `PerSetting` (ModeCount), `SaveStore`/`SaveSync`/`SaveData` (the save model), `LeaderboardContract`, `RunSetup`, `BundleSchedule`, `NotificationPlanner` (game rules, but they depend only on core pieces: fine to stay), everything hero/chest/bundle/reward related.
* Referenced by: `FluffyClimbers.Economy` (uses `Catalog`, `DayKeys`, `Grant`, `SplitMix64`, `WeekKeys`, `WeightedDraw`), `FluffyClimbers.Leaderboard` (`Grant`, `WeekKeys`), `FluffyClimbers.Gameplay` (`LeaderboardPlates`, `QuietUploadGate`, `RewardOrder`), tests.

### 4.3 FluffyCore.Services (`Core/Services/{Account,Ads,Payments}`): 12 files + 1 new

* asmdef: `references: []`, engine refs on (`ConfigFile`, `StubAccountService`, `StubAdService` use UnityEngine), `autoReferenced: true`.
* No change:
  `S/Account/IAccountService.cs`, `S/Account/StubAccountService.cs`, `S/Account/UnavailableAccountService.cs`, `S/Ads/IAdService.cs`, `S/Ads/StubAdService.cs`, `S/Ads/InterstitialPolicy.cs`, `S/Payments/IPaymentService.cs`, `S/Payments/UnavailablePaymentService.cs`, `S/Payments/PurchaseGate.cs`, `S/ConfigFile.cs`, `S/Services.cs` (the service locator; only references the interfaces, stubs and `ServiceFactories`).
* Hook (1 file): `S/Payments/StubPaymentService.cs` reads `ProductCatalog.Get(id)` twice (lines 26 and 39). **Inversion:** split `ProductCatalog.cs` into `ProductDef.cs` (types `ProductKind`, `ProductDef`: id, kind, name, price, gems, coins, period; moves to core) and `ProductCatalog.cs` (the game's table and `GemPackPrice`; stays); add `public static Func<string, ProductDef> PaymentProducts.Lookup` (or a constructor argument on `StubPaymentService`) that the game sets to `ProductCatalog.Get`. `UnityIapPaymentService` (stays, integration asmdef) keeps calling `ProductCatalog` directly.
* Stays in `FluffyClimbers.Services` (game): `Ads/AdPlacements.cs` (placement names revive / double_reward / daily_powerup), `Ads/AdGate.cs`, `Ads/AdsConfig.cs`, `Payments/ProductCatalog.cs`, `Payments/IapConfig.cs`, `Account/PlayGamesConfig.cs`. The four integration asmdefs (AdMob, GooglePlay, UnityIap, Firebase) stay as they are; they are generic implementations of the core interfaces but carry Fluffy defines and config, and renaming them is not needed for reuse.
* References to add: `FluffyClimbers.Services` (uses `ConfigFile`, `Services`), `Services.AdMob`, `Services.GooglePlay`, `Services.UnityIap`, `FluffyClimbers.Leaderboard` (uses the `Services` locator), `FluffyClimbers.Gameplay`, `FluffyCore.Ui` (`Purchases`), both test asmdefs.

### 4.4 FluffyCore.Ui (`Core/Ui`): 27 files + 2 new

* asmdef: `references: ["FluffyCore.Services", "UnityEngine.UI", "Unity.InputSystem"]`, engine refs on, `autoReferenced: true`.
* Files (lines):

| Group | Files |
|---|---|
| Text and numbers | `G/UiText.cs` 79, `G/UiNumber.cs` 35 |
| UI kit (one partial class + MonoBehaviours `A11yLabel`, `SafeAreaFitter`, `ResizeWatcher`) | `G/UiKit.cs` 378, `G/UiKit.Common.cs` 94, `G/UiKit.Layout.cs` 85 |
| Look | `G/ToyKit.cs` 459, `G/Theme.cs` 276, `G/Glyphs.cs` 179, `G/SliceBorders.cs` 27, `G/TagKit.cs` 207 |
| Art container | `G/ArtCatalog.cs` 177 (ScriptableObject; `KindPiece`, `PlatformMetric`, `RegionArt`) |
| Widgets | `G/HudPill.cs` 112, `G/GaugeMarker.cs` 56, `G/WalletBar.cs` 48, `G/PopupShell.cs` 98, `G/HeroPage.cs` 57, `G/ControlKit.cs` 80, `G/ShopKit.cs` 77, `G/Purchases.cs` 123, `G/RewardCardFit.cs` 52, `G/RewardArt.cs` 130 |
| Sprite helpers | `G/SpriteFit.cs` 93, `G/ViewSlots.cs` 79, `G/ProceduralSprites.cs` 58 |
| Small utilities | `G/SoundCooldown.cs` 15, `G/MusicDuck.cs` 115, `G/PerformanceSettings.cs` 28 |

* Why these 27 move together: `UiKit`, `ToyKit` and `Theme` reference each other (one cycle), so none can stay behind; `ArtCatalog` is used by `UiKit`, `ToyKit`, `WalletBar`, `PopupShell`, `SpriteFit`, `ViewSlots`; the rest are leaves of that cluster. The set was checked: after the hooks below, **no file in it references a game file** (the check printed zero violations).
* Skin note: 9 `Resources.Load` strings remain inside core code (`UiKit` 2, `ToyKit` 1, `SliceBorders` 1, `RewardArt` 5) and the palette in `Theme`. A new skin supplies different art under the same `Resources` paths and may edit `Theme`; that is data, not a dependency.
* Needs hooks: see section 6 (H1 to H5). Stays in the game: `AudioManager`, `GameSettings`, `Haptics`, `MusicCatalog` (they form a knot with `GameSession`, `AdminAccess`, `CharacterRig`, `PenaltyUi`), all screens, `ShopChrome`, `ShopPopups`, `TimedIcons`, `PenaltyUi`, `PowerGearArt`, `PlatformViewDef`, `PickupStyle`, `LevelHud`.
* References to add: `FluffyClimbers.Gameplay`, `Tests.EditMode`, `Tests.PlayMode`.

## 5. What must stay in the game layer (summary)

* The whole **simulation** except `Fx`, `Rng`, `SimMath`: kind enum, kind rows, movers, special platforms, level builder, endless tower, bot, config, hero physics, special level types.
* **Economy:** save model and services (`ProgressService.*` 27 files, `SaveData`, `SaveStore`, `SaveSync`), heroes (`HeroTable`, `HeroVariants`, `HeroRolls`, `Characters`, `TierRules`, `MergeTierDefs`, region penalty), rewards, chests, bundles, subscriptions, time records, crown score, `LeaderboardContract`, `RunSetup`, `PerSetting`, `AdminGate`.
* **Content** (7 files): `Models`, repository, `LevelSpecFactory` (compiled by two dotnet projects, content schema is Fluffy's).
* **Leaderboard** (16): models, hub, client, config (optional later split into a net core, section 10).
* **Gameplay** (108 files): run controller and view, run HUD, `RunSession` (linked by the server tests), special platform art, all screens, audio, settings, haptics, notifications, autopilot, brand intro, etc.
* **Services (game):** ad placements, product table, configs.

## 6. Dependency inversions needed before the moves (all are small)

Each hook is written and compiled **inside the current assemblies first** (step 5: same assembly, behaviour identical), so the later move is a pure move.

| ID | Where | Change | Callers touched | Behaviour risk |
|---|---|---|---|---|
| H1 | `UiKit.cs:361`, `ShopKit.cs:33`, `Purchases.cs:31` call `AudioManager.Play(Sfx.X)` | New core file `Core/Ui/Sfx.cs` (the `enum Sfx` cut out of `AudioManager.cs` line 6; same names and order) and `Core/Ui/UiHooks.cs` with `public static Action<Sfx> PlaySfx`. The three call sites become `UiHooks.PlaySfx(Sfx.X)` (null-safe). The game installs `UiHooks.PlaySfx = AudioManager.Play` | 3 lines in core, 1 in `AudioManager.cs`, 1 install line | none if installed (see H6) |
| H2 | `UiKit.Common.cs:73` default `ReducedMotion = () => GameSettings.ReducedMotion` | default becomes `() => false`; the game sets `UiKit.ReducedMotion = () => GameSettings.ReducedMotion` in the same installer | 1 line + installer | **a screen built before the installer runs would not honour Reduced motion**: install must run first (H6) |
| H3 | `Theme.Warmup` calls `TimedIcons.Warmup()` and `PenaltyUi.Warmup()` (`Theme.cs:42-43`) | remove the two lines; new game file `GameWarmup.cs` with `Run()` = `Theme.Warmup(); TimedIcons.Warmup(); PenaltyUi.Warmup();`; its two callers (`BootLoader.cs:46`, `GameSession.cs:220`) call it. Only 2 callers exist | 2 | none (same calls, same order) |
| H4 | `ArtCatalog.cs` `RegionArt.KindPieceIndex`, `KindPieceIndexAtOrAbove`, `KindSprite` take `PlatformKind` (only to cast to int) | move the three methods to game file `RegionArtKinds.cs` as **extension methods** in namespace `FluffyClimbers.Gameplay` (`this RegionArt`); they use only public fields (`KindPieces`, `KindSprites`). Callers in `RunView.cs` and `SpecialPlatformFx.cs` keep the same call syntax | 0 syntax changes | none |
| H5 | `Services/Payments/StubPaymentService.cs` | see section 4.3 (`ProductDef` split + lookup hook) | 2 lines + constructor or static | none |
| H6 | installer | new game file `CoreHooks.cs`: `public static void Install()`, idempotent, sets H1 and H2. Called from `GameSettings`' static constructor (new, tiny), `BootLoader.Awake`, and a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` method. **Guard test** `CoreHooksTests`: after touching `GameSettings`, `UiHooks.PlaySfx != null` and the `UiKit.ReducedMotion` delegate follows `GameSettings.ReducedMotion` | 3 | the installation points are the real risk (section 11, R1) |
| H7 | `CrashSafeFile` (optional) | section 4.2 | 1 file | none; `SaveStoreTests` already cover the load order |

Everything else in the four core sets is a pure `git mv`.

## 7. Link edits for the dotnet projects (per step)

* **Step 1 (Core.Sim):**
  `Tests/Simulation/...Tests.csproj`: add `<Compile Include="../../Assets/_Game/Core/Sim/**/*.cs" />` (the existing `Simulation/**/*.cs` glob no longer finds `Fx`, `Rng`, `SimMath`).
  `Tools/leaderboard_service/LeaderboardService.csproj`: add `<Compile Include="../../Assets/_Game/Core/Sim/**/*.cs" Link="Linked/CoreSim/%(RecursiveDir)%(Filename)%(Extension)" />` next to the Simulation glob (separate `Link` folder, otherwise two files could share a link path).
* **Step 2 (Core.Economy):**
  `Tests/Simulation`: delete the lines for `WeightedDraw`, `SplitMix64`, `DayKeys`, `WeekKey`, `Grant`, `Catalog`, `QuietUploadGate` and add one `<Compile Include="../../Assets/_Game/Core/Economy/**/*.cs" />` (this also picks up `LeaderboardPlates` and `RewardOrder`, which are engine-free). `AdminGate`, `PerSetting` stay where they are. Catalog's `#if UNITY` branch is inactive under dotnet: unchanged.
  `Tools/leaderboard_service`: in the 16-file Economy list change `SplitMix64.cs` and `WeekKey.cs` to the `Core/Economy` paths (the list uses `Link="Linked/Economy/%(Filename)%(Extension)"`: keep that Link so the file names stay unique).
  `Tests/LeaderboardService`: `LeaderboardPlates.cs` path to `Core/Economy`.
* **Step 3 (Core.Services):** no dotnet project compiles `Services/` today. Nothing to edit. (If the server ever links `ProductDef`, add it then.)
* **Steps 4 to 8:** no dotnet edit (UI and Gameplay are not compiled by dotnet, except `RunSession`, `RevivePolicy`, `LevelFailRules`, which do not move).
* `.gcloudignore`: no pattern change (Core is uploaded); update the comment "links Assets/_Game/{Simulation,Content,Economy}" to include `Core`.

After each of these edits run all three builds (section 9). The golden files `Content/golden/refactor_safety_net.txt` and `level_hashes_r1-5.txt` must not change: no moved file is edited, so a diff in them means the step is wrong, never "regenerate".

## 8. Test assemblies and kits

* `FluffyClimbers.Tests.EditMode` and `.PlayMode`: after each step that creates an asmdef add its name to `references` (all four: `FluffyCore.Sim`, `FluffyCore.Economy`, `FluffyCore.Services`, `FluffyCore.Ui`). Without this, tests that use `Grant`, `Fx`, `WeekKeys` or `PurchaseGate` fail to compile.
* Optional new assembly **`FluffyCore.Tests`** (EditMode, references only core asmdefs): a hard proof that core has no game dependency. Candidates already testable that way: tests of `WeightedDraw`, `SplitMix64`, `DayKeys`, `WeekKeys`, `QuietUploadGate`, `RewardOrder`, `LeaderboardPlates` (today in `Tests/Simulation/*Tests.cs` under dotnet; keep them there, add Unity copies only if wanted). Build break = a game dependency crept into core.
* `UxHarness` (PlayMode support, 21 test files use it): becomes a core test helper after three hooks: `UxHarness.IsDefaultTextSize` (`Func<bool>`, game: `GameSettings.TextPercent == 100 && !GameSettings.LeftHanded`), `UxHarness.ExtraDecorativeNames` (game adds `MetaController.LockedShadeName`), and no other change; put it in a `FluffyCore.Tests.Ux` asmdef (PlayMode, references `FluffyCore.Ui`, TestRunner). Callers keep `UxHarness.X` (same namespace `FluffyClimbers.Tests`). Do this last; it is optional for reuse.
* `Tests/Simulation/Kit/*` and `TestSave.cs`: stay; their headers already say "copy and change the hooks".

## 9. Step order, compile check after each step, rollback

Work on one branch `refactor/asmdef-split`, **one commit per step**, tag `pre-asmdef-split` first. Every step is atomic: asmdef + its `.meta`, `git mv` of files and metas, reference edits in dependents and tests, csproj edits, in one commit. A half-moved assembly does not compile.

Standard checks (called "CHECK-N" below):
* **CHECK-D (dotnet, about 5 min):** `dotnet build Tests/Simulation -c Release`, `dotnet build Tools/leaderboard_service -c Release`, `dotnet build Tests/LeaderboardService -c Release`, then `dotnet test Tests/Simulation --filter RefactorSafetyNet` and `--filter GoldenHash`, `dotnet test Tests/LeaderboardService`.
* **CHECK-U (Unity compile, about 3 min):** `E:\Unity\Hub\Editor\6000.3.26f1\Editor\Unity.exe -batchmode -nographics -quit -projectPath <repo> -logFile E:\Unity\logs\asmdef_<step>.log`; pass = exit code 0 and `grep -c "error CS"` = 0 and no "Assembly ... has a cyclic dependency" and no "duplicate GUID". (Exit 198 = no licence; not a failure of the step.)
* **CHECK-T:** `Tools/unity_tests.ps1 -Platform EditMode`, then `-Platform PlayMode`; at minimum before step 6 and at the end the categories `CriticalUX`, Rewards, Help, Hero screens (the suites the lead already runs after a merge).
* **CHECK-M (moves are clean):** `git diff -M --stat main...HEAD` shows every moved `.cs` and its `.cs.meta` as a **100 percent rename**, with identical `guid:` lines (`git diff -M main...HEAD -- '*.meta'` shows no content change in renamed metas). Any `.cs` rename without a `.meta` rename is a bug.

| # | Step | Content | Checks |
|---|---|---|---|
| 0 | Baseline | tag, record test counts (dotnet 1030 / LB 124 / EditMode 1089 / PlayMode 137 as of 2026-12-02; re-measure), run CHECK-D, CHECK-U, CHECK-T once on `main` | all green before anything moves |
| 1 | `FluffyCore.Sim` | create `Core/Sim` folder `.meta`, asmdef + meta; move 3 files; refs: Simulation, Content, Economy, Gameplay, both test asmdefs; csproj edits section 7 | CHECK-D, CHECK-U, CHECK-M |
| 2 | `FluffyCore.Economy` | folder, asmdef; move 9 files; refs: Economy, Leaderboard, Gameplay, tests; csproj edits | CHECK-D, CHECK-U, CHECK-M |
| 3 | 3b (optional) `CrashSafeFile` | extract the file-store core into `Core/Economy`, `FileSaveStore` delegates | CHECK-D (`SaveStore` tests), CHECK-U |
| 4 | `FluffyCore.Services` | split `ProductDef.cs` from `ProductCatalog.cs` (new file + meta, same assembly first, compile), then asmdef, move 12 files (+`ProductDef.cs`), set the stub lookup hook in `Services` bootstrap; refs: FluffyClimbers.Services, AdMob, GooglePlay, UnityIap, Leaderboard, Gameplay, tests | CHECK-U, CHECK-D (unchanged), EditMode subset `Ads`, `Payments`, `AdFeature`, `Account` tests, CHECK-M |
| 5 | Hooks inside Gameplay (no assembly change) | H1 to H4, H6; new files `Sfx.cs`, `UiHooks.cs` (written in `Gameplay/`, moved in step 6), `CoreHooks.cs`, `RegionArtKinds.cs`, `GameWarmup.cs`; `CoreHooksTests` | CHECK-U, then CHECK-T in full (this is the only step that edits code that runs) |
| 6 | `FluffyCore.Ui` | folder, asmdef; move 27 files + `Sfx.cs`, `UiHooks.cs`; refs: Gameplay, both test asmdefs; patch the stale `m_EditorClassIdentifier` line in `Assets/Resources/ArtCatalog.asset` (optional; Unity does it on the next save) | CHECK-U, CHECK-T full, CHECK-M, one device smoke (`python Tools/android_test/smoke_test.py`) |
| 7 | Guard tests | add the core-only `FluffyCore.Tests` asmdef (optional); a script check `Tools/check_core_deps.py` (new, later) that fails when a core asmdef lists a non-core reference | CHECK-U |
| 8 | UxHarness hooks (optional) | section 8 | CHECK-T PlayMode |
| 9 | Docs | update `CLAUDE.md` layout, `Assets/_Game/*/NOTES.md`, `.gcloudignore` comment; mark the owner-facing audit items closed | none |
| 10 | Optional later | namespace rename to `FluffyCore.*` (mass edit of `using` lines, see R7); core.Net split (section 10); Tier 2 | separate plan |

Rollback rule:
1. Each step is one commit; a step is accepted only when **all** its checks are green.
2. If a check is red and the cause is not understood and fixed within one working session (about 2 hours), run `git revert <step commit>` (a revert of a pure-rename commit restores paths, metas and GUIDs exactly) and record the finding in this file. Never "fix forward" with a second structural change on top of a red step.
3. If the Library cache looks inconsistent after a revert (ghost assemblies, "missing script" on a prefab), close Unity, delete `Library/ScriptAssemblies` and `Library/Bee` only, reopen. Never regenerate `.meta` files and never re-import to "fix" a GUID.
4. Never edit a golden file to make a step pass.
5. Steps 1 to 4 and 6 are independent assemblies and can be reverted independently as long as no later step depends on them (step 6 depends on step 4, `Purchases` needs `FluffyCore.Services`).

## 10. Not in Tier 1 (decisions and options)

**Tier 2: a kind-agnostic simulation core (`FluffyCore.Sim.Engine`).** Needed so that `Platform`, `Level`, `Sim`, `PlayerKick`, `AirZoneTable`, `RowEngine`, `GongFactory`, `KindDef/KindTable` and the view classes `PlatformViewDef`, `PickupStyle`, `ILevelHud` can leave. Preconditions measured above: `PlatformKind` is a 60-value enum used 907 times (607 in `Simulation`, 186 in `Gameplay`, 114 in Unity tests, 880 in dotnet tests); `KindDef` lambdas take `SimConfig` (961 lines of Fluffy tuning); `Sim.cs` is 2,557 lines inside a 14-file knot; `SpecialPlatforms.cs` (1,032) and `Movers.cs` (538) are per-kind behaviour. Steps would be: (a) `Platform.Kind` and every table keyed by `int`; the enum stays in game as named constants, (b) `KindDef<TCfg>` generic over the config, (c) per-kind behaviour behind an `IKindBehaviour` registry, (d) `SimConfig` split into core physics and game kind tuning. Every step must keep `Content/golden/*` byte-identical. Estimated 5 to 8 working days and the highest regression risk of anything here; **recommended only if a second game with the same jumper mechanics is actually planned.** A second game with a different simulation would reuse Tier 1 only.

**core.Net (small, later).** `AuthorizedCall`, `ILeaderboardAuth`/`LbProfile`, `HttpReply`, `ILeaderboardTransport`, `UnityWebTransport` (+ `LeaderboardRunner`), `LeaderboardRetryPolicy`, `TicketWaitPolicy`. Needs: cut `HttpReply` and `ILeaderboardTransport` (lines 10 to 52) out of `LeaderboardClient.cs` into their own file, cut `ILeaderboardAuth` and the two stubs out of `LeaderboardAuth.cs` (it also holds the game's `LeaderboardServices` static), and rename away the word "Leaderboard". About 8 files, 0 behaviour risk, low value until a second online feature exists.

**Game-side run logic assembly (optional, helps the dotnet projects).** `RunSession`, `RevivePolicy`, `LevelFailRules`, `RunTarget`, `TimedText`, `AutopilotBrain`, `AutopilotPlanner` are the engine-free Gameplay files. Moving them into `FluffyClimbers.RunLogic` (`noEngineReferences: true`) would let `Tests/LeaderboardService` link a folder instead of three paths. Not needed for reuse.

## 11. Risks

| ID | Risk | Mitigation |
|---|---|---|
| R1 | A static hook is not installed in some path (EditMode test, a scene started directly, a tool): Reduced motion ignored, tap sound silent, game icons warmed lazily | single idempotent `CoreHooks.Install()` called from three places; `CoreHooksTests`; step 5 compiles and runs the full CHECK-T **before** the move, so a red result is attributable to the hook, not the move |
| R2 | A Unity asmdef cycle or a missing reference (references are not transitive): the derived reference lists in section 4 come from a scan | the compile after each step is the check; fix by adding the reference named in the error. A cycle error means a core file still references a game type: revert the step and add the missing hook |
| R3 | `noEngineReferences` wrong: `FluffyCore.Economy` must keep engine refs because of `Catalog.cs` `#if UNITY` code | stated in 4.2; `Core.Sim` is the only `true` asmdef |
| R4 | A moved `.cs` without its `.meta` (new GUID, "missing script" on `ArtCatalog.asset` or on a component added in a scene) | `git mv` both always; CHECK-M rejects it. Only `ArtCatalog.asset` references a core script by GUID |
| R5 | dotnet projects compile a different file set after a move (a test passes while the server build breaks, or the reverse), or a `Link` path collision | step-wise csproj edits in the same commit; CHECK-D builds all three; separate `Link` folder for `Core/Sim` |
| R6 | A "core" file silently gains a game reference later | optional `FluffyCore.Tests` asmdef and `check_core_deps.py` in step 7; the asmdefs themselves forbid it (no reference to a game assembly exists, so it cannot compile) |
| R7 | Moved files keep `FluffyClimbers.*` namespaces, so core still carries the game's brand in type names | deliberate (zero code edits). A rename is a later mechanical edit; do it only when the second game starts, and then with `sed` over `using` lines in one commit |
| R8 | Unity managed stripping drops a type that is only used by reflection (Newtonsoft on `Catalog`, `Grant`) | the assembly boundary does not change stripping behaviour for referenced types; the device smoke test in step 6 covers it |
| R9 | Test-asmdef references forgotten: EditMode/PlayMode fail to compile only in the test assembly | included in every step's list; CHECK-U compiles test assemblies too in batch mode |
| R10 | Concurrent branches edit moved files (worker branches merge into `refactor/wave3`) | do the split after the wave branches are merged; a rename carries edits through `git merge` (rename detection) as long as the file is not also split in the same commit |

## 12. Open decisions for the owner

1. Tier 1 only (recommended) or also Tier 2 (section 10)? Tier 2 is only worth it if a second game with the same jumper mechanics is planned.
2. Folder: `Assets/_Game/Core/*` (recommended) or a sibling `Assets/_Core/*` (cleaner for a later package, needs the same csproj edits plus a `.gcloudignore` check).
3. Namespace rename now or later (recommended: later, step 10).
4. Keep `AdminGate` (holds the built-in admin code) in the game (recommended) or move it with a config-only code.
