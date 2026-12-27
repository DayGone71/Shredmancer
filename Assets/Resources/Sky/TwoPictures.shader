// A picture that goes over into another one: the view from a window by night and by day.
Shader "Shredmancer/Two Pictures"
{
    Properties
    {
        _MainTex ("Night", 2D) = "black" {}
        _DayTex ("Day", 2D) = "white" {}
        _Tint ("Light", Color) = (1, 1, 1, 1)
        _Day ("Day", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _DayTex;
            half4 _Tint;
            half _Day;
            half4 frag(v2f_img i) : SV_Target
            {
                return half4(lerp(tex2D(_MainTex, i.uv).rgb, tex2D(_DayTex, i.uv).rgb * _Tint.rgb, _Day), 1);
            }
            ENDCG
        }
    }
}
