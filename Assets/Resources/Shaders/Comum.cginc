#ifndef ESCONDE_COMUM
#define ESCONDE_COMUM
#include "UnityCG.cginc"
sampler2D _Ambiente; float4 _Corpos[6];
// luz gravada como sqrt(v/8) em 8 bits
float3 DecodificaLuz(float3 c) { return c * c * 8.0; }
// curva filmica ACES (Narkowicz)
float3 Filme(float3 x) { x *= 0.95; return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }
float3 Reflexo(float3 r, float rug)
{
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1.0, 1.0)) * 0.31830989 + 0.5);
    float3 e = DecodificaLuz(tex2Dlod(_Ambiente, float4(uv, 0, 3.0 + rug * 3.5)).rgb); return e / (1.0 + 0.6 * e);
}
// sombra de contato: cada corpo tapa um pouco da luz ao redor
float Contato(float3 p, float3 n)
{
    float s = 1.0;
    for (int i = 0; i < 6; i++)
    {
        float3 d = _Corpos[i].xyz - p; float2 h = d.xz; float q = dot(h, h);
        float frente = saturate(dot(n, normalize(d)) + 0.15);
        s *= 1.0 - _Corpos[i].w * 0.62 * frente * exp(-q * 5.0) * saturate(1.6 - max(p.y - 0.9, 0.0));
    }
    return s;
}
float3 NormalMapa(sampler2D t, float2 uv, float3 T, float3 B, float3 N, float f)
{
    float3 m = tex2D(t, uv).xyz * 2.0 - 1.0; m.xy *= f; return normalize(m.x * T + m.y * B + max(m.z, 0.05) * N);
}
#endif
