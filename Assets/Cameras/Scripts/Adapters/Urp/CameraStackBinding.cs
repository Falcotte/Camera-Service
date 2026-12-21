using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AngryKoala.Cameras
{
    [RequireComponent(typeof(CameraService))]
    public sealed class CameraStackBinding : MonoBehaviour
    {
        [SerializeField] private Camera _overlay = null;
        public Camera Overlay => _overlay;

        private CameraService _service;
        private UniversalAdditionalCameraData _owner;

        private void OnEnable()
        {
            _service = GetComponent<CameraService>();
            _service.Changed += OnChanged;
            OnChanged(_service.ActiveRole, _service.ActiveCamera);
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
            Detach();
            _overlay = overlay;
            if (isActiveAndEnabled && _service)
            {
                OnChanged(_service.ActiveRole, _service.ActiveCamera);
            }
        }

        private void OnChanged(string role, Camera camera)
        {
            Detach();
            if (!camera || !_overlay)
            {
                return;
            }
            if (camera == _overlay ||
                !camera.TryGetComponent(out UniversalAdditionalCameraData baseData) ||
                baseData.renderType != CameraRenderType.Base ||
                !_overlay.TryGetComponent(out UniversalAdditionalCameraData overlayData) ||
                overlayData.renderType != CameraRenderType.Overlay)
            {
                Debug.LogError("Configure distinct URP Base and Overlay cameras.", this);
                return;
            }
            var stack = baseData.cameraStack;
            if (stack == null)
            {
                Debug.LogError("This renderer does not support a camera stack.", this);
                return;
            }
            if (!stack.Contains(_overlay))
            {
                stack.Add(_overlay);
                _owner = baseData;
            }
        }

        private void Detach()
        {
            if (_owner && _owner.renderType == CameraRenderType.Base)
            {
                _owner.cameraStack?.Remove(_overlay);
            }
            _owner = null;
        }
    }
}
