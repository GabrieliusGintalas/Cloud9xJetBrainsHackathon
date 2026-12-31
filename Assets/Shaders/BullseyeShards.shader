// Colors broken pieces by where they sat on the bullseye, so every shard carries its part of the rings.
Shader "Flickstep/Bullseye Shards"
{
    Properties
    {
        _Edges ("Ring edges, outside in", Vector) = (0.9, 0.62, 0.54, 0.36)
        _Center ("Center edge", Float) = 0.18
        _Color0 ("Outer ring", Color) = (0, 0, 0, 1)
        _Color1 ("Ring 2", Color) = (1, 1, 1, 1)
        _Color2 ("Ring 3", Color) = (0, 0, 0, 1)
        _Color3 ("Ring 4", Color) = (1, 1, 1, 1)
        _Color4 ("Ring 5", Color) = (0, 0, 0, 1)
        _Color5 ("Center", Color) = (1, 0.1, 0.1, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Edges;
            float _Center;
            half4 _Color0, _Color1, _Color2, _Color3, _Color4, _Color5;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv);
                half4 color = _Color0;
                color = r < _Edges.x ? _Color1 : color;
                color = r < _Edges.y ? _Color2 : color;
                color = r < _Edges.z ? _Color3 : color;
                color = r < _Edges.w ? _Color4 : color;
                color = r < _Center ? _Color5 : color;
                // Shade each flat side by where it faces, so tumbling pieces look solid.
                float3 normal = normalize(cross(ddy(i.world), ddx(i.world)));
                color.rgb *= 0.75 + 0.25 * dot(normal, normalize(float3(-0.4, 0.8, -0.45)));
                return color;
            }
            ENDHLSL
        }
    }
}
