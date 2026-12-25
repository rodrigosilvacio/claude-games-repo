using UnityEngine;

namespace Esconde.Jogo
{
    /// <summary>Sons sintetizados em tempo de execucao: nenhum arquivo de audio externo.</summary>
    public class Sons : MonoBehaviour
    {
        const int Hz = 22050; AudioSource fonte; AudioClip toque, passo, achou, coracao, inicio, vitoria, derrota; float prox;
        void Awake()
        {
            fonte = gameObject.AddComponent<AudioSource>(); fonte.spatialBlend = 0;
            toque = Gerar(.12f, t => Mathf.Sin(t * 5200) * Mathf.Exp(-t * 45) * .6f + Mathf.Sin(t * 2300) * Mathf.Exp(-t * 60) * .4f);
            float r = 0; passo = Gerar(.14f, t => { r = r * .82f + (Random.value * 2 - 1) * .18f; return (r * 1.6f + Mathf.Sin(t * 420) * .5f) * Mathf.Exp(-t * 38); });
            achou = Gerar(.7f, t => (Mathf.Sin(t * 2090) + Mathf.Sin(t * 2217)) * .3f * Mathf.Exp(-t * 5));
            coracao = Gerar(.45f, t => Mathf.Sin(t * 330) * (Mathf.Exp(-t * 22) + (t > .18f ? .7f * Mathf.Exp(-(t - .18f) * 24) : 0)));
            inicio = Gerar(.9f, t => Mathf.Sin(t * 1382 + Mathf.Sin(t * 30) * .5f) * .4f * Mathf.Exp(-t * 3));
            vitoria = Acorde(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }); derrota = Acorde(new[] { 440f, 392f, 349.23f, 293.66f });
        }
        static AudioClip Gerar(float dur, System.Func<float, float> f)
        { int n = (int)(dur * Hz); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)Hz), -1, 1) * Mathf.Min(1, (n - i) / 200f); var c = AudioClip.Create("som", n, 1, Hz, false); c.SetData(d, 0); return c; }
        static AudioClip Acorde(float[] notas)
        { return Gerar(1.6f, t => { float s = 0; for (int i = 0; i < notas.Length; i++) { float x = t - i * .16f; if (x > 0) s += Mathf.Sin(x * notas[i] * 6.2832f) * Mathf.Exp(-x * 3.5f) * .28f; } return s; }); }
        public void Toque() { fonte.PlayOneShot(toque, .7f); }
        public void Inicio() { fonte.PlayOneShot(inicio, .7f); }
        public void Achou() { fonte.PlayOneShot(achou, .7f); }
        public void Fim(bool venceu) { fonte.PlayOneShot(venceu ? vitoria : derrota, .8f); }
        public void Passo(float distancia, bool corrida) { float v = Mathf.Clamp01(1 - distancia / 11f); if (v > .02f) fonte.PlayOneShot(passo, v * v * (corrida ? .8f : .4f)); }
        public void Coracao(float perigo, float dt)
        { prox -= dt; if (perigo < .05f || prox > 0) return; prox = Mathf.Lerp(1.15f, .45f, perigo); fonte.PlayOneShot(coracao, .25f + .65f * perigo); }
    }
}
