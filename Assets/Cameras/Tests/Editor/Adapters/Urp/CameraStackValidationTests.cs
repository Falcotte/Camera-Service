using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AngryKoala.Cameras.Tests
{
    public sealed class CameraStackValidationTests
    {
        private GameObject _host;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("Cameras");
            _host.SetActive(false);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_host);

        [Test]
        public void StackRequiresBaseDataOnlyForStackedRoles()
        {
            var camera = _host.AddComponent<Camera>();
            var service = _host.AddComponent<CameraService>();
            using var settings = new SerializedObject(service);
            SerializedProperty bindings = settings.FindProperty("_bindings");
            bindings.arraySize = 1;
            SerializedProperty row = bindings.GetArrayElementAtIndex(0);
            row.FindPropertyRelative("Role").stringValue = "world";
            row.FindPropertyRelative("Camera").objectReferenceValue = camera;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsEmpty(CameraSetupValidator.Validate(service));

            var stack = _host.AddComponent<CameraStackBinding>();
            stack.enabled = false;
            Assert.IsEmpty(CameraSetupValidator.Validate(service));
            stack.enabled = true;
            Assert.IsEmpty(CameraSetupValidator.Validate(stack));
            Assert.AreEqual("InvalidBaseCamera", CameraSetupValidator.Validate(service)[0].Code);
            Assert.IsFalse(_host.TryGetComponent<UniversalAdditionalCameraData>(out _));
            var data = _host.AddComponent<UniversalAdditionalCameraData>();
            data.renderType = CameraRenderType.Overlay;
            Assert.AreEqual("InvalidBaseCamera", CameraSetupValidator.Validate(service)[0].Code);
            data.renderType = CameraRenderType.Base;
            Assert.IsEmpty(CameraSetupValidator.Validate(service));
        }

        [Test]
        public void DisabledOverlayAndStackSkipRenderTypeChecks()
        {
            var overlay = _host.AddComponent<CameraOverlayBinding>();
            var stack = _host.AddComponent<CameraStackBinding>();
            stack.SetOverlay(_host.GetComponent<Camera>());
            stack.enabled = false;
            overlay.enabled = false;
            Assert.IsEmpty(CameraSetupValidator.Validate(stack));
            Assert.IsEmpty(CameraSetupValidator.Validate(overlay));
        }

        [Test]
        public void OverlayBindingsCheckRenderTypeWithoutChangingIt()
        {
            var overlay = _host.AddComponent<CameraOverlayBinding>();
            var stack = _host.AddComponent<CameraStackBinding>();
            stack.SetOverlay(_host.GetComponent<Camera>());
            var data = _host.AddComponent<UniversalAdditionalCameraData>();
            data.renderType = CameraRenderType.Base;
            Assert.AreEqual("_overlay", CameraSetupValidator.Validate(stack)[0].Field);
            Assert.AreEqual("InvalidOverlayCamera", CameraSetupValidator.Validate(overlay)[0].Code);
            Assert.AreEqual(CameraRenderType.Base, data.renderType);
            data.renderType = CameraRenderType.Overlay;
            Assert.IsEmpty(CameraSetupValidator.Validate(stack));
            Assert.IsEmpty(CameraSetupValidator.Validate(overlay));
        }
    }
}
