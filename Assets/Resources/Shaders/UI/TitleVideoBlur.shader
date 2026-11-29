// 가로 패스에서 sRGB로 변환하고 세로 패스까지 같은 색 공간을 유지한다.
Shader "Hidden/Espoir/UI/TitleVideoBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "black" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "UiSrgbComposite.cginc"

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        float _Sigma;

        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        v2f vert (appdata_img v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord;
            return o;
        }

        float3 Sample(float2 uv, bool toSrgb)
        {
            float3 c = tex2D(_MainTex, uv).rgb;
            return toSrgb ? UiLinToSrgb(c) : c;
        }

        float3 Blur(float2 uv, float2 step, bool toSrgb)
        {
            if (_Sigma < 0.05) return Sample(uv, toSrgb);

            int radius = (int)min(ceil(_Sigma * 3.0), 24.0);
            float3 sum = 0.0;
            float total = 0.0;
            for (int i = -radius; i <= radius; i++)
            {
                float w = exp(-0.5 * i * i / (_Sigma * _Sigma));
                sum += Sample(uv + step * i, toSrgb) * w;
                total += w;
            }

            return sum / total;
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target
            {
                return float4(Blur(i.uv, float2(_MainTex_TexelSize.x, 0.0), true), 1.0);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target
            {
                return float4(Blur(i.uv, float2(0.0, _MainTex_TexelSize.y), false), 1.0);
            }
            ENDCG
        }
    }
}
