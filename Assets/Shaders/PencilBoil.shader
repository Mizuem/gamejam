// Unlit sprite shader for the pencil drawings: the lines "boil" a little, like a hand-drawn animation
// where every frame is traced again. A few times a second the picture is nudged by a smooth noise field
// (in world space, so neighbouring sprites boil together), by about a texel.
Shader "UIGame/PencilBoil"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Boil ("Boil (world units)", Float) = 0.022
        _BoilScale ("Boil Scale (per world unit)", Float) = 0.9
        _BoilFps ("Boil Frames per Second", Float) = 7
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        // Core2D brings the SpriteRenderer's per-renderer data (colour, flip), as in URP's Sprite-Unlit-Default
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _Boil;
            float _BoilScale;
            float _BoilFps;
        CBUFFER_END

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
            float2 positionWS : TEXCOORD1;
        };

        float Hash(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float ValueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash(i);
            float b = Hash(i + float2(1, 0));
            float c = Hash(i + float2(0, 1));
            float d = Hash(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        Varyings Vert(Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            SetUpSpriteInstanceProperties();
            v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
            float3 world = TransformObjectToWorld(v.positionOS);
            o.positionCS = TransformWorldToHClip(world);
            o.positionWS = world.xy;
            o.uv = TRANSFORM_TEX(v.uv, _MainTex);
            o.color = v.color * unity_SpriteColor;   // the SpriteRenderer's colour
            return o;
        }

        half4 Frag(Varyings i) : SV_Target
        {
            float step = floor(_Time.y * _BoilFps);
            float2 seed = float2(step * 17.13, step * 7.71);
            float2 p = i.positionWS * _BoilScale;
            float2 offsetWS = (float2(ValueNoise(p + seed), ValueNoise(p + seed + 31.7)) - 0.5) * 2.0 * _Boil;

            // world offset -> uv offset, through the screen-space derivatives (works for any sprite size,
            // scale or rotation; SpriteRenderers don't give the material their texture's texel size)
            float2 duvdx = ddx(i.uv), duvdy = ddy(i.uv);
            float2 dwdx = ddx(i.positionWS), dwdy = ddy(i.positionWS);
            float det = dwdx.x * dwdy.y - dwdy.x * dwdx.y;
            float2 uv = i.uv;
            if (abs(det) > 1e-12)
            {
                float2 a = float2(dwdy.y, -dwdy.x) / det;   // d(screen x)/d(world)
                float2 b = float2(-dwdx.y, dwdx.x) / det;   // d(screen y)/d(world)
                float sx = dot(a, offsetWS), sy = dot(b, offsetWS);
                uv += duvdx * sx + duvdy * sy;
            }
            return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * i.color;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
