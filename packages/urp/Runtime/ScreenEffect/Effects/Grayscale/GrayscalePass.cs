using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Mu3Library.URP.ScreenEffect.Effects.Grayscale
{
    public class GrayscalePass : ScreenPassBase
    {
        protected override string _shaderPath => "Hidden/Mu3Library/Grayscale";

        public static float WeightMin => 0f;
        public static float WeightMax => 1f;
        private ClampedFloatParameter _weight = new ClampedFloatParameter(1f, WeightMin, WeightMax);

        private static readonly int WeightId = Shader.PropertyToID("_Weight");



        public GrayscalePass()
        {
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (_material == null)
            {
                return;
            }

            _material.SetFloat(WeightId, _weight.value);

            BlitCameraColor(renderGraph, frameData, "Grayscale");
        }

        public void SetWeight(float weight) => _weight.value = weight;
    }
}