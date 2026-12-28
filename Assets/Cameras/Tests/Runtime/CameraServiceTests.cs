using System.Collections;
using AngryKoala.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AngryKoala.Cameras.Tests
{
    public sealed class CameraServiceTests
    {
        private CameraService _service;
        private Camera _first;
        private Camera _second;

        [SetUp]
        public void SetUp()
        {
            _service = new GameObject("Cameras").AddComponent<CameraService>();
            _first = new GameObject("World").AddComponent<Camera>();
            _second = new GameObject("Details").AddComponent<Camera>();
            _service.RegisterCamera("world", _first);
            _service.RegisterCamera("details", _second);
            _service.Activate("world");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_service.gameObject);
            Object.DestroyImmediate(_first.gameObject);
            Object.DestroyImmediate(_second.gameObject);
        }

        [Test]
        public void DuplicateDoesNotDisableTheActiveCamera()
        {
            var host = new GameObject("Duplicate cameras");
            try
            {
                host.SetActive(false);
                var duplicate = host.AddComponent<CameraService>();
                ConfigureCamera(duplicate, _first, autoRegister: true, initialRole: string.Empty);
                LogAssert.Expect(LogType.Warning,
                    "CameraService is disabled because another ICameraService is already registered.");

                host.SetActive(true);

                Assert.IsFalse(duplicate.enabled);
                Assert.IsTrue(_first.enabled);
                Assert.AreSame(_service, ServiceLocator.Get<ICameraService>());
                Assert.AreSame(_first, _service.ActiveCamera);
                Assert.AreEqual("world", _service.ActiveRole);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RegistrationExposesConfiguredCamera(bool autoRegister)
        {
            var host = new GameObject("Replacement cameras");
            try
            {
                host.SetActive(false);
                var replacement = host.AddComponent<CameraService>();
                ConfigureCamera(replacement, _second, autoRegister, initialRole: "view");
                _service.Deregister();
                Camera observed = null;
                ServiceLocator.WhenRegistered<ICameraService>(service => observed = service.ActiveCamera);

                host.SetActive(true);
                if (!autoRegister)
                {
                    Assert.IsFalse(ServiceLocator.IsRegistered<ICameraService>());
                    replacement.Register();
                }

                Assert.AreSame(_second, observed);
                Assert.IsTrue(_second.enabled);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void SwitchingPreservesValidRoleOnFailure()
        {
            Assert.IsFalse(_service.RegisterCamera("world", _second));
            Assert.IsFalse(_service.Activate("absent"));
            Assert.IsTrue(_first.enabled);
            Assert.IsFalse(_second.enabled);
            string observed = null;
            _service.Changed += (role, camera) => observed = role;
            Assert.IsTrue(_service.Activate("details"));
            Assert.AreEqual("details", observed);
            Assert.IsFalse(_first.enabled);
            Assert.IsTrue(_second.enabled);
            Assert.IsTrue(_service.UnregisterCamera("details"));
            Assert.IsNull(_service.ActiveCamera);
            Assert.IsNull(observed);
        }

        [Test]
        public void MultipleRolesCanShareOnePhysicalCamera()
        {
            Assert.IsTrue(_service.RegisterCamera("cinematic", _first));
            Assert.IsTrue(_first.enabled);
            Assert.IsTrue(_service.Activate("cinematic"));
            Assert.AreSame(_first, _service.ActiveCamera);
            Assert.AreEqual("cinematic", _service.ActiveRole);
        }

        [Test]
        public void BoundsAndLensRespectCameraMode()
        {
            _service.SetBounds(new Bounds(Vector3.zero, Vector3.one * 2f));
            _service.MoveTo(Vector3.one * 4f);
            Assert.AreEqual(Vector3.one, _first.transform.position);
            _service.ZoomTo(45f);
            Assert.AreEqual(45f, _first.fieldOfView, 0.001f);
            _first.orthographic = true;
            _service.ZoomTo(3f);
            Assert.AreEqual(3f, _first.orthographicSize);
            _service.SetBounds(null);
            _service.MoveTo(Vector3.one * 4f);
            Assert.AreEqual(Vector3.one * 4f, _first.transform.position);
        }

        [Test]
        public void ProjectionPreservesDepth()
        {
            var point = new Vector3(1f, 2f, 10f);
            var screen = _service.WorldToScreen(point);
            Assert.Less(Vector3.Distance(point, _service.ScreenToWorld(screen)), 0.001f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RejectedHostBindingLeavesActiveCameraUntouched(bool bindBeforeAwake)
        {
            var host = new GameObject("Duplicate cameras");
            try
            {
                host.SetActive(false);
                var duplicate = host.AddComponent<CameraService>();
                var binding = _service.gameObject.AddComponent<CameraRoleBinding>();
                binding.enabled = bindBeforeAwake;
                binding.Bind(duplicate, "other", _first);
                Assert.IsTrue(_first.enabled);

                LogAssert.Expect(LogType.Warning,
                    "CameraService is disabled because another ICameraService is already registered.");
                host.SetActive(true);
                binding.enabled = true;
                Assert.IsTrue(_first.enabled);

                _service.Activate("details");
                binding.enabled = false;
                Assert.IsFalse(_first.enabled);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [TestCase(true, "")]
        [TestCase(false, "")]
        [TestCase(true, "view")]
        [TestCase(false, "view")]
        public void EarlyBindingWaitsForAcceptedHostAndFollowsItsRoles(bool autoRegister, string initialRole)
        {
            var host = new GameObject("New cameras");
            try
            {
                host.SetActive(false);
                var replacement = host.AddComponent<CameraService>();
                ConfigureCamera(replacement, _second, autoRegister, initialRole);
                var target = _second.gameObject.AddComponent<Light>();
                bool startsWithoutRole = string.IsNullOrEmpty(initialRole);
                target.enabled = startsWithoutRole;
                bool? observed = null;
                replacement.Changed += (_, _) => observed = target.enabled;
                var binding = _service.gameObject.AddComponent<CameraRoleBinding>();
                binding.Bind(replacement, "view", target);
                Assert.AreEqual(startsWithoutRole, target.enabled);
                if (autoRegister)
                {
                    _service.Deregister();
                }

                host.SetActive(true);
                if (startsWithoutRole)
                {
                    Assert.IsNull(observed);
                    Assert.IsFalse(target.enabled);
                    replacement.Activate("view");
                }
                Assert.AreEqual(true, observed);
                Assert.IsTrue(target.enabled);
                replacement.UnregisterCamera("view");
                Assert.AreEqual(false, observed);
                Assert.IsFalse(target.enabled);
                binding.enabled = false;
                Assert.AreEqual(startsWithoutRole, target.enabled);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void RoleBindingFollowsSwitchesAndRestoresOriginalState()
        {
            var target = _second.gameObject.AddComponent<Light>();
            target.enabled = true;
            var binding = _service.gameObject.AddComponent<CameraRoleBinding>();
            bool? observed = null;
            _service.Changed += (_, _) => observed = target.enabled;
            binding.Bind(_service, "details", target);
            Assert.IsFalse(target.enabled);
            _service.Activate("details");
            Assert.AreEqual(true, observed);
            Assert.IsTrue(target.enabled);
            _service.Activate("world");
            Assert.AreEqual(false, observed);
            Assert.IsFalse(target.enabled);
            binding.enabled = false;
            Assert.IsTrue(target.enabled);
        }

        [UnityTest]
        public IEnumerator SwitchingStopsShakeAndMotion()
        {
            _service.Shake(2f, 10f);
            _service.ZoomTo(40f, 10f);
            yield return null;
            _service.Activate("details");
            Assert.Less(_first.transform.position.magnitude, 0.0001f);
            _service.MoveTo(Vector3.forward, 0.001f);
            _service.ZoomTo(35f, 0.001f);
            yield return new WaitForSecondsRealtime(0.05f);
            Assert.AreEqual(Vector3.forward, _second.transform.position);
            Assert.AreEqual(35f, _second.fieldOfView, 0.001f);
        }

        private static void ConfigureCamera(CameraService service, Camera camera, bool autoRegister, string initialRole)
        {
            var fields = new CameraFields(camera, autoRegister, initialRole);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fields), service);
        }

        [System.Serializable]
        private sealed class CameraFields
        {
            [SerializeField] private bool _autoRegister;
            [SerializeField] private string _initialRole;
            [SerializeField] private Binding[] _bindings;

            public CameraFields(Camera camera, bool autoRegister, string initialRole)
            {
                _autoRegister = autoRegister;
                _initialRole = initialRole;
                _bindings = new[] { new Binding { Role = "view", Camera = camera } };
            }

            [System.Serializable]
            private sealed class Binding
            {
                public string Role;
                public Camera Camera;
            }
        }
    }
}
