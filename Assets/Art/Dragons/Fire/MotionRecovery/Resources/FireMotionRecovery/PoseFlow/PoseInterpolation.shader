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
                // Pick one source for the whole draw. Occluded limbs never leave a translucent second copy.
                bool useFirst = t < .5;
                float fraction = useFirst ? t : 1 - t;
                float4 flow = SampleFlow(uv);
                float2 initial = useFirst ? flow.xy : flow.zw;
                float2 source = uv - fraction * initial;
                float4 refined = SampleFlow(source);
                float2 displacement = useFirst ? refined.xy : refined.zw;

                // If matching forward and back lands far from the source, reduce the deformation
                // at that occlusion rather than pulling bright stray pixels across the silhouette.
                float4 reverse = SampleFlow(source + displacement);
                float2 opposite = useFirst ? reverse.zw : reverse.xy;
                float mismatch = length(displacement + opposite);
                float strength = 1 - smoothstep(.025, .095, mismatch);
                float4 color = SamplePose(uv - fraction * displacement * strength, useFirst ? _FromRect : _ToRect);
                return color * float4(_PoseTint.rgb * _PoseTint.a, _PoseTint.a);
            }
            ENDCG
        }
    }
}
