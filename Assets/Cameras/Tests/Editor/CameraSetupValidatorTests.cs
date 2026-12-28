using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AngryKoala.Cameras.Tests
{
    public sealed class CameraSetupValidatorTests
    {
        private CameraService _service;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            var host = new GameObject("Cameras");
            _service = host.AddComponent<CameraService>();
            _camera = host.AddComponent<Camera>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_service.gameObject);

        [Test]
        public void RuntimeRegistrationNeedsNoSerializedRoles()
        {
            Assert.IsEmpty(CameraSetupValidator.Validate(_service));
            var binding = _service.gameObject.AddComponent<CameraRoleBinding>();
            binding.Bind(_service, "runtime", _camera);
            Assert.IsEmpty(CameraSetupValidator.Validate(binding));
        }

        [Test]
        public void CaseSensitiveRolesCanShareOneCamera()
        {
            Configure("World", "world", "World");
            Assert.IsEmpty(CameraSetupValidator.Validate(_service));
            Assert.IsTrue(_camera.enabled);
            Assert.IsNull(_service.ActiveRole);
        }

        [Test]
        public void BadBindingsReportSerializedFieldsAndPreserveSettings()
        {
            Configure("World", "world", "world", " ");
            using var settings = new SerializedObject(_service);
            settings.FindProperty("_bindings").GetArrayElementAtIndex(0)
                .FindPropertyRelative("Camera").objectReferenceValue = null;
            settings.ApplyModifiedPropertiesWithoutUndo();
            string before = EditorJsonUtility.ToJson(_service);
            var issues = CameraSetupValidator.Validate(_service);
            Assert.AreEqual(4, issues.Count);
            Assert.AreEqual("_bindings.Array.data[0].Camera", issues[0].Field);
            Assert.AreEqual("_bindings.Array.data[1].Role", issues[1].Field);
            Assert.AreEqual("DuplicateRole", issues[1].Code);
            Assert.AreEqual("_bindings.Array.data[2].Role", issues[2].Field);
            Assert.AreEqual("_initialRole", issues[3].Field);
            Assert.AreEqual(MessageType.Error, issues[3].Severity);
            Assert.AreEqual(before, EditorJsonUtility.ToJson(_service));
        }

        [Test]
        public void EmptyRoleBindingWarnsUntilBoundAtRuntime()
        {
            var binding = _service.gameObject.AddComponent<CameraRoleBinding>();
            var issues = CameraSetupValidator.Validate(binding);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(MessageType.Warning, issues[0].Severity);
            Assert.AreEqual("UnconfiguredRoleBinding", issues[0].Code);
            binding.Bind(_service, "world", _camera);
            Assert.IsEmpty(CameraSetupValidator.Validate(binding));
        }

        [Test]
        public void PartialRoleBindingRequiresServiceRoleAndIndependentTarget()
        {
            var binding = _service.gameObject.AddComponent<CameraRoleBinding>();
            using var settings = new SerializedObject(binding);
            settings.FindProperty("_target").objectReferenceValue = _camera;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var issues = CameraSetupValidator.Validate(binding);
            Assert.AreEqual(2, issues.Count);
            Assert.AreEqual("_service", issues[0].Field);
            Assert.AreEqual("_role", issues[1].Field);
            Assert.AreEqual(MessageType.Error, issues[0].Severity);
            Assert.AreEqual(MessageType.Error, issues[1].Severity);
            binding.Bind(_service, "world", _camera);
            settings.Update();
            foreach (Behaviour invalid in new Behaviour[] { binding, _service })
            {
                settings.FindProperty("_target").objectReferenceValue = invalid;
                settings.ApplyModifiedPropertiesWithoutUndo();
                issues = CameraSetupValidator.Validate(binding);
                Assert.AreEqual(1, issues.Count);
                Assert.AreEqual("InvalidTarget", issues[0].Code);
                Assert.AreEqual(MessageType.Error, issues[0].Severity);
            }
        }

        private void Configure(string initialRole, params string[] roles)
        {
            using var settings = new SerializedObject(_service);
            settings.FindProperty("_initialRole").stringValue = initialRole;
            SerializedProperty bindings = settings.FindProperty("_bindings");
            bindings.arraySize = roles.Length;
            for (int index = 0; index < roles.Length; index++)
            {
                SerializedProperty row = bindings.GetArrayElementAtIndex(index);
                row.FindPropertyRelative("Role").stringValue = roles[index];
                row.FindPropertyRelative("Camera").objectReferenceValue = _camera;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
