using System.Collections.Generic;
using System.Text.RegularExpressions;
using Mu3Library.URP.Cam;
using Mu3Library.URP.ScreenEffect;
using Mu3Library.URP.ScreenEffect.Effects.Grayscale;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Mu3Library.URP.Tests
{
    public class ScreenEffectRenderTests
    {
        public enum Setup
        {
            SingleCamera,
            StackBase,
            StackMiddle,
            StackLast,
        }

        private const int Size = 16;

        private readonly List<Object> _objects = new();

        private ScreenEffectManager _manager;
        private IScreenEffect _effect;
        private bool _allowAsyncCompilation;



        [SetUp]
        public void SetUp()
        {
            _manager = new ScreenEffectManager();

            // Otherwise a shader's first draw in an open Editor can show the placeholder instead.
            _allowAsyncCompilation = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
        }

        [TearDown]
        public void TearDown()
        {
            ShaderUtil.allowAsyncCompilation = _allowAsyncCompilation;

            _manager.UnregisterEffect(_effect, true);
            _manager.Dispose();

            foreach (Object obj in _objects)
            {
                Object.DestroyImmediate(obj);
            }

            _objects.Clear();
        }

        [TestCase(RenderPassEvent.BeforeRenderingPostProcessing, Setup.SingleCamera)]
        [TestCase(RenderPassEvent.BeforeRenderingPostProcessing, Setup.StackBase)]
        [TestCase(RenderPassEvent.BeforeRenderingPostProcessing, Setup.StackMiddle)]
        [TestCase(RenderPassEvent.BeforeRenderingPostProcessing, Setup.StackLast)]
        [TestCase(RenderPassEvent.AfterRenderingPostProcessing, Setup.SingleCamera)]
        [TestCase(RenderPassEvent.AfterRenderingPostProcessing, Setup.StackBase)]
        [TestCase(RenderPassEvent.AfterRenderingPostProcessing, Setup.StackMiddle)]
        [TestCase(RenderPassEvent.AfterRenderingPostProcessing, Setup.StackLast)]
        [TestCase(RenderPassEvent.AfterRendering, Setup.StackBase)]
        public void Grayscale_ShowsInTheImage(RenderPassEvent renderPassEvent, Setup setup)
        {
            Camera camera = CreateCameras(setup, renderPassEvent);

            _effect.SetActive(false);
            Assert.IsFalse(IsGray(Render(camera)), "The image is gray without the effect.");

            _effect.SetActive(true);
            Assert.IsTrue(IsGray(Render(camera)), "The effect does not show in the image.");
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(Setup.SingleCamera)]
        [TestCase(Setup.StackLast)]
        public void Grayscale_AfterTheImageIsOnTheScreen_DrawsNothingAndWarnsOnce(Setup setup)
        {
            Camera camera = CreateCameras(setup, RenderPassEvent.AfterRendering);
            _effect.SetActive(true);

            LogAssert.Expect(LogType.Warning, new Regex("GrayscalePass .* drew nothing at AfterRendering"));
            Assert.IsFalse(IsGray(Render(camera)));
            Assert.IsFalse(IsGray(Render(camera)));
            LogAssert.NoUnexpectedReceived();
        }

        // The base camera, which renders its whole stack, with the effect on the camera the setup names.
        private Camera CreateCameras(Setup setup, RenderPassEvent renderPassEvent)
        {
            Camera root = CreateCamera("Base");
            Camera target = root;

            if (setup != Setup.SingleCamera)
            {
                Camera middle = CreateCamera("Middle");
                Camera last = CreateCamera("Last");
                CameraStackSetter.SetCameraStack(root, middle);
                CameraStackSetter.SetCameraStack(root, last);

                if (setup != Setup.StackBase)
                {
                    target = setup == Setup.StackMiddle ? middle : last;
                }
            }

            RenderTexture image = new RenderTexture(Size, Size, 24);
            _objects.Add(image);
            root.targetTexture = image;

            _effect = _manager.RegisterEffect<GrayscaleEffect>(camera => camera == target);
            _effect.SetRenderPassEvent(renderPassEvent);

            return root;
        }

        private Camera CreateCamera(string name)
        {
            GameObject go = new GameObject(name);
            _objects.Add(go);

            Camera camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.red;
            camera.cullingMask = 0;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            return camera;
        }

        private Color Render(Camera camera)
        {
            camera.Render();

            Texture2D copy = new Texture2D(Size, Size);
            _objects.Add(copy);

            RenderTexture.active = camera.targetTexture;
            copy.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = null;

            return copy.GetPixel(Size / 2, Size / 2);
        }

        private static bool IsGray(Color color)
        {
            return Mathf.Abs(color.r - color.g) < 0.05f && Mathf.Abs(color.g - color.b) < 0.05f;
        }
    }
}
