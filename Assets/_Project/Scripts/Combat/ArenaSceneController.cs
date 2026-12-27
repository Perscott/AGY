using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Orchestrates Arena_Combat: spawns player and Stage 1..20 enemies (1..3 enemies via CombatDirector,
    /// Stage 10 Mini-Boss, or Stage 20 2-Phase Wrath Boss), resolves impacts, triggers Relic picker on clear,
    /// and handles permadeath reset back to Sanctuary.
    /// </summary>
    public class ArenaSceneController : MonoBehaviour
    {
        public CombatInputRouter inputRouter;
        public CameraRigController cameraRig;
        public CombatHUD hud;
        public RelicPickerUI relicPicker;

        public Vector3 playerHomeSlot = new Vector3(-2.4f, 0f, 0f);
        public Vector3[] enemySlots = new[]
        {
            new Vector3(2.2f, 0f, 0f),
            new Vector3(3.6f, 0f, 1.55f),
            new Vector3(3.6f, 0f, -1.55f)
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

            _director = new CombatDirector(minImpactStaggerSec: 0.45f, maxConcurrentAttackers: 2);
            SpawnPlayer(session);
            SpawnStageEnemies(session);

            if (inputRouter != null)
            {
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
                brain.PhaseController.OnPhaseShifted += (phaseIdx, quote) =>
                {
                    cameraRig?.AddImpactFeedback(0.85f, 4.5f);
                    HitstopController.Instance?.Trigger(0.09f);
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
                attacker.ReceivePlayerStrike(0f, res.EnemyPostureDamage);
            }

            if (res.Outcome == CombatOutcome.PerfectDeflect)
            {
                HitstopController.Instance?.Trigger(move.hitstopDuration);
                cameraRig?.AddImpactFeedback(0.42f, 2.6f);
                hud?.ShowCallout("KUSURSUZ DEFLECT", "Duruş sarsıldı", new Color(0.35f, 0.85f, 1f), 0.7f);
            }
            else if (res.Outcome == CombatOutcome.PerfectPerilousDodge)
            {
                HitstopController.Instance?.Trigger(0.045f);
                cameraRig?.AddImpactFeedback(0.28f, 1.8f);
                hud?.ShowCallout("KUSURSUZ KAÇINMA", "Karşı vuruş açık!", new Color(0.3f, 0.92f, 0.6f), 0.75f);
            }
            else if (res.Outcome == CombatOutcome.GuardBroken)
            {
                cameraRig?.AddImpactFeedback(0.75f, 3.2f);
                hud?.ShowCallout("DENGE BOZULDU!", "Kısa sersemleme", new Color(1f, 0.35f, 0.35f), 0.85f);
            }
            else if (res.Outcome == CombatOutcome.CleanHit)
            {
                HitstopController.Instance?.Trigger(0.06f);
                cameraRig?.AddImpactFeedback(0.62f, 2.0f);
                hud?.ShowCallout($"DARBE! -{Mathf.RoundToInt(res.PlayerHpDamage)}", "", new Color(1f, 0.3f, 0.3f), 0.7f);
            }
        }

        private void HandleDefenseResolved(CombatResolution res)
        {
            // Hook for additional VFX/particles in Unity Inspector
        }

        private void HandlePlayerAttackStrike(float hpDmg, float postureDmg, bool isSinArt)
        {
            if (_encounterFinished) return;
            var target = GetTargetEnemy();
            if (target == null || target.IsDead) return;
            target.ReceivePlayerStrike(hpDmg, postureDmg);
            if (isSinArt)
            {
                HitstopController.Instance?.Trigger(0.085f);
                cameraRig?.AddImpactFeedback(0.75f, 4.2f);
                hud?.ShowCallout("KIZIL PATLAMA!", "Günah Yeteneği", new Color(1f, 0.4f, 0.2f), 1.0f);
            }
            else
            {
                cameraRig?.AddImpactFeedback(0.14f, 0.8f);
            }
        }

        private void HandlePlayerDeathblow()
        {
            if (_encounterFinished) return;
            var target = GetTargetEnemy();
            if (target != null && target.ReceiveDeathblow())
            {
                HitstopController.Instance?.Trigger(0.11f);
                cameraRig?.AddImpactFeedback(0.95f, 5.5f);
                hud?.ShowCallout("MÜHÜR KIRILDI!", "İnfaz", new Color(1f, 0.88f, 0.25f), 1.1f);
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
            StartCoroutine(ShowVictoryAndRelicPicker());
        }

        private IEnumerator ShowVictoryAndRelicPicker()
        {
            yield return new WaitForSeconds(0.85f);
            var session = GameSessionManager.Instance;
            if (session == null) yield break;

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
            StartCoroutine(HandleDeathSequence());
        }

        private IEnumerator HandleDeathSequence()
        {
            hud?.ShowCallout("ATEŞİN SÖNDÜ", "Bölüm I — 1. Aşamaya dönülüyor (Kalıcı Günah Mühürlerin korunur)", new Color(1f, 0.3f, 0.3f), 2.2f);
            yield return new WaitForSeconds(2.0f);
            GameSessionManager.Instance?.OnPlayerDefeatedInRun();
        }
    }
}
