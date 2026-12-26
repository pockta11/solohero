---
project_name: 'SoloHero'
user_name: 'Tae-jun'
date: '2026-09-20'
sections_completed: ['technology_stack', 'engine_rules', 'performance_rules', 'organization_rules', 'testing_rules', 'platform_rules', 'anti_patterns']
status: 'complete'
rule_count: 62
optimized_for_llm: true
source: '_bmad-output/planning-artifacts/architecture/arch-solohero-2026-09-20/game-architecture.md'
---

# Project Context for AI Agents

_This file contains critical rules and patterns that AI agents must follow when implementing game code in this project. Focus on unobvious details that agents might otherwise miss._

Authoritative detail lives in `game-architecture.md` (decisions D1–D15, ADR-1–7, patterns with code). This file is the short version you read before touching code. When they disagree, the architecture document wins.

---

## Technology Stack & Versions

| Item | Version / Value | Notes |
|---|---|---|
| Unity | **2022.3.62f3 — pinned.** Last 2022.3 patch available to Personal/Pro; 63f1+ is Extended LTS (Industry/Enterprise only). Do not attempt to upgrade within 2022.3 | **Not Unity 6.** No `Awaitable`, no `Unity.Mathematics` assumptions, C# 9 / .NET Standard 2.1 |
| Render | URP 14.0.12, `Renderer2D` | SRP Batcher on. No 3D renderer |
| 2D | `com.unity.feature.2d` 2.0.1 (Pixel Perfect, Sprite Atlas, 2D Animation) | PPU 32, reference 270×480 |
| Async | UniTask **v2.5.11** (git URL pinned) | Coroutines are banned |
| Tween | DOTween (Assets/Plugins/Demigiant) | Needs asmdef via Utility Panel |
| JSON | Newtonsoft `com.unity.nuget.newtonsoft-json` 3.2.1 | Save v2. `JsonUtility` only to read legacy v1 |
| UI | uGUI + TextMeshPro 3.0.7 | UI Toolkit not used |
| Backend | Firebase Auth (anonymous) / Realtime Database / Analytics via EDM4U | Save node `users/{uid}/v2` |
| Ads | Google Mobile Ads Unity 11.5.0 (Android play-services-ads 25.4.0) + its UMP consent API, rewarded only. App ID lives only in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` (GMA 11 writes it into `GoogleMobileAdsPlugin.androidlib`; the main manifest has no copy since D-138). The SDK starts only after the player agreed to ads (`ConsentService.Ads`, D-188) and UMP allows them (`AdConsent`, D-135) | Test IDs forced in development builds |
| Payments | ONE store IAP SDK V21 (`com.onestorecorp.sdk:sdk-iap:21.04.00`, D-187) through the official Unity plugin v1.3.4 in `Assets/OneStoreCorpPlugins` (vendor folder, read only; the only file of ours there is `OneStoreCorp.Plugins.asmdef`) | Core `StoreSession` (state machine, tested without Unity) talks to `IStoreClient`; Game `OneStorePurchaseGateway` is the only file that touches the plugin. Order is fixed: store report -> `ReceiptCheck` / `StoreSignature` (SHA512withRSA, `OneStoreLicenseKey`) -> `PurchaseService.DeliverAsync` (ledger) -> only then consume. Unconsumed purchases are refunded by the store after 3 days. The Google Play build (D-189) has none of this: `NoPurchaseGateway`, and `PurchaseService.HasStore` is false |
| Tests | Unity Test Framework 1.1.33, EditMode only | |
| Build | Gradle (embedded AGP 7.4.2), custom templates in `Assets/Plugins/Android/`, `BuildAutomator.Build`. CI = GitHub Actions only (Jenkins dormant): plain `docker run unityci/editor` + `.github/scripts/unity-build.sh` (Licensing Client Personal activation, secrets `UNITY_EMAIL`/`UNITY_PASSWORD`; `.ulf`/`UNITY_LICENSE` no longer works). `Free disk space` step is required | **JDK 11 confirmed** (E1-09 result A, 2026-09-21): all 18 `.so` 16 KB-aligned with AGP 7.4.2. Re-run `tools/spike/Check16Kb.ps1` whenever a native SDK is added |
| Removed (do not reintroduce) | Addressables, Input System package, `StreamingAssets/JSON`, project-owned `Resources/` (vendor-required exceptions stay: `Assets/Resources/DOTweenSettings.asset`, `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`, `Assets/TextMesh Pro/Resources/**` - TMP Essentials, tracked since E1-03), `SingletonMB`, `JsonDataManager`, Box-Muller `GachaSystem` — all removed in E1-03. Unity IAP (`com.unity.purchasing`, which brings Google Play Billing) and `com.unity.services.core` — removed in D-187; `BuildAutomator` fails a release build whose manifest still has the Play billing permission | D1, D2, D9, D-187 |

## Critical Implementation Rules

### Engine-Specific Rules

- **Time is the registered `IClock` (a `TrustedClock`, D-133): server-anchored plus a monotonic clock.** Never `new SystemClock()`, `DateTime.Now` or `DateTimeOffset.UtcNow` for game rules. Daily rollovers compare with `DayKey.IsNewDay(stored, today)` (later day only), never `!=`. Offline gold goes through `OfflineReturn.Apply` (return) and `OfflineReturn.StampLeave` (leave); untrusted time defers the reward.
- **Realtime Database access goes through `GameDatabase.Instance`**, never `FirebaseDatabase.DefaultInstance` (development builds can point it at the Firebase emulator for QA).
- **`SoloHero.Core` has `noEngineReferences: true`.** No `UnityEngine.*` there — not `Mathf`, `Debug`, `Time`, `Random`, `Vector2`, `Color`. Use `System.Math`, `Log`, `Tick(float dt)`, `IRandom`, `IClock`. It will not compile otherwise.
- Four assemblies only: `SoloHero.Core` ← `SoloHero.Game` ← `SoloHero.Editor`; `SoloHero.Tests.EditMode` references **Core only**. Never add a reference from Core to Game.
- C# 9 positional `record` types need `Core/Common/IsExternalInit.cs` polyfill — it exists; do not duplicate it, do not delete it.
- MonoBehaviour only for things that must exist in a scene: views, presenters, boot, infrastructure adapters, audio. Domain logic (`*Service`, `*Brain`, `StageRunner`, `Formulas`) is plain C# in Core.
- Services are registered **once** in `BootSequence` in the documented order (Config → IClock/IRandom/ILogSink → Save → PlayerState → Economy → Progression/HeroLevel → Equipment/Upgrade/Skill → StatAggregator → Gacha → Offline/AdSlot → Ad/Analytics/Audio). Never call `Services.Register` elsewhere. Resolve with `Services.Get<T>()` in `OnEnable`/`Awake`, not in field initializers.
- Presenter lifecycle: `OnEnable` → `Services.Get`, subscribe, immediate refresh; `OnDisable` → unsubscribe. Every subscription has a matching unsubscription.
- Async: `UniTask` only, pass `this.GetCancellationTokenOnDestroy()`, `.Forget()` only on `UniTaskVoid` methods that catch internally. `await` on Firebase/AdMob happens only inside `Game/Infrastructure/`.
- Native SDK callbacks (Firebase, AdMob) may arrive off the main thread — route through `MainThreadDispatcher` before touching state or raising events.
- Animator receives only Triggers `Attack` / `Hit` / `Die` / `Skill1..3` and Bool `Moving`. State lives in Core enums, never in Animator parameters or `StateMachineBehaviour`.
- Hit detection = Animation Event `OnHitFrame` on the 3rd frame (index 2) of Attack clips → `HitFrameRelay` → `HeroBrain.OnHitFrame` (which re-checks range). Not a physics overlap, not a timer.
- Serialization: `SaveDataV2` fields are `double`/`int`/`bool`/`string`/`List<>`; no properties-only members, no dictionaries, no nullable. `MissingMemberHandling.Ignore`. Types preserved in `Assets/link.xml`.
- ScriptableObjects are read once at boot and mirrored into plain C# (`BalanceValues`, `ContentDefs`). Runtime code never touches SO assets.

### Performance Rules

- Targets: 60 FPS mid-range Android (1% low ≥ 50), ≤ 120 draw calls in battle, ≤ 400 MB after 2 h idle, FPS drop ≤ 10% over 30 min.
- **Zero runtime `Instantiate`/`Destroy` in gameplay.** Enemies, damage text, VFX, SFX sources come from `UnityEngine.Pool.ObjectPool<T>` wrappers (`EnemyPool`, `DamageTextPool`, `VfxPool`, `SfxPool`) pre-warmed at boot. `Instantiate` appears only in a pool's `createFunc`.
- `EnemyBrain` objects are reused via `Reset(def, g, x)`; do not allocate a new brain per spawn.
- No allocations in `Tick`/`Update`: no LINQ, no `foreach` over non-`List<T>`, no string interpolation, no closures, no `new` collections. Damage text formatting uses `BigNumberFormat` with a cached `StringBuilder`.
- No `Find*`, `GetComponent` in hot paths; cache in `Awake`.
- Logging in per-frame paths is forbidden. `Log.Info`/`Log.Debug` are stripped in release via `[Conditional]`; `Log.Error`/`Warn` are not — never call them per frame.
- Max `SPAWN_MAX_ALIVE` enemies alive (8 since D-109, one wave); the spawn queue waits, it never exceeds. D-110: enemies walk in Core (`EnemyBrain` moves toward its `Stand`, which `CombatWorld.AssignStands` hands out every tick: front fighting spots, then a queue; shooters keep range and their shots fly in `CombatWorld`). Views only add visual offsets (knockback, death fling) on top of the Core X. The view has the same number of enemy renderers, HP bars and shadows (`CombatWorldView.EnemySlotVisualCount`, built by ArtBuilder).
- Sprites: Point filter, no compression, no mipmaps, PPU 32, packed into 4 atlases (`Hero`, `Enemies`, `UI`, `BG_{Theme}`). `SpriteImportPreset` applies this automatically under `Art/` — do not hand-edit importer settings. D-108 exception: the smooth UI skin under `Art/UI/Hd` (generated by `tools/art/uigen3.py`, `icongen3.py`, `equipgen3.py`, `skillgen3.py`) imports at PPU 100 (1 px = 1 canvas unit) with bilinear filtering, and its `Icons/`, `Equipment/` and `Skills/` folders get trilinear mipmaps; the battle world stays pixel art.
- `lowEffectMode` disables particles and camera shake only; damage text stays. `fps30Mode` sets `Application.targetFrameRate = 30`.

### Code Organization Rules

- Everything the project owns lives under `Assets/SoloHero/`. Vendor folders (`Firebase/`, `GoogleMobileAds/`, `ExternalDependencyManager/`, `Plugins/Demigiant/`, `TextMesh Pro/`) are read-only.
- The 3D-era `Scripts/Legacy/` quarantine was fully ported and deleted on 2026-09-28 (D-076). Do not bring 3D-era code back; v1 save handling lives in `MigrationV1ToV2`.
- Folder = namespace: `SoloHero.{Assembly}.{Folder}` (`SoloHero.Core.Gacha`, `SoloHero.Game.UI.Panels`).
- Naming: classes/methods/properties `PascalCase`; private and `[SerializeField]` fields `_camelCase`; interfaces `I*`; services `{Domain}Service` (Core); presenters `{View}Presenter` (Game); events `{Noun}{PastParticiple}` (`GoldChanged`); fallible operations `Try*` returning `Result`; async `*Async`.
- `BalanceConfig` fields are `UPPER_SNAKE_CASE` matching GDD constant names exactly (`ENEMY_HP_GROWTH`). Only this class may break C# casing. No magic numbers anywhere else — read `BalanceValues`.
- All formulas live in `Formulas`, `StatAggregator`, `DamageCalc`, `BigNumberFormat`. Arithmetic on game values outside these four files is a violation.
- Asset names: SO `{Type}_{Name}[_{Variant}]` (`Equipment_Sword_Rare`), prefab `{Category}_{Name}` (`Popup_OfflineReward`), sprite sheets `{entity}_{clip}_{frames}.png` (`slime_run_6.png` — last number drives auto-slicing), audio `bgm_{theme}.ogg` / `sfx_{event}.wav`.
- Equipment ids come from `GachaCatalog.IdOf(slot, grade)` (`Equipment_Sword_Rare`); saved data stores these strings. 3D-era ids are mapped by `MigrationV1ToV2.MapLegacyId` (D-076).
- Save-state field names come verbatim from the GDD table (`highestStage`, `farmingStage`, `retreatMode`, `pityCount`, `upgradeHp` …). Do not invent synonyms.
- **All text inside code is English** — identifiers, comments, log messages, string keys. Korean appears only in the `Strings` table values. Non-ASCII in a `.cs` file is a review failure.
- Player-facing text: `Strings.Get("toast.not_enough_gold")`. No literal Korean in `.cs` or prefabs.
- Job words are terms, not literals (D-140): a value that names the hero's attack stat, AP main stat or weapon writes `{atk}`, `{main}` or `{weapon}`; `JobTerms.Apply` switches them per job line (spell power / INT / staff for mages). Never hard-code the attack word in a new string.

### Testing Rules

- EditMode tests only, in `Assets/SoloHero/Scripts/Tests/EditMode/`, referencing `SoloHero.Core` only. If a test needs `UnityEngine`, the code under test is in the wrong assembly.
- Required suites (GDD E9-06): `GachaTests` (table sums to 1.0, pity guarantees Legendary), `FormulasTests` (enemy scaling, stage gold, upgrade cost, ratio defense min 1), `UpgradeServiceTests` (cost, unbounded HP/ATK/DEF, SPD cap 100 → `MaxLevel`), `OfflineRewardTests` (600 s → exact gold, cap 21 600, beyond 2×cap → cap, negative → 0 and reset on server time / kept on the device clock, <60 s no popup, first run none), `TrustedTimeTests` (clock moves ignored, day rollover only forward, deferred reward), `MigrationV1ToV2Tests` (refund math, slot renames, g preserved), `BigNumberFormatTests` (3 significant digits, trailing zeros trimmed, T → "aa").
- Inject `IClock` and `IRandom` fakes; never rely on wall clock or unseeded randomness in tests.
- Test names: `Method_Condition_Expected` (`TryUpgrade_SpdAtMax_ReturnsMaxLevel`).
- `GachaVerifier` (editor menu) is the Monte Carlo check; it is not a substitute for `GachaTests`.

### Platform & Build Rules

- Android only. Portrait locked. Reference 1080×1920; Pixel Perfect Camera reference 270×480 with integer upscale — taller phones show more vertical world, never stretch.
- Target API **36** (chosen for Google Play's rule for new apps; kept after the move to ONE store, D-187). minSdk 24. 16 KB page alignment must pass `tools/spike/Check16Kb.ps1` (devices with 16 KB pages exist whatever the store) — first verified by the E1-09 build spike.
- **Two stores, one game (D-189).** `SOLOHERO_STORE=googleplay` builds the same game without purchases (`Builds/game-googleplay.aab`): define `SOLOHERO_GOOGLE_PLAY` for that build only, ONE store's SDK taken out of the generated Gradle project (`Editor/StoreBuild.cs`), and `BuildAutomator` fails it when anything of the SDK or Google's billing permission is left. Code that touches the plugin sits behind `!SOLOHERO_GOOGLE_PLAY`; UI asks `PurchaseService.HasStore`, never the define. Nothing in that build or its listing may point to paying elsewhere (Google Play payments policy). Package name, AdMob app ID and save data are the same in both.
- Build environment is JDK **11** (decided by the E1-09 spike, result A). Do not bump AGP/Gradle/JDK without re-running the 16 KB check.
- `BuildConfig.useTestAdIds` is forced `true` in development builds. Release checklist (E6-14) swaps to real unit IDs; never hardcode an ad unit ID in code.
- `Assets/google-services.json` is not committed. If missing, boot enters `local` mode (PlayerPrefs only) and the game must still run.
- Input: legacy Input Manager only (`activeInputHandler: 0` since 1-09; the Input System package itself is removed in E1-03). UI via `StandaloneInputModule`; Android back = `Input.GetKeyDown(KeyCode.Escape)` handled solely by `BackKeyRouter` (popup → panel → quit confirm; D-108 pins the bottom panel open, so after the popups it goes to the quit confirm).
- Debug tooling (`DebugPanel`, `PerfOverlay`, cheats) is wrapped in `#if DEVELOPMENT_BUILD || UNITY_EDITOR`. Release builds must not contain it — compile-time, not a runtime flag.
- Save on `OnApplicationPause(true)` and `OnApplicationQuit` via `SaveService.FlushAsync()`; `lastQuitTimeUtc` is stamped there (`OfflineReturn.StampLeave`), by the offline grant/claim, and nowhere else.
- **Consent comes first (D-188).** `ConsentGate.PassAsync` is the first step of the boot: no sign-in, server call, analytics or ad SDK may start before it, and no class may start an SDK from its own `Awake`/`Start`. Optional features follow `ConsentService.Analytics` / `.Ads` and its `Changed` event. Firebase Analytics is off in the manifest (`firebase_analytics_collection_enabled`) and only `AnalyticsService` switches it. A new SDK or a new kind of data means: an item on the consent screen (`ConsentTerms`, `strings_ko.txt`), the same words in `store/privacy-policy.html`, and a higher `ConsentService.TermsVersion` (everyone is asked again).
- Boot never waits on the network: the remote load gives up after `SaveService.RemoteLoadTimeoutMs` (local backup), first-run sign-in after `AuthService.SignInTimeoutMs` (local mode), uploads during load are not awaited (D-136).
- Account tools (D-134) call `SaveService.Suspend()` before deleting data or adopting a transferred save, write with `WriteThroughAsync`, and restart the app (`AppRestart.Now`); `Resume()` only when they give up.
- Every save request bumps `SaveDataV2.saveRevision` and writes the local backup at once; only the upload is debounced. On load the copy with the higher revision wins and a newer local copy is uploaded (D-073). Never bypass `SaveService` to write either store.

### Critical Don't-Miss Rules

- **Mutation order is always: mutate `PlayerState` → raise event → `RequestSave()`.** Only the seven GDD save triggers call `RequestSave` (stage clear, gacha result, equip change, upgrade success, skill level-up, offline claim, pause/quit flush), plus the other currency-changing player decisions that follow the same rule: ad rewards (`AdSlotPolicy`), the gem gold pack (`GemShop`), the farming stage choice (`FarmingStageService`) and talent learn / reset (`TalentService`, D-087). UI, views, and event handlers never call it.
- Expected failures (not enough gold, max level, on cooldown, locked, busy) return `Result.Fail(reason)` — never throw, never `Debug.LogError`. Exceptions are for programmer errors only.
- External I/O failure is a fallback, not an error state: remote load fails → local backup; ad fails → normal claim stays enabled; auth fails → `local` mode. Nothing ever calls `Application.Quit` or blocks boot - except the consent screen (D-188): it waits for the player, and declining the required items leaves the app.
- Gacha: **confirm result → save → then animate.** Skipping or quitting mid-animation must not lose or duplicate a pull. 10-pull deducts the full price up front; pity counts per pull.
- Gacha is a **cumulative probability table + pity**. Gear and pets (D-113, D-114): seven grades `GEAR_RATE_*` 60 / 28 / 9 / 2.5 / 0.45 / 0.045 / 0.005 %, pity `GEAR_PITY` 200 to Legendary; skills: four grades `GACHA_RATE_*` with pity `GACHA_PITY` 100. Summon levels open grades and raise the upper rates (D-123): every draw goes through `AtLevel`, and pity only counts once Legendary is open (`PityOpen`). Pity resets on a Legendary or better. The Gaussian/μ-shift design in old code (`GachaSystem.cs`) is dead — do not port it.
- Stat aggregation order (GDD): `(base + level gain) × 1.16^upgrade × equipmentMult × (1 + Σ buffs)`; attack speed additive with cap 3.0; crit additive. UI stat summary and combat call the same `StatAggregator.Compute`.
- Defense is ratio-based with a self-scaling reference: `DEF_REF = DEF_REF_MULT (3) × enemyAtk`, `damage = max(1, enemyAtk × DEF_REF / (DEF_REF + def))`. Never subtractive.
- Hero move speed is a constant (2.0 u/s). Attack speed is the only speed stat. "SPD" in legacy v1 data meant move speed and is refunded, not migrated.
- Stage index is one global `g = (chapter − 1) × 10 + stage`; `(chapter, stage)` is derived for display only. Chapters ≥ 6 reuse themes via `(chapter − 1) % 5`.
- Simultaneous-death resolution inside `StageRunner.Tick`: enemy deaths → clear check → boss timer → hero death. Clear beats hero death; boss kill beats timer expiry.
- Offline reward (D-133): paid on a cold start and on a return from the background, measured on trusted time; capped at 21 600 s (a longer absence pays the cap). Negative elapsed on server time → 0 and reset; on the device clock (local mode) → 0 and the quit stamp never moves back. Signed in but no server time yet → the reward waits for it. `elapsed < 60` → grant without popup. Unclaimed popup survives restart without double counting (claim is what moves `lastQuitTimeUtc`).
- Ad daily counters reset at **device-local midnight** (`IClock.LocalNow`), not UTC.
- Migration v1 → v2: upgrade levels are **refunded as gold** using the v1 linear cost formula, not copied (×1.16^level would explode). Slot ids `Weapon→Sword`, `Helmet→Helm`. v1 node `users/{uid}` is read-only; v2 lives at `users/{uid}/v2`.
- No `Collider2D`/`Rigidbody2D`/`Physics2D` in gameplay even though the modules remain installed. Range checks are 1-D distance on X.
- No `Resources.Load`, no Addressables, no `StreamingAssets` reads. Everything is a direct SO/prefab reference.
- One panel open at a time via `PanelHost`; popups stack via `PopupHost`; toasts queue via `ToastQueue` (max 4 pending) and draw on their own sorting canvas above every popup (D-137). Do not open UI by calling `SetActive` on panels directly.
- C# exceptions and `Log.Error` reach analytics as `app_exception` through `ExceptionReporter` (D-135): keep `Log.Error` for real errors, expected failures stay `Result.Fail`.
- Every spend button is a `TapGuardButton` — disabled on tap, re-enabled after the `Try*` call returns (or the ad callback fires).

---

## Usage Guidelines

**For AI Agents:**

- Read this file before implementing any game code
- Follow ALL rules exactly as documented
- When in doubt, prefer the more restrictive option
- Update this file if new patterns emerge

**For Humans:**

- Keep this file lean and focused on agent needs
- Update when technology stack changes
- Review quarterly for outdated rules
- Remove rules that become obvious over time

Last Updated: 2026-12-26 (D-187 ONE store, D-188 consent to data collection, D-189 Google Play build without purchases)
