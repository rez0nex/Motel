using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Motel
{
    // One visible-surface mask shared by the aimed object’s visible parts. No scene material swaps or cloned meshes.
    internal sealed class InteractionOutline : ScriptableRenderPass, IDisposable
    {
        private readonly Camera camera;
        private readonly Material material;
        private readonly List<Draw> draws = new();
        private readonly Dictionary<Renderer, int> submeshes = new();

        private readonly struct Draw
        {
            public readonly Renderer renderer;
            public readonly int count;
            public Draw(Renderer r, int n) { renderer=r; count=n; }
        }

        public InteractionOutline(Camera view)
        {
            camera = view;
            material = CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("MotelInteractionContour"));
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            RenderPipelineManager.beginCameraRendering += Enqueue;
        }

        public void Add(Renderer[] parts)
        {
            foreach (var r in parts)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!submeshes.TryGetValue(r, out int n))
                {
                    if (r is SkinnedMeshRenderer skin && skin.sharedMesh != null) n = skin.sharedMesh.subMeshCount;
                    else if (r.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null) n = filter.sharedMesh.subMeshCount;
                    else n = 0; // No text, sprites, projected decals or particle systems.
                    submeshes.Add(r,n);
                }
                if (n != 0) draws.Add(new Draw(r,n));
            }
        }

        public void Clear() => draws.Clear();
        private void Enqueue(ScriptableRenderContext context, Camera view)
        {
            if (view == camera && draws.Count != 0 && material != null)
                view.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
        }

        private sealed class MaskData { public List<Draw> objects; public Material mat; }
        private sealed class EdgeData { public TextureHandle mask; public Material mat; }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var buffers = frame.Get<UniversalResourceData>();
            var desc = graph.GetTextureDesc(buffers.activeColorTexture);
            desc.name = "Motel visible interactables";
            desc.format = GraphicsFormat.R8_UNorm;
            desc.clearBuffer = true;
            desc.clearColor = Color.clear;
            var mask = graph.CreateTexture(desc);
            using (var pass = graph.AddRasterRenderPass<MaskData>("Motel • visible interaction surfaces",out var data))
            {
                data.objects = draws; data.mat = material;
                pass.SetRenderAttachment(mask,0,AccessFlags.Write);
                pass.SetRenderAttachmentDepth(buffers.activeDepthTexture, AccessFlags.Read);
                pass.SetRenderFunc(static (MaskData d, RasterGraphContext ctx) => {
                    foreach (var item in d.objects)
                        for (int i=0; i<item.count; i++)
                            ctx.cmd.DrawRenderer(item.renderer,d.mat,i,0);
                });
            }
            using (var pass = graph.AddRasterRenderPass<EdgeData>("Motel • thin contour",out var data))
            {
                data.mask = mask; data.mat = material;
                pass.UseTexture(mask,AccessFlags.Read);
                pass.SetRenderAttachment(buffers.activeColorTexture,0,AccessFlags.ReadWrite);
                pass.SetRenderFunc(static (EdgeData d, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd,d.mask,new Vector4(1,1,0,0),d.mat,1));
            }
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            CoreUtils.Destroy(material);
        }
    }
}
