using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

public class FogRenderPass : ScriptableRendererFeature
{
    class FogPass : ScriptableRenderPass
    {
        Material material;

        public FogPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            // Tell URP we need the depth texture generated before this pass
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public void Setup(Material mat)
        {
            material = mat;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameContext)
        {
            if (material == null) return;

            UniversalResourceData resourceData = frameContext.Get<UniversalResourceData>();

            TextureHandle source = resourceData.activeColorTexture;
            TextureHandle depth = resourceData.cameraDepthTexture;

            if (!source.IsValid())
            {
                Debug.LogError("[FogPass] Active color texture is not valid.");
                return;
            }

            if (!depth.IsValid())
            {
                Debug.LogError("[FogPass] Camera depth texture is not valid. Enable Depth Texture on your URP asset or camera.");
                return;
            }

            // RenderGraph blit: source -> temp -> source (no read/write same target)
            var desc = renderGraph.GetTextureDesc(source);
            desc.name = "_TempFogTexture";
            desc.clearBuffer = false;
            TextureHandle tempHandle = renderGraph.CreateTexture(desc);

            // Pass 1: apply fog material into temp
            RenderGraphUtils.BlitMaterialParameters fogParams = new(source, tempHandle, material, 0);
            renderGraph.AddBlitPass(fogParams, passName: "Fog Blit");

            // Pass 2: copy temp back to active color
            renderGraph.AddBlitPass(tempHandle, source, Vector2.one, Vector2.zero, passName: "Fog Copy Back");
        }
    }

    public Material fogMaterial;
    FogPass pass;

    public override void Create()
    {
        pass = new FogPass();
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (fogMaterial == null) return;

        pass.Setup(fogMaterial);
        renderer.EnqueuePass(pass);
    }
}