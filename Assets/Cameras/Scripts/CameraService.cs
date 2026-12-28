using System;
using System.Collections.Generic;
using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.Cameras
{
    [DisallowMultipleComponent]
    public sealed class CameraService : BaseService<ICameraService>, ICameraService
    {
        [Serializable]
        private sealed class Binding
        {
            public string Role = string.Empty;
            public Camera Camera = null;
        }

        [SerializeField] private List<Binding> _bindings = new();
        [SerializeField] private string _initialRole;

        public Camera ActiveCamera { get; private set; }
        public string ActiveRole => ActiveCamera ? _activeRole : null;
        public event Action<string, Camera> Changed;

        internal bool IsInitialized { get; private set; }
        internal event Action<string, Camera> RoleStateChanged;

        private readonly Dictionary<string, Camera> _cameras = new(StringComparer.Ordinal);
        private string _activeRole;
        private Bounds? _bounds;
        private Vector3 _moveOrigin;
        private Vector3 _moveTarget;
        private float _moveDuration;
        private float _moveElapsed;
        private float _zoomOrigin;
        private float _zoomTarget;
        private float _zoomDuration;
        private float _zoomElapsed;
        private float _shakeDuration;
        private float _shakeElapsed;
        private float _shakeAmplitude;
        private Vector3 _offset;

        private const float _horizontalFrequency = 73f;
        private const float _verticalFrequency = 97f;

        protected override void Awake()
        {
            if (_autoRegister && ServiceLocator.TryGet<ICameraService>(out var registered) &&
                !ReferenceEquals(registered, this))
            {
                Debug.LogWarning("CameraService is disabled because another ICameraService is already registered.", this);
                enabled = false;
                return;
            }

            foreach (var binding in _bindings)
            {
                if (binding == null || !binding.Camera || string.IsNullOrWhiteSpace(binding.Role) ||
                    !RegisterCamera(binding.Role, binding.Camera))
                {
                    Debug.LogError("Missing or duplicate camera binding.", this);
                }
            }
            IsInitialized = true;
            if (string.IsNullOrWhiteSpace(_initialRole))
            {
                NotifyListeners(RoleStateChanged);
            }
            else if (!Activate(_initialRole))
            {
                Debug.LogError($"Unknown initial camera role: {_initialRole}", this);
                NotifyListeners(RoleStateChanged);
            }
            base.Awake();
        }

        private void OnDisable() => StopEffects();

        public bool RegisterCamera(string role, Camera camera)
        {
            if (role == null)
            {
                throw new ArgumentNullException(nameof(role));
            }
            if (!camera)
            {
                throw new ArgumentNullException(nameof(camera));
            }
            if (string.IsNullOrWhiteSpace(role) || (_cameras.TryGetValue(role, out var existing) && existing))
            {
                return false;
            }
            _cameras[role] = camera;
            if (camera != ActiveCamera)
            {
                camera.enabled = false;
            }
            return true;
        }

        public bool UnregisterCamera(string role)
        {
            if (!_cameras.Remove(role))
            {
                return false;
            }
            if (role == _activeRole)
            {
                StopEffects();
                if (ActiveCamera)
                {
                    ActiveCamera.enabled = false;
                }
                ActiveCamera = null;
                _activeRole = null;
                NotifyChanged();
            }
            return true;
        }

        public bool Activate(string role)
        {
            if (!_cameras.TryGetValue(role, out var camera) || !camera)
            {
                return false;
            }
            if (role == ActiveRole && camera.enabled)
            {
                return true;
            }
            StopEffects();
            if (ActiveCamera)
            {
                ActiveCamera.enabled = false;
            }
            _activeRole = role;
            ActiveCamera = camera;
            camera.enabled = true;
            ClampPosition();
            NotifyChanged();
            return true;
        }

        public Vector3 WorldToScreen(Vector3 worldPosition) => RequireCamera().WorldToScreenPoint(worldPosition);

        public Vector3 ScreenToWorld(Vector3 screenPosition) => RequireCamera().ScreenToWorldPoint(screenPosition);

        public void SetBounds(Bounds? bounds)
        {
            RemoveOffset();
            _bounds = bounds;
            ClampPosition();
        }

        public void MoveTo(Vector3 position, float seconds = 0f)
        {
            var camera = RequireCamera();
            RemoveOffset();
            _moveOrigin = camera.transform.position;
            _moveTarget = position;
            _moveDuration = seconds;
            _moveElapsed = 0f;
            if (seconds <= 0f)
            {
                camera.transform.position = Clamp(position);
            }
        }

        public void ZoomTo(float value, float seconds = 0f)
        {
            var camera = RequireCamera();
            if (value <= 0f || float.IsInfinity(value) || float.IsNaN(value) || (!camera.orthographic && value >= 180f))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            _zoomOrigin = camera.orthographic ? camera.orthographicSize : camera.fieldOfView;
            _zoomTarget = value;
            _zoomDuration = seconds;
            _zoomElapsed = 0f;
            if (seconds <= 0f)
            {
                ApplyZoom(value);
            }
        }

        public void Shake(float amplitude, float seconds)
        {
            RequireCamera();
            RemoveOffset();
            _shakeAmplitude = Mathf.Max(0f, amplitude);
            _shakeDuration = seconds;
            _shakeElapsed = 0f;
        }

        public void StopEffects()
        {
            RemoveOffset();
            _moveDuration = _zoomDuration = _shakeDuration = 0f;
        }

        private Camera RequireCamera() => ActiveCamera ? ActiveCamera : throw new InvalidOperationException("Activate a camera first.");

        private void NotifyChanged()
        {
            if (IsInitialized)
            {
                NotifyListeners(RoleStateChanged);
            }
            NotifyListeners(Changed);
        }

        private void NotifyListeners(Action<string, Camera> listeners)
        {
            if (listeners == null)
            {
                return;
            }
            foreach (Action<string, Camera> listener in listeners.GetInvocationList())
            {
                try
                {
                    listener.Invoke(ActiveRole, ActiveCamera);
                }
                catch (Exception exception)
                {
                    Debug.LogError("Camera change callback failed.", this);
                    Debug.LogException(exception, this);
                }
            }
        }

        private void ApplyZoom(float value)
        {
            if (ActiveCamera.orthographic)
            {
                ActiveCamera.orthographicSize = value;
            }
            else
            {
                ActiveCamera.fieldOfView = value;
            }
        }

        private Vector3 Clamp(Vector3 position) => _bounds?.ClosestPoint(position) ?? position;

        private void ClampPosition()
        {
            if (ActiveCamera && _bounds.HasValue)
            {
                ActiveCamera.transform.position = Clamp(ActiveCamera.transform.position);
            }
        }

        private void RemoveOffset()
        {
            if (ActiveCamera && _offset.sqrMagnitude > 0f)
            {
                ActiveCamera.transform.position -= _offset;
            }
            _offset = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (!ActiveCamera)
            {
                return;
            }
            RemoveOffset();
            float delta = Time.unscaledDeltaTime;
            if (_moveElapsed < _moveDuration)
            {
                _moveElapsed += delta;
                float progress = Mathf.SmoothStep(0f, 1f, _moveElapsed / _moveDuration);
                ActiveCamera.transform.position = Clamp(Vector3.Lerp(_moveOrigin, _moveTarget, progress));
            }
            if (_zoomElapsed < _zoomDuration)
            {
                _zoomElapsed += delta;
                float progress = Mathf.SmoothStep(0f, 1f, _zoomElapsed / _zoomDuration);
                ApplyZoom(Mathf.Lerp(_zoomOrigin, _zoomTarget, progress));
            }
            if (_shakeElapsed < _shakeDuration)
            {
                _shakeElapsed += delta;
                float magnitude = _shakeAmplitude * Mathf.Clamp01(1f - _shakeElapsed / _shakeDuration);
                var cameraTransform = ActiveCamera.transform;
                var displacement = cameraTransform.right * Mathf.Sin(_shakeElapsed * _horizontalFrequency) +
                    cameraTransform.up * Mathf.Sin(_shakeElapsed * _verticalFrequency);
                var origin = cameraTransform.position;
                cameraTransform.position = Clamp(origin + displacement.normalized * magnitude);
                _offset = cameraTransform.position - origin;
            }
        }
    }
}
