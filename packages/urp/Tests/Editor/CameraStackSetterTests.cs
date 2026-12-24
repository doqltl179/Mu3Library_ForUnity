using System.Collections.Generic;
using System.Text.RegularExpressions;
using Mu3Library.URP.Cam;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Mu3Library.URP.Tests
{
    public class CameraStackSetterTests
    {
        private readonly List<GameObject> _objects = new();

        private Camera _root;
        private List<Camera> Stack => _root.GetUniversalAdditionalCameraData().cameraStack;



        [SetUp]
        public void SetUp()
        {
            _root = CreateCamera("Root");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _objects)
            {
                Object.DestroyImmediate(go);
            }

            _objects.Clear();
        }

        private Camera CreateCamera(string name)
        {
            GameObject go = new GameObject(name);
            _objects.Add(go);

            return go.AddComponent<Camera>();
        }

        [Test]
        public void SetCameraStackAsFirst_FromAnEmptyStack_PutsEachCameraInFrontQuietly()
        {
            Camera first = CreateCamera("First");
            Camera second = CreateCamera("Second");

            CameraStackSetter.SetCameraStackAsFirst(_root, first);
            CollectionAssert.AreEqual(new[] { first }, Stack);
            Assert.AreEqual(CameraRenderType.Overlay, first.GetUniversalAdditionalCameraData().renderType);

            CameraStackSetter.SetCameraStackAsFirst(_root, second);
            CollectionAssert.AreEqual(new[] { second, first }, Stack);

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SetCameraStack_IndexAtTheEnd_AddsQuietly()
        {
            Camera first = CreateCamera("First");
            Camera last = CreateCamera("Last");

            CameraStackSetter.SetCameraStack(_root, first);
            CameraStackSetter.SetCameraStack(_root, last, 1);

            CollectionAssert.AreEqual(new[] { first, last }, Stack);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SetCameraStack_IndexPastTheEnd_WarnsAndAddsLast()
        {
            Camera first = CreateCamera("First");
            Camera last = CreateCamera("Last");
            CameraStackSetter.SetCameraStack(_root, first);

            LogAssert.Expect(LogType.Warning, new Regex("Stack index is out of range. stackCount: 1, index: 2"));
            CameraStackSetter.SetCameraStack(_root, last, 2);

            CollectionAssert.AreEqual(new[] { first, last }, Stack);
        }
    }
}
