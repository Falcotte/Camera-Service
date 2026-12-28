using System;
using UnityEngine;

namespace AngryKoala.Cameras
{
    public sealed class CameraRoleBinding : MonoBehaviour
    {
        [SerializeField] private CameraService _service = null;
        [SerializeField] private string _role = string.Empty;
        [SerializeField] private Behaviour _target = null;

        private bool _bound;
        private bool _previousState;

        private void OnEnable() => Subscribe();

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (!_service || !_target || _target == this || _target == _service || string.IsNullOrWhiteSpace(_role))
            {
                return;
            }
            _service.RoleStateChanged += OnChanged;
            if (_service.IsInitialized)
            {
                OnChanged(_service.ActiveRole, _service.ActiveCamera);
            }
        }

        private void Unsubscribe()
        {
            if (_service)
            {
                _service.RoleStateChanged -= OnChanged;
            }
            if (!_bound)
            {
                return;
            }
            _bound = false;
            if (_target)
            {
                _target.enabled = _previousState;
            }
        }

        public void Bind(CameraService service, string role, Behaviour target)
        {
            if (!service)
            {
                throw new ArgumentNullException(nameof(service));
            }
            if (string.IsNullOrWhiteSpace(role))
            {
                throw new ArgumentException("Expected a role.", nameof(role));
            }
            if (!target)
            {
                throw new ArgumentNullException(nameof(target));
            }
            if (target == this || target == service)
            {
                throw new ArgumentException("The binding cannot control itself or the camera service.", nameof(target));
            }
            Unsubscribe();
            _service = service;
            _role = role;
            _target = target;
            if (isActiveAndEnabled)
            {
                Subscribe();
            }
        }

        private void OnChanged(string role, Camera camera)
        {
            if (_target)
            {
                if (!_bound)
                {
                    _previousState = _target.enabled;
                    _bound = true;
                }
                _target.enabled = role == _role && camera;
            }
        }
    }
}
