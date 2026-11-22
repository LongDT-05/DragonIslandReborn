Shader "DragonIsland/FirePoseInterpolation"
{
    Properties
    {
        [PerRendererData] _MainTex ("Pose atlas", 2D) = "white" {}
        [PerRendererData] _FlowTex ("Displacement atlas", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _FlowTex;
            float4 _FromRect, _ToRect, _FlowRect, _PoseTint;
            float _PoseProgress;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float4 SampleFlow(float2 uv)
            {
                float4 field = (tex2D(_FlowTex, _FlowRect.xy + saturate(uv) * _FlowRect.zw) * 2 - 1) * .45;
                return field * float4(1, -1, 1, -1);
            }

            float4 SamplePose(float2 uv, float4 rect)
            {
                float2 inside = step(0, uv) * step(uv, 1);
                float4 color = tex2D(_MainTex, rect.xy + saturate(uv) * rect.zw);
                color.a *= inside.x * inside.y;
                color.rgb *= color.a;
                return color;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = (i.uv - _FromRect.xy) / _FromRect.zw;
                float t = _PoseProgress;
                float4 motion = SampleFlow(uv);
                float2 a = uv - t * SampleFlow(uv - t * motion.xy).xy;
                float2 b = uv - (1 - t) * SampleFlow(uv - (1 - t) * motion.zw).zw;
                float4 first = SamplePose(a, _FromRect);
                float4 second = SamplePose(b, _ToRect);
                float4 color = lerp(first, second, t);
                // Tighten contours only where the two warped silhouettes disagree.
                float trim = .45 * 4 * t * (1 - t) * abs(first.a - second.a);
                float alpha = saturate((color.a - trim) / (1 - trim));
                color.rgb *= alpha / max(color.a, 1e-6);
                color.a = alpha;
                return color * float4(_PoseTint.rgb * _PoseTint.a, _PoseTint.a);
            }
            ENDCG
        }
    }
}
