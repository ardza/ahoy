using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Ahoy
{
    /// <summary>
    /// Adds the sea to the camera's depth texture once everything has been drawn, so depth of field blurs water by
    /// how far away the water is, not by what lies behind it. Only queued while the lens is in use.
    /// </summary>
    sealed class SeaDepthPass : ScriptableRenderPass
    {
        class Data { public Mesh Mesh; public Material Material; public int Pass; }

        public SeaDepthPass() { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var mesh = SeaSystem.SeaMesh;
            var material = SeaSystem.SeaMaterial;
            if (mesh == null || material == null) return;
            var depth = frame.Get<UniversalResourceData>().cameraDepthTexture;
            // The light renderer keeps depth as a colour copy, which can't be drawn into this way.
            if (!depth.IsValid() || !GraphicsFormatUtility.IsDepthFormat(graph.GetTextureDesc(depth).format)) return;
            using (var builder = graph.AddRasterRenderPass<Data>("Ahoy sea depth", out var data))
            {
                data.Mesh = mesh; data.Material = material; data.Pass = material.FindPass("SeaDepth");
                builder.SetRenderAttachmentDepth(depth, AccessFlags.ReadWrite);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc((Data d, RasterGraphContext ctx) => ctx.cmd.DrawMesh(d.Mesh, Matrix4x4.identity, d.Material, 0, d.Pass));
            }
        }
    }
}
