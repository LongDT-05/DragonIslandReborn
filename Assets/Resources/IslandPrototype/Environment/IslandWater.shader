Shader "DragonIsland/IslandWater"
{
    Properties
    {
        _MainTex ("Island foreground", 2D) = "white" {}
        _Ocean ("Shared ocean", 2D) = "white" {}
        _ForegroundMask ("Island coverage", 2D) = "white" {}
        _ShoreData ("Shallows, foam, contact, detail", 2D) = "black" {}
        _ShoreEnabled ("Use shoreline detail", Float) = 0
        _WaterMask ("Ocean, depth, falls, pool", 2D) = "black" {}
        _WaveDetail ("Water surface detail", 2D) = "gray" {}
        _SkyHorizon ("Sky and distant archipelago", 2D) = "white" {}
        _Moon ("Moon disk", 2D) = "black" {}
        _HorizonIsland ("Island silhouette in front of the horizon", 2D) = "black" {}
        _WindClouds ("Cloud sprite atlas", 2D) = "black" {}
        _GoldenTree ("Golden canopy", 2D) = "black" {}
        _Boat ("Moored boat", 2D) = "black" {}
        _EggNest ("Nest without baked egg", 2D) = "black" {}
        _EggNestRect ("Egg nest rectangle", Vector) = (0,0,0,0)
        _TreeRect ("Canopy rectangle", Vector) = (0,0,0,0)
        _BoatRect ("Boat rectangle", Vector) = (0,0,0,0)
        _Harbor ("Harbor center and radius", Vector) = (0,0,0,0)
        _UpperFall ("Upper fall center and radius", Vector) = (0,0,0,0)
        _LowerFall ("Lower fall center and radius", Vector) = (0,0,0,0)
        _Phase ("Loop phase", Float) = 0
        _Weather ("Weather phase", Float) = 0
        _CloudPhase ("Crossing phase", Float) = 0
        _Lighting ("Night, sun position, moon position, twilight", Vector) = (0,.5,0,0)
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Ocean;
            sampler2D _ForegroundMask;
            sampler2D _ShoreData;
            sampler2D _WaterMask;
            sampler2D _WaveDetail;
            sampler2D _SkyHorizon;
            sampler2D _Moon;
            sampler2D _HorizonIsland;
            sampler2D _WindClouds;
            sampler2D _GoldenTree;
            sampler2D _Boat;
            sampler2D _EggNest;
            float4 _EggNestRect;
            float4 _TreeRect, _BoatRect, _Harbor, _UpperFall, _LowerFall, _Lighting;
            float _Phase;
            float _Weather;
            float _CloudPhase;
            float _ShoreEnabled;
            static const float2 LayoutSize = float2(1280.0, 720.0);
            static const float Tau = 6.2831853;

            float Peak(float wave, float sharpness)
            {
                return pow(saturate(wave), sharpness);
            }

            float Oval(float2 p, float2 center, float2 radius)
            {
                float2 q = (p - center) / max(radius, float2(1,1));
                return exp(-dot(q, q));
            }

            float4 Sprite(sampler2D art, float2 p, float4 rect)
            {
                float2 q = (p - rect.xy) / max(rect.zw, float2(1,1));
                if (min(rect.z, rect.w) <= 0 || min(q.x, q.y) <= 0 || max(q.x, q.y) >= 1)
                    return float4(0,0,0,0);
                return tex2D(art, float2(q.x, 1 - q.y));
            }

            float3 Composite(float3 background, float4 art, float opacity)
            {
                return lerp(background, art.rgb, opacity * art.a);
            }

            float3 DisplayColor(float3 color)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                    return LinearToGammaSpace(color);
                #else
                    return color;
                #endif
            }

            float3 SceneColor(float3 color)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                    return GammaToLinearSpace(color);
                #else
                    return color;
                #endif
            }

            float3 WorldTone(float3 color)
            {
                if (_Lighting.x <= 0)
                    return color;
                float3 day = DisplayColor(color);
                float tone = dot(day, float3(.22,.56,.22));
                float3 night = lerp(day, float3(tone,tone,tone), .18)
                    * float3(.42,.54,.74) + float3(.023,.032,.057);
                return SceneColor(lerp(day, night, _Lighting.x));
            }

            float4 CrossingCloud(float2 p, float2 tile, float width, float height, float lane, float offset)
            {
                float path = frac(_CloudPhase + offset);
                float x = lerp(-width - 24, LayoutSize.x + 24, path);
                float y = lane + sin(path * Tau * 2 + offset * Tau) * 6;
                float2 q = (p - float2(x, y)) / float2(width, height);
                if (min(q.x, q.y) <= 0 || max(q.x, q.y) >= 1)
                    return float4(0,0,0,0);
                float2 uv = (q + tile) * .5;
                float4 cloud = tex2D(_WindClouds, float2(uv.x, 1 - uv.y));
                cloud.rgb = lerp(cloud.rgb, cloud.rgb * SceneColor(float3(.25,.34,.55)), _Lighting.x);
                return cloud;
            }

            float3 SkyScenery(float3 color, float2 p)
            {
                float3 day = DisplayColor(color);
                float lowSky = smoothstep(34, 185, p.y);
                float3 night = lerp(float3(.045,.071,.16), float3(.066,.145,.27), lowSky)
                    + day * float3(.060,.086,.125);
                float warmHorizon = Oval(p, float2(640,164), float2(690,91));
                color = SceneColor(saturate(lerp(day, night, _Lighting.x)
                    + float3(.17,.056,0) * warmHorizon * _Lighting.w));
                if (p.y >= 171)
                    return color;

                float sunVisible = 1 - _Lighting.x;
                float2 sun = float2(lerp(143, 1160, _Lighting.y), 95 - 61 * sin(_Lighting.y * 3.14159265));
                float sunDistance = length(p - sun);
                float warmGlow = exp(-sunDistance * sunDistance / 1850) * sunVisible * .70;
                color = lerp(color, SceneColor(float3(1,.86,.51)), warmGlow);
                float sunDisk = (1 - smoothstep(12.6,14.1,sunDistance)) * sunVisible;
                color = lerp(color, SceneColor(float3(1,.98,.83)), sunDisk);

                float2 moon = float2(lerp(1130, 155, _Lighting.z), 100 - 66 * sin(_Lighting.z * 3.14159265));
                float moonGlow = Oval(p, moon, float2(34,32)) * _Lighting.x * .30;
                color = lerp(color, SceneColor(float3(.48,.62,.87)), moonGlow);
                color = Composite(color, Sprite(_Moon, p, float4(moon - float2(23,23),46,46)), _Lighting.x);

                float cover = 1 - smoothstep(137, 171, p.y);
                color = Composite(color, CrossingCloud(p, float2(0,0), 458, 120, -30, .31), cover * .66);
                color = Composite(color, CrossingCloud(p, float2(1,0), 428, 114, -2, .82), cover * .63);
                color = Composite(color, CrossingCloud(p, float2(0,1), 366, 74, 37, .58), cover * .63);
                color = Composite(color, CrossingCloud(p, float2(1,1), 395, 95, 65, .08), cover * .61);
                color = Composite(color, CrossingCloud(p, float2(0,0), 324, 85, 85, .44), cover * .54);
                return color;
            }

            float2 BoatPosition(float2 p)
            {
                float2 pivot = _BoatRect.xy + _BoatRect.zw * float2(.48, .88);
                float angle = sin(_Weather * Tau * 13) * .035
                    + sin(_Weather * Tau * 19 + .8) * .009;
                float heave = sin(_Weather * Tau * 13 + 1.05) * 2.5
                    + sin(_Weather * Tau * 17) * .6;
                float2 q = (p - pivot - float2(2.5, heave)) / 1.125;
                float2 atRest = pivot + float2(cos(angle) * q.x + sin(angle) * q.y,
                    -sin(angle) * q.x + cos(angle) * q.y);
                float2 local = (atRest - _BoatRect.xy) / max(_BoatRect.zw, float2(1,1));

                // Cloth flex increases toward the free edge, keeping the mast and hull rigid.
                float flag = smoothstep(.33, .67, local.x) * (1 - smoothstep(.185, .24, local.y));
                float sail = smoothstep(.40, .77, local.x) * smoothstep(.17, .36, local.y)
                    * (1 - smoothstep(.65, .74, local.y));
                atRest.y += flag * sin(local.x * 14 - _Weather * Tau * 48) * 2.5;
                atRest.x += sail * sin(local.y * 10 - _Weather * Tau * 23) * 1.5;
                atRest.y += sail * sin(local.x * 8 - _Weather * Tau * 23) * 1.05;
                return atRest;
            }

            float3 OceanLight(float2 uv, float2 p, float2 water, float4 shore, float3 color)
            {
                float swell = sin(dot(p, float2(.027, .080)) - _Phase * 5.0);
                float chop = sin(dot(p, float2(.083, -.130)) - _Phase * 7.0);
                float perspective = lerp(.52, 1.0, p.y / LayoutSize.y);
                float travel = perspective * lerp(.26, 1.0, water.y);
                float2 displacement = float2(16.0 * swell + 5.0 * chop, -8.0 * swell + 3.0 * chop);
                float3 original = tex2D(_WaveDetail, uv).rgb;
                float3 moving = tex2D(_WaveDetail, uv + displacement * travel / LayoutSize).rgb;
                float3 detail = (moving - original) * .50;
                if (shore.r > 0)
                {
                    float2 offset = float2(5.2 * swell + 2.0 * chop, -2.8 * swell)
                        * (1 - .58 * shore.b) / LayoutSize;
                    float shoreDetail = tex2D(_ShoreData, uv + offset).a - shore.a;
                    detail = lerp(detail, shoreDetail * float3(.30,.46,.50), shore.r);
                }
                float crest = Peak(sin(dot(p, float2(.067, -.162)) + _Phase * 8.0 + swell * .86), 8.0);
                float crestShape = sin(dot(p, float2(.019, .035)) - _Phase * 3.0);
                float light = perspective * (.056 * crest * (.38 + .62 * crestShape * crestShape)
                    + .021 * swell - .012 * chop);
                float shorePulse = Peak(sin(dot(p, float2(.047, .09)) - _Phase * 6.0), 4.0);
                float foam = (1.0 - water.y) * smoothstep(.51, .94, color.g) * shorePulse;
                float2 harbor = (p - _Harbor.xy) * float2(1.0, 3.2);
                float wake = Oval(p, _Harbor.xy, _Harbor.zw)
                    * Peak(sin(length(harbor) * .24 - _Phase * 7.0), 12.0) * step(1, _Harbor.z);
                float foamBreath = .5 + .5 * sin(dot(p, float2(.037,.112)) - _Phase * 6);
                float brokenCrest = .35 + .65 * Peak(sin(dot(p, float2(.045,.071)) - _Phase * 2), 2);
                float incoming = Peak(sin((1 - shore.b) * 8.5 + _Phase * 4
                    + .65 * sin(dot(p, float2(.071,.037)))), 9);
                float shoreLight = shore.g * (.055 * foamBreath - .028) - shore.b * .019
                    + shore.r * shore.b * incoming * brokenCrest * .047;
                return (detail + float3(.60, .87, 1.0) * light * (1 - shore.r * .43)
                    + float3(.63, .9, 1.0) * (.085 * foam * (1 - shore.r) + .060 * wake)) * water.x
                    + float3(.65,.86,1.0) * shoreLight;
            }

            float4 frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float2 p = float2(uv.x, 1.0 - uv.y) * LayoutSize;
                float3 ground = tex2D(_MainTex, uv).rgb;
                ground = Composite(ground, Sprite(_EggNest, p, _EggNestRect), 1);
                float3 ocean = tex2D(_Ocean, uv).rgb;
                float local = tex2D(_ForegroundMask, uv).r;
                float3 color = lerp(ocean, ground, local);
                float4 mask = tex2D(_WaterMask, uv);
                mask.rg = lerp(float2(1,1), mask.rg, local);
                float4 shore = tex2D(_ShoreData, uv);
                shore.rgb *= _ShoreEnabled;

                if (mask.r + mask.b + mask.a > 0)
                {
                    #ifndef UNITY_COLORSPACE_GAMMA
                        color = LinearToGammaSpace(color);
                    #endif

                    if (mask.r > 0.0)
                    {
                        float whiteFoam = shore.g * smoothstep(.66, .99, color.g);
                        color = lerp(color, color * float3(.84,.94,.99), whiteFoam * .52);
                        color += OceanLight(uv, p, mask.rg, shore, color);
                    }

                    if (mask.b + mask.a > 0.0)
                    {
                        float streak = sin(p.y * .29 + sin(p.x * .79) * 3.2 - _Phase * 12.0);
                        streak = Peak(streak, 5.0) * (.45 + .55 * Peak(sin(p.x * 1.54), 2.0));
                        float rush = sin(p.y * .057 + sin(p.x * .31) * 1.2 - _Phase * 4.0);
                        float2 pond = (p - _LowerFall.xy) * float2(1.0, 3.4);
                        float ripple = Peak(sin(length(pond) * .30 - _Phase * 9.0), 10.0);
                        float mistCenter = Oval(p, _UpperFall.xy, _UpperFall.zw)
                            + Oval(p, _LowerFall.xy, _LowerFall.zw);
                        float spray = mistCenter * (.40 + .60 * Peak(sin(p.x * .25 - _Phase * 5.0), 3.0));
                        float coolLight = mask.b * (.12 * streak + .036 * rush)
                            + mask.a * .086 * ripple + saturate(mask.b + mask.a) * .085 * spray;
                        color += float3(.65, .91, 1.0) * coolLight;
                    }
                    color = saturate(color);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        color = GammaToLinearSpace(color);
                    #endif
                }

                color = WorldTone(color);
                if (p.y < 236)
                {
                    float2 horizonUV = float2(uv.x, 1 - p.y / 240);
                    float3 sky = tex2D(_SkyHorizon, horizonUV).rgb;
                    sky = SkyScenery(sky, p);
                    float4 islandEdge = tex2D(_HorizonIsland, horizonUV);
                    float opaque = smoothstep(.92, .995, islandEdge.a) * smoothstep(.92, .995, local);
                    islandEdge.rgb = lerp(WorldTone(islandEdge.rgb), color, opaque);
                    float3 horizon = Composite(sky, islandEdge, 1);
                    color = lerp(horizon, color, smoothstep(178, 236, p.y));
                }

                if (_TreeRect.z > 0 && p.y <= _TreeRect.y + _TreeRect.w &&
                    p.x > _TreeRect.x - 12 && p.x < _TreeRect.x + _TreeRect.z + 12)
                {
                    float height = 1 - smoothstep(0, _TreeRect.w, p.y - _TreeRect.y);
                    float sway = 4.5 * sin(_Weather * Tau * 9)
                        + 2.0 * sin(_Weather * Tau * 14 + p.x * .024);
                    float lift = sin(_Weather * Tau * 9 + p.x * .03);
                    float2 atRest = p - float2(sway, lift) * height;
                    float4 tree = Sprite(_GoldenTree, atRest, _TreeRect);
                    tree.rgb = WorldTone(tree.rgb);
                    color = Composite(color, tree, 1);
                }

                if (_BoatRect.z > 0 && p.x > _BoatRect.x - 14 && p.y > _BoatRect.y - 27 &&
                    p.x < _BoatRect.x + _BoatRect.z + 20 && p.y < _BoatRect.y + _BoatRect.w + 12)
                {
                    float2 atRest = BoatPosition(p);
                    float2 waterline = _BoatRect.xy + _BoatRect.zw * float2(.5, .96);
                    color *= 1 - Oval(atRest, waterline, _BoatRect.zw * float2(.41,.055)) * mask.r * .22;
                    float4 boat = Sprite(_Boat, atRest, _BoatRect);
                    boat.rgb = WorldTone(boat.rgb);
                    color = Composite(color, boat, 1);
                }
                return float4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
