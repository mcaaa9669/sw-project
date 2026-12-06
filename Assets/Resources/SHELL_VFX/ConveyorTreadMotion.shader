Shader "SHELL/Conveyor Tread Motion"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _BeltDistance ("Track travel", Float) = 0
        _BeltPitch ("Tread rib spacing", Float) = 0.296875
        _BeltHalfHeight ("Tread half height", Float) = 0.21875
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
                float2 beltLocal : TEXCOORD4;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
          
            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _BeltDistance;
                float _BeltPitch;
                float _BeltHalfHeight;
            CBUFFER_END


            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color *_Color * unity_SpriteColor;
                o.beltLocal = input.positionOS.xy;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 source = CommonUnlitFragment(input, input.color);
                if (source.a <= 0.01h) return source;
                // Shade moving transverse ribs across the BODY, not just its edges.
                // Upper and lower runs travel in opposite directions on the same loop.
                float side = input.beltLocal.y >= 0 ? 1.0 : -1.0;
                float pitch = max(_BeltPitch, 0.01);
                float across = abs(input.beltLocal.y) / max(_BeltHalfHeight, 0.001);
                float phase = frac((input.beltLocal.x - side * _BeltDistance) / pitch);
                float seam = 1.0 - smoothstep(0.035, 0.11, abs(phase - 0.50));
                float bevel = 1.0 - smoothstep(0.025, 0.075, abs(phase - 0.34));
                // Preserve the fixed central join and outer silhouette of the original sprite.
                float surface = smoothstep(0.04, 0.20, across) * (1.0 - smoothstep(0.86, 1.0, across));
                source.rgb *= 1.0 - seam * surface * 0.52;
                source.rgb += half3(0.11h, 0.13h, 0.16h) * bevel * surface;
                return source;
            }
            ENDHLSL
        }
    }
}
