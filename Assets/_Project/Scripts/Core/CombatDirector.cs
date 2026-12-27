using System;
using System.Collections.Generic;

namespace SevenEmbers.Core
{
    /// <summary>
    /// Coordinates multi-enemy encounters (Stages 1-19): permits 1 primary duelist plus up to
    /// 1 secondary flank attacker while guaranteeing >= 0.45s separation between impacts so
    /// every incoming strike remains physically deflectable in rhythm.
    /// </summary>
    public sealed class CombatDirector
    {
        private sealed class ActiveToken
        {
            public int EnemyId;
            public float ScheduledImpactTime;
        }

        private readonly float _minImpactStaggerSec;
        private readonly int _maxConcurrentAttackers;
        private readonly List<int> _registeredEnemies = new List<int>();
        private readonly List<ActiveToken> _activeTokens = new List<ActiveToken>();
        private int _primaryEnemyId = -1;

        public int PrimaryEnemyId => _primaryEnemyId;
        public int ActiveAttackerCount => _activeTokens.Count;

        public CombatDirector(float minImpactStaggerSec = 0.45f, int maxConcurrentAttackers = 2)
        {
            _minImpactStaggerSec = Math.Max(0.2f, minImpactStaggerSec);
            _maxConcurrentAttackers = Math.Max(1, maxConcurrentAttackers);
        }

        public void RegisterEnemy(int enemyId, bool isPrimary = false)
        {
            if (!_registeredEnemies.Contains(enemyId))
                _registeredEnemies.Add(enemyId);
            if (isPrimary || _primaryEnemyId == -1)
                _primaryEnemyId = enemyId;
        }

        public void UnregisterEnemy(int enemyId)
        {
            _registeredEnemies.Remove(enemyId);
            ReleaseAttackToken(enemyId);
            if (_primaryEnemyId == enemyId)
            {
                _primaryEnemyId = _registeredEnemies.Count > 0 ? _registeredEnemies[0] : -1;
            }
        }

        /// <summary>
        /// Claims an attack token for an enemy. If another active attack would impact within
        /// minImpactStaggerSec, computes a positive scheduledStartDelay so impacts stay separated.
        /// </summary>
        public bool TryClaimAttackToken(int enemyId, float now, float windupDuration, out float scheduledStartDelay)
        {
            scheduledStartDelay = 0f;
            if (!_registeredEnemies.Contains(enemyId)) return false;

            // Remove any stale token for this enemy
            ReleaseAttackToken(enemyId);

            // Clean up expired impact tokens
            for (int i = _activeTokens.Count - 1; i >= 0; i--)
            {
                if (_activeTokens[i].ScheduledImpactTime < now - 0.1f)
                    _activeTokens.RemoveAt(i);
            }

            if (_activeTokens.Count >= _maxConcurrentAttackers)
                return false;

            float desiredImpact = now + Math.Max(0.1f, windupDuration);
            float adjustedImpact = desiredImpact;

            // Ensure adjustedImpact is separated by at least _minImpactStaggerSec from all active impacts
            bool adjusted;
            int safety = 0;
            do
            {
                adjusted = false;
                for (int i = 0; i < _activeTokens.Count; i++)
                {
                    float otherImpact = _activeTokens[i].ScheduledImpactTime;
                    if (Math.Abs(adjustedImpact - otherImpact) < _minImpactStaggerSec)
                    {
                        adjustedImpact = otherImpact + _minImpactStaggerSec;
                        adjusted = true;
                    }
                }
                safety++;
            } while (adjusted && safety < 8);

            scheduledStartDelay = Math.Max(0f, adjustedImpact - desiredImpact);
            _activeTokens.Add(new ActiveToken
            {
                EnemyId = enemyId,
                ScheduledImpactTime = adjustedImpact
            });
            return true;
        }

        public void ReleaseAttackToken(int enemyId)
        {
            for (int i = _activeTokens.Count - 1; i >= 0; i--)
            {
                if (_activeTokens[i].EnemyId == enemyId)
                    _activeTokens.RemoveAt(i);
            }
        }

        /// <summary>
        /// Returns the enemy whose attack is about to land soonest, falling back to PrimaryEnemyId.
        /// Eliminates the need for a manual target-switch button on mobile.
        /// </summary>
        public int GetAutoTargetEnemyId(float now)
        {
            int bestId = -1;
            float soonest = float.MaxValue;
            for (int i = 0; i < _activeTokens.Count; i++)
            {
                var tok = _activeTokens[i];
                if (tok.ScheduledImpactTime >= now - 0.05f && tok.ScheduledImpactTime < soonest)
                {
                    soonest = tok.ScheduledImpactTime;
                    bestId = tok.EnemyId;
                }
            }
            if (bestId != -1) return bestId;
            return _primaryEnemyId;
        }
    }
}
