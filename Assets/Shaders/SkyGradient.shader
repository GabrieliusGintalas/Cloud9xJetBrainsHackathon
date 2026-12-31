Shader "Flickstep/Sky Gradient"
{
    Properties
    {
        _Top ("Top", Color) = (0.012, 0.035, 0.11, 1)
        _Middle ("Middle", Color) = (0.02, 0.17, 0.42, 1)
        _Horizon ("Horizon", Color) = (0.16, 0.62, 0.92, 1)
        _Bottom ("Bottom", Color) = (0.02, 0.13, 0.33, 1)
        _Stars ("Star brightness", Range(0, 1)) = 0.8
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Top, _Middle, _Horizon, _Bottom;
            half _Stars;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (float4 v : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v);
                o.dir = v.xyz;
                return o;
            }
            float hash (float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }
            // One round star at the center of a few cells of a grid wrapped around the sky.
            half stars (float3 dir)
            {
                float3 p = dir * 70.0;
                float3 cell = floor(p);
                float size = hash(cell);
                float d = length(frac(p) - 0.5);
                return step(0.985, size) * smoothstep(0.16, 0.05, d);
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float y = dir.y;
                half4 color = y > 0
                    ? lerp(lerp(_Horizon, _Middle, smoothstep(0, 0.28, y)), _Top, smoothstep(0.2, 0.85, y))
                    : lerp(_Horizon, _Bottom, smoothstep(0, 0.35, -y));
                color.rgb += stars(dir) * _Stars * smoothstep(0.18, 0.5, y);
                return color;
            }
            ENDHLSL
        }
    }
}
