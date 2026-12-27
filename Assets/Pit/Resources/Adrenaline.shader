// Makes the middle of the picture a little bigger and squeezes the edges, which also get a bit darker.
// Used by Adrenaline.cs. It never reads past the edge of the picture.
Shader "Hidden/Shredmancer/Adrenaline"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Bulge ("How much bigger the middle gets", Float) = 0
        _Dark ("How dark the corners get", Float) = 0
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
            float _Bulge, _Dark;

            half4 frag (v2f_img i) : SV_Target
            {
                float2 fromMiddle = i.uv - 0.5;
                float wide = _ScreenParams.x / _ScreenParams.y;
                // 0 in the middle, 1 in the corners. Round, whatever shape the screen has.
                float outwards = (fromMiddle.x * fromMiddle.x * wide * wide + fromMiddle.y * fromMiddle.y) / (0.25 * (wide * wide + 1.0));
                half4 color = tex2D(_MainTex, 0.5 + fromMiddle * (1.0 - _Bulge * (1.0 - outwards)));
                color.rgb *= 1.0 - _Dark * outwards * outwards;
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
