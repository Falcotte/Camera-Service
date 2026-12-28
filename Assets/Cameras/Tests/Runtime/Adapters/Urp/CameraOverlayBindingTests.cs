using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AngryKoala.Cameras.Tests
{
    public sealed class CameraOverlayBindingTests
    {
        private readonly List<GameObject> _objects = new();
        private Camera _world;
        private Camera _details;
        private Camera _ui;

        [SetUp]
        public void SetUp()
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset)
            {
                Assert.Ignore("The camera stack tests require an active URP asset.");
            }
            _world = CreateCamera("World", CameraRenderType.Base);
            _details = CreateCamera("Details", CameraRenderType.Base);
            _ui = CreateCamera("UI", CameraRenderType.Overlay);
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _objects.Count - 1; index >= 0; index--)
            {
                if (_objects[index])
                {
                    Object.DestroyImmediate(_objects[index]);
                }
            }
            _objects.Clear();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OverlayFollowsRoleAndReplacementInEitherLoadOrder(bool uiFirst)
        {
            if (uiFirst)
            {
                _ui.gameObject.AddComponent<CameraOverlayBinding>();
            }
            CameraService service = CreateService(_world);
            if (!uiFirst)
            {
                _ui.gameObject.AddComponent<CameraOverlayBinding>();
            }
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_world));

            service.RegisterCamera("details", _details);
            service.Activate("details");
            Assert.IsEmpty(Stack(_world));
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_details));

            service.Deregister();
            Assert.IsEmpty(Stack(_details));
            CameraService replacement = CreateService(_world);
            Object.DestroyImmediate(service.gameObject);
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_world));
            Object.DestroyImmediate(replacement.gameObject);
            Assert.IsEmpty(Stack(_world));

            CreateService(_details);
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_details));
        }

        [Test]
        public void LateStackAndReenabledBindingsAttachExactlyOnce()
        {
            var overlay = _ui.gameObject.AddComponent<CameraOverlayBinding>();
            var service = CreateObject("Cameras").AddComponent<CameraService>();
            service.RegisterCamera("world", _world);
            service.Activate("world");
            Assert.IsEmpty(Stack(_world));

            var binding = service.gameObject.AddComponent<CameraStackBinding>();
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_world));
            binding.enabled = false;
            Assert.IsEmpty(Stack(_world));
            binding.enabled = true;
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_world));

            overlay.enabled = false;
            Assert.IsEmpty(Stack(_world));
            overlay.enabled = true;
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_world));
            Object.DestroyImmediate(binding);
            Assert.IsEmpty(Stack(_world));
            service.gameObject.AddComponent<CameraStackBinding>();
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_world));
            Object.DestroyImmediate(overlay);
            Assert.IsEmpty(Stack(_world));
        }

        [Test]
        public void SwitchingAndDisablingLeaveGameOwnedEntriesAlone()
        {
            Camera other = CreateCamera("Other", CameraRenderType.Overlay);
            Stack(_world).Add(other);
            Stack(_world).Add(_ui);
            CameraService service = CreateService(_world);
            var overlay = _ui.gameObject.AddComponent<CameraOverlayBinding>();
            CollectionAssert.AreEqual(new[] { other, _ui }, Stack(_world));

            service.RegisterCamera("details", _details);
            service.Activate("details");
            CollectionAssert.AreEqual(new[] { other, _ui }, Stack(_world));
            CollectionAssert.AreEqual(new[] { _ui }, Stack(_details));
            overlay.enabled = false;
            Assert.IsEmpty(Stack(_details));
            CollectionAssert.AreEqual(new[] { other, _ui }, Stack(_world));
        }

        [Test]
        public void AddingAndRemovingAnotherOverlayPreservesGameCameraOrder()
        {
            CreateService(_world);
            _ui.gameObject.AddComponent<CameraOverlayBinding>();
            Camera gameOverlay = CreateCamera("Game Overlay", CameraRenderType.Overlay);
            Stack(_world).Add(gameOverlay);

            Camera second = CreateCamera("Second UI", CameraRenderType.Overlay);
            var binding = second.gameObject.AddComponent<CameraOverlayBinding>();
            CollectionAssert.AreEqual(new[] { _ui, gameOverlay, second }, Stack(_world));
            binding.enabled = false;
            CollectionAssert.AreEqual(new[] { _ui, gameOverlay }, Stack(_world));
        }

        [Test]
        public void MultipleBindingsAndManualOverlayCanBeRemovedIndependently()
        {
            CameraService service = CreateService(_world);
            var stack = service.GetComponent<CameraStackBinding>();
            var first = _ui.gameObject.AddComponent<CameraOverlayBinding>();
            Camera second = CreateCamera("Second UI", CameraRenderType.Overlay);
            var other = second.gameObject.AddComponent<CameraOverlayBinding>();
            CollectionAssert.AreEqual(new[] { _ui, second }, Stack(_world));

            stack.SetOverlay(_ui);
            CollectionAssert.AreEqual(new[] { _ui, second }, Stack(_world));
            first.enabled = false;
            CollectionAssert.AreEqual(new[] { _ui, second }, Stack(_world));
            stack.SetOverlay(null);
            CollectionAssert.AreEqual(new[] { second }, Stack(_world));
            other.enabled = false;
            Assert.IsEmpty(Stack(_world));
        }

        private CameraService CreateService(Camera camera)
        {
            var host = CreateObject("Cameras");
            host.SetActive(false);
            var service = host.AddComponent<CameraService>();
            host.AddComponent<CameraStackBinding>();
            host.SetActive(true);
            service.RegisterCamera("world", camera);
            service.Activate("world");
            return service;
        }

        private Camera CreateCamera(string name, CameraRenderType type)
        {
            var camera = CreateObject(name).AddComponent<Camera>();
            camera.GetUniversalAdditionalCameraData().renderType = type;
            return camera;
        }

        private GameObject CreateObject(string name)
        {
            var instance = new GameObject(name);
            _objects.Add(instance);
            return instance;
        }

        private static List<Camera> Stack(Camera camera) => camera.GetUniversalAdditionalCameraData().cameraStack;
    }
}
