using System;
using System.Collections.Generic;
using SevenEmbers.Core;

namespace SevenEmbers.Core.Tests
{
    public static class AllCoreTests
    {
        public static List<(string, Action)> GetTests() => new List<(string, Action)>
        {
            ("DomainTypes: Perilous attack dodge matching & Relic tier clamp", Test_DomainTypes),
            ("Combat: Perfect Deflect on Normal deals 0 HP, heavy enemy posture, and grants gauge", Test_PerfectDeflect_Normal),
            ("ReviewFocus #3: Perfect Deflect at 99% player posture NEVER triggers Guard Break; early Block DOES", Test_PerfectDeflect_GuardBreakImmunity),
            ("Combat: Flexible Swipe on Normal attack evades with 0 enemy posture and 0 Sin Art gauge", Test_FlexibleNormalSwipe),
            ("ReviewFocus #5: Perilous matching swipe evades + grants gauge; mismatched swipe or Deflect takes full hit", Test_PerilousDodgeMatching),
            ("Combat: Sekiro posture decay slows progressively as HP ratio drops", Test_PostureDecay_HpScaled),
            ("Combat: ModifierPipeline stacks permanent Wrath passive with run Relics", Test_ModifierPipeline_Stacking),
            ("Combat: SinArtGauge stays locked until Wrath defeated, then fills slowly and consumes at 100%", Test_SinArtGauge_Lifecycle),
            ("Combat: HealingFlask channels 0.7s, heals on completion, and interrupts cleanly on hit", Test_HealingFlask),
            ("Input: 0ms Touch-Down Deflect, hold-left Block, cancelable 4-way Swipe, and Flask safe zone", Test_TouchGesture_Core),
            ("ReviewFocus #1: Dual-Hold triggers Sin Art at 250ms when ready, NEVER when locked/undercharged", Test_TouchGesture_DualHoldGating),
            ("ReviewFocus #2: CombatDirector staggers secondary attacker >= 0.45s and caps concurrent attackers", Test_CombatDirector_StaggerAndTarget),
            ("Boss: Sekiro Phase Orbs — Deathblow ends Phase 1 immediately regardless of HP; 2nd defeats boss", Test_BossPhaseState_PhaseOrbs),
            ("Map: Wrath Chapter has 20 stages, Stage 10 Mini-Boss, Stage 20 Boss, branches & all 4 archetypes", Test_WrathMap_Structure),
            ("ReviewFocus #4: Death in later chapter resets stage & run Relics while preserving permanent Wrath powers across Save/Load", Test_PermanentSinPower_SurvivesDeathAndSaveLoad)
        };

        private static void Test_DomainTypes()
        {
            var sweep = new AttackSpec("sw", "Sweep", AttackCategory.Sweep_Jump, 25f, 25f);
            var heavy = new AttackSpec("hv", "Heavy", AttackCategory.Heavy_Backstep, 30f, 30f);
            var thrust = new AttackSpec("th", "Thrust", AttackCategory.Thrust_Sidestep, 24f, 24f);

            Assert.True(sweep.MatchesDodge(DodgeDirection.Up));
            Assert.False(sweep.MatchesDodge(DodgeDirection.Down));
            Assert.True(heavy.MatchesDodge(DodgeDirection.Down));
            Assert.False(heavy.MatchesDodge(DodgeDirection.Left));
            Assert.True(thrust.MatchesDodge(DodgeDirection.Left));
            Assert.True(thrust.MatchesDodge(DodgeDirection.Right));
            Assert.False(thrust.MatchesDodge(DodgeDirection.Up));

            var relic = new RelicSpec("r1", "Çelik", "Desc", RelicModifierType.DeflectPostureBonus, new[] { 0.15f, 0.25f, 0.35f });
            var inst = new ActiveRelicInstance(relic);
            Assert.Near(0.15f, inst.CurrentValue);
            Assert.True(inst.Upgrade());
            Assert.Near(0.25f, inst.CurrentValue);
            Assert.True(inst.Upgrade());
            Assert.Near(0.35f, inst.CurrentValue);
            Assert.False(inst.Upgrade());
            Assert.Equal(3, inst.Tier);
        }

        private static void Test_PerfectDeflect_Normal()
        {
            var atk = new AttackSpec("n1", "Cut", AttackCategory.Normal, 20f, 24f);
            var res = DeflectResolver.Resolve(atk, DefenseAction.PerfectDeflect, DodgeDirection.None, null);
            Assert.Equal(CombatOutcome.PerfectDeflect, res.Outcome);
            Assert.Near(0f, res.PlayerHpDamage);
            Assert.Near(24f, res.EnemyPostureDamage);
            Assert.True(res.SinArtGaugeGain > 0f);
            Assert.False(res.AllowPlayerGuardBreak);
        }

        private static void Test_PerfectDeflect_GuardBreakImmunity()
        {
            var posture = new PostureSystem(100f);
            posture.AddPosture(99f, allowBreak: false);
            Assert.Near(99f, posture.CurrentPosture);
            Assert.False(posture.IsBroken);

            var atk = new AttackSpec("n1", "Cut", AttackCategory.Normal, 20f, 30f);
            var perfectRes = DeflectResolver.Resolve(atk, DefenseAction.PerfectDeflect, DodgeDirection.None, null);
            bool brokeOnPerfect = posture.AddPosture(perfectRes.PlayerPostureDamage, perfectRes.AllowPlayerGuardBreak);
            Assert.False(brokeOnPerfect, "Perfect Deflect must never guard-break player");
            Assert.False(posture.IsBroken);
            Assert.Near(99f, posture.CurrentPosture);

            var blockRes = DeflectResolver.Resolve(atk, DefenseAction.Block, DodgeDirection.None, null);
            bool brokeOnBlock = posture.AddPosture(blockRes.PlayerPostureDamage, blockRes.AllowPlayerGuardBreak);
            Assert.True(brokeOnBlock, "Early Block at 99% posture must trigger guard break");
            Assert.True(posture.IsBroken);
        }

        private static void Test_FlexibleNormalSwipe()
        {
            var atk = new AttackSpec("n1", "Cut", AttackCategory.Normal, 20f, 24f);
            var res = DeflectResolver.Resolve(atk, DefenseAction.Dodge, DodgeDirection.Left, null);
            Assert.Equal(CombatOutcome.FlexibleNormalDodge, res.Outcome);
            Assert.Near(0f, res.PlayerHpDamage);
            Assert.Near(0f, res.EnemyPostureDamage);
            Assert.Near(0f, res.SinArtGaugeGain);
        }

        private static void Test_PerilousDodgeMatching()
        {
            var sweep = new AttackSpec("sw", "Sweep", AttackCategory.Sweep_Jump, 30f, 30f);
            var thrust = new AttackSpec("th", "Thrust", AttackCategory.Thrust_Sidestep, 28f, 28f);

            // Matching swipe succeeds
            var ok = DeflectResolver.Resolve(sweep, DefenseAction.Dodge, DodgeDirection.Up, null);
            Assert.Equal(CombatOutcome.PerfectPerilousDodge, ok.Outcome);
            Assert.Near(0f, ok.PlayerHpDamage);
            Assert.True(ok.SinArtGaugeGain > 0f);
            Assert.True(ok.OpensCounterWindow);

            // Mismatched swipe fails
            var wrongSwipe = DeflectResolver.Resolve(sweep, DefenseAction.Dodge, DodgeDirection.Down, null);
            Assert.Equal(CombatOutcome.CleanHit, wrongSwipe.Outcome);
            Assert.Near(30f, wrongSwipe.PlayerHpDamage);

            // Deflect tap on Thrust fails
            var wrongDeflect = DeflectResolver.Resolve(thrust, DefenseAction.PerfectDeflect, DodgeDirection.None, null);
            Assert.Equal(CombatOutcome.CleanHit, wrongDeflect.Outcome);
            Assert.Near(28f, wrongDeflect.PlayerHpDamage);
        }

        private static void Test_PostureDecay_HpScaled()
        {
            var fullHp = new PostureSystem(100f, 10f);
            var lowHp = new PostureSystem(100f, 10f);
            fullHp.AddPosture(50f, true);
            lowHp.AddPosture(50f, true);

            fullHp.TickDecay(1f, 1.0f);
            lowHp.TickDecay(1f, 0.20f);

            Assert.Near(40f, fullHp.CurrentPosture);
            Assert.Near(48.5f, lowHp.CurrentPosture);
            Assert.True(lowHp.CurrentPosture > fullHp.CurrentPosture);
        }

        private static void Test_ModifierPipeline_Stacking()
        {
            var mods = new CombatModifierPipeline();
            mods.AddPermanentSinPassive(SinId.Wrath, 8f);
            var relic = new ActiveRelicInstance(new RelicSpec("r1", "Çelik", "", RelicModifierType.DeflectPostureBonus, new[] { 0.25f, 0.35f, 0.5f }), 1);
            mods.SetRunRelics(new[] { relic });

            var atk = new AttackSpec("n1", "Cut", AttackCategory.Normal, 20f, 20f);
            var res = DeflectResolver.Resolve(atk, DefenseAction.PerfectDeflect, DodgeDirection.None, mods);
            // 20 * 1.25 + 8 = 33
            Assert.Near(33f, res.EnemyPostureDamage);
        }

        private static void Test_SinArtGauge_Lifecycle()
        {
            var g = new SinArtGauge(isUnlocked: false);
            g.TickPassive(10f);
            g.AddGain(0.5f);
            Assert.Near(0f, g.CurrentValue);
            Assert.False(g.IsReady);
            Assert.False(g.TryConsume());

            g.Unlock();
            g.AddGain(0.5f);
            Assert.Near(0.5f, g.CurrentValue);
            Assert.False(g.TryConsume());
            g.AddGain(0.6f);
            Assert.True(g.IsReady);
            Assert.True(g.TryConsume());
            Assert.Near(0f, g.CurrentValue);
        }

        private static void Test_HealingFlask()
        {
            var flask = new HealingFlask(2, 35f, 0.70f);
            Assert.True(flask.StartDrink());
            Assert.False(flask.Tick(0.40f, 1f, out float h1));
            Assert.Near(0f, h1);
            Assert.True(flask.Tick(0.35f, 1f, out float h2));
            Assert.Near(35f, h2);
            Assert.Equal(1, flask.CurrentCharges);

            Assert.True(flask.StartDrink());
            flask.Tick(0.25f, 1f, out _); // past 0.15s commit
            flask.Interrupt();
            Assert.False(flask.IsChanneling);
            Assert.Equal(0, flask.CurrentCharges);

            flask.RefillAll();
            Assert.Equal(2, flask.CurrentCharges);
        }

        private static void Test_TouchGesture_Core()
        {
            var c = new TouchGestureClassifier();
            var d = c.OnPointerDown(1, 0.2f, 0.5f, 0.0f, sinArtReady: false, inFlaskSafeZone: false);
            Assert.Equal(InputCommandKind.DeflectStart, d.Kind);
            Assert.True(c.IsHoldingLeftBlock);

            // Swipe up within 100ms cancels startup into Up dodge
            var sw = c.OnPointerMove(1, 0.2f, 0.62f, 0.05f);
            Assert.Equal(InputCommandKind.CancelIntoSwipeDodge, sw.Kind);
            Assert.Equal(DodgeDirection.Up, sw.DodgeDirection);

            c.OnPointerUp(1, 0.12f);

            // Right half tap -> AttackTap
            var atk = c.OnPointerDown(2, 0.8f, 0.5f, 1.0f, sinArtReady: false, inFlaskSafeZone: false);
            Assert.Equal(InputCommandKind.AttackTap, atk.Kind);
            c.OnPointerUp(2, 1.05f);

            // Flask safe zone -> FlaskUse
            var fl = c.OnPointerDown(3, 0.5f, 0.08f, 2.0f, sinArtReady: false, inFlaskSafeZone: true);
            Assert.Equal(InputCommandKind.FlaskUse, fl.Kind);
        }

        private static void Test_TouchGesture_DualHoldGating()
        {
            var c = new TouchGestureClassifier();
            // When sinArtReady == false (locked or <100%): Dual-Hold must NEVER activate Sin Art
            c.OnPointerDown(1, 0.2f, 0.5f, 0.0f, sinArtReady: false, inFlaskSafeZone: false);
            c.OnPointerDown(2, 0.8f, 0.5f, 0.05f, sinArtReady: false, inFlaskSafeZone: false);
            Assert.Equal(InputCommandKind.None, c.Tick(0.40f, sinArtReady: false).Kind);
            Assert.True(c.IsHoldingLeftBlock, "Left block must still be preserved when SinArt is locked");
            c.Reset();

            // When sinArtReady == true: Dual-Hold fires after 0.25s
            c.OnPointerDown(1, 0.2f, 0.5f, 1.0f, sinArtReady: true, inFlaskSafeZone: false);
            c.OnPointerDown(2, 0.8f, 0.5f, 1.05f, sinArtReady: true, inFlaskSafeZone: false);
            Assert.Equal(InputCommandKind.None, c.Tick(1.20f, sinArtReady: true).Kind);
            Assert.Equal(InputCommandKind.SinArtActivate, c.Tick(1.32f, sinArtReady: true).Kind);
        }

        private static void Test_CombatDirector_StaggerAndTarget()
        {
            var dir = new CombatDirector(minImpactStaggerSec: 0.45f, maxConcurrentAttackers: 2);
            dir.RegisterEnemy(1, isPrimary: true);
            dir.RegisterEnemy(2, isPrimary: false);
            dir.RegisterEnemy(3, isPrimary: false);

            Assert.True(dir.TryClaimAttackToken(1, 10.0f, 0.60f, out float d1));
            Assert.Near(0f, d1);

            // Enemy 2 tries to land at same time -> must be staggered by >= 0.45s
            Assert.True(dir.TryClaimAttackToken(2, 10.0f, 0.60f, out float d2));
            Assert.True(d2 >= 0.449f, $"Expected stagger >= 0.45s, got {d2}");

            // Enemy 3 denied because maxConcurrentAttackers == 2
            Assert.False(dir.TryClaimAttackToken(3, 10.0f, 0.60f, out _));

            // Auto-target picks Enemy 1 (soonest imminent impact)
            Assert.Equal(1, dir.GetAutoTargetEnemyId(10.1f));
        }

        private static void Test_BossPhaseState_PhaseOrbs()
        {
            var p1 = new PhaseSpec("Faz 1", 300f, 100f, 5f, Array.Empty<AttackSpec>());
            var p2 = new PhaseSpec("Faz 2", 400f, 130f, 6f, Array.Empty<AttackSpec>());
            var boss = new BossPhaseState(new[] { p1, p2 });

            Assert.Equal(2, boss.RemainingPhaseOrbs);
            // Break posture while HP is still high (270/300)
            boss.ApplyDamage(30f, 105f);
            Assert.True(boss.IsStaggered);
            Assert.True(boss.ExecuteDeathblow());

            // Phase 1 ended immediately regardless of remaining HP!
            Assert.Equal(1, boss.CurrentPhaseIndex);
            Assert.Equal(1, boss.RemainingPhaseOrbs);
            Assert.Near(400f, boss.CurrentHp);

            // Second deathblow defeats boss
            boss.ApplyDamage(10f, 135f);
            Assert.True(boss.ExecuteDeathblow());
            Assert.True(boss.IsDefeated);
            Assert.Equal(0, boss.RemainingPhaseOrbs);
        }

        private static void Test_WrathMap_Structure()
        {
            var map = ExpeditionMapGenerator.GenerateWrathChapterMap(42);
            Assert.Equal(SinId.Wrath, map.SinId);
            Assert.Equal(20, map.Stages.Count);
            Assert.Equal(StageNodeType.MiniBoss, map.GetStage(10).Choices[0].NodeType);
            Assert.Equal(ExpeditionMapGenerator.WrathMiniBoss, map.GetStage(10).Choices[0].EnemyArchetypeIds[0]);
            Assert.Equal(StageNodeType.MainBoss, map.GetStage(20).Choices[0].NodeType);
            Assert.Equal(ExpeditionMapGenerator.WrathMainBoss, map.GetStage(20).Choices[0].EnemyArchetypeIds[0]);

            var seen = new HashSet<string>();
            bool hasBranch = false;
            for (int s = 1; s <= 19; s++)
            {
                var row = map.GetStage(s);
                if (row.Choices.Count >= 2) hasBranch = true;
                for (int c = 0; c < row.Choices.Count; c++)
                {
                    foreach (var id in row.Choices[c].EnemyArchetypeIds) seen.Add(id);
                }
            }
            Assert.True(hasBranch, "Map must contain branching choices");
            Assert.True(seen.Contains(ExpeditionMapGenerator.WrathSwordsman));
            Assert.True(seen.Contains(ExpeditionMapGenerator.WrathSpearman));
            Assert.True(seen.Contains(ExpeditionMapGenerator.WrathReaper));
            Assert.True(seen.Contains(ExpeditionMapGenerator.WrathAxeman));
        }

        private static void Test_PermanentSinPower_SurvivesDeathAndSaveLoad()
        {
            var save = new PersistentSaveData();
            Assert.False(save.HasAnySinArt);

            // Defeat Chapter 1 (Wrath)
            save.UnlockSinVictory(SinId.Wrath);
            string json = SaveSystem.Serialize(save);
            var reloaded = SaveSystem.Deserialize(json);

            Assert.True(reloaded.HasDefeated(SinId.Wrath));
            Assert.True(reloaded.UnlockedSinPassives.Contains(SinId.Wrath));
            Assert.Equal(SinId.Wrath, reloaded.GetEquippedSinArt().Value);

            // Enter a later chapter (Sloth), climb to Stage 18 with run Relics, then DIE
            var run = new RunState(SinId.Sloth, 100f);
            for (int i = 1; i < 18; i++) run.AdvanceStage();
            run.AddOrUpgradeRelic(new RelicSpec("r1", "Çelik", "", RelicModifierType.DeflectPostureBonus, new[] { 0.15f, 0.25f, 0.35f }));
            Assert.Equal(18, run.CurrentStageNumber);
            Assert.Equal(1, run.RunRelics.Count);

            run.OnPlayerDeath();

            // Run resets to Stage 1 and wipes temporary Relics
            Assert.Equal(1, run.CurrentStageNumber);
            Assert.Equal(0, run.RunRelics.Count);

            // Permanent Wrath Passive & Active Sin Art remain 100% intact!
            var mods = run.BuildModifierPipeline(reloaded);
            Assert.True(mods.HasPermanentSinPassive(SinId.Wrath));
            Assert.Near(8f, mods.GetPerfectDeflectBonusPosture());
            Assert.Equal(SinId.Wrath, reloaded.GetEquippedSinArt().Value);
        }
    }
}
