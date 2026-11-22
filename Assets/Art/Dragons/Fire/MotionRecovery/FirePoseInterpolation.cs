using System;
using System.Collections.Generic;
using UnityEngine;

namespace DragonIslandReborn.Art.FireDragon
{
    internal sealed class FirePoseInterpolation
    {
        const string ResourceRoot = "FireMotionRecovery/PoseFlow/";
        const int Tile = 160;
        const int Pitch = Tile + 2;
        const int Columns = 4;
        static readonly int FlowTexture = Shader.PropertyToID("_FlowTex");
        static readonly int FlowRect = Shader.PropertyToID("_FlowRect");
        static readonly int FromRect = Shader.PropertyToID("_FromRect");
        static readonly int ToRect = Shader.PropertyToID("_ToRect");
        static readonly int Progress = Shader.PropertyToID("_PoseProgress");
        static readonly int Tint = Shader.PropertyToID("_PoseTint");
        static readonly Dictionary<string, Texture2D> FlowTextures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        static Material interpolationMaterial;
        static bool lookedForShader;
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        readonly Material fallback;
        readonly SpriteRenderer renderer;

        internal FirePoseInterpolation(SpriteRenderer renderer)
        {
            this.renderer = renderer;
            fallback = renderer.sharedMaterial;
        }

        internal bool IsInterpolating => interpolationMaterial != null && renderer.sharedMaterial == interpolationMaterial;

        internal void Draw(FireMotionSheet.Clip clip, Sprite frame, FireMotionSheet.PoseBlend pose, Color tint)
        {
            if (renderer.sprite != frame) renderer.sprite = frame;
            if (pose.Weight <= 0f || !TryApply(clip, frame, pose, tint))
            {
                if (renderer.sharedMaterial != fallback)
                {
                    renderer.sharedMaterial = fallback;
                    renderer.SetPropertyBlock(null);
                }
                renderer.color = tint;
            }
        }

        bool TryApply(FireMotionSheet.Clip clip, Sprite frame, FireMotionSheet.PoseBlend pose, Color tint)
        {
            if (!lookedForShader)
            {
                lookedForShader = true;
                var shader = Resources.Load<Shader>(ResourceRoot + "PoseInterpolation");
                if (shader != null && shader.isSupported)
                    interpolationMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (interpolationMaterial == null) return false;
            if (!FlowTextures.TryGetValue(clip.name, out var flow))
            {
                flow = Resources.Load<Texture2D>(ResourceRoot + "flow_" + clip.name);
                FlowTextures.Add(clip.name, flow);
            }

            int x = pose.Segment % Columns * Pitch + 1;
            int y = flow != null ? flow.height - (pose.Segment / Columns * Pitch + 1 + Tile) : -1;
            if (flow == null || y < 0 || x + Tile > flow.width) return false;

            var next = FireMotionSheet.GetFrame(clip, pose.Next);
            if (next == null) return false;
            if (renderer.sharedMaterial != interpolationMaterial)
                renderer.sharedMaterial = interpolationMaterial;
            properties.SetTexture(FlowTexture, flow);
            properties.SetVector(FlowRect, new Vector4((x + .5f) / flow.width, (y + .5f) / flow.height,
                (Tile - 1f) / flow.width, (Tile - 1f) / flow.height));
            properties.SetVector(FromRect, NormalizedRect(frame));
            properties.SetVector(ToRect, NormalizedRect(next));
            properties.SetFloat(Progress, pose.Weight);
            properties.SetColor(Tint, tint);
            renderer.SetPropertyBlock(properties);
            return true;
        }

        static Vector4 NormalizedRect(Sprite sprite)
        {
            Rect rect = sprite.rect;
            var texture = sprite.texture;
            return new Vector4(rect.x / texture.width, rect.y / texture.height,
                rect.width / texture.width, rect.height / texture.height);
        }
    }
}
