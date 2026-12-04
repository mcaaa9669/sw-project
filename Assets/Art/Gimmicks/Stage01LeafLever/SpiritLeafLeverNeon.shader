Shader "SHELL/Spirit Leaf Lever Neon"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineColor ("Spirit neon cyan", Color) = (0.18,1.15,1.25,1)
        _OutlinePixels ("Neon edge width in source pixels", Float) = 6
        _NeonStrength ("Surface neon", Range(0,1)) = 0.55
        _GlowStrength ("Soft cyan halo", Range(0,1)) = 0.45
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties. They're here so that materials using this shader can gracefully fallback to the legacy sprite shader.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
          
            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _OutlineColor;
                float _OutlinePixels;
                float _NeonStrength;
                float _GlowStrength;
            CBUFFER_END

            float4 _MainTex_TexelSize;

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                return o;
            }

            half AlphaAround(float2 uv, float2 d)
            {
                half edge = 0;
                edge = max(edge, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(d.x, 0)).a);
                edge = max(edge, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(d.x, 0)).a);
                edge = max(edge, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0, d.y)).a);
                edge = max(edge, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0, d.y)).a);
                edge = max(edge, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + d).a);
                edge = max(edge, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - d).a);
                edge = max(edge, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(d.x, -d.y)).a);
                edge = max(edge, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(-d.x, d.y)).a);
                return edge;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 source = CommonUnlitFragment(input, input.color);
                float2 d = _MainTex_TexelSize.xy * _OutlinePixels;
                if (source.a > 0.01h)
                {
                    // Keep the lever's bevel and dark teal detail, lifting cyan highlights.
                    half brightness = max(source.r, max(source.g, source.b));
                    source.rgb = lerp(source.rgb, source.rgb * half3(0.84h, 1.22h, 1.26h), _NeonStrength);
                    source.rgb += half3(0.02h, 0.14h, 0.18h) * brightness * _NeonStrength;
                    return source;
                }
                half nearEdge = AlphaAround(input.uv, d);
                half midGlow = AlphaAround(input.uv, d * 2.0);
                half farGlow = AlphaAround(input.uv, d * 3.0);
                half alpha = nearEdge * 0.82h + (midGlow * 0.36h + farGlow * 0.18h) * _GlowStrength;
                return half4(_OutlineColor.rgb * input.color.rgb, saturate(alpha) * _OutlineColor.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
