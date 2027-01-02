// The picture twice, moved apart and blurred. Used by DrunkView.cs.
Shader "Hidden/Shredmancer/DrunkView"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Apart ("How wide each of the two is moved", Vector) = (0, 0, 0, 0)
        _Soft ("How wide the blur reaches", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Apart;
            float _Soft;

            half3 look (float2 uv)
            {
                float2 wide = float2(_Soft, _Soft * _ScreenParams.x / _ScreenParams.y);
                float2 little = wide * 0.5;
                half3 color = tex2D(_MainTex, saturate(uv)).rgb;
                color += tex2D(_MainTex, saturate(uv + float2(wide.x, 0))).rgb;
                color += tex2D(_MainTex, saturate(uv - float2(wide.x, 0))).rgb;
                color += tex2D(_MainTex, saturate(uv + float2(0, wide.y))).rgb;
                color += tex2D(_MainTex, saturate(uv - float2(0, wide.y))).rgb;
                color += tex2D(_MainTex, saturate(uv + little)).rgb;
                color += tex2D(_MainTex, saturate(uv - little)).rgb;
                color += tex2D(_MainTex, saturate(uv + float2(little.x, -little.y))).rgb;
                color += tex2D(_MainTex, saturate(uv + float2(-little.x, little.y))).rgb;
                return color / 9;
            }

            half4 frag (v2f_img i) : SV_Target
            {
                return half4(look(i.uv + _Apart.xy) * 0.55 + look(i.uv - _Apart.xy) * 0.45, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
