# Seven Embers — Chapter 1 (Öfke / Wrath) Vertical Slice Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a playable, data-driven Unity (3D URP, C#) Vertical Slice for *Seven Embers* covering **Chapter 1: Öfke (Wrath)** — complete with locked 3/4 Landscape camera, 0ms Touch-Down Deflect & 4-Way Swipe combat, coordinated multi-enemy encounters, a 20-stage branching map (4 unique Wrath enemy archetypes, Stage 10 Mini-Boss, Stage 20 2-Phase Phase-Orb Wrath Boss), 8 upgradeable run Relics, permanent Wrath Sin Power unlock, and a one-click Unity Editor builder for Android APK & PC builds.

**Architecture:** Split cleanly into two C# layers: (1) `SevenEmbers.Core`, a zero-dependency pure C# 9.0 assembly housing all deterministic combat resolution, gesture classification, multi-enemy attack-token coordination, boss phase orbs, 20-stage map generation, modifier pipelines, and JSON persistence — compiled and TDD-verified directly with `dotnet`; and (2) `SevenEmbers.Unity` + `SevenEmbers.Editor`, thin `ScriptableObject` data cards, Unity New Input System / URP MonoBehaviours, procedural audio/VFX, and an automated Unity Editor builder (`SevenEmbersProjectBuilder`) that generates all scenes, Wrath `ScriptableObject` assets, and stylized low-poly 3D lore-matched character prefabs ready for drag-and-drop Mixamo/Blender Humanoid swaps.

**Tech Stack:** Unity 6 LTS / 2022.3 LTS (3D URP, C# 9.0, Unity Input System), .NET 8 SDK (`dotnet` offline test runner + Unity stub compile checker), Android APK Build Support (Landscape, ARM64/IL2CPP).

**Spec:** [docs/superpowers/specs/2026-12-27-seven-embers-design.md](file:///home/antigravity/Perscott/AGY/docs/superpowers/specs/2026-12-27-seven-embers-design.md)

## Global Constraints

- **Single-Sin Scope:** Create map, enemy archetypes, Mini-Boss, 2-Phase Boss, Relics, and permanent Sin Power exclusively for **Chapter 1: Öfke (Wrath)**; architecture remains data-driven for Chapters 2–7.
- **Pure Skill Deflect:** No "Ruh Ateşi" burst damage multiplier and no contracting timing-ring UI for normal deflectable attacks.
- **Perilous Attack Telegraphs:** Unblockable attacks (`Sweep_Jump`, `Thrust_Sidestep`, `Heavy_Backstep`) have distinct 3D visual & audio cues and require their matching swipe direction (`↑`, `←/→`, `↓`); normal attacks allow flexible swipe evasion with 0 posture damage and 0 Sin Art gauge gain.
- **Boss Phase Orbs:** Filling Boss Posture to 100% opens a Deathblow that immediately ends the current phase regardless of remaining HP; lowering HP slows posture recovery.
- **Multi-Enemy Balance:** `CombatDirector` allows 1 primary + 1 secondary flank attacker with minimum `0.45s` impact stagger (no unavoidable simultaneous pile-ups) and automatic target locking.
- **Sin Power Persistence & Lock:** Sin Art (Left + Right Dual-Hold) is locked until Chapter 1 Boss (Wrath) is defeated; once unlocked, passive Sin Powers stack permanently and survive deaths in all future runs/chapters.
- **In-Combat Healing:** Limited-charge *Ocak Matarası* (2 base charges, `0.7s` punishable channel, refilled at Rest Nodes & after Stage 10 Mini-Boss) placed in a safe touch zone excluded from Left/Right deflect/attack areas.
- **Unity Compatibility:** All C# code targets Unity C# 9.0 (`<LangVersion>9.0</LangVersion>`); no external NuGet packages required for offline tests; Landscape orientation (`ScreenOrientation.LandscapeLeft` / `AutoRotation` landscape-only) and 60 FPS target.

## Review Focus

1. **Locked or under-charged Dual-Hold:** Holding Left + Right halves before Wrath is defeated or when `SinArtGauge < 1.0` must never trigger Sin Art or silently swallow a normal Block/Attack (pinned in Task 3).
2. **Multi-enemy simultaneous impact collision:** Two active enemies attempting to hit within `< 0.45s` must be staggered by `CombatDirector` so every attack in a multi-enemy room is physically deflectable (pinned in Task 3).
3. **Perfect Deflect at 99% player posture:** Must never trigger Guard Break (caps player posture at `maxPosture - 1`), whereas an early Block at 99% must trigger Guard Break stun (pinned in Task 2).
4. **Death after earning a permanent Sin Power:** Dying in a subsequent run/chapter resets the run to Stage 1 and clears temporary Relics, while permanent Wrath Passive (`Öfke Mührü`) and unlocked Active Sin Art (`Kızıl Patlama`) survive JSON Save/Load intact (pinned in Task 4).
5. **Mismatched swipe or Deflect tap against Perilous attacks:** Swiping the wrong direction or tapping Deflect against `Sweep_Jump`, `Thrust_Sidestep`, or `Heavy_Backstep` must result in a clean hit; only the matching direction evades and grants bonus Sin Art gauge (pinned in Task 2).

---

## File Structure Overview

- `Packages/manifest.json`, `ProjectSettings/ProjectSettings.asset` — Minimal Unity URP 3D + Input System project descriptors configured for Landscape Android & PC.
- `Assets/_Project/Scripts/Core/` (`SevenEmbers.Core.asmdef`) — Pure C# 9.0 domain types, combat rules, input gesture classifier, attack-token director, boss phase state, 20-stage map generator, modifier pipeline, run state, and JSON save serializer.
- `Assets/_Project/Scripts/Data/` (`SevenEmbers.Unity.asmdef`) — `ScriptableObject` cards (`AttackMoveData`, `EnemyProfile`, `BossPhaseData`, `SinChapterData`, `SinPowerData`, `RelicData`).
- `Assets/_Project/Scripts/Combat/`, `Input/`, `AI/`, `Map/`, `UI/`, `Core/` (Unity MonoBehaviours) — Thin Unity bindings (`CombatInputRouter`, `FighterController`, `AnimationEventBridge`, `BossPhaseController`, `TelegraphVisualController`, `CameraRigController`, `ProceduralSfxGenerator`, `ArenaSceneController`, `CombatHUD`, `MapUI`, `RelicPickerUI`, `SanctuaryUI`).
- `Assets/_Project/Editor/SevenEmbersProjectBuilder.cs` (`SevenEmbers.Editor.asmdef`) — One-click Unity menu generating all 4 scenes, all Wrath Chapter `ScriptableObject` assets, stylized low-poly 3D lore-matched character prefabs, and Android APK build helper.
- `Tests/SevenEmbers.Core.Tests/` — Zero-dependency `net8.0` C# 9.0 test harness executing all Core unit tests via `dotnet run`.
- `Tests/SevenEmbers.UnityCompileCheck/` — Zero-dependency `net8.0` compile-check project with minimal Unity API stubs ensuring all Unity & Editor scripts compile cleanly with zero C# errors.

---

### Task 1: Project Scaffolding, Core Domain Models & Offline C# TDD Harness

**Files:**
- Create: `Packages/manifest.json`
- Create: `ProjectSettings/ProjectSettings.asset`
- Create: `ProjectSettings/ProjectVersion.txt`
- Create: `Assets/_Project/Scripts/Core/SevenEmbers.Core.asmdef`
- Create: `Assets/_Project/Scripts/Core/DomainTypes.cs`
- Create: `Tests/SevenEmbers.Core.Tests/SevenEmbers.Core.Tests.csproj`
- Create: `Tests/SevenEmbers.Core.Tests/TestRunner.cs`
- Create: `Tests/SevenEmbers.Core.Tests/DomainTypesTests.cs`

**Interfaces:**
- Produces in namespace `SevenEmbers.Core`:
  - Enums: `SinId { Wrath, Sloth, Greed, Envy, Gluttony, Lust, Pride }`, `AttackCategory { Normal, Sweep_Jump, Thrust_Sidestep, Heavy_Backstep }`, `DodgeDirection { None, Up, Down, Left, Right }`, `DefenseAction { None, PerfectDeflect, Block, Dodge }`, `CombatOutcome { CleanHit, Blocked, PerfectDeflect, FlexibleNormalDodge, PerfectPerilousDodge, GuardBroken }`, `StageNodeType { Combat, RestSanctuary, EliteTrial, MiniBoss, MainBoss }`, `ModifierHook { OnPerfectDeflect, OnPerfectDodge, OnDeathblow, OnBlock, OnStageReward, StatQuery }`
  - Immutable/plain DTO structs & classes: `AttackSpec`, `PhaseSpec`, `RelicSpec`, `SinPowerSpec`, `ActiveRelicInstance`
  - Test runner helpers in `Tests/SevenEmbers.Core.Tests/TestRunner.cs`: `Assert.Equal<T>`, `Assert.True`, `Assert.False`, `Assert.Near`

- [ ] **Step 1: Create Unity project scaffolding (`Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/ProjectSettings.asset`) and `SevenEmbers.Core.asmdef`**

Configure URP 3D (`com.unity.render-pipelines.universal`), Unity Input System (`com.unity.inputsystem`), TextMeshPro/uGUI (`com.unity.ugui`), Landscape-only Android/iOS orientation settings, and `SevenEmbers.Core.asmdef` with `noEngineReferences: true`.

- [ ] **Step 2: Create the zero-dependency C# 9.0 test harness (`Tests/SevenEmbers.Core.Tests/`) and failing `DomainTypesTests.cs`**

Create `SevenEmbers.Core.Tests.csproj` targeting `net8.0` with `<LangVersion>9.0</LangVersion>` and `<Compile Include="../../Assets/_Project/Scripts/Core/**/*.cs" />`. Write `TestRunner.cs` (discovers and runs registered test methods, prints PASS/FAIL per test, returns exit code `0` or `1`) and `DomainTypesTests.cs` asserting:
- `AttackSpec.MatchesDodge(DodgeDirection)` returns `true` only for `(Sweep_Jump, Up)`, `(Heavy_Backstep, Down)`, and `(Thrust_Sidestep, Left | Right)`.
- `ActiveRelicInstance` upgrades cleanly from Tier 1 to max Tier 3 and returns `tierValues[tier - 1]`.

- [ ] **Step 3: Run test harness to verify failure**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests`
Expected: Build FAIL because `DomainTypes.cs` does not exist yet.

- [ ] **Step 4: Implement `Assets/_Project/Scripts/Core/DomainTypes.cs`**

Define all enums, `AttackSpec` (including `MatchesDodge(DodgeDirection dir)` and `IsPerilous`), `PhaseSpec`, `RelicSpec` (with `float[] TierValues` of length 3), `ActiveRelicInstance` (`Upgrade()` clamped to Tier 3, `CurrentValue`), and `SinPowerSpec`.

- [ ] **Step 5: Run test harness to verify tests pass**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests`
Expected: PASS (`0 failed`), exit code `0`.

- [ ] **Step 6: Commit**

```bash
git add Packages ProjectSettings Assets/_Project/Scripts/Core Tests/SevenEmbers.Core.Tests
git commit -m "chore: scaffold Unity URP project, core domain types, and C# test harness"
```

---

### Task 2: Deflect, Posture, 4-Way Swipe Resolution, Modifiers, Sin Art Gauge & Healing Flask

**Files:**
- Create: `Assets/_Project/Scripts/Core/PostureSystem.cs`
- Create: `Assets/_Project/Scripts/Core/CombatModifierPipeline.cs`
- Create: `Assets/_Project/Scripts/Core/DeflectResolver.cs`
- Create: `Assets/_Project/Scripts/Core/SinArtGauge.cs`
- Create: `Assets/_Project/Scripts/Core/HealingFlask.cs`
- Create: `Tests/SevenEmbers.Core.Tests/CombatRulesTests.cs`
- Modify: `Tests/SevenEmbers.Core.Tests/TestRunner.cs`

**Interfaces:**
- Consumes: `DomainTypes.cs` enums and DTOs from Task 1.
- Produces in `SevenEmbers.Core`:
  - `PostureSystem(float maxPosture, float baseDecayPerSecond)`: `CurrentPosture`, `MaxPosture`, `IsBroken`, `AddPosture(float amount, bool allowBreak)`, `TickDecay(float dt, float hpRatio)`, `Reset()`.
  - `CombatModifierPipeline`: `AddPermanentSinPassive(SinId sinId, float value)`, `SetRunRelics(IReadOnlyList<ActiveRelicInstance> relics)`, `GetPostureDamageMultiplier()`, `GetBlockChipReduction()`, `GetPerfectDeflectBonusPosture()`, `GetMaxFlaskBonus()`, `GetFlaskHealMultiplier()`, `GetDeathblowHealAmount()`, `GetPostDodgeAttackMultiplier()`.
  - `DeflectResolver.Resolve(AttackSpec attack, DefenseAction defense, DodgeDirection dodgeDir, CombatModifierPipeline modifiers)` → returns `CombatResolution` (`Outcome`, `PlayerHpDamage`, `PlayerPostureDamage`, `EnemyPostureDamage`, `SinArtGaugeGain`, `OpensCounterWindow`, `AllowPlayerGuardBreak`).
  - `SinArtGauge(bool isUnlocked)`: `IsUnlocked`, `CurrentValue` (`0f..1f`), `IsReady`, `Unlock()`, `TickPassive(float dt)`, `AddGain(float amount)`, `TryConsume()`.
  - `HealingFlask(int baseMaxCharges, float baseHealAmount, float channelDuration)`: `CurrentCharges`, `MaxCharges`, `IsChanneling`, `StartDrink()`, `Tick(float dt, out float healedAmount)`, `Interrupt()`, `RefillAll()`.

- [ ] **Step 1: Write failing tests in `Tests/SevenEmbers.Core.Tests/CombatRulesTests.cs`**

Cover all core rules and **Review Focus #3 & #5**:
- `Test_PerfectDeflect_OnNormal_DealsZeroHpAndHeavyEnemyPosture_GrantsGauge`
- `Test_PerfectDeflect_At99PercentPlayerPosture_NeverTriggersGuardBreak` (**Review Focus #3**)
- `Test_EarlyBlock_At99PercentPlayerPosture_TriggersGuardBreak` (**Review Focus #3**)
- `Test_FlexibleSwipe_OnNormalAttack_EvadesWithZeroEnemyPostureAndZeroGauge`
- `Test_PerilousAttack_MatchingSwipe_EvadesAndGrantsGaugeAndCounterWindow` (**Review Focus #5**)
- `Test_PerilousAttack_MismatchedSwipeOrDeflectTap_DealsFullCleanHit` (**Review Focus #5**)
- `Test_PostureDecay_SlowsDownAsHpRatioDrops` (Sekiro rule: `hpRatio=1.0` decays fastest, `hpRatio=0.25` decays at `<= 0.35x` speed)
- `Test_ModifierPipeline_StacksWrathPassiveAndRelics`
- `Test_SinArtGauge_LockedUntilFirstSinDefeated_ThenFillsSlowlyAndConsumesAtFull`
- `Test_HealingFlask_ChannelsFor0Point7s_HealsOnCompletion_AndInterruptsOnHit`

- [ ] **Step 2: Run test harness to verify failure**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests`
Expected: FAIL (missing combat classes).

- [ ] **Step 3: Implement `PostureSystem.cs`, `CombatModifierPipeline.cs`, `DeflectResolver.cs`, `SinArtGauge.cs`, and `HealingFlask.cs`**

Key spec values to pin:
- `PostureSystem.AddPosture(amount, allowBreak: false)` clamps `CurrentPosture` to `MaxPosture - 1f` so Perfect Deflect never breaks player guard.
- `PostureSystem.TickDecay(dt, hpRatio)` scales decay by `1.0f` (`hpRatio > 0.75`), `0.66f` (`> 0.50`), `0.33f` (`> 0.25`), `0.15f` (`<= 0.25`).
- `DeflectResolver`: `Normal` + `PerfectDeflect` → `0` HP dmg, `attack.PostureDamage * mod.GetPostureDamageMultiplier() + mod.GetPerfectDeflectBonusPosture()` enemy posture, `0.12f` gauge gain, `AllowPlayerGuardBreak = false`. `Normal` + `Block` → `attack.Damage * 0.25f * (1 - chipReduction)` HP dmg, `AllowPlayerGuardBreak = true`. `Normal` + `Dodge` → `FlexibleNormalDodge`, `0` HP, `0` enemy posture, `0` gauge. `Perilous` + matching `DodgeDirection` → `PerfectPerilousDodge`, `0` HP, `0.14f` gauge, `OpensCounterWindow = true`, plus extra posture if `Sweep_Jump`. `Perilous` + wrong direction or `Deflect`/`Block` → `CleanHit`, full `attack.Damage`.
- `SinArtGauge`: `IsReady` requires `IsUnlocked && CurrentValue >= 1f`; passive fill `0.015f/sec` (~66s idle, ~20–30s with active deflects = 1–2 uses per boss).
- `HealingFlask`: base `2` charges, `0.7f` channel duration, `Interrupt()` cancels heal without refunding if past `0.15s` commit point (or refunds before commit point).

- [ ] **Step 4: Run test harness to verify all tests pass**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests`
Expected: PASS (`0 failed`), exit code `0`.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts/Core Tests/SevenEmbers.Core.Tests
git commit -m "feat: implement deflect, 4-way swipe, posture, modifier pipeline, sin art gauge, and healing flask"
```

---

### Task 3: Touch Gesture Classifier (0ms Deflect + Cancelable Swipe + Dual-Hold) & Multi-Enemy Combat Director

**Files:**
- Create: `Assets/_Project/Scripts/Core/TouchGestureClassifier.cs`
- Create: `Assets/_Project/Scripts/Core/CombatDirector.cs`
- Create: `Tests/SevenEmbers.Core.Tests/InputAndDirectorTests.cs`
- Modify: `Tests/SevenEmbers.Core.Tests/TestRunner.cs`

**Interfaces:**
- Consumes: `DodgeDirection` from Task 1.
- Produces in `SevenEmbers.Core`:
  - `InputCommandKind { None, DeflectStart, BlockHold, BlockRelease, AttackTap, SwipeDodge, CancelIntoSwipeDodge, SinArtActivate, FlaskUse }`
  - `InputCommand` struct (`Kind`, `DodgeDirection`)
  - `TouchGestureClassifier(float swipeThresholdRatio = 0.06f, float swipeCancelWindowSec = 0.10f, float dualHoldWindowSec = 0.12f, float dualHoldDurationSec = 0.25f)`:
    - `OnPointerDown(int pointerId, float normX, float normY, float time, bool sinArtReady, bool inFlaskSafeZone)` → `InputCommand`
    - `OnPointerMove(int pointerId, float normX, float normY, float time)` → `InputCommand`
    - `OnPointerUp(int pointerId, float time)` → `InputCommand`
    - `Tick(float time, bool sinArtReady)` → `InputCommand`
  - `CombatDirector(float minImpactStaggerSec = 0.45f, int maxConcurrentAttackers = 2)`:
    - `RegisterEnemy(int enemyId, bool isPrimary)`, `UnregisterEnemy(int enemyId)`
    - `TryClaimAttackToken(int enemyId, float now, float windupDuration, out float scheduledStartDelay)` → `bool`
    - `ReleaseAttackToken(int enemyId)`
    - `GetAutoTargetEnemyId(float now)` → `int` (returns enemy with soonest imminent impact, falling back to primary duelist)

- [ ] **Step 1: Write failing tests in `Tests/SevenEmbers.Core.Tests/InputAndDirectorTests.cs`**

Cover all touch rules and **Review Focus #1 & #2**:
- `Test_LeftHalfTouchDown_FiresDeflectImmediately_AndHoldMaintainsBlockUntilUp`
- `Test_RightHalfTouchDown_FiresAttackImmediately`
- `Test_SwipePastThresholdWithin100ms_CancelsStartupIntoDirectionalDodge_AllFourDirections`
- `Test_DualHold_WhenSinArtReady_TriggersSinArtAfter250ms`
- `Test_DualHold_WhenSinArtLockedOrNotReady_DoesNotTriggerSinArt_AndPreservesNormalAction` (**Review Focus #1**)
- `Test_FlaskZoneTap_TriggersFlaskUse_NotDeflectOrAttack`
- `Test_CombatDirector_StaggersSecondaryEnemyImpactByAtLeast0Point45s` (**Review Focus #2**)
- `Test_CombatDirector_DeniesThirdSimultaneousAttacker_AndAutoTargetsImminentThreat`

- [ ] **Step 2: Run test harness to verify failure**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests`
Expected: FAIL (missing `TouchGestureClassifier` and `CombatDirector`).

- [ ] **Step 3: Implement `TouchGestureClassifier.cs` and `CombatDirector.cs`**

Ensure `TouchGestureClassifier` tracks active pointers (`pointerId -> startX, startY, startTime, isLeftHalf, swiped`), supports swipes starting on either screen half, emits `CancelIntoSwipeDodge` if drag distance exceeds `swipeThresholdRatio` within `swipeCancelWindowSec` (or `SwipeDodge` after), and checks dual-hold across 1 left + 1 right pointer only when `sinArtReady == true`. Ensure `CombatDirector` tracks active attack impact timestamps and enforces `>= 0.45f` separation by computing `scheduledStartDelay` (or returning `false` when `maxConcurrentAttackers` is already full).

- [ ] **Step 4: Run test harness to verify all tests pass**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests`
Expected: PASS (`0 failed`), exit code `0`.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts/Core Tests/SevenEmbers.Core.Tests
git commit -m "feat: add 0ms touch gesture classifier and multi-enemy attack-token combat director"
```

---

### Task 4: Sekiro Phase-Orb Boss Engine, 20-Stage Wrath Map Generator & Permanent Save System

**Files:**
- Create: `Assets/_Project/Scripts/Core/BossPhaseState.cs`
- Create: `Assets/_Project/Scripts/Core/ExpeditionMapGenerator.cs`
- Create: `Assets/_Project/Scripts/Core/RunState.cs`
- Create: `Assets/_Project/Scripts/Core/SaveSystem.cs`
- Create: `Tests/SevenEmbers.Core.Tests/ProgressionAndMapTests.cs`
- Modify: `Tests/SevenEmbers.Core.Tests/TestRunner.cs`

**Interfaces:**
- Consumes: `SinId`, `StageNodeType`, `PhaseSpec`, `ActiveRelicInstance`, `PostureSystem` from Tasks 1–2.
- Produces in `SevenEmbers.Core`:
  - `BossPhaseState(IReadOnlyList<PhaseSpec> phases)`: `CurrentPhaseIndex`, `RemainingPhaseOrbs`, `CurrentHp`, `MaxHp`, `Posture`, `IsStaggered`, `IsDefeated`, `ApplyDamage(float hpDmg, float postureDmg)`, `ExecuteDeathblow()` (immediately finishes current phase regardless of remaining HP and advances to next phase with fresh HP/Posture), `Tick(float dt)`.
  - `StageNode`: `StageNumber` (`1..20`), `LaneIndex` (`0` or `1`), `NodeType`, `EnemyArchetypeIds[]`, `NextNodeIndices[]`.
  - `ExpeditionMap`: `SinId`, `Stages` (20 stages, branching choices between Combat / RestSanctuary / EliteTrial; Stage 10 strictly single `MiniBoss` node; Stage 20 strictly single `MainBoss` node).
  - `ExpeditionMapGenerator.GenerateWrathChapterMap(int seed)` → `ExpeditionMap`.
  - `PersistentSaveData`: `UnlockedSinPassives` (`List<SinId>`), `UnlockedSinArts` (`List<SinId>`), `EquippedSinArt` (`SinId?`), `DefeatedSins` (`List<SinId>`).
  - `RunState`: `ActiveSin`, `CurrentStageNumber`, `PlayerHp`, `PlayerMaxHp`, `FlaskCharges`, `RunRelics`, `OnPlayerDeath()` (resets to Stage 1 & clears `RunRelics` without touching `PersistentSaveData`).
  - `SaveSystem.Serialize(PersistentSaveData)` / `SaveSystem.Deserialize(string json)` (pure C# JSON with zero external dependency or `System.Text.Json`/manual Unity `JsonUtility`-compatible flat JSON).

- [ ] **Step 1: Write failing tests in `Tests/SevenEmbers.Core.Tests/ProgressionAndMapTests.cs`**

Cover all progression/map rules and **Review Focus #4**:
- `Test_BossPhaseState_DeathblowEndsPhase1ImmediatelyRegardlessOfRemainingHp` (e.g., Phase 1 still has 80% HP, posture hits 100%, `ExecuteDeathblow()` transitions to Phase 2 with `RemainingPhaseOrbs == 1` and fresh Phase 2 HP/Posture)
- `Test_BossPhaseState_SecondDeathblowDefeats2PhaseBoss`
- `Test_WrathMap_HasExactly20Stages_Stage10MiniBoss_Stage20MainBoss_AndBranchingChoices`
- `Test_WrathMap_UsesAllFourWrathEnemyArchetypesAcrossStages1To19`
- `Test_DeathInLaterChapter_ResetsStageAndRunRelics_WhilePreservingPermanentWrathPowersAcrossSaveLoad` (**Review Focus #4**)

- [ ] **Step 2: Run test harness to verify failure**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests`
Expected: FAIL (missing progression/map classes).

- [ ] **Step 3: Implement `BossPhaseState.cs`, `ExpeditionMapGenerator.cs`, `RunState.cs`, and `SaveSystem.cs`**

Ensure `ExpeditionMapGenerator.GenerateWrathChapterMap(int seed)` uses deterministic `System.Random(seed)` to generate Stages 1–20:
- Stage 1: single Combat entry (`wrath_swordsman`).
- Stages 2–9: alternating single and 2-way branching choices mixing `Combat`, `RestSanctuary` (Stages 5, 9), and `EliteTrial` (Stage 7), progressively introducing `wrath_swordsman`, `wrath_spearman`, `wrath_reaper`, and `wrath_axeman`.
- Stage 10: single `MiniBoss` (`wrath_iron_jailer`).
- Stages 11–19: multi-enemy paired encounters (2–3 enemies coordinated by `CombatDirector`), Rest/Upgrade stops (Stages 14, 18), and Elite Trials (Stage 16).
- Stage 20: single `MainBoss` (`wrath_chained_oni`).
Ensure `SaveSystem` writes clean Unity `JsonUtility`-compatible JSON so both `dotnet` tests and Unity Android `Application.persistentDataPath` share the exact same format.

- [ ] **Step 4: Run test harness to verify all tests pass**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests`
Expected: PASS (`0 failed`), exit code `0`.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts/Core Tests/SevenEmbers.Core.Tests
git commit -m "feat: add Sekiro phase-orb boss engine, 20-stage Wrath map generator, and permanent save system"
```

---

### Task 5: Unity ScriptableObject Data Layer, Hybrid Animation Timing & Combat MonoBehaviours

**Files:**
- Create: `Assets/_Project/Scripts/Unity/SevenEmbers.Unity.asmdef`
- Create: `Assets/_Project/Scripts/Data/AttackMoveData.cs`
- Create: `Assets/_Project/Scripts/Data/BossPhaseData.cs`
- Create: `Assets/_Project/Scripts/Data/EnemyProfile.cs`
- Create: `Assets/_Project/Scripts/Data/RelicData.cs`
- Create: `Assets/_Project/Scripts/Data/SinPowerData.cs`
- Create: `Assets/_Project/Scripts/Data/SinChapterData.cs`
- Create: `Assets/_Project/Scripts/Combat/AnimationEventBridge.cs`
- Create: `Assets/_Project/Scripts/Combat/FighterController.cs`
- Create: `Assets/_Project/Scripts/AI/EnemyBrain.cs`
- Create: `Assets/_Project/Scripts/AI/BossPhaseController.cs`
- Create: `Assets/_Project/Scripts/AI/TelegraphVisualController.cs`
- Create: `Tests/SevenEmbers.UnityCompileCheck/SevenEmbers.UnityCompileCheck.csproj`
- Create: `Tests/SevenEmbers.UnityCompileCheck/UnityStubs.cs`

**Interfaces:**
- Consumes: All `SevenEmbers.Core` types from Tasks 1–4.
- Produces in namespace `SevenEmbers.Unity`:
  - `ScriptableObject` assets with `[CreateAssetMenu(menuName = "Seven Embers/...")]` and conversion methods (`ToSpec()`): `AttackMoveData`, `BossPhaseData`, `EnemyProfile`, `RelicData`, `SinPowerData`, `SinChapterData`.
  - `AnimationEventBridge`: receives Unity Animation Events (`OnTelegraphStart()`, `OnDeflectWindowOpen()`, `OnAttackImpact()`) AND runs a normalized-time fallback driver (`TickNormalizedFallback(float normTime, AttackMoveData move)`) so swapping Mixamo FBX clips never breaks combat timing.
  - `FighterController`: manages player/enemy slot interpolation, HP, `PostureSystem`, `HealingFlask`, `SinArtGauge`, Animator triggers, hitstop hooks, and visual lunge/jump/backstep/sidestep motion.
  - `EnemyBrain` & `BossPhaseController`: integrate `CombatDirector` attack tokens, multi-phase transitions (`BossPhaseState`), unique combo chains per enemy/boss, and `TelegraphVisualController` (3D ground sweep line for `Sweep_Jump`, forward crimson thrust beam for `Thrust_Sidestep`, overhead shock ring for `Heavy_Backstep` — strictly zero timing ring on `Normal` attacks).

- [ ] **Step 1: Create `Tests/SevenEmbers.UnityCompileCheck/` with minimal `UnityEngine` / `UnityEditor` / `UnityEngine.UI` / `UnityEngine.InputSystem` C# stubs**

Configure `SevenEmbers.UnityCompileCheck.csproj` (`net8.0`, `<LangVersion>9.0</LangVersion>`) referencing `Assets/_Project/Scripts/**/*.cs` and `Assets/_Project/Editor/**/*.cs` so every Unity script is strictly type-checked by Roslyn in this VM.

- [ ] **Step 2: Create `SevenEmbers.Unity.asmdef` and all 6 `ScriptableObject` data card classes in `Assets/_Project/Scripts/Data/`**

Include Turkish `[Tooltip(...)]` Inspector attributes on every tunable field so the user can tweak timings, damage, movesets, and swap 3D prefabs effortlessly without writing code.

- [ ] **Step 3: Implement `AnimationEventBridge.cs`, `FighterController.cs`, `EnemyBrain.cs`, `BossPhaseController.cs`, and `TelegraphVisualController.cs`**

Connect `FighterController` and `EnemyBrain` directly to `DeflectResolver`, `PostureSystem`, `CombatModifierPipeline`, `CombatDirector`, and `BossPhaseState`. Ensure `TelegraphVisualController` activates distinct 3D cue objects only for Perilous categories (`Sweep_Jump`, `Thrust_Sidestep`, `Heavy_Backstep`) and never shows a timing ring for `Normal`.

- [ ] **Step 4: Run both Core tests and Unity compile check**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests && dotnet build Tests/SevenEmbers.UnityCompileCheck`
Expected: All Core tests PASS and `SevenEmbers.UnityCompileCheck` builds with `0 Error(s)`.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts Tests/SevenEmbers.UnityCompileCheck
git commit -m "feat: add Unity ScriptableObjects, hybrid animation bridge, fighter, and multi-phase boss controllers"
```

---

### Task 6: Unity Input Router, Locked 3/4 Camera, Procedural Audio, Scene Flow & Combat/Map/Sanctuary UI

**Files:**
- Create: `Assets/_Project/Scripts/Core/UnitySaveManager.cs`
- Create: `Assets/_Project/Scripts/Core/HitstopController.cs`
- Create: `Assets/_Project/Scripts/Core/ProceduralSfxGenerator.cs`
- Create: `Assets/_Project/Scripts/Core/GameSessionManager.cs`
- Create: `Assets/_Project/Scripts/Input/CombatInputRouter.cs`
- Create: `Assets/_Project/Scripts/Combat/CameraRigController.cs`
- Create: `Assets/_Project/Scripts/Combat/ArenaSceneController.cs`
- Create: `Assets/_Project/Scripts/UI/CombatHUD.cs`
- Create: `Assets/_Project/Scripts/UI/MapUI.cs`
- Create: `Assets/_Project/Scripts/UI/RelicPickerUI.cs`
- Create: `Assets/_Project/Scripts/UI/SanctuaryUI.cs`

**Interfaces:**
- Consumes: `TouchGestureClassifier`, `CombatDirector`, `ExpeditionMapGenerator`, `RunState`, `SaveSystem`, `FighterController`, `BossPhaseController`, `SinChapterData`.
- Produces in `SevenEmbers.Unity`:
  - `GameSessionManager` (`DontDestroyOnLoad` singleton): holds `PersistentSaveData`, active `RunState`, active `ExpeditionMap`, `SinChapterData`, and scene transitions (`Bootstrap → Hub_Sanctuary → Map_Expedition → Arena_Combat`).
  - `CombatInputRouter`: translates both multi-touch screen events (via `TouchGestureClassifier` with safe-zone Flask exclusion) and PC Keyboard/Mouse (`Space`/`J`/RMB Deflect, `K`/`F`/LMB Attack, `WASD`/Arrows 4-Way Dodge, `E` or LMB+RMB Sin Art, `R`/`Q` Flask) into `FighterController` actions.
  - `CameraRigController`: locked 3/4 Landscape arena framing with dynamic hitstop zoom punch, spring-damped trauma shake, and aspect-safe framing.
  - `ProceduralSfxGenerator`: generates runtime `AudioClip` buffers for crisp Sekiro metallic deflect clang, dull block thud, swipe whoosh, perilous warning screech, deathblow chime, flask sip, and Phase 2 roar (zero external audio files needed to play immediately!).
  - `ArenaSceneController`, `CombatHUD` (Boss HP, Posture, Phase Orbs, Player HP/Posture, subtle corner icon hints for Left/Right halves, Flask button in safe corner, Sin Art ring hidden/locked until unlocked), `MapUI` (interactive 20-stage branching map with Rest/Upgrade modal), `RelicPickerUI` (3-choice post-combat modal), and `SanctuaryUI` (Wrath Gate + permanent Sin Passives & Active Sin Art selector).

- [ ] **Step 1: Implement `UnitySaveManager.cs`, `HitstopController.cs`, `ProceduralSfxGenerator.cs`, and `GameSessionManager.cs`**

Persist `PersistentSaveData` to `Path.Combine(Application.persistentDataPath, "seven_embers_save.json")` via `SaveSystem`.

- [ ] **Step 2: Implement `CombatInputRouter.cs`, `CameraRigController.cs`, and `ArenaSceneController.cs`**

Wire multi-touch `EnhancedTouch` / `Input.touches` + PC keyboard/mouse to `TouchGestureClassifier`, spawn Stage 1–20 enemies/Mini-Boss/2-Phase Boss from `ExpeditionMap` & `SinChapterData`, handle player death (resetting current Wrath expedition to Stage 1 while preserving permanent Sin Powers), and handle Stage 20 Boss defeat (permanently unlocking `SinId.Wrath` passive + active Sin Art and saving).

- [ ] **Step 3: Implement `CombatHUD.cs`, `MapUI.cs`, `RelicPickerUI.cs`, and `SanctuaryUI.cs`**

Ensure `CombatHUD` respects Landscape safe area, places the *Ocak Matarası* button outside the Left/Right deflect/attack zones, displays Boss Phase Orbs (`Faz Küreleri`), hides/locks the Sin Art ring before Wrath is slain, and shows each boss's single dramatic lore quote at arena entry.

- [ ] **Step 4: Run Core tests and Unity compile check**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests && dotnet build Tests/SevenEmbers.UnityCompileCheck`
Expected: All Core tests PASS and `SevenEmbers.UnityCompileCheck` builds with `0 Error(s)`.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts Tests/SevenEmbers.UnityCompileCheck
git commit -m "feat: implement Unity input router, locked 3/4 camera, procedural audio, and gameplay UI"
```

---

### Task 7: One-Click Unity Editor Builder for Chapter 1 (Wrath) Map, Lore-Matched 3D Characters, APK Pipeline & Guide

**Files:**
- Create: `Assets/_Project/Editor/SevenEmbers.Editor.asmdef`
- Create: `Assets/_Project/Editor/WrathAssetFactory.cs`
- Create: `Assets/_Project/Editor/StylizedCharacterPrefabFactory.cs`
- Create: `Assets/_Project/Editor/SevenEmbersProjectBuilder.cs`
- Create: `.github/workflows/build-android-apk.yml`
- Create: `README.md`

**Interfaces:**
- Consumes: All `ScriptableObject` classes and Unity MonoBehaviours from Tasks 5–6.
- Produces Unity Editor Menu items under `Seven Embers/`:
  - `Seven Embers/1. Build Wrath Vertical Slice (Assets, Characters & Scenes)` — Creates all Wrath `ScriptableObject` assets in `Assets/_Project/Data/`:
    - **4 Unique Wrath Normal Enemies** (each with distinct 3–4 move sets & combo chains):
      1. *Kızıl Kılıççı* (`wrath_swordsman`): disciplined deflect combos + quick slash.
      2. *Kor Mızrakçı* (`wrath_spearman`): long-range `Thrust_Sidestep` (`←/→`) + jab combos.
      3. *Kül Orakçısı* (`wrath_reaper`): low `Sweep_Jump` (`↑`) + spinning cleave.
      4. *Kül Baltacı* (`wrath_axeman`): delayed `Heavy_Backstep` (`↓`) + heavy chop.
    - **Stage 10 Mini-Boss** — *Demir Gardiyan (Iron Jailer)* (`wrath_iron_jailer`): chained flail/greatsword with mixed Deflect + `Sweep_Jump` + `Heavy_Backstep` combos.
    - **Stage 20 Main Boss** — *Öfke: Zincir Kıran Kızıl Oni* (`wrath_chained_oni`): 2 Phase Orbs; Phase 1 disciplined heavy odachi combos + fire sweep (`↑`); Phase 2 shattered flaming armor visual swap + relentless fury chains + ground-splitting `Heavy_Backstep` (`↓`) + crimson `Thrust_Sidestep` (`←/→`).
    - **8 Upgradeable Run Relics** (`RelicData` assets) + **Wrath Permanent Sin Power** (`Öfke Mührü` Passive + `Kızıl Patlama` Active Sin Art) + **Chapter 1 `SinChapterData`** (20-stage Wrath map).
    - **Stylized Low-Poly 3D Lore-Matched Character Prefabs** (`StylizedCharacterPrefabFactory`): builds distinct, high-contrast stylized 3D characters (Ember Warrior with conical iron-hat & crimson mantle; all 4 Wrath enemies with distinct weapons & silhouettes; Iron Jailer Mini-Boss; towering horned Chained Wrath Boss with broken chains & flaming Phase 2 aura) using clean URP materials and a `ModelRoot` child designed for 1-click Mixamo/Blender Humanoid swap.
    - **All 4 Scenes** (`Bootstrap`, `Hub_Sanctuary`, `Map_Expedition`, `Arena_Combat`) wired and registered in `EditorBuildSettings`.
  - `Seven Embers/2. Configure Android Landscape Settings` — Sets Landscape-only orientation, 60 FPS target, IL2CPP + ARM64, package name `com.perscott.sevenembers`.
  - `Seven Embers/3. Build Android APK` — Builds `Builds/Android/SevenEmbers_Wrath.apk` directly via `BuildPipeline.BuildPlayer`.

- [ ] **Step 1: Implement `WrathAssetFactory.cs` and `StylizedCharacterPrefabFactory.cs` in `Assets/_Project/Editor/`**

Generate all Wrath moves (22+ distinct `AttackMoveData` assets covering Normal, `Sweep_Jump`, `Thrust_Sidestep`, `Heavy_Backstep` with tuned windups & normalized event points), all 6 enemy/boss `EnemyProfile` assets (4 archetypes + Mini-Boss + 2-Phase Wrath Boss), 8 `RelicData` assets, Wrath `SinPowerData`, `SinChapterData`, and stylized 3D URP character prefabs with dark-fantasy lighting & distinct weapons.

- [ ] **Step 2: Implement `SevenEmbersProjectBuilder.cs` (4-Scene Generator + Android APK Builder) and `.github/workflows/build-android-apk.yml`**

Generate `Bootstrap.unity`, `Hub_Sanctuary.unity`, `Map_Expedition.unity`, and `Arena_Combat.unity` (with dark stone ritual arena, glowing pillars, URP directional + point lights, locked 3/4 camera, Canvas HUDs, and wired references), plus the optional GameCI GitHub Actions Android APK workflow.

- [ ] **Step 3: Write Turkish quick-start `README.md`**

Include clear, zero-code step-by-step instructions for: (1) Opening `Perscott/AGY` in Unity Hub, (2) Clicking `Seven Embers → 1. Build Wrath Vertical Slice`, (3) Pressing Play to test in Unity Editor, (4) Clicking `Seven Embers → 3. Build Android APK` to play on Android phone, (5) How to swap any placeholder 3D character with a Mixamo/Blender Humanoid model, and (6) Optional GitHub Actions automatic APK setup.

- [ ] **Step 4: Run full verification suite (Core TDD tests + Unity & Editor Compile Check)**

Run: `dotnet run --project Tests/SevenEmbers.Core.Tests && dotnet build Tests/SevenEmbers.UnityCompileCheck`
Expected: All Core unit tests PASS (`0 failed`) and ALL Unity runtime + Editor C# scripts compile cleanly with `0 Error(s)`.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Editor .github README.md Tests/SevenEmbers.UnityCompileCheck
git commit -m "feat: add one-click Unity Editor builder for Wrath map, 3D characters, scenes, and Android APK"
```
