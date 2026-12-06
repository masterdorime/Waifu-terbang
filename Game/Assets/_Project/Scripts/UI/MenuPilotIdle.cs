using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// Lightweight idle for the 3D pilot standing in the hangar. Keeps the imported
    /// A-pose down at her sides, adds breathing, hair sway, head drift and blink.
    /// The main menu capture calls ApplyForCapture because edit mode does not tick
    /// LateUpdate.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuPilotIdle : MonoBehaviour
    {
        [SerializeField, Range(0f, 70f)] private float _armDownAngle = 44f;
        [SerializeField, Range(0.2f, 3f)] private float _breathRate = 1.35f;
        [SerializeField, Range(0f, 1.5f)] private float _hairSway = 0.8f;

        [Header("Rail Lean")]
        [SerializeField] private bool _railLean;
        [SerializeField] private Vector3 _railHandTarget = new Vector3(-0.95f, 1.73f, -9.13f);
        [SerializeField] private Vector3 _rightFootTarget = new Vector3(-0.42f, 0.06f, -8.52f);
        [SerializeField] private Vector3 _leftFootTarget = new Vector3(0.30f, 0.06f, -8.10f);
        [SerializeField] private Vector3 _rightElbowHint = new Vector3(-2.2f, 2.1f, -9.0f);
        [SerializeField] private Vector3 _rightKneeHint = new Vector3(-0.6f, 1.0f, -8.9f);
        [SerializeField] private Vector3 _leftKneeHint = new Vector3(0.6f, 1.0f, -8.9f);
        [SerializeField] private bool _standFeet;
        [SerializeField, Range(0f, 1f)] private float _handIkWeight = 1f;
        [SerializeField, Range(0f, 1f)] private float _footIkWeight = 1f;
        [SerializeField, Range(-8f, 8f)] private float _leanBack = -2f;
        [SerializeField, Range(-8f, 8f)] private float _leanSide = 1.5f;

        private bool _initialized;
        private bool _poseDriven;
        private Animator _animator;

        private Transform _spine2;
        private Transform _spine3;
        private Transform _neck;
        private Transform _head;
        private Transform _upperArmL;
        private Transform _upperArmR;
        private Transform _forearmR;
        private Transform _handR;
        private Transform _thighL;
        private Transform _shinL;
        private Transform _footL;
        private Transform _thighR;
        private Transform _shinR;
        private Transform _footR;
        private Transform _eyeL;
        private Transform _eyeR;

        private Quaternion _spine2Base;
        private Quaternion _spine3Base;
        private Quaternion _neckBase;
        private Quaternion _headBase;
        private Quaternion _upperArmLBase;
        private Quaternion _upperArmRBase;
        private Vector3 _eyeLBaseScale;
        private Vector3 _eyeRBaseScale;

        private Transform[] _hairBones = Array.Empty<Transform>();
        private Quaternion[] _hairBase = Array.Empty<Quaternion>();
        private BlendBinder[] _blinkBinders = Array.Empty<BlendBinder>();

        private float _blinkStart = -1f;
        private float _nextBlink = 2.8f;
        private float _blinkWeight = -1f;

        private void Start()
        {
            EnsureInitialized();
        }

        private void LateUpdate()
        {
            EnsureInitialized();
            float t = Time.unscaledTime;
            UpdateBlink(t);
            ApplyPose(t);
        }

        /// <summary>Pose and blink state for the edit-mode main-menu capture.</summary>
        public void ApplyForCapture()
        {
            EnsureInitialized();

            if (_poseDriven && _animator != null)
            {
                _animator.Rebind();
                _animator.Play(Animator.StringToHash("Base Layer.Pose"), 0, 0f);
                _animator.Update(0f);
            }

            SetBlinkWeight(0f);
            ApplyPose(1.15f);
        }

        public bool HasRailLean => _railLean;

        public void ClearRailLean()
        {
            _railLean = false;
            _standFeet = false;
        }

        /// <summary>
        /// Keeps the imported standing pose but plants both feet on the platform.
        /// No hand IK and no torso lean; used for the no-lean Main Menu stance.
        /// </summary>
        public void ConfigureStandingFeet(Vector3 leftFoot, Vector3 rightFoot,
            Vector3 leftKnee, Vector3 rightKnee)
        {
            _railLean = false;
            _standFeet = true;
            _leftFootTarget = leftFoot;
            _rightFootTarget = rightFoot;
            _leftKneeHint = leftKnee;
            _rightKneeHint = rightKnee;
        }

        /// <summary>
        /// Configures the foreground-rail lean. Called by the scene builder after the
        /// catwalk is placed; the targets are world-space so the hand and feet stay on
        /// the built rail and deck instead of guessing from a downloaded clip.
        /// </summary>
        public void ConfigureRailLean(bool enabled, Vector3 handTarget,
            Vector3 rightFoot, Vector3 leftFoot, Vector3 rightElbow,
            Vector3 rightKnee, Vector3 leftKnee, float leanBack, float leanSide)
        {
            _railLean = enabled;
            _railHandTarget = handTarget;
            _rightFootTarget = rightFoot;
            _leftFootTarget = leftFoot;
            _rightElbowHint = rightElbow;
            _rightKneeHint = rightKnee;
            _leftKneeHint = leftKnee;
            _leanBack = leanBack;
            _leanSide = leanSide;
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _animator = GetComponent<Animator>();
            _poseDriven = _animator != null && _animator.runtimeAnimatorController != null;

            var all = GetComponentsInChildren<Transform>(true);
            _spine2 = FindExact(all, "spine.002");
            _spine3 = FindExact(all, "spine.003");
            _neck = FindExact(all, "Neck");
            _head = FindExact(all, "Head");
            _upperArmL = ResolveBone(all, HumanBodyBones.LeftUpperArm, "upper_arm.L");
            _upperArmR = ResolveBone(all, HumanBodyBones.RightUpperArm, "upper_arm.R");
            _forearmR = ResolveBone(all, HumanBodyBones.RightLowerArm, "forearm.R");
            _handR = ResolveBone(all, HumanBodyBones.RightHand, "hand.R");
            _thighL = ResolveBone(all, HumanBodyBones.LeftUpperLeg, "thigh.L");
            _shinL = ResolveBone(all, HumanBodyBones.LeftLowerLeg, "shin.L");
            _footL = ResolveBone(all, HumanBodyBones.LeftFoot, "foot.L");
            _thighR = ResolveBone(all, HumanBodyBones.RightUpperLeg, "thigh.R");
            _shinR = ResolveBone(all, HumanBodyBones.RightLowerLeg, "shin.R");
            _footR = ResolveBone(all, HumanBodyBones.RightFoot, "foot.R");
            _eyeL = FindExact(all, "Eye L");
            _eyeR = FindExact(all, "Eye R");

            _hairBones = new[]
            {
                FindExact(all, "Back Hair "),
                FindExact(all, "Back Hair L"),
                FindExact(all, "Back Hair R")
            };
            _hairBase = new Quaternion[_hairBones.Length];

            if (_spine2 != null) _spine2Base = _spine2.localRotation;
            if (_spine3 != null) _spine3Base = _spine3.localRotation;
            if (_neck != null) _neckBase = _neck.localRotation;
            if (_head != null) _headBase = _head.localRotation;
            if (_upperArmL != null) _upperArmLBase = _upperArmL.localRotation;
            if (_upperArmR != null) _upperArmRBase = _upperArmR.localRotation;
            if (_eyeL != null) _eyeLBaseScale = _eyeL.localScale;
            if (_eyeR != null) _eyeRBaseScale = _eyeR.localScale;

            for (int i = 0; i < _hairBones.Length; i++)
                if (_hairBones[i] != null)
                    _hairBase[i] = _hairBones[i].localRotation;

            var binders = new List<BlendBinder>(6);
            var skinned = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int s = 0; s < skinned.Length; s++)
            {
                var mesh = skinned[s].sharedMesh;
                if (mesh == null) continue;

                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    if (mesh.GetBlendShapeName(i).IndexOf("blin", StringComparison.OrdinalIgnoreCase) >= 0)
                        binders.Add(new BlendBinder(skinned[s], i));
                }
            }
            _blinkBinders = binders.ToArray();
            ResetBlink();
        }

        private void UpdateBlink(float time)
        {
            float weight = 0f;

            if (_blinkStart < 0f)
            {
                if (time >= _nextBlink)
                {
                    _blinkStart = time;
                    _nextBlink = time + UnityEngine.Random.Range(3.0f, 6.5f);
                }
            }
            else
            {
                float progress = (time - _blinkStart) / 0.16f;
                if (progress >= 1f)
                {
                    _blinkStart = -1f;
                }
                else
                {
                    weight = progress < 0.5f ? progress * 2f : (1f - progress) * 2f;
                }
            }

            SetBlinkWeight(weight);
        }

        private void SetBlinkWeight(float weight)
        {
            if (Mathf.Abs(weight - _blinkWeight) < 0.0005f) return;

            _blinkWeight = weight;
            var binders = _blinkBinders;
            for (int i = 0; i < binders.Length; i++)
                binders[i].Renderer.SetBlendShapeWeight(binders[i].Index, weight * 100f);

            float eyeScale = 1f - 0.85f * weight;
            if (_eyeL != null)
                _eyeL.localScale = new Vector3(_eyeLBaseScale.x,
                    _eyeLBaseScale.y * eyeScale, _eyeLBaseScale.z);
            if (_eyeR != null)
                _eyeR.localScale = new Vector3(_eyeRBaseScale.x,
                    _eyeRBaseScale.y * eyeScale, _eyeRBaseScale.z);
        }

        private void ResetBlink()
        {
            _blinkWeight = -1f;
            SetBlinkWeight(0f);
            _blinkStart = -1f;
        }

        private void ApplyPose(float time)
        {
            float breath = Mathf.Sin(time * _breathRate);
            float micro = Mathf.Sin(time * 0.29f + 0.6f);

            if (_poseDriven)
            {
                // The humanoid Animator owns the body pose. Layer only a tiny breath
                // and head drift on top of its current rotations.
                if (_spine2 != null)
                    _spine2.localRotation = _spine2.localRotation *
                        Quaternion.Euler(breath * 0.10f, 0f, micro * 0.02f);
                if (_spine3 != null)
                    _spine3.localRotation = _spine3.localRotation *
                        Quaternion.Euler(breath * 0.06f, 0f, micro * 0.015f);
                if (_neck != null)
                    _neck.localRotation = _neck.localRotation *
                        Quaternion.Euler(micro * 0.05f, 0f, 0f);
                if (_head != null)
                    _head.localRotation = _head.localRotation *
                        Quaternion.Euler(micro * 0.06f, micro * 0.10f, micro * 0.03f);
            }
            else
            {
                if (_spine2 != null)
                    _spine2.localRotation = _spine2Base *
                        Quaternion.Euler(breath * 0.42f, 0f, micro * 0.07f);

                if (_spine3 != null)
                    _spine3.localRotation = _spine3Base *
                        Quaternion.Euler(breath * 0.26f, 0f, micro * 0.12f);

                if (_neck != null)
                    _neck.localRotation = _neckBase * Quaternion.Euler(micro * 0.24f, 0f, micro * 0.14f);

                if (_head != null)
                    _head.localRotation = _headBase *
                        Quaternion.Euler(micro * 0.32f, micro * 0.55f, micro * 0.2f);

                // Akari's hangar instance faces the camera (yaw 180), so the world-forward
                // arm rotation has the opposite sign from the CharacterSelect stage.
                ApplyArm(_upperArmL, _upperArmLBase, -_armDownAngle);
                ApplyArm(_upperArmR, _upperArmRBase, _armDownAngle);
            }

            for (int i = 0; i < _hairBones.Length; i++)
            {
                var hair = _hairBones[i];
                if (hair == null) continue;

                float sway = Mathf.Sin(time * 0.72f + 0.6f + i * 0.9f);
                hair.localRotation = _hairBase[i] *
                    Quaternion.Euler(sway * 0.28f, 0f, sway * _hairSway);
            }

            if (_railLean)
            {
                ApplyTorsoLean();
                ApplyRailLean();
            }
            else if (_standFeet)
            {
                ApplyStandingFeet();
            }
        }

        private void ApplyStandingFeet()
        {
            if (_footIkWeight <= 0f) return;
            SolveTwoBone(_thighR, _shinR, _footR,
                _rightFootTarget, _rightKneeHint, _footIkWeight);
            SolveTwoBone(_thighL, _shinL, _footL,
                _leftFootTarget, _leftKneeHint, _footIkWeight);
        }

        private void ApplyTorsoLean()
        {
            // World-space pitch/roll on the lower spine. Local bone axes on this Rigify
            // avatar do not map cleanly to a visible lean, so rotate in world space and
            // counter-rotate the neck to keep her head upright.
            var lean = Quaternion.Euler(_leanBack, 0f, _leanSide);
            if (_spine2 != null) _spine2.rotation = lean * _spine2.rotation;
            if (_neck != null)
            {
                var counter = Quaternion.Euler(-_leanBack * 0.45f, 0f,
                    -_leanSide * 0.35f);
                _neck.rotation = counter * _neck.rotation;
            }
            if (_head != null)
                _head.rotation = Quaternion.Euler(0f, -20f, 0f) * _head.rotation;
        }

        private void ApplyRailLean()
        {
            if (_handIkWeight > 0f)
            {
                SolveTwoBone(_upperArmR, _forearmR, _handR,
                    _railHandTarget, _rightElbowHint, _handIkWeight);
            }

            if (_footIkWeight > 0f)
            {
                SolveTwoBone(_thighR, _shinR, _footR,
                    _rightFootTarget, _rightKneeHint, _footIkWeight);
                SolveTwoBone(_thighL, _shinL, _footL,
                    _leftFootTarget, _leftKneeHint, _footIkWeight);
            }
        }

        /// <summary>
        /// Small two-bone solver used after the Animator has evaluated. It preserves roll
        /// by rotating each bone by the delta between its current child direction and the
        /// solved direction, so the imported Humanoid rig keeps its twist.
        /// </summary>
        private static void SolveTwoBone(Transform upper, Transform lower, Transform end,
            Vector3 target, Vector3 hint, float weight)
        {
            if (upper == null || lower == null || end == null) return;

            Vector3 a = upper.position;
            Vector3 b = lower.position;
            Vector3 c = end.position;
            float upperLength = Vector3.Distance(a, b);
            float lowerLength = Vector3.Distance(b, c);
            if (upperLength < 0.0001f || lowerLength < 0.0001f) return;

            Vector3 desired = Vector3.Lerp(c, target, Mathf.Clamp01(weight));
            Vector3 toTarget = desired - a;
            float distance = Mathf.Clamp(toTarget.magnitude, 0.001f,
                upperLength + lowerLength - 0.001f);
            Vector3 direction = toTarget.normalized;

            float cosine = (upperLength * upperLength + distance * distance -
                lowerLength * lowerLength) / (2f * upperLength * distance);
            float angle = Mathf.Acos(Mathf.Clamp(cosine, -1f, 1f));

            Vector3 hintDirection = hint - a;
            Vector3 perpendicular = hintDirection -
                Vector3.Dot(hintDirection, direction) * direction;
            if (perpendicular.sqrMagnitude < 0.000001f)
                perpendicular = Vector3.Cross(direction, Vector3.up);
            if (perpendicular.sqrMagnitude < 0.000001f)
                perpendicular = Vector3.Cross(direction, Vector3.forward);
            perpendicular.Normalize();

            Vector3 elbow = a + direction * (upperLength * Mathf.Cos(angle)) +
                perpendicular * (upperLength * Mathf.Sin(angle));
            RotateBoneTowards(upper, b, elbow);
            RotateBoneTowards(lower, end.position, desired);
        }

        private static void RotateBoneTowards(Transform bone, Vector3 currentChild,
            Vector3 desiredChild)
        {
            Vector3 current = currentChild - bone.position;
            Vector3 wanted = desiredChild - bone.position;
            if (current.sqrMagnitude < 0.0000001f || wanted.sqrMagnitude < 0.0000001f)
                return;
            bone.rotation = Quaternion.FromToRotation(current, wanted) * bone.rotation;
        }

        private Transform ResolveBone(Transform[] all, HumanBodyBones bone, string fallback)
        {
            if (_animator != null)
            {
                var humanoid = _animator.GetBoneTransform(bone);
                if (humanoid != null) return humanoid;
            }
            return FindExact(all, fallback);
        }

        private static void ApplyArm(Transform arm, Quaternion baseLocal, float angle)
        {
            if (arm == null || arm.parent == null) return;

            var baseWorld = arm.parent.rotation * baseLocal;
            arm.rotation = Quaternion.AngleAxis(angle, Vector3.forward) * baseWorld;
        }

        private static Transform FindExact(Transform[] all, string name)
        {
            for (int i = 0; i < all.Length; i++)
                if (all[i].name == name)
                    return all[i];
            return null;
        }

        private readonly struct BlendBinder
        {
            public readonly SkinnedMeshRenderer Renderer;
            public readonly int Index;

            public BlendBinder(SkinnedMeshRenderer renderer, int index)
            {
                Renderer = renderer;
                Index = index;
            }
        }
    }
}
