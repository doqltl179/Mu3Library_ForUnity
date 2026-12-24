using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Mu3Library.URP.ScreenEffect.Effects
{
    public abstract class ScreenPassBase : ScriptableRenderPass, IDisposable
    {
        protected abstract string _shaderPath { get; }

        private Shader m_shader = null;
        private bool m_isShaderMissing = false;
        protected Shader _shader
        {
            get
            {
                if (m_shader == null && !m_isShaderMissing)
                {
                    m_shader = ScreenEffectShaders.Find(_shaderPath);

                    if (m_shader == null)
                    {
                        // A pass looks for its shader once: the material is asked for on every frame,
                        // for every active effect and camera, so a shader loaded later needs a new pass.
                        m_isShaderMissing = true;
                        ScreenEffectShaders.ReportMissing(_shaderPath);
                    }
                }

                return m_shader;
            }
        }

        private Material m_material = null;
        protected Material _material
        {
            get
            {
                if (_shader != null && m_material == null)
                {
                    m_material = CoreUtils.CreateEngineMaterial(_shader);
                }

                return m_material;
            }
        }

        private bool m_isLateEventReported = false;



        public void Dispose()
        {
            if (m_material != null)
            {
                CoreUtils.Destroy(m_material);
                m_material = null;
            }

            OnDispose();
        }

        protected virtual void OnDispose()
        {

        }

        /// <summary>
        /// Draws the camera's image through <see cref="_material"/>, whose properties the pass sets first.
        /// Once the image is on the screen, as at <see cref="RenderPassEvent.AfterRendering"/> on a single camera or the
        /// last one of a stack, a pass can no longer read it: nothing is drawn, with a warning the first time.
        /// </summary>
        protected void BlitCameraColor(RenderGraph renderGraph, ContextContainer frameData, string passName)
        {
            var resourceData = frameData.Get<UniversalResourceData>();
            if (resourceData.isActiveTargetBackBuffer)
            {
                ReportLateEvent();
                return;
            }

            TextureHandle source = resourceData.activeColorTexture;

            var destinationDesc = renderGraph.GetTextureDesc(source);
            destinationDesc.name = passName;
            destinationDesc.clearBuffer = false;

            TextureHandle destination = renderGraph.CreateTexture(destinationDesc);

            RenderGraphUtils.BlitMaterialParameters para = new(source, destination, _material, 0);
            renderGraph.AddBlitPass(para, passName: passName);

            // The next camera of a stack goes on from the texture post-processing wrote, whatever cameraColor is by then.
            if (renderPassEvent >= RenderPassEvent.AfterRenderingPostProcessing && !frameData.Get<UniversalCameraData>().resolveFinalTarget)
            {
                renderGraph.AddBlitPass(destination, source, Vector2.one, Vector2.zero, passName: "Copy To Stack Color");
                return;
            }

            resourceData.cameraColor = destination;
        }

        private void ReportLateEvent()
        {
            if (m_isLateEventReported)
            {
                return;
            }

            m_isLateEventReported = true;
            Debug.LogWarning($"** {GetType().Name} ** drew nothing at {renderPassEvent}: the image is already on the screen. Use {nameof(RenderPassEvent.AfterRenderingPostProcessing)} or an earlier event.");
        }
    }
}