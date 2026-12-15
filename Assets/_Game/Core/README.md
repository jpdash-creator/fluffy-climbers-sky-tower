# Core assemblies (reusable by another game)

Four assemblies under `Assets/_Game/Core/<Name>/`. They hold the generic parts of Fluffy Climbers: seeded fixed-point math, an economy helper kit, service abstractions and the UI toolkit. They contain no game rules and **never reference a game assembly**. Namespaces were kept (`FluffyClimbers.Simulation`, `.Economy`, `.Monetization`, `.Gameplay`), so no `using` changed when the files moved; a rename to `FluffyCore.*` is a later mechanical edit (plan section 10). Plan and decisions: `Planning/ASMDEF-SPLIT-PLAN.md`.

| Assembly | Folder | References | Contents |
|---|---|---|---|
| `FluffyCore.Sim` | `Core/Sim` | none, `noEngineReferences` | `Fx` (16.16 fixed point), `Rng` (xoshiro), `SimMath` |
| `FluffyCore.Economy` | `Core/Economy` | Newtonsoft | `Catalog` (content tables), `WeightedDraw`, `SplitMix64`, `DayKeys`, `WeekKeys`, `Grant`, `QuietUploadGate`, `LeaderboardPlates`, `RewardOrder` |
| `FluffyCore.Services` | `Core/Services` | none | account, ad and payment interfaces + stubs, `PurchaseGate`, `InterstitialPolicy`, `ConfigFile`, the `Services` locator, `ProductDef` |
| `FluffyCore.Ui` | `Core/Ui` | `FluffyCore.Services`, UnityEngine.UI, Unity.InputSystem | `UiKit`, `ToyKit`, `Theme`, `Glyphs`, `ArtCatalog`, wallet/popup/shop widgets, `Purchases`, `UiText`, `UiNumber`, `Sfx`, `UiHooks`, sprite helpers |
| `FluffyCore.Tests` | `Core/Tests` | the four above only | EditMode tests that prove the core stands alone (a game dependency breaks this assembly's build) |

## Allowed dependencies

`Sim` and `Services` reference nothing of ours; `Economy` only Newtonsoft; `Ui` only `Services` plus engine packages. No cycles. All core asmdefs stay `autoReferenced` (the Editor scripts see them). `python Tools/check_core_deps.py` fails on any other reference, a cycle, or a `using` of a game namespace, and the `FluffyCore.Tests` asmdef lists no game assembly.

dotnet projects (`Tests/Simulation`, `Tools/leaderboard_service`, `Tests/LeaderboardService`) compile `Core/Sim/**` and `Core/Economy/**` by path: the files must stay engine-free (only `#if UNITY_2017_1_OR_NEWER` for engine code), C# 9.

## Hooks (what the core asks of the game)

The core never calls a game type. The few things it needs are static hooks, all installed in ONE place, `Gameplay/CoreHooks.Install()` (idempotent, fills only empty slots, so a test hook stays):

| Hook | Core side | Game installs |
|---|---|---|
| play a sound | `UiHooks.PlaySfx` (`Action<Sfx>`, null = silent; use `UiHooks.Play(id)`) | `AudioManager.Play` |
| Reduced motion | `UiKit.ReducedMotion` (`Func<bool>`, null = off) | `GameSettings.ReducedMotion` |
| stub payments product table | `StubPaymentService.ProductLookup` (`Func<string, ProductDef>`) | `Services/Payments/GameProducts.cs` |
| first-use warm-up | `Theme.Warmup()` only warms core sprites | the game calls `GameWarmup.Run()` (Theme + its own icon sets) |
| painted platform art by kind | `ArtCatalog`/`RegionArt` store ints (`KindPiece.Kind`) | `Gameplay/RegionArtKinds.cs` extension methods typed on `PlatformKind` |

`CoreHooks.Install` runs from `GameSettings`' static constructor, `BootLoader.Awake`, a `RuntimeInitializeOnLoad` (SubsystemRegistration) method and an editor `InitializeOnLoad` method. Guard tests `CoreHooksEditModeTests` and `CoreHooksPlayModeTests` fail when a hook is empty without calling the installer. A new hook is added in `CoreHooks.Install` and nowhere else.

## How a new game reuses the core

1. Copy or reference the four `Core/*` folders (or move them into a package; asmdefs are self-contained). Keep the folder names or fix the dotnet globs.
2. Write your own game asmdefs and reference the core ones you need (references are not transitive in Unity: list `FluffyCore.Ui` and also `FluffyCore.Services` if you call the `Services` locator).
3. Add a game-side installer like `CoreHooks` and call it before the first screen is built: set `UiHooks.PlaySfx`, `UiKit.ReducedMotion` and the payment product lookup.
4. Supply art under the `Resources` paths the core loads (`ToyKit`, `RewardArt`, `SliceBorders`, `UiKit`: the palette lives in `Theme`) and an `ArtCatalog` asset built by your own catalog builder.
5. Reuse the simulation math (`Fx`, `Rng`) for a deterministic server replay, and the economy helpers (`WeightedDraw`, `SplitMix64`, `Catalog`).

## What stays in the game and why

Platform kinds, the level builder, movers and the whole simulation (one dependency knot typed on the 60-value `PlatformKind` enum: "Tier 2" of the plan, only worth it if a second jumper is planned), the save model and `ProgressService`, heroes, rewards, chests, bundles, `PerSetting`, `AdminGate`, `LeaderboardContract`, `RunSetup`, all screens, `RewardCardFit` (calls `RewardsScreen`), `ShopPopups`, `AudioManager`, `GameSettings`.
