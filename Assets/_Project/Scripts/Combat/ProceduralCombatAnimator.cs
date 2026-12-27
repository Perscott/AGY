using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Procedural 3D articulated combat animator driving torso, head, weapon arm, offhand arm,
    /// legs, cape, and 3D sword TrailRenderer in character-local space (+Z forward, +Y up, +X right).
    /// Every idle, windup telegraph, slash, deflect, 4-way dodge, stagger, and deathblow is
    /// unmistakably readable in 3D space without relying on external FBX clips.
    /// </summary>
    public class ProceduralCombatAnimator : MonoBehaviour
    {
        public Transform torsoPivot;
        public Transform headPivot;
        public Transform weaponArmPivot;
        public Transform offhandArmPivot;
        public Transform leftLegPivot;
        public Transform rightLegPivot;
        public Transform capePivot;
        public TrailRenderer weaponTrail;
        public Renderer weaponRenderer;

        public bool isEnemy;

        private string _pose = "Idle";
        private AttackCategory _windupCategory = AttackCategory.Normal;
        private float _windupProgress;
        private float _poseTimer;
        private float _poseDuration = 0.25f;
        private int _comboSwingSide = 1;
        private Color _baseWeaponColor = Color.white;
        private Material _weaponMatInstance;

        private void Awake()
        {
            if (weaponRenderer != null)
            {
                _weaponMatInstance = weaponRenderer.material;
                if (_weaponMatInstance != null) _baseWeaponColor = _weaponMatInstance.color;
            }
            if (weaponTrail != null) weaponTrail.emitting = false;
        }

        public void SetIdle()
        {
            _pose = "Idle";
            _windupProgress = 0f;
            SetTrail(false, Color.white);
            SetWeaponGlow(0.35f, _baseWeaponColor);
        }

        public void SetWindup(AttackCategory category, float progress01)
        {
            _pose = "Windup";
            _windupCategory = category;
            _windupProgress = Mathf.Clamp01(progress01);

            if (category == AttackCategory.Normal)
            {
                // Pure weapon steel gleam near strike release (no timing ring — pure blade read!)
                float glint = progress01 > 0.55f ? Mathf.Clamp01((progress01 - 0.55f) / 0.32f) : 0.18f;
                SetWeaponGlow(0.4f + glint * 2.4f, new Color(1f, 0.90f, 0.62f));
            }
            else
            {
                // Blazing crimson perilous glow on the weapon
                SetWeaponGlow(2.8f, new Color(1f, 0.16f, 0.12f));
            }
            SetTrail(false, Color.white);
        }

        public void TriggerStrike(AttackCategory category, float duration = 0.28f)
        {
            _pose = "Strike";
            _windupCategory = category;
            _poseDuration = Mathf.Max(0.16f, duration);
            _poseTimer = _poseDuration;
            _comboSwingSide = -_comboSwingSide;

            Color trailCol = category == AttackCategory.Normal
                ? (isEnemy ? new Color(1f, 0.45f, 0.18f) : new Color(0.88f, 0.96f, 1f))
                : new Color(1f, 0.14f, 0.12f);
            SetTrail(true, trailCol);
            SetWeaponGlow(2.2f, trailCol);
        }

        public void TriggerSinArt(float duration = 0.55f)
        {
            _pose = "SinArt";
            _poseDuration = duration;
            _poseTimer = duration;
            SetTrail(true, new Color(1f, 0.32f, 0.08f));
            SetWeaponGlow(3.2f, new Color(1f, 0.42f, 0.10f));
        }

        public void SetDeflectOrBlock(bool isPerfectStartup)
        {
            _pose = isPerfectStartup ? "Deflect" : "Block";
            _poseDuration = 0.24f;
            _poseTimer = 0.24f;
            SetTrail(false, Color.white);
            SetWeaponGlow(isPerfectStartup ? 2.6f : 0.6f, new Color(0.45f, 0.88f, 1f));
        }

        public void TriggerEnemyGuard(float duration = 0.22f)
        {
            _pose = "Block";
            _poseDuration = duration;
            _poseTimer = duration;
            SetTrail(false, Color.white);
            SetWeaponGlow(1.4f, new Color(1f, 0.68f, 0.25f));
        }

        public void TriggerDodge(DodgeDirection dir, float duration = 0.36f)
        {
            _pose = "Dodge_" + dir;
            _poseDuration = duration;
            _poseTimer = duration;
            SetTrail(false, Color.white);
        }

        public void SetStaggered()
        {
            _pose = "Staggered";
            SetTrail(false, Color.white);
            SetWeaponGlow(0.1f, _baseWeaponColor);
        }

        public void TriggerHurt(float duration = 0.28f)
        {
            _pose = "Hurt";
            _poseDuration = duration;
            _poseTimer = duration;
            SetTrail(false, Color.white);
        }

        public void TriggerFlask(float duration = 0.70f)
        {
            _pose = "Flask";
            _poseDuration = duration;
            _poseTimer = duration;
            SetTrail(false, Color.white);
        }

        public void TriggerDeath()
        {
            _pose = "Dead";
            SetTrail(false, Color.white);
            SetWeaponGlow(0f, _baseWeaponColor);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            if (_poseTimer > 0f)
            {
                _poseTimer -= dt;
                if (_poseTimer <= 0f && (_pose == "Strike" || _pose == "SinArt" || _pose == "Hurt" || _pose == "Flask" || _pose == "Block" || _pose == "Deflect" || _pose.StartsWith("Dodge_")))
                {
                    SetIdle();
                }
            }

            // All rotations in character-local space: +Z is forward toward opponent, +Y up, +X right hand.
            Vector3 torsoRot = Vector3.zero;
            Vector3 headRot = Vector3.zero;
            Vector3 wArmRot = new Vector3(-28f, -15f, -12f);
            Vector3 oArmRot = new Vector3(-22f, 20f, 16f);
            Vector3 lLegRot = new Vector3(-14f, 0f, -4f);
            Vector3 rLegRot = new Vector3(14f, 0f, 4f);
            Vector3 capeRot = new Vector3(14f + Mathf.Sin(t * 4.2f) * 7f, 0f, 0f);
            Vector3 rootOffset = Vector3.zero;

            float breath = Mathf.Sin(t * (isEnemy ? 2.8f : 3.6f));

            switch (_pose)
            {
                case "Idle":
                    torsoRot = new Vector3(6f + breath * 2.5f, -12f, 0f);
                    headRot = new Vector3(-4f, 10f, 0f);
                    wArmRot = new Vector3(-32f + breath * 5f, -18f, -14f);
                    oArmRot = new Vector3(-24f - breath * 4f, 24f, 18f);
                    lLegRot = new Vector3(-16f, 0f, -5f);
                    rLegRot = new Vector3(16f, 0f, 5f);
                    rootOffset = new Vector3(0f, breath * 0.03f, 0f);
                    break;

                case "Windup":
                    float p = _windupProgress;
                    if (_windupCategory == AttackCategory.Sweep_Jump)
                    {
                        // Deep crouch + wide horizontal draw-back for unmistakable low sweep
                        rootOffset = new Vector3(0f, -0.34f * p, -0.15f * p);
                        torsoRot = new Vector3(24f * p, 68f * p, 8f * p);
                        headRot = new Vector3(-14f * p, -45f * p, 0f);
                        wArmRot = new Vector3(18f * p, 95f * p, -72f * p);
                        oArmRot = new Vector3(20f * p, -35f * p, 35f * p);
                        lLegRot = new Vector3(-34f * p, 0f, -12f * p);
                        rLegRot = new Vector3(30f * p, 0f, 12f * p);
                    }
                    else if (_windupCategory == AttackCategory.Thrust_Sidestep)
                    {
                        // Coil back horizontally, weapon aimed straight forward like a lance
                        rootOffset = new Vector3(0f, -0.12f * p, -0.32f * p);
                        torsoRot = new Vector3(12f * p, 58f * p, 0f);
                        headRot = new Vector3(-6f * p, -45f * p, 0f);
                        wArmRot = new Vector3(72f * p, 22f * p, -8f * p);
                        oArmRot = new Vector3(-45f * p, -20f * p, 20f * p);
                        lLegRot = new Vector3(-28f * p, 0f, 0f);
                        rLegRot = new Vector3(32f * p, 0f, 0f);
                    }
                    else if (_windupCategory == AttackCategory.Heavy_Backstep)
                    {
                        // Towering two-handed overhead raise — unmistakable heavy slam!
                        rootOffset = new Vector3(0f, 0.14f * p, -0.18f * p);
                        torsoRot = new Vector3(-24f * p, 0f, 0f);
                        headRot = new Vector3(12f * p, 0f, 0f);
                        wArmRot = new Vector3(-162f * p, -12f * p, 14f * p);
                        oArmRot = new Vector3(-150f * p, 12f * p, -14f * p);
                        capeRot = new Vector3(38f * p, 0f, 0f);
                    }
                    else
                    {
                        // Crisp katana/blade windup: shoulder twist & high raised sword!
                        float side = _comboSwingSide;
                        rootOffset = new Vector3(0f, -0.06f * p, -0.14f * p);
                        torsoRot = new Vector3(-10f * p, 54f * side * p, -6f * side * p);
                        headRot = new Vector3(4f * p, -38f * side * p, 0f);
                        wArmRot = new Vector3(-128f * p, 35f * side * p, -38f * side * p);
                        oArmRot = new Vector3(-40f * p, -20f * side * p, 24f * p);
                    }
                    break;

                case "Strike":
                case "SinArt":
                    float sProg = 1f - Mathf.Clamp01(_poseTimer / Mathf.Max(0.05f, _poseDuration));
                    float swing = Mathf.Sin(sProg * Mathf.PI * 0.72f);
                    if (_windupCategory == AttackCategory.Heavy_Backstep)
                    {
                        rootOffset = new Vector3(0f, -0.22f * swing, 0.42f * swing);
                        torsoRot = new Vector3(42f * swing, 0f, 0f);
                        wArmRot = new Vector3(68f * swing, 0f, 10f);
                        oArmRot = new Vector3(58f * swing, 0f, -10f);
                    }
                    else if (_windupCategory == AttackCategory.Thrust_Sidestep)
                    {
                        rootOffset = new Vector3(0f, -0.08f * swing, 0.55f * swing);
                        torsoRot = new Vector3(26f * swing, -32f * swing, 0f);
                        wArmRot = new Vector3(88f, -18f * swing, 0f);
                    }
                    else if (_windupCategory == AttackCategory.Sweep_Jump)
                    {
                        rootOffset = new Vector3(0f, -0.28f * swing, 0.35f * swing);
                        torsoRot = new Vector3(28f * swing, -88f * swing, 0f);
                        wArmRot = new Vector3(38f * swing, -95f * swing, 65f * swing);
                    }
                    else
                    {
                        float side = _comboSwingSide;
                        rootOffset = new Vector3(0f, -0.05f * swing, 0.32f * swing);
                        torsoRot = new Vector3(24f * swing, -68f * side * swing, 8f * side * swing);
                        wArmRot = new Vector3(65f * swing, -76f * side * swing, 52f * side * swing);
                        oArmRot = new Vector3(25f * swing, 35f * side * swing, 20f);
                    }
                    break;

                case "Deflect":
                case "Block":
                    // Crisp horizontal/diagonal katana guard right across chest!
                    float lift = _pose == "Deflect" ? 1.18f : 0.92f;
                    torsoRot = new Vector3(-6f, -24f, 0f);
                    headRot = new Vector3(4f, 18f, 0f);
                    wArmRot = new Vector3(-68f * lift, -62f, 78f);
                    oArmRot = new Vector3(-54f, 42f, -32f);
                    break;

                case "Dodge_Up":
                    float jProg = 1f - Mathf.Clamp01(_poseTimer / Mathf.Max(0.05f, _poseDuration));
                    torsoRot = new Vector3(28f, 0f, 0f);
                    lLegRot = new Vector3(-58f, 0f, 0f);
                    rLegRot = new Vector3(48f, 0f, 0f);
                    wArmRot = new Vector3(-85f, 0f, -35f);
                    rootOffset = new Vector3(0f, Mathf.Sin(jProg * Mathf.PI) * 0.48f, 0f);
                    break;

                case "Dodge_Down":
                    torsoRot = new Vector3(-26f, 0f, 0f);
                    lLegRot = new Vector3(36f, 0f, 0f);
                    rLegRot = new Vector3(-36f, 0f, 0f);
                    capeRot = new Vector3(52f, 0f, 0f);
                    break;

                case "Dodge_Left":
                case "Dodge_Right":
                    float sideDir = _pose == "Dodge_Left" ? -1f : 1f;
                    torsoRot = new Vector3(16f, 42f * sideDir, -20f * sideDir);
                    wArmRot = new Vector3(32f, -28f * sideDir, -40f);
                    break;

                case "Staggered":
                    // Deep vulnerable kneel — unmistakable Deathblow opening!
                    rootOffset = new Vector3(0f, -0.44f, 0f);
                    torsoRot = new Vector3(46f, 0f, 0f);
                    headRot = new Vector3(28f, 0f, 0f);
                    wArmRot = new Vector3(58f, 20f, -58f);
                    oArmRot = new Vector3(58f, -20f, 58f);
                    lLegRot = new Vector3(-65f, 0f, 0f);
                    rLegRot = new Vector3(45f, 0f, 0f);
                    break;

                case "Hurt":
                    torsoRot = new Vector3(-30f, 18f, 0f);
                    headRot = new Vector3(-20f, 0f, 0f);
                    wArmRot = new Vector3(-38f, 0f, -64f);
                    break;

                case "Flask":
                    torsoRot = new Vector3(-12f, 0f, 0f);
                    oArmRot = new Vector3(-118f, 26f, 0f);
                    break;

                case "Dead":
                    rootOffset = new Vector3(0f, -0.82f, -0.25f);
                    torsoRot = new Vector3(-82f, 0f, 0f);
                    wArmRot = new Vector3(-75f, 0f, -48f);
                    break;
            }

            float lerpRate = Mathf.Clamp01(dt * 18f);
            if (torsoPivot != null)
            {
                torsoPivot.localRotation = Quaternion.Slerp(torsoPivot.localRotation, Quaternion.Euler(torsoRot), lerpRate);
                torsoPivot.localPosition = Vector3.Lerp(torsoPivot.localPosition, new Vector3(0f, 1.02f, 0f) + rootOffset, lerpRate);
            }
            if (headPivot != null) headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.Euler(headRot), lerpRate);
            if (weaponArmPivot != null) weaponArmPivot.localRotation = Quaternion.Slerp(weaponArmPivot.localRotation, Quaternion.Euler(wArmRot), lerpRate);
            if (offhandArmPivot != null) offhandArmPivot.localRotation = Quaternion.Slerp(offhandArmPivot.localRotation, Quaternion.Euler(oArmRot), lerpRate);
            if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, Quaternion.Euler(lLegRot), lerpRate);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.Euler(rLegRot), lerpRate);
            if (capePivot != null) capePivot.localRotation = Quaternion.Slerp(capePivot.localRotation, Quaternion.Euler(capeRot), lerpRate);
        }

        private void SetTrail(bool active, Color color)
        {
            if (weaponTrail == null) return;
            weaponTrail.emitting = active;
            if (active)
            {
                weaponTrail.startColor = color;
                weaponTrail.endColor = new Color(color.r, color.g, color.b, 0f);
            }
        }

        private void SetWeaponGlow(float intensity, Color glowColor)
        {
            if (_weaponMatInstance == null) return;
            if (intensity > 0.05f)
            {
                _weaponMatInstance.EnableKeyword("_EMISSION");
                _weaponMatInstance.SetColor("_EmissionColor", glowColor * intensity);
            }
            else
            {
                _weaponMatInstance.SetColor("_EmissionColor", _baseWeaponColor * 0.25f);
            }
        }
    }
}
