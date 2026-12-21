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

        private readonly Dictionary<string, Camera> _cameras = new(StringComparer.Ordinal);
        private string _activeRole;

        protected override void Awake()
        {
            foreach (var binding in _bindings)
            {
                if (binding == null || !binding.Camera || string.IsNullOrWhiteSpace(binding.Role) ||
                    !RegisterCamera(binding.Role, binding.Camera))
                {
                    Debug.LogError("Missing or duplicate camera binding.", this);
                }
            }
            if (!string.IsNullOrWhiteSpace(_initialRole) && !Activate(_initialRole))
            {
                Debug.LogError($"Unknown initial camera role: {_initialRole}", this);
            }
            base.Awake();
        }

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
            if (ActiveCamera)
            {
                ActiveCamera.enabled = false;
            }
            _activeRole = role;
            ActiveCamera = camera;
            camera.enabled = true;
            NotifyChanged();
            return true;
        }

        private void NotifyChanged()
        {
            if (Changed == null)
            {
                return;
            }
            foreach (Action<string, Camera> listener in Changed.GetInvocationList())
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
    }
}
