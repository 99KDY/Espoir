// 블러 결과는 sRGB 값이므로 선형 합성 구간에서만 변환한다.
Shader "Espoir/UI/TitleVideo"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UiSrgbComposite.cginc"

            sampler2D _MainTex;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float alpha : TEXCOORD1;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.alpha = v.color.a;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 srgb = tex2D(_MainTex, i.uv).rgb;
                float3 c = _UiGammaOut > 0.5 ? srgb : UiSrgbToLin(srgb);
                return float4(c * i.alpha, i.alpha);
            }
            ENDCG
        }
    }
}
