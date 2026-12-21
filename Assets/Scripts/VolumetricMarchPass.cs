using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Section 25: the URP render pass for ray-marched scattering (Hidden/Dungeon/VolumetricMarch). It marches into a texture at
// 1/resolution of the screen (half or quarter), reading the camera depth texture so the march stops at the first stone,
// then composites over the camera colour before transparents. Queued per camera by VolumetricShafts at the high tier;
// no Renderer asset is changed, so the lower tiers and the mobile pipeline keep the geometry fallback.
public sealed class VolumetricMarchPass : ScriptableRenderPass
{
    readonly Material material;
    static readonly int IdFogTexel=Shader.PropertyToID("_FogTexel");
    public int downsample=2;
    sealed class MarchData{public Material material;}
    sealed class CompositeData{public Material material;public TextureHandle fog;}
    public VolumetricMarchPass(Material material)
    {
        this.material=material;
        renderPassEvent=RenderPassEvent.BeforeRenderingTransparents;
        ConfigureInput(ScriptableRenderPassInput.Depth);
    }
    public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
    {
        if(!material)return;
        var resources=frame.Get<UniversalResourceData>();
        var camera=frame.Get<UniversalCameraData>();
        if(resources.isActiveTargetBackBuffer)return;
        var desc=camera.cameraTargetDescriptor;
        desc.width=Mathf.Max(1,desc.width/Mathf.Max(1,downsample));desc.height=Mathf.Max(1,desc.height/Mathf.Max(1,downsample));
        desc.depthBufferBits=0;desc.msaaSamples=1;desc.graphicsFormat=GraphicsFormat.R16G16B16A16_SFloat;desc.depthStencilFormat=GraphicsFormat.None;
        var fog=UniversalRenderer.CreateRenderGraphTexture(graph,desc,"_VolumetricMarch",false,FilterMode.Bilinear);
        // The composite finds the four scattering texels round each pixel by this.
        material.SetVector(IdFogTexel,new Vector4(1f/desc.width,1f/desc.height,desc.width,desc.height));
        using(var builder=graph.AddRasterRenderPass<MarchData>("Volumetric march",out var data))
        {
            data.material=material;
            if(resources.cameraDepthTexture.IsValid())builder.UseTexture(resources.cameraDepthTexture);
            builder.UseAllGlobalTextures(true);
            builder.SetRenderAttachment(fog,0);
            builder.SetRenderFunc((MarchData d,RasterGraphContext ctx)=>Blitter.BlitTexture(ctx.cmd,new Vector4(1,1,0,0),d.material,0));
        }
        using(var builder=graph.AddRasterRenderPass<CompositeData>("Volumetric composite",out var data))
        {
            data.material=material;data.fog=fog;
            builder.UseTexture(fog);
            if(resources.cameraDepthTexture.IsValid())builder.UseTexture(resources.cameraDepthTexture);
            builder.UseAllGlobalTextures(true);
            builder.SetRenderAttachment(resources.activeColorTexture,0);
            builder.SetRenderFunc((CompositeData d,RasterGraphContext ctx)=>Blitter.BlitTexture(ctx.cmd,d.fog,new Vector4(1,1,0,0),d.material,1));
        }
    }
}
