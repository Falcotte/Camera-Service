using System;
using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.Cameras
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraOverlayBinding : MonoBehaviour
    {
        private Camera _camera;
        private CameraStackBinding _stack;

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();
            ServiceLocator.OnServiceRegistered += OnServiceChanged;
            ServiceLocator.OnServiceDeregistered += OnServiceChanged;
            CameraStackBinding.Enabled += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            ServiceLocator.OnServiceRegistered -= OnServiceChanged;
            ServiceLocator.OnServiceDeregistered -= OnServiceChanged;
            CameraStackBinding.Enabled -= Refresh;
            Detach();
        }

        private void Refresh()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            CameraStackBinding stack = null;
            if (ServiceLocator.TryGet<ICameraService>(out var service) && service is CameraService cameras)
            {
                cameras.TryGetComponent(out stack);
            }
            if (ReferenceEquals(stack, _stack))
            {
                return;
            }

            Detach();
            _stack = stack;
            if (_stack)
            {
                _stack.AddOverlay(_camera);
            }
        }

        private void Detach()
        {
            if (_stack)
            {
                _stack.RemoveOverlay(_camera);
            }
            _stack = null;
        }

        private void OnServiceChanged(Type type, IService service)
        {
            if (type == typeof(ICameraService))
            {
                Refresh();
            }
        }
    }
}
