using System;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Bridges Landscape multi-touch (Left half = 0ms Deflect/Block, Right half = Attack/Deathblow,
    /// anywhere 4-Way Swipe = Directional Dodge, Dual-Hold = Sin Art, Safe Zones = Flask / Menu)
    /// and PC Keyboard/Mouse controls into FighterController.
    /// </summary>
    public class CombatInputRouter : MonoBehaviour
    {
        [Header("Dokunmatik Eşik Ayarları")]
        [Range(0.03f, 0.14f)] public float swipeThresholdRatio = 0.06f;
        [Range(0.05f, 0.20f)] public float swipeCancelWindowSec = 0.10f;
        [Range(0.08f, 0.25f)] public float dualHoldWindowSec = 0.12f;
        [Range(0.15f, 0.45f)] public float dualHoldDurationSec = 0.25f;

        [Header("Güvenli UI Bölgeleri (Normalize Ekran 0..1)")]
        public Rect flaskSafeRect = new Rect(0.42f, 0.02f, 0.16f, 0.16f);
        public Rect menuSafeRect = new Rect(0.0f, 0.84f, 0.16f, 0.16f);

        public bool IsInputBlocked { get; set; }

        public event Action<InputCommand> OnCommandIssued;

        private TouchGestureClassifier _classifier;
        private Func<bool> _isSinArtReadyProvider;

        public void Initialize(Func<bool> isSinArtReadyProvider)
        {
            _isSinArtReadyProvider = isSinArtReadyProvider;
            _classifier = new TouchGestureClassifier(
                swipeThresholdRatio,
                swipeCancelWindowSec,
                dualHoldWindowSec,
                dualHoldDurationSec);
        }

        private void Awake()
        {
            if (_classifier == null)
            {
                _classifier = new TouchGestureClassifier(
                    swipeThresholdRatio,
                    swipeCancelWindowSec,
                    dualHoldWindowSec,
                    dualHoldDurationSec);
            }
        }

        private void Update()
        {
            if (IsInputBlocked) return;

            bool sinArtReady = _isSinArtReadyProvider != null && _isSinArtReadyProvider();
            float now = Time.time;

            ProcessTouches(now, sinArtReady);
            ProcessPcInputs(sinArtReady);

            var tickCmd = _classifier.Tick(now, sinArtReady);
            if (tickCmd.Kind != InputCommandKind.None)
                OnCommandIssued?.Invoke(tickCmd);
        }

        public void TriggerFlaskFromUiButton()
        {
            if (IsInputBlocked) return;
            OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.FlaskUse));
        }

        private void ProcessTouches(float now, bool sinArtReady)
        {
            int count = Input.touchCount;
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);

            for (int i = 0; i < count; i++)
            {
                Touch t = Input.GetTouch(i);
                float nx = t.position.x / w;
                float ny = t.position.y / h;
                Vector2 np = new Vector2(nx, ny);
                if (menuSafeRect.Contains(np)) continue;
                bool inFlask = flaskSafeRect.Contains(np);

                InputCommand cmd = InputCommand.None;
                if (t.phase == TouchPhase.Began)
                    cmd = _classifier.OnPointerDown(t.fingerId, nx, ny, now, sinArtReady, inFlask);
                else if (t.phase == TouchPhase.Moved)
                    cmd = _classifier.OnPointerMove(t.fingerId, nx, ny, now);
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    cmd = _classifier.OnPointerUp(t.fingerId, now);

                if (cmd.Kind != InputCommandKind.None)
                    OnCommandIssued?.Invoke(cmd);
            }
        }

        private void ProcessPcInputs(bool sinArtReady)
        {
            // Deflect / Block: Space, J, or Right Mouse Button
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(1))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.DeflectStart));
            if (Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.J) || Input.GetMouseButtonUp(1))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.BlockRelease));

            // Attack / Deathblow: K or F
            if (Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.F))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.AttackTap));

            // 4-Way Directional Dodge: WASD / Arrow Keys
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.SwipeDodge, DodgeDirection.Up));
            else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.SwipeDodge, DodgeDirection.Down));
            else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.SwipeDodge, DodgeDirection.Left));
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.SwipeDodge, DodgeDirection.Right));

            // Sin Art: E or simultaneous Left + Right Mouse Buttons
            bool dualMouse = Input.GetMouseButton(0) && Input.GetMouseButton(1);
            if (sinArtReady && (Input.GetKeyDown(KeyCode.E) || dualMouse))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.SinArtActivate));

            // Healing Flask: R or Q
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Q))
                OnCommandIssued?.Invoke(new InputCommand(InputCommandKind.FlaskUse));
        }
    }
}
