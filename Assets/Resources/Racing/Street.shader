Shader "Kathmandu/Street"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Input { float3 position : POSITION; float3 normal : NORMAL; half4 tint : COLOR; };
            struct Varying { float4 clip : SV_POSITION; half3 color : TEXCOORD0; };
            Varying Vert(Input v)
            {
                Varying o;
                o.clip = TransformObjectToHClip(v.position);
                half3 n = TransformObjectToWorldNormal(v.normal);
                Light sun = GetMainLight();
                half3 albedo = v.tint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                albedo = SRGBToLinear(albedo);
                #endif
                o.color = albedo * (0.53h + 0.47h * saturate(dot(n,sun.direction)) * sun.color);
                return o;
            }
            half4 Frag(Varying v) : SV_Target { return half4(v.color,1); }
            ENDHLSL
        }
    }
}
