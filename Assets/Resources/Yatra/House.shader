Shader "Kathmandu/YatraHomes"
{
    Properties { _MainTex ("Facade atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct Input {
                float3 position : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float3 tile : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output { float4 clip : SV_POSITION; half3 color : COLOR; float3 tile : TEXCOORD0; };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.clip = TransformObjectToHClip(v.position);
                o.tile = v.tile;
                Light sun = GetMainLight();
                half3 n = TransformObjectToWorldNormal(v.normal);
                o.color = v.color.rgb * (.58h + .46h * saturate(dot(n,sun.direction))*sun.color);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half3 color = i.color;
                #ifdef UNITY_COLORSPACE_GAMMA
                    color = LinearToSRGB(color);
                #endif
                if(i.tile.z > .5)
                {
                    float id = round(i.tile.z)-1;
                    float2 cell = float2(fmod(id,4),floor(id/4));
                    float2 pad = 4.0/float2(384,512);
                    float2 uv = (cell + pad + frac(i.tile.xy)*(1-2*pad))/float2(4,3);
                    uv.y = 1-uv.y;
                    color *= SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
                }
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
