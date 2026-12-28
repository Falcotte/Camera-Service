using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AngryKoala.Cameras
{
    [RequireComponent(typeof(CameraService))]
    public sealed class CameraStackBinding : MonoBehaviour
    {
        [SerializeField] private Camera _overlay = null;
        public Camera Overlay => _overlay;

        internal static event Action Enabled;

        private readonly List<Camera> _overlays = new();
        private readonly List<Camera> _ownedEntries = new();
        private CameraService _service;
        private UniversalAdditionalCameraData _owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Enabled = null;

        private void OnEnable()
        {
            _service = GetComponent<CameraService>();
            _service.Changed += OnChanged;
            Refresh();

            // A service created at runtime can register before its stack binding is added.
            if (Enabled == null)
            {
                return;
            }
            foreach (Action listener in Enabled.GetInvocationList())
            {
                try
                {
                    listener.Invoke();
                }
                catch (Exception exception)
                {
                    var target = listener.Target as UnityEngine.Object;
                    Debug.LogError("Camera overlay binding failed.", target);
                    Debug.LogException(exception, target);
                }
            }
        }

        private void OnDisable()
        {
            if (_service)
            {
                _service.Changed -= OnChanged;
            }
            Detach();
        }

        public void SetOverlay(Camera overlay)
        {
            _overlay = overlay;
            Refresh();
        }

        internal void AddOverlay(Camera overlay)
        {
            if (overlay && !_overlays.Contains(overlay))
            {
                _overlays.Add(overlay);
                Refresh();
            }
        }

        internal void RemoveOverlay(Camera overlay)
        {
            if (_overlays.Remove(overlay))
            {
                Refresh();
            }
        }

        private void OnChanged(string role, Camera camera) => Refresh();

        private void Refresh()
        {
            if (!isActiveAndEnabled || !_service || !_service.ActiveCamera || (!_overlay && _overlays.Count == 0))
            {
                Detach();
                return;
            }

            Camera camera = _service.ActiveCamera;
            if (!camera.TryGetComponent(out UniversalAdditionalCameraData baseData) ||
                baseData.renderType != CameraRenderType.Base)
            {
                Detach();
                Debug.LogError("Configure distinct URP Base and Overlay cameras.", this);
                return;
            }
            var stack = baseData.cameraStack;
            if (stack == null)
            {
                Detach();
                Debug.LogError("This renderer does not support a camera stack.", this);
                return;
            }

            if (_owner != baseData)
            {
                Detach();
                _owner = baseData;
            }
            else
            {
                RemoveStaleEntries(stack);
            }
            Attach(stack, _overlay);
            foreach (Camera overlay in _overlays)
            {
                Attach(stack, overlay);
            }
        }

        private void RemoveStaleEntries(List<Camera> stack)
        {
            // Keep surviving overlays in place relative to game-owned cameras.
            for (int index = _ownedEntries.Count - 1; index >= 0; index--)
            {
                Camera overlay = _ownedEntries[index];
                if (overlay && (overlay == _overlay || _overlays.Contains(overlay)) && stack.Contains(overlay))
                {
                    continue;
                }
                stack.Remove(overlay);
                _ownedEntries.RemoveAt(index);
            }
        }

        private void Attach(List<Camera> stack, Camera overlay)
        {
            if (!overlay)
            {
                return;
            }
            if (!overlay.TryGetComponent(out UniversalAdditionalCameraData overlayData) ||
                overlayData.renderType != CameraRenderType.Overlay)
            {
                if (_ownedEntries.Remove(overlay))
                {
                    stack.Remove(overlay);
                }
                Debug.LogError("Configure distinct URP Base and Overlay cameras.", this);
                return;
            }
            if (!stack.Contains(overlay))
            {
                stack.Add(overlay);
                _ownedEntries.Add(overlay);
            }
        }

        private void Detach()
        {
            if (_owner && _owner.renderType == CameraRenderType.Base && _ownedEntries.Count > 0)
            {
                var stack = _owner.cameraStack;
                foreach (Camera overlay in _ownedEntries)
                {
                    stack?.Remove(overlay);
                }
            }
            _ownedEntries.Clear();
            _owner = null;
        }
    }
}
