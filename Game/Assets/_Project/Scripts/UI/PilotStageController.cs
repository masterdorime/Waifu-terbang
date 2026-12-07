using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// Drives the 3D pilot portrait on its own layer and render texture.
    /// The model has no authored clips, so the life comes from small procedural
    /// bone offsets plus a blink shape-key track. Everything is cached on first
    /// use; the per-frame path allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PilotStageController : MonoBehaviour
    {
        public const int PilotLayer = 8;

        [Header("Stage references")]
        [SerializeField] private Camera _stageCamera;
        [SerializeField] private GameObject _contentRoot;
        [SerializeField] private GameObject _modelRoot;
        [SerializeField] private RenderTexture _targetTexture;
        [SerializeField] private Material _portraitUnlitMaterial;

        [Header("Idle")]
        [SerializeField, Range(0.2f, 3f)] private float _breathRate = 1.55f;
        [SerializeField, Range(0f, 1.5f)] private float _breathPitch = 0.55f;
        [SerializeField, Range(0f, 2f)] private float _hairSway = 0.9f;
        [SerializeField, Range(0f, 0.05f)] private float _cameraDrift = 0.012f;
        [SerializeField, Range(0f, 70f)] private float _armDownAngle = 44f;
        [SerializeField] private bool _applyArmPose = true;

        [Header("Blink")]
        [SerializeField, Range(1f, 8f)] private float _blinkIntervalMin = 3.2f;
        [SerializeField, Range(1f, 12f)] private float _blinkIntervalMax = 6.8f;

        private const float BlinkDuration = 0.16f;
        private const float PulseSeconds = 0.9f;

        private bool _initialized;
        private bool _visible;
        private float _nextBlink = 2.4f;
        private float _blinkStart = -1f;
        private float _blinkWeight = -1f;
        private float _pulse;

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

        private Vector3 _cameraBaseLocal;
        private Vector3 _lookTarget;

        public RenderTexture TargetTexture => _targetTexture;

        /// <summary>
        /// Results uses the real 3D rig as a portrait, not a gameplay-lit object.
        /// Keep its authored albedo readable by swapping to the unlit URP variant.
        /// </summary>
        public void UseUnlitPortraitMaterials()
        {
            if (_modelRoot == null) return;

            var baseMaterial = _portraitUnlitMaterial;
            var shader = baseMaterial != null ? baseMaterial.shader
                : Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            if (shader == null) return;

            var renderers = _modelRoot.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                var source = renderers[r].sharedMaterials;
                var assigned = new Material[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    var texture = source[i] != null ? source[i].mainTexture : null;
                    var material = baseMaterial != null
                        ? new Material(baseMaterial)
                        : new Material(shader);
                    if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                    material.mainTexture = texture;
                    material.SetFloat("_Cull", 0f);
                    material.SetFloat("_AlphaClip", 0f);
                    assigned[i] = material;
                }
                renderers[r].sharedMaterials = assigned;
            }
        }

        public void Configure(Camera stageCamera, GameObject contentRoot, GameObject modelRoot,
            RenderTexture targetTexture)
        {
            _stageCamera = stageCamera;
            _contentRoot = contentRoot;
            _modelRoot = modelRoot;
            _targetTexture = targetTexture;
            _initialized = false;
        }

        public void SetPortraitMaterial(Material material) => _portraitUnlitMaterial = material;

        /// <summary>Show or hide the portrait without destroying the render texture.</summary>
        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;

            _visible = visible;
            if (_contentRoot != null) _contentRoot.SetActive(visible);
            if (_stageCamera != null) _stageCamera.enabled = visible;

            if (visible)
            {
                EnsureInitialized();
                Pulse();
            }
        }

        /// <summary>A short head-and-shoulder acknowledgement when the pilot is focused.</summary>
        public void Pulse()
        {
            _pulse = 1f;
        }

        /// <summary>
        /// A re-bake from a saved scene must not apply the A-pose correction twice:
        /// the scene already stores the corrected arm rotations.
        /// </summary>
        public void SetArmPose(bool apply)
        {
            _applyArmPose = apply;
        }

        /// <summary>
        /// Edit-mode capture cannot rely on LateUpdate or a Game view, so pose and
        /// render the stage explicitly before the UI camera samples the texture.
        /// </summary>
        public void RenderForCapture()
        {
            EnsureInitialized();

            if (!_visible)
            {
                _visible = true;
                if (_contentRoot != null) _contentRoot.SetActive(true);
                if (_stageCamera != null) _stageCamera.enabled = true;
            }

            ResetBlink();
            _pulse = 0f;
            ApplyPose(1.15f);
            ApplyCamera(1.15f);

            if (_stageCamera == null || _targetTexture == null) return;

            if (!_targetTexture.IsCreated()) _targetTexture.Create();
            _stageCamera.targetTexture = _targetTexture;
            _stageCamera.aspect = _targetTexture.width / (float)_targetTexture.height;
            _stageCamera.Render();
        }

        /// <summary>
        /// Renders one frame into a cell of a portrait sheet. The builder uses this
        /// to bake the idle and blink loop into a normal sRGB texture, avoiding the
        /// render-texture colour path in the uGUI shader.
        /// </summary>
        public void BakeFrame(Texture2D sheet, int column, int row, int width, int height,
            float time, float blink)
        {
            if (sheet == null || _stageCamera == null) return;

            EnsureInitialized();
            _visible = true;
            if (_contentRoot != null) _contentRoot.SetActive(true);
            _stageCamera.enabled = true;

            var previousTarget = _stageCamera.targetTexture;
            float previousAspect = _stageCamera.aspect;
            var previousClear = _stageCamera.clearFlags;
            var previousColor = _stageCamera.backgroundColor;

            if (_targetTexture == null) return;
            if (!_targetTexture.IsCreated()) _targetTexture.Create();

            _stageCamera.targetTexture = _targetTexture;
            _stageCamera.aspect = _targetTexture.width / (float)_targetTexture.height;
            _stageCamera.clearFlags = CameraClearFlags.SolidColor;
            _stageCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);

            _pulse = 0f;
            SetBlinkWeight(blink);
            ApplyPose(time);
            ApplyCamera(time);
            _stageCamera.Render();

            var previousActive = RenderTexture.active;
            RenderTexture.active = _targetTexture;
            sheet.ReadPixels(new Rect(0f, 0f, _targetTexture.width, _targetTexture.height),
                column * width, row * height);
            RenderTexture.active = previousActive;

            _stageCamera.targetTexture = previousTarget;
            _stageCamera.aspect = previousAspect;
            _stageCamera.clearFlags = previousClear;
            _stageCamera.backgroundColor = previousColor;
            SetBlinkWeight(0f);
        }

        private void LateUpdate()
        {
            if (!_visible) return;

            EnsureInitialized();
            float t = Time.unscaledTime;

            if (_pulse > 0f)
                _pulse = Mathf.Max(0f, _pulse - Time.unscaledDeltaTime / PulseSeconds);

            UpdateBlink(t);
            ApplyPose(t);
            ApplyCamera(t);
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            if (_modelRoot == null) return;

            // Older scene instances serialized the arm pose before it existed.
            if (_armDownAngle < 1f) _armDownAngle = 44f;

            var all = _modelRoot.GetComponentsInChildren<Transform>(true);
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
            for (int i = 0; i < _hairBones.Length; i++)
                if (_hairBones[i] != null)
                    _hairBase[i] = _hairBones[i].localRotation;

            if (_spine2 != null) _spine2Base = _spine2.localRotation;
            if (_spine3 != null) _spine3Base = _spine3.localRotation;
            if (_neck != null) _neckBase = _neck.localRotation;
            if (_head != null) _headBase = _head.localRotation;
            if (_upperArmL != null) _upperArmLBase = _upperArmL.localRotation;
            if (_upperArmR != null) _upperArmRBase = _upperArmR.localRotation;
            if (_eyeL != null) _eyeLBaseScale = _eyeL.localScale;
            if (_eyeR != null) _eyeRBaseScale = _eyeR.localScale;

            if (_stageCamera != null)
            {
                _cameraBaseLocal = _stageCamera.transform.localPosition;
                _lookTarget = new Vector3(0f, 0.90f, 0f);
            }

            var binders = new List<BlendBinder>(6);
            var skinned = _modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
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
                    _nextBlink = time + UnityEngine.Random.Range(_blinkIntervalMin, _blinkIntervalMax);
                }
            }
            else
            {
                float progress = (time - _blinkStart) / BlinkDuration;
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

            // The imported shapes mostly move the lid line; squash the eye bones
            // a little so the blink reads at portrait scale.
            float eyeScale = 1f - 0.85f * weight;
            if (_eyeL != null)
                _eyeL.localScale = new Vector3(_eyeLBaseScale.x, _eyeLBaseScale.y * eyeScale,
                    _eyeLBaseScale.z);
            if (_eyeR != null)
                _eyeR.localScale = new Vector3(_eyeRBaseScale.x, _eyeRBaseScale.y * eyeScale,
                    _eyeRBaseScale.z);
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
            float micro = Mathf.Sin(time * 0.33f + 0.6f);
            float pulse = _pulse > 0f ? Mathf.Sin((1f - _pulse) * Mathf.PI) : 0f;

            if (_spine2 != null)
                _spine2.localRotation = _spine2Base *
                    Quaternion.Euler(breath * _breathPitch, 0f, micro * 0.08f);

            if (_spine3 != null)
                _spine3.localRotation = _spine3Base *
                    Quaternion.Euler(breath * 0.34f + pulse * 0.35f, pulse * 0.5f, micro * 0.16f);

            if (_neck != null)
                _neck.localRotation = _neckBase * Quaternion.Euler(micro * 0.30f, 0f, micro * 0.18f);

            if (_head != null)
                _head.localRotation = _headBase * Quaternion.Euler(
                    micro * 0.45f - pulse * 1.1f,
                    micro * 0.8f + pulse * 2.0f,
                    micro * 0.25f);

            if (_applyArmPose)
            {
                ApplyArm(_upperArmL, _upperArmLBase, _armDownAngle);
                ApplyArm(_upperArmR, _upperArmRBase, -_armDownAngle);
            }

            for (int i = 0; i < _hairBones.Length; i++)
            {
                var hair = _hairBones[i];
                if (hair == null) continue;

                float sway = Mathf.Sin(time * 0.75f + 0.6f + i * 0.9f);
                hair.localRotation = _hairBase[i] *
                    Quaternion.Euler(sway * 0.35f, 0f, sway * _hairSway);
            }
        }

        private static void ApplyArm(Transform arm, Quaternion baseLocal, float angle)
        {
            if (arm == null || arm.parent == null) return;

            // The imported rig is an A-pose. Rotating around world forward lowers
            // the arm in the frontal plane without fighting the shoulder's local roll.
            var baseWorld = arm.parent.rotation * baseLocal;
            arm.rotation = Quaternion.AngleAxis(angle, Vector3.forward) * baseWorld;
        }

        private void ApplyCamera(float time)
        {
            if (_stageCamera == null) return;

            var drift = new Vector3(
                Mathf.Sin(time * 0.21f) * _cameraDrift,
                Mathf.Sin(time * 0.29f + 1.2f) * _cameraDrift * 0.6f,
                Mathf.Sin(time * 0.17f + 0.4f) * _cameraDrift * 0.7f);

            _stageCamera.transform.localPosition = _cameraBaseLocal + drift;
            _stageCamera.transform.LookAt(_lookTarget + drift * 0.12f);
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
