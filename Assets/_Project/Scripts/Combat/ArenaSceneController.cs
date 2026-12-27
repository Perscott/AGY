using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Orchestrates Arena_Combat: spawns player and Stage 1..20 enemies (1..3 enemies via CombatDirector,
    /// Stage 10 Mini-Boss, or Stage 20 2-Phase Wrath Boss), resolves impacts & VFX spark bursts,
    /// enforces anti-spam feedback, triggers Relic picker on clear, and handles permadeath reset.
    /// </summary>
    public class ArenaSceneController : MonoBehaviour
    {
        public CombatInputRouter inputRouter;
        public CameraRigController cameraRig;
        public CombatHUD hud;
        public RelicPickerUI relicPicker;

        public Vector3 playerHomeSlot = new Vector3(-2.3f, 0f, 0f);
        public Vector3[] enemySlots = new[]
        {
            new Vector3(2.1f, 0f, 0f),
            new Vector3(3.5f, 0f, 1.55f),
            new Vector3(3.5f, 0f, -1.55f)
        };

        private CombatDirector _director;
        private FighterController _player;
        private readonly List<EnemyBrain> _enemies = new List<EnemyBrain>();
        private bool _encounterFinished;

        private void Start()
        {
            var session = GameSessionManager.Instance;
            if (session == null || session.wrathChapterData == null)
            {
                Debug.LogError("[SevenEmbers] GameSessionManager or WrathChapterData missing. Start from Bootstrap scene.");
                return;
            }

            if (session.CurrentRun == null || session.CurrentMap == null)
            {
                session.StartWrathExpedition();
                return;
            }

            CombatVfxFactory.CreateAmbientEmbers(new Vector3(0f, 0.4f, 0f), 7.5f);

            _director = new CombatDirector(minImpactStaggerSec: 0.45f, maxConcurrentAttackers: 2);
            SpawnPlayer(session);
            SpawnStageEnemies(session);

            if (inputRouter != null)
            {
                inputRouter.IsInputBlocked = false;
                inputRouter.Initialize(() => _player != null && _player.SinArtGauge != null && _player.SinArtGauge.IsReady);
                inputRouter.OnCommandIssued += HandlePlayerCommand;
            }

            if (hud != null)
            {
                hud.Bind(_player, GetTargetEnemy(), session.CurrentRun, session.SaveData, inputRouter);
                var primary = GetTargetEnemy();
                if (primary != null && primary.Profile != null && !string.IsNullOrEmpty(primary.Profile.loreQuote))
                {
                    hud.ShowCallout(primary.Profile.displayName, primary.Profile.loreQuote, new Color(1f, 0.78f, 0.3f), 2.4f);
                }
            }
        }

        private void OnDestroy()
        {
            if (inputRouter != null) inputRouter.OnCommandIssued -= HandlePlayerCommand;
        }

        private void Update()
        {
            if (hud != null && _player != null)
            {
                hud.Refresh(GetTargetEnemy());
            }
        }

        private void SpawnPlayer(GameSessionManager session)
        {
            GameObject prefab = session.wrathChapterData.playerPrefab;
            GameObject go = prefab != null ? Instantiate(prefab, playerHomeSlot, Quaternion.identity) : new GameObject("Player_EmberWarrior");
            _player = go.GetComponent<FighterController>();
            if (_player == null) _player = go.AddComponent<FighterController>();
            _player.Initialize(session.CurrentRun, session.SaveData, playerHomeSlot);
            _player.OnDefenseResolved += HandleDefenseResolved;
            _player.OnPlayerAttackStrike += HandlePlayerAttackStrike;
            _player.OnPlayerDeathblowRequested += HandlePlayerDeathblow;
            _player.OnPlayerDied += HandlePlayerDied;
        }

        private void SpawnStageEnemies(GameSessionManager session)
        {
            StageNode node = session.ActiveStageNode;
            if (node == null)
            {
                var row = session.CurrentMap.GetStage(session.CurrentRun.CurrentStageNumber);
                node = row.Choices[0];
            }

            string[] ids = node.EnemyArchetypeIds;
            if (ids == null || ids.Length == 0) ids = new[] { ExpeditionMapGenerator.WrathSwordsman };

            for (int i = 0; i < ids.Length && i < enemySlots.Length; i++)
            {
                EnemyProfile profile = session.wrathChapterData.FindEnemyProfile(ids[i]);
                if (profile == null) continue;

                Vector3 slot = enemySlots[i];
                GameObject go = profile.characterPrefab != null
                    ? Instantiate(profile.characterPrefab, slot, Quaternion.identity)
                    : new GameObject("Enemy_" + profile.archetypeId);
                go.transform.localScale = Vector3.one * Mathf.Max(0.5f, profile.characterScale);

                if (go.GetComponent<AnimationEventBridge>() == null) go.AddComponent<AnimationEventBridge>();
                if (go.GetComponent<BossPhaseController>() == null) go.AddComponent<BossPhaseController>();
                var brain = go.GetComponent<EnemyBrain>() ?? go.AddComponent<EnemyBrain>();

                brain.Initialize(i + 1, profile, _director, slot, isPrimary: i == 0);
                brain.OnAttackImpactReady += HandleEnemyImpact;
                brain.OnPerilousTelegraphShown += HandlePerilousTelegraph;
                brain.PhaseController.OnPhaseShifted += (phaseIdx, quote) =>
                {
                    cameraRig?.AddImpactFeedback(0.85f, 4.5f);
                    HitstopController.Instance?.Trigger(0.09f);
                    CombatVfxFactory.SpawnSparkBurst(brain.transform.position + new Vector3(0f, 1.8f, 0f), new Color(1f, 0.25f, 0.12f), 45, 9.5f, 0.22f);
                    hud?.ShowCallout($"FAZ {phaseIdx + 1}", quote, new Color(1f, 0.35f, 0.25f), 2.2f);
                };
                brain.PhaseController.OnDefeated += CheckVictoryCondition;
                _enemies.Add(brain);
            }
        }

        private EnemyBrain GetTargetEnemy()
        {
            if (_enemies.Count == 0) return null;
            int autoId = _director != null ? _director.GetAutoTargetEnemyId(Time.time) : -1;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (!_enemies[i].IsDead && _enemies[i].EnemyId == autoId) return _enemies[i];
            }
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (!_enemies[i].IsDead) return _enemies[i];
            }
            return _enemies[0];
        }

        private Vector3 GetClashPoint(EnemyBrain enemy)
        {
            Vector3 pPos = _player != null ? _player.transform.position : playerHomeSlot;
            Vector3 ePos = enemy != null ? enemy.transform.position : enemySlots[0];
            return Vector3.Lerp(pPos, ePos, 0.45f) + new Vector3(0f, 1.45f, 0f);
        }

        private void HandlePerilousTelegraph(EnemyBrain attacker, AttackCategory category)
        {
            if (_encounterFinished) return;
            switch (category)
            {
                case AttackCategory.Sweep_Jump:
                    hud?.ShowCallout("⚠ YERDEN SÜPÜRME!", "↑ YUKARI KAYDIR — ZIPLA!", new Color(1f, 0.28f, 0.22f), 0.72f);
                    break;
                case AttackCategory.Thrust_Sidestep:
                    hud?.ShowCallout("⚠ SAPLAMA SALDIRISI!", "← veya → YANA KAYDIR!", new Color(1f, 0.28f, 0.22f), 0.72f);
                    break;
                case AttackCategory.Heavy_Backstep:
                    hud?.ShowCallout("⚠ AĞIR EZİCİ DARBE!", "↓ AŞAĞI KAYDIR — GERİ KAÇ!", new Color(1f, 0.38f, 0.16f), 0.78f);
                    break;
            }
        }

        private void HandlePlayerCommand(InputCommand cmd)
        {
            if (_encounterFinished || _player == null) return;
            var target = GetTargetEnemy();
            bool targetStaggered = target != null && target.IsStaggered;
            var equippedPower = GameSessionManager.Instance?.GetEquippedSinPowerData();
            _player.HandleInputCommand(cmd, targetStaggered, equippedPower);
        }

        private void HandleEnemyImpact(EnemyBrain attacker, AttackMoveData move)
        {
            if (_encounterFinished || _player == null || move == null) return;
            CombatResolution res = _player.ReceiveEnemyAttack(move.ToSpec());
            if (res.EnemyPostureDamage > 0f && attacker != null && !attacker.IsDead)
            {
                attacker.ApplyDeflectPostureDamage(res.EnemyPostureDamage);
            }

            Vector3 clashPos = GetClashPoint(attacker);

            if (res.Outcome == CombatOutcome.PerfectDeflect)
            {
                HitstopController.Instance?.Trigger(move.hitstopDuration);
                cameraRig?.AddImpactFeedback(0.45f, 3.0f);
                CombatVfxFactory.SpawnSparkBurst(clashPos, new Color(1f, 0.88f, 0.32f), 32, 9.0f, 0.16f);
                CombatVfxFactory.SpawnSparkBurst(clashPos, new Color(0.40f, 0.90f, 1f), 18, 6.5f, 0.12f);
                hud?.ShowCallout("KUSURSUZ DEFLECT!", "Karşı vuruş açık — SAĞA DOKUN!", new Color(0.35f, 0.88f, 1f), 0.85f);
            }
            else if (res.Outcome == CombatOutcome.Blocked)
            {
                cameraRig?.AddImpactFeedback(0.18f, 0.9f);
                CombatVfxFactory.SpawnSparkBurst(clashPos, new Color(1f, 0.56f, 0.18f), 14, 5.2f, 0.11f);
            }
            else if (res.Outcome == CombatOutcome.PerfectPerilousDodge)
            {
                HitstopController.Instance?.Trigger(0.045f);
                cameraRig?.AddImpactFeedback(0.28f, 2.0f);
                CombatVfxFactory.SpawnSparkBurst(_player.transform.position + new Vector3(0f, 1.2f, 0f), new Color(0.28f, 0.96f, 0.58f), 22, 6.5f, 0.13f);
                hud?.ShowCallout("KUSURSUZ KAÇINMA!", "Karşı vuruş açık — SAĞA DOKUN!", new Color(0.3f, 0.94f, 0.6f), 0.85f);
            }
            else if (res.Outcome == CombatOutcome.GuardBroken)
            {
                cameraRig?.AddImpactFeedback(0.75f, 3.2f);
                CombatVfxFactory.SpawnSparkBurst(clashPos, new Color(1f, 0.25f, 0.22f), 28, 7.0f, 0.16f);
                hud?.ShowCallout("DENGE BOZULDU!", "Kısa sersemleme", new Color(1f, 0.35f, 0.35f), 0.85f);
            }
            else if (res.Outcome == CombatOutcome.CleanHit)
            {
                HitstopController.Instance?.Trigger(0.065f);
                cameraRig?.AddImpactFeedback(0.65f, 2.2f);
                CombatVfxFactory.SpawnSparkBurst(_player.transform.position + new Vector3(0f, 1.3f, 0f), new Color(0.95f, 0.16f, 0.16f), 24, 6.8f, 0.15f);
                hud?.ShowCallout($"DARBE! -{Mathf.RoundToInt(res.PlayerHpDamage)}", "Sol ekranla tam anda Deflect yap!", new Color(1f, 0.3f, 0.3f), 0.85f);
            }
        }

        private void HandleDefenseResolved(CombatResolution res)
        {
            // Extension hook for future custom VFX listeners
        }

        private void HandlePlayerAttackStrike(float hpDmg, float postureDmg, bool isPunishWindow, bool isSinArt)
        {
            if (_encounterFinished) return;
            var target = GetTargetEnemy();
            if (target == null || target.IsDead) return;

            EnemyStrikeResult result = target.ReceivePlayerStrike(hpDmg, postureDmg, isPunishWindow, isSinArt);
            Vector3 hitPos = GetClashPoint(target);

            if (isSinArt)
            {
                HitstopController.Instance?.Trigger(0.085f);
                cameraRig?.AddImpactFeedback(0.78f, 4.4f);
                CombatVfxFactory.SpawnSparkBurst(hitPos, new Color(1f, 0.38f, 0.10f), 42, 9.5f, 0.20f);
                hud?.ShowCallout("KIZIL PATLAMA!", "Günah Yeteneği", new Color(1f, 0.42f, 0.18f), 1.0f);
                return;
            }

            if (result == EnemyStrikeResult.BlockedByEnemy)
            {
                cameraRig?.AddImpactFeedback(0.10f, 0.4f);
                CombatVfxFactory.SpawnSparkBurst(hitPos, new Color(1f, 0.62f, 0.20f), 12, 4.8f, 0.10f);
                hud?.ShowCallout("DÜŞMAN BLOKLADI!", "Önce SOL ile Deflect yapıp açık yakala!", new Color(1f, 0.72f, 0.28f), 0.78f);
            }
            else if (result == EnemyStrikeResult.CounterTriggered)
            {
                cameraRig?.AddImpactFeedback(0.22f, 1.0f);
                CombatVfxFactory.SpawnSparkBurst(hitPos, new Color(1f, 0.35f, 0.15f), 20, 6.4f, 0.14f);
                hud?.ShowCallout("DÜŞMAN KARŞI SALDIRIYA GEÇTİ!", "SAVUNMAYA GEÇ (SOL)!", new Color(1f, 0.32f, 0.24f), 0.85f);
            }
            else if (result == EnemyStrikeResult.CleanHit)
            {
                cameraRig?.AddImpactFeedback(0.20f, 1.2f);
                CombatVfxFactory.SpawnSparkBurst(hitPos, new Color(1f, 0.22f, 0.18f), 18, 6.2f, 0.13f);
            }
        }

        private void HandlePlayerDeathblow()
        {
            if (_encounterFinished) return;
            var target = GetTargetEnemy();
            if (target != null && target.ReceiveDeathblow())
            {
                HitstopController.Instance?.Trigger(0.12f);
                cameraRig?.AddImpactFeedback(0.95f, 5.8f);
                CombatVfxFactory.SpawnSparkBurst(target.transform.position + new Vector3(0f, 1.5f, 0f), new Color(1f, 0.86f, 0.24f), 48, 10.5f, 0.22f);
                CombatVfxFactory.SpawnSparkBurst(target.transform.position + new Vector3(0f, 1.5f, 0f), new Color(1f, 0.18f, 0.14f), 32, 8.2f, 0.18f);
                hud?.ShowCallout("MÜHÜR KIRILDI!", "İnfaz", new Color(1f, 0.88f, 0.25f), 1.15f);
            }
        }

        private void CheckVictoryCondition()
        {
            if (_encounterFinished) return;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (!_enemies[i].IsDead) return;
            }
            _encounterFinished = true;
            if (inputRouter != null) inputRouter.IsInputBlocked = true;
            StartCoroutine(ShowVictoryAndRelicPicker());
        }

        private IEnumerator ShowVictoryAndRelicPicker()
        {
            yield return new WaitForSeconds(0.90f);
            var session = GameSessionManager.Instance;
            if (session == null) yield break;

            if (session.IsQuickDuelMode)
            {
                hud?.ShowCallout("DÜELLO ZAFERİ!", "İlk Ocak'a dönülüyor...", new Color(1f, 0.86f, 0.30f), 1.8f);
                yield return new WaitForSeconds(1.8f);
                session.GoToSanctuary();
                yield break;
            }

            bool isMainBoss = session.ActiveStageNode != null && session.ActiveStageNode.NodeType == StageNodeType.MainBoss;
            if (isMainBoss)
            {
                hud?.ShowCallout("ÖFKE MÜHÜRLENDİ!", "Kalıcı Öfke Mührü & Kızıl Patlama açıldı", new Color(1f, 0.85f, 0.25f), 2.5f);
                yield return new WaitForSeconds(2.2f);
                session.OnCombatStageCleared(_player.CurrentHp, null);
                yield break;
            }

            if (relicPicker != null && session.wrathChapterData != null)
            {
                relicPicker.ShowChoices(session.wrathChapterData.BuildRelicSpecs(), picked =>
                {
                    session.OnCombatStageCleared(_player.CurrentHp, picked);
                });
            }
            else
            {
                session.OnCombatStageCleared(_player.CurrentHp, null);
            }
        }

        private void HandlePlayerDied()
        {
            if (_encounterFinished) return;
            _encounterFinished = true;
            if (inputRouter != null) inputRouter.IsInputBlocked = true;
            StartCoroutine(HandleDeathSequence());
        }

        private IEnumerator HandleDeathSequence()
        {
            var session = GameSessionManager.Instance;
            string sub = session != null && session.IsQuickDuelMode
                ? "Hızlı Düello bitti — İlk Ocak'a dönülüyor"
                : "Bölüm I — 1. Aşamaya dönülüyor (Kalıcı Günah Mühürlerin korunur)";
            hud?.ShowCallout("ATEŞİN SÖNDÜ", sub, new Color(1f, 0.3f, 0.3f), 2.2f);
            yield return new WaitForSeconds(2.0f);
            session?.OnPlayerDefeatedInRun();
        }
    }
}
