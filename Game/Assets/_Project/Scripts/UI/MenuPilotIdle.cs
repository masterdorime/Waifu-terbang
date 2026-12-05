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

        private bool _initialized;
        private bool _poseDriven;
        private Animator _animator;

        private Transform _spine2;
        private Transform _spine3;
        private Transform _neck;
        private Transform _head;
        private Transform _upperArmL;
        private Transform _upperArmR;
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
            _upperArmL = FindExact(all, "upper_arm.L");
            _upperArmR = FindExact(all, "upper_arm.R");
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
