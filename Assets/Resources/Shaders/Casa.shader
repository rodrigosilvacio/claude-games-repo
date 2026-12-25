Shader "Esconde/Casa"
{
    Properties
    {
        _MainTex ("Cor", 2D) = "white" {}
        _Normal ("Normal", 2D) = "bump" {}
        _Rugosidade ("Rugosidade", 2D) = "white" {}
        _Luz ("Mapa de luz", 2D) = "black" {}
        _LuzNoVertice ("Luz no vertice", Float) = 0
        _Recorte ("Recorte", Float) = 0
        _Brilho ("Emissao", Float) = 0
        _Lados ("Lados", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Lados]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Comum.cginc"
            sampler2D _MainTex, _Normal, _Rugosidade, _Luz; float _Recorte, _Brilho, _LuzNoVertice;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float3 wp : TEXCOORD2; float3 n : TEXCOORD3; float3 t : TEXCOORD4; float3 b : TEXCOORD5; float3 lv : TEXCOORD6; };
            v2f vert (appdata_full v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.uv2 = v.texcoord1.xy; o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = v.normal; o.t = v.tangent.xyz; o.b = cross(v.normal, v.tangent.xyz) * v.tangent.w; o.lv = DecodificaLuz(v.color.rgb); return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv); if (_Recorte > 0.5) clip(c.a - 0.4);
                float3 N0 = normalize(i.n), N = NormalMapa(_Normal, i.uv, i.t, i.b, N0, 1.0), V = normalize(_WorldSpaceCameraPos - i.wp);
                float3 luz = _LuzNoVertice > 0.5 ? i.lv : DecodificaLuz(tex2D(_Luz, i.uv2).rgb); float rug = tex2D(_Rugosidade, i.uv).g;
                // relevo: a luz de uma casa vem sobretudo de cima
                float3 dirL = normalize(N0 + float3(0.35, 0.75, 0.25)); float relevo = clamp(dot(N, dirL) / max(dot(N0, dirL), 0.2), 0.45, 1.5);
                float ao = Contato(i.wp, N0); float3 cor = c.rgb * luz * relevo * ao;
                float F = 0.04 + (1.0 - rug) * 0.96 * pow(1.0 - saturate(dot(N, V)), 5.0) * 0.6;
                float lum = saturate(dot(luz, float3(0.33, 0.33, 0.33)) * 1.6);
                cor += Reflexo(reflect(-V, N), rug) * F * lum * ao * (1.0 - rug * 0.6);
                cor += c.rgb * _Brilho;
                return fixed4(Filme(cor), 1);
            }
            ENDCG
        }
    }
}
