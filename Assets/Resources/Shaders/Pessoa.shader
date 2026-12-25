Shader "Esconde/Pessoa"
{
    Properties
    {
        _MainTex ("Cor", 2D) = "white" {}
        _Normal ("Normal", 2D) = "bump" {}
        _LuzLocal ("Luz local (linear)", Vector) = (1,1,1,1)
        _Pele ("Pele", Float) = 0
        _Recorte ("Recorte", Float) = 0
        _Lados ("Lados", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Lados]
        Pass
        {
            AlphaToMask Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Comum.cginc"
            sampler2D _MainTex, _Normal; float4 _LuzLocal; float _Pele, _Recorte;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float3 t : TEXCOORD3; float3 b : TEXCOORD4; };
            v2f vert (appdata_full v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal); o.t = UnityObjectToWorldDir(v.tangent.xyz); o.b = cross(o.n, o.t) * v.tangent.w * unity_WorldTransformParams.w; return o;
            }
            fixed4 frag (v2f i, fixed lado : VFACE) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv); if (_Recorte > 0.5) clip(c.a - 0.45);
                float3 N0 = normalize(i.n) * (lado > 0 ? 1.0 : -1.0);
                float3 N = _Recorte > 0.5 ? N0 : NormalMapa(_Normal, i.uv, i.t, i.b, N0, 1.0), V = normalize(_WorldSpaceCameraPos - i.wp);
                float3 L = normalize(float3(0.35, 0.85, 0.3)); float nl = dot(N, L); float3 luz = _LuzLocal.rgb;
                // luz principal de cima, com luz rebatida do chao; na pele a sombra e mais suave e avermelhada
                float3 dif = lerp(saturate(nl).xxx, saturate(float3(nl + 0.42, nl + 0.18, nl + 0.12) / float3(1.42, 1.18, 1.12)), _Pele);
                float3 ceu = lerp(float3(0.30, 0.25, 0.21), float3(0.52, 0.52, 0.55), N.y * 0.5 + 0.5);
                float pe = lerp(0.6, 1.0, saturate(i.wp.y * 1.6));
                float3 cor = c.rgb * luz * (dif * 0.75 + ceu) * pe;
                float3 H = normalize(L + V); float esp = pow(saturate(dot(N, H)), _Pele > 0.5 ? 26.0 : 14.0) * (_Pele > 0.5 ? 0.13 : 0.05);
                float borda = pow(1.0 - saturate(dot(N, V)), 4.0) * 0.16;
                cor += luz * esp + Reflexo(reflect(-V, N), 0.85) * borda * saturate(dot(luz, float3(0.4, 0.4, 0.4)));
                return fixed4(Filme(cor), 1);
            }
            ENDCG
        }
    }
}
