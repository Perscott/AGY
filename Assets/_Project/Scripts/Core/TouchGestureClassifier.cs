using System;
using System.Collections.Generic;

namespace SevenEmbers.Core
{
    public enum InputCommandKind
    {
        None = 0,
        DeflectStart = 1,
        BlockHold = 2,
        BlockRelease = 3,
        AttackTap = 4,
        SwipeDodge = 5,
        CancelIntoSwipeDodge = 6,
        SinArtActivate = 7,
        FlaskUse = 8
    }

    public readonly struct InputCommand
    {
        public InputCommandKind Kind { get; }
        public DodgeDirection DodgeDirection { get; }

        public InputCommand(InputCommandKind kind, DodgeDirection dodgeDirection = DodgeDirection.None)
        {
            Kind = kind;
            DodgeDirection = dodgeDirection;
        }

        public static InputCommand None => new InputCommand(InputCommandKind.None);
    }

    /// <summary>
    /// Classifies mobile half-screen touches (0ms Touch-Down Deflect, Hold-Left Block,
    /// anywhere-on-screen cancelable 4-way Swipe, safe-zone Flask tap, and 0.25s Dual-Hold Sin Art).
    /// </summary>
    public sealed class TouchGestureClassifier
    {
        private sealed class PointerTrack
        {
            public int PointerId;
            public float StartX;
            public float StartY;
            public float StartTime;
            public bool IsLeftHalf;
            public bool Swiped;
            public bool InFlaskZone;
        }

        private readonly Dictionary<int, PointerTrack> _active = new Dictionary<int, PointerTrack>();
        private readonly float _swipeThreshold;
        private readonly float _swipeCancelWindowSec;
        private readonly float _dualHoldWindowSec;
        private readonly float _dualHoldDurationSec;

        private bool _dualHoldTracking;
        private float _dualHoldStartTime;
        private bool _dualHoldFired;

        public bool IsHoldingLeftBlock
        {
            get
            {
                foreach (var kv in _active)
                {
                    if (kv.Value.IsLeftHalf && !kv.Value.Swiped && !kv.Value.InFlaskZone)
                        return true;
                }
                return false;
            }
        }

        public TouchGestureClassifier(
            float swipeThresholdRatio = 0.06f,
            float swipeCancelWindowSec = 0.10f,
            float dualHoldWindowSec = 0.12f,
            float dualHoldDurationSec = 0.25f)
        {
            _swipeThreshold = Math.Max(0.01f, swipeThresholdRatio);
            _swipeCancelWindowSec = Math.Max(0.02f, swipeCancelWindowSec);
            _dualHoldWindowSec = Math.Max(0.02f, dualHoldWindowSec);
            _dualHoldDurationSec = Math.Max(0.05f, dualHoldDurationSec);
        }

        public InputCommand OnPointerDown(int pointerId, float normX, float normY, float time, bool sinArtReady, bool inFlaskSafeZone)
        {
            if (inFlaskSafeZone)
            {
                _active[pointerId] = new PointerTrack
                {
                    PointerId = pointerId,
                    StartX = normX,
                    StartY = normY,
                    StartTime = time,
                    IsLeftHalf = normX < 0.5f,
                    InFlaskZone = true
                };
                return new InputCommand(InputCommandKind.FlaskUse);
            }

            bool isLeft = normX < 0.5f;
            var track = new PointerTrack
            {
                PointerId = pointerId,
                StartX = normX,
                StartY = normY,
                StartTime = time,
                IsLeftHalf = isLeft,
                Swiped = false,
                InFlaskZone = false
            };
            _active[pointerId] = track;

            // Check if a second pointer on the opposite half starts Dual-Hold (ONLY when SinArt is unlocked & ready)
            if (sinArtReady && HasOppositeHalfPointer(pointerId, isLeft, time, out float latestStart))
            {
                _dualHoldTracking = true;
                _dualHoldStartTime = latestStart;
                _dualHoldFired = false;
            }

            // 0ms Touch-Down immediate response for Deflect or Attack
            return new InputCommand(isLeft ? InputCommandKind.DeflectStart : InputCommandKind.AttackTap);
        }

        public InputCommand OnPointerMove(int pointerId, float normX, float normY, float time)
        {
            if (!_active.TryGetValue(pointerId, out var track) || track.Swiped || track.InFlaskZone)
                return InputCommand.None;

            float dx = normX - track.StartX;
            float dy = normY - track.StartY;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist < _swipeThreshold) return InputCommand.None;

            track.Swiped = true;
            _dualHoldTracking = false;

            DodgeDirection dir;
            if (Math.Abs(dy) >= Math.Abs(dx))
                dir = dy > 0f ? DodgeDirection.Up : DodgeDirection.Down;
            else
                dir = dx > 0f ? DodgeDirection.Right : DodgeDirection.Left;

            bool withinCancel = (time - track.StartTime) <= _swipeCancelWindowSec;
            return new InputCommand(
                withinCancel ? InputCommandKind.CancelIntoSwipeDodge : InputCommandKind.SwipeDodge,
                dir);
        }

        public InputCommand OnPointerUp(int pointerId, float time)
        {
            if (!_active.TryGetValue(pointerId, out var track)) return InputCommand.None;
            _active.Remove(pointerId);

            if (!HasBothHalvesHeld())
            {
                _dualHoldTracking = false;
                _dualHoldFired = false;
            }

            if (track.IsLeftHalf && !track.Swiped && !track.InFlaskZone && !IsHoldingLeftBlock)
            {
                return new InputCommand(InputCommandKind.BlockRelease);
            }
            return InputCommand.None;
        }

        public InputCommand Tick(float time, bool sinArtReady)
        {
            if (!_dualHoldTracking) return InputCommand.None;
            if (!sinArtReady || !HasBothHalvesHeld())
            {
                _dualHoldTracking = false;
                return InputCommand.None;
            }
            if (!_dualHoldFired && (time - _dualHoldStartTime) >= _dualHoldDurationSec)
            {
                _dualHoldFired = true;
                _dualHoldTracking = false;
                return new InputCommand(InputCommandKind.SinArtActivate);
            }
            return InputCommand.None;
        }

        public void Reset()
        {
            _active.Clear();
            _dualHoldTracking = false;
            _dualHoldFired = false;
        }

        private bool HasOppositeHalfPointer(int currentId, bool isLeft, float now, out float latestStart)
        {
            latestStart = now;
            foreach (var kv in _active)
            {
                if (kv.Key == currentId) continue;
                var other = kv.Value;
                if (other.InFlaskZone || other.Swiped) continue;
                if (other.IsLeftHalf != isLeft && Math.Abs(now - other.StartTime) <= _dualHoldWindowSec)
                {
                    latestStart = Math.Max(now, other.StartTime);
                    return true;
                }
            }
            return false;
        }

        private bool HasBothHalvesHeld()
        {
            bool left = false, right = false;
            foreach (var kv in _active)
            {
                if (kv.Value.InFlaskZone || kv.Value.Swiped) continue;
                if (kv.Value.IsLeftHalf) left = true;
                else right = true;
            }
            return left && right;
        }
    }
}
