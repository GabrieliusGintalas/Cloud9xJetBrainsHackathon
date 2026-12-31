Shader "Flickstep/Sky Gradient"
{
    Properties
    {
        _Top ("Top", Color) = (0.25, 0.58, 0.92, 1)
        _Horizon ("Horizon", Color) = (0.80, 0.92, 1, 1)
        _Bottom ("Bottom", Color) = (0.55, 0.78, 0.96, 1)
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
            fixed4 _Top, _Horizon, _Bottom;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (float4 v : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v);
                o.dir = v.xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float y = normalize(i.dir).y;
                return y > 0 ? lerp(_Horizon, _Top, sqrt(y)) : lerp(_Horizon, _Bottom, sqrt(-y));
            }
            ENDHLSL
        }
    }
}
