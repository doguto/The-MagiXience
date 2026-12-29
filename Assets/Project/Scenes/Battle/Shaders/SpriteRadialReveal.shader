// 中心から外側へ順に現れ、中心から順に消えるスプライト用シェーダー。
// _Reveal が 0 で全て透明、1 で全て表示。_Hide が 0 で何も消えず、1 で全て消える。
// 位置は UV で決めるため、アトラスに入れないスプライトで使う。
Shader "Project/Sprite/RadialReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _Reveal ("Reveal", Range(0, 1)) = 1
        _Hide ("Hide", Range(0, 1)) = 0
        _Center ("Center (UV)", Vector) = (0.5, 0.5, 0, 0)
        _Radius ("Radius (UV)", Float) = 0.5
        _Softness ("Softness (ratio of radius)", Range(0.001, 1)) = 0.2
        _CellCount ("Dots per side (0 = smooth)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Center;
                float _Reveal;
                float _Hide;
                float _Radius;
                float _Softness;
                float _CellCount;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                SetUpSpriteInstanceProperties();
                o.positionCS = TransformObjectToHClip(UnityFlipSprite(v.positionOS, unity_SpriteProps.xy));
                o.uv = v.uv;
                o.color = v.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 color = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);

                // ドット絵の 1 マスごとに透明度を揃える
                float2 uv = _CellCount >= 1 ? (floor(i.uv * _CellCount) + 0.5) / _CellCount : i.uv;
                float distanceRate = length(uv - _Center.xy) / max(_Radius, 1e-4);
                float2 edge = float2(_Reveal, _Hide) * (1 + _Softness);
                float2 inside = saturate((edge - distanceRate) / _Softness);
                color.a *= inside.x * (1 - inside.y);
                return color;
            }
            ENDHLSL
        }
    }
}
