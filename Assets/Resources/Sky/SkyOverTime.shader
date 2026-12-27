// The sky on the street at any hour. At night it's the painted night sky; by day the same city stands under
// painted colours, with clouds that go by the clock. The numbers come from Scripts/Days/SkyOverTime.cs.
// The pictures are laid out like Unity's Skybox/Panoramic: the middle is +X.
Shader "Shredmancer/Sky Over Time"
{
    Properties
    {
        _NightTex ("Night sky, without a moon", 2D) = "black" {}
        _Shapes ("City (red), its windows (green), clouds (blue)", 2D) = "black" {}
        _MoonTex ("Moon", 2D) = "black" {}
        _Top ("Up high", Color) = (0.3, 0.5, 0.7, 1)
        _Horizon ("Low down", Color) = (0.8, 0.8, 0.7, 1)
        _Glow ("Around the sun, low down", Color) = (0, 0, 0, 1)
        _Cloud ("Clouds", Color) = (1, 1, 1, 1)
        _City ("City, far away", Color) = (0.5, 0.5, 0.5, 1)
        _CityNear ("City, closer", Color) = (0.4, 0.4, 0.4, 1)
        _Fog ("Fog", Color) = (0.5, 0.5, 0.5, 1)
        _SunColor ("Sun", Color) = (1, 1, 0.8, 1)
        _Night ("Night", Range(0, 1)) = 0
        _Drift ("Clouds moved", Float) = 0
        _SunWay ("Way to the sun", Vector) = (0, 1, 0, 0)
        _MoonWay ("Way to the moon", Vector) = (0, -1, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _NightTex, _Shapes, _MoonTex;
            float4 _Shapes_TexelSize;
            half4 _Top, _Horizon, _Glow, _Cloud, _City, _CityNear, _Fog, _SunColor;
            half _Night;
            float _Drift;
            float4 _SunWay, _MoonWay;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 way : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.way = vertex.xyz;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                float2 uv = float2(0.5 - atan2(way.z, way.x) / (2.0 * UNITY_PI), 1.0 - acos(clamp(way.y, -1.0, 1.0)) / UNITY_PI);
                float up = saturate(way.y);
                float haze = saturate(1.0 - degrees(asin(clamp(way.y, -1.0, 1.0))) / 3.2); // everything ends in fog low down

                half3 night = tex2Dlod(_NightTex, float4(uv, 0, 0)).rgb;
                half3 shapes = tex2Dlod(_Shapes, float4(uv, 0, 0)).rgb;
                half clouds = tex2Dlod(_Shapes, float4(uv.x + _Drift, uv.y, 0, 0)).b;

                half3 sky = lerp(_Horizon.rgb, _Top.rgb, pow(up, 0.55));
                float facing = dot(normalize(way.xz + 0.0001), normalize(_SunWay.xz + 0.0001)) * 0.5 + 0.5;
                sky += _Glow.rgb * pow(facing, 3.0) * exp(-up * 4.5);
                sky = lerp(sky, _Cloud.rgb + _Glow.rgb * pow(facing, 3.0) * 0.6, clouds * 0.75 * smoothstep(0.03, 0.22, up));
                float sun = dot(way, _SunWay.xyz);
                sky += _SunColor.rgb * pow(saturate(sun), 220.0) * 0.45;
                sky = lerp(sky, night, _Night);

                float3 right = normalize(cross(float3(0, 1, 0), _MoonWay.xyz) + float3(0, 0, 0.0001)), above = cross(_MoonWay.xyz, right);
                float moonSide = dot(way, _MoonWay.xyz);
                float2 onMoon = float2(dot(way, right), dot(way, above)) / 0.152 + 0.5;
                half4 moon = tex2Dlod(_MoonTex, float4(saturate(onMoon), 0, 0));
                half shown = _Night * (1.0 - haze) * smoothstep(-0.05, 0.1, _MoonWay.y);
                sky += half3(0.38, 0.35, 0.47) * (pow(saturate(moonSide), 600.0) * 0.45 + pow(saturate(moonSide), 60.0) * 0.22) * shown;
                sky = lerp(sky, moon.rgb, moon.a * shown * step(0.9, moonSide) * step(abs(onMoon.x - 0.5), 0.49) * step(abs(onMoon.y - 0.5), 0.49));

                half3 city = shapes.r > 0.75 ? _CityNear.rgb : _City.rgb;
                city = lerp(city * (1.0 - 0.18 * shapes.g), night, _Night);
                sky = lerp(sky, city, step(0.25, shapes.r));
                sky = lerp(sky, lerp(_Fog.rgb, night, _Night), haze);
                half disc = smoothstep(0.99860, 0.99885, sun) * (1.0 - step(0.25, shapes.r));
                sky = lerp(sky, _SunColor.rgb, disc * lerp(0.95, 0.75, haze)); // low down it still burns through the fog
                return half4(way.y < 0.0 ? _Fog.rgb : sky, 1);
            }
            ENDCG
        }
    }
}
