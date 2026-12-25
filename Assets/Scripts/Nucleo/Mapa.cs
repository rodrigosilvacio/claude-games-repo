using System;
using System.Collections.Generic;
using System.IO;

namespace Esconde.Nucleo
{
    public struct Ponto
    {
        public float X, Z;
        public Ponto(float x, float z) { X = x; Z = z; }
        public float Dist(Ponto o) { float a = X - o.X, b = Z - o.Z; return (float)Math.Sqrt(a * a + b * b); }
    }

    /// <summary>Casa vista como grade: altura dos obstaculos e luz por celula. Nao depende do Unity.</summary>
    public class Mapa
    {
        public const float RaioCorpo = 0.24f;
        public int L, P; public float Celula, X0, Z0;
        public float[] Altura; public byte[] Luz;      // Luz: RGB por celula
        public Ponto Contagem; public float YawContagem;
        public readonly List<Ponto> Esconderijos = new List<Ponto>();
        public readonly List<string> NomesComodos = new List<string>();
        public readonly List<float[]> Comodos = new List<float[]>();   // x0,z0,x1,z1
        bool[] livre;                                  // ja descontado o raio do corpo

        /// <summary>Formato: gerado por ferramentas/casa.py (inteiros e floats little-endian).</summary>
        public static Mapa Ler(byte[] dados)
        {
            var r = new BinaryReader(new MemoryStream(dados));
            var m = new Mapa { L = r.ReadInt32(), P = r.ReadInt32(), Celula = r.ReadSingle(), X0 = r.ReadSingle(), Z0 = r.ReadSingle() };
            m.Contagem = new Ponto(r.ReadSingle(), r.ReadSingle()); m.YawContagem = r.ReadSingle();
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                m.NomesComodos.Add(System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())));
                m.Comodos.Add(new[] { r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle() });
            }
            var a = r.ReadBytes(m.L * m.P); m.Altura = new float[a.Length];
            for (int i = 0; i < a.Length; i++) m.Altura[i] = a[i] * 0.02f;
            m.Luz = r.ReadBytes(m.L * m.P * 3);
            m.Preparar(); return m;
        }

        public void Preparar()
        {
            livre = new bool[L * P];
            for (int z = 0; z < P; z++) for (int x = 0; x < L; x++) livre[z * L + x] = Cabe(Centro(x, z), RaioCorpo);
            AcharEsconderijos();
        }

        public Ponto Centro(int x, int z) { return new Ponto(X0 + (x + .5f) * Celula, Z0 + (z + .5f) * Celula); }
        int Cx(float x) { return (int)Math.Floor((x - X0) / Celula); }
        int Cz(float z) { return (int)Math.Floor((z - Z0) / Celula); }
        bool Dentro(int x, int z) { return x >= 0 && z >= 0 && x < L && z < P; }
        public float AlturaEm(float x, float z) { int a = Cx(x), b = Cz(z); return Dentro(a, b) ? Altura[b * L + a] : 9f; }

        public bool Cabe(Ponto p, float raio)
        {
            int n = (int)Math.Ceiling(raio / Celula) + 1, cx = Cx(p.X), cz = Cz(p.Z);
            for (int z = cz - n; z <= cz + n; z++)
                for (int x = cx - n; x <= cx + n; x++)
                {
                    if (Dentro(x, z) && Altura[z * L + x] < 0.12f) continue;
                    float ex = X0 + x * Celula, ez = Z0 + z * Celula;      // ponto da celula mais proximo do corpo
                    float dx = p.X - Math.Max(ex, Math.Min(p.X, ex + Celula)), dz = p.Z - Math.Max(ez, Math.Min(p.Z, ez + Celula));
                    if (dx * dx + dz * dz < raio * raio) return false;
                }
            return true;
        }

        /// <summary>Move com deslize nas paredes, em passos curtos para nunca atravessar.</summary>
        public Ponto Mover(Ponto p, float dx, float dz)
        {
            int passos = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dz * dz) / (Celula * .6f)));
            dx /= passos; dz /= passos;
            for (int i = 0; i < passos; i++)
            {
                var t = new Ponto(p.X + dx, p.Z + dz);
                if (Cabe(t, RaioCorpo)) { p = t; continue; }
                t = new Ponto(p.X + dx, p.Z); if (Cabe(t, RaioCorpo)) { p = t; continue; }
                t = new Ponto(p.X, p.Z + dz); if (Cabe(t, RaioCorpo)) p = t;
            }
            return p;
        }

        /// <summary>Linha de visao em 3D entre dois pontos, considerando a altura dos moveis.</summary>
        public bool Ve(Ponto a, float ha, Ponto b, float hb)
        {
            float d = a.Dist(b); int n = Math.Max(1, (int)(d / (Celula * .5f)));
            for (int i = 1; i < n; i++)
            {
                float t = i / (float)n;
                if (AlturaEm(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t) > ha + (hb - ha) * t) return false;
            }
            return true;
        }

        /// <summary>Quanto do corpo aparece (0, 0.5 ou 1): testa cabeca e tronco.</summary>
        public float Exposicao(Ponto olho, float alturaOlho, Ponto alvo, bool agachado)
        {
            float cabeca = agachado ? 0.95f : 1.62f, tronco = agachado ? 0.5f : 1.05f;
            return (Ve(olho, alturaOlho, alvo, cabeca) ? .5f : 0f) + (Ve(olho, alturaOlho, alvo, tronco) ? .5f : 0f);
        }

        public float Claridade(Ponto p)
        {
            int x = Cx(p.X), z = Cz(p.Z); if (!Dentro(x, z)) return 1f;
            int i = (z * L + x) * 3; return (Luz[i] * .3f + Luz[i + 1] * .59f + Luz[i + 2] * .11f) / 255f;
        }

        public Ponto MaisProximoLivre(Ponto p)
        {
            if (Cabe(p, RaioCorpo)) return p;
            float melhor = 1e9f; Ponto r = p;
            for (int z = 0; z < P; z++) for (int x = 0; x < L; x++)
                if (livre[z * L + x]) { var c = Centro(x, z); float d = c.Dist(p); if (d < melhor) { melhor = d; r = c; } }
            return r;
        }

        // ---------- caminhos (A*) ----------
        float[] g; int[] pai; int[] marca; int geracao;
        public List<Ponto> Caminho(Ponto de, Ponto para)
        {
            var saida = new List<Ponto>();
            de = MaisProximoLivre(de); para = MaisProximoLivre(para);
            int ini = Idx(de), fim = Idx(para);
            if (!livre[ini]) ini = Idx(LivreVizinho(de)); if (!livre[fim]) fim = Idx(LivreVizinho(para));
            if (g == null) { g = new float[L * P]; pai = new int[L * P]; marca = new int[L * P]; }
            geracao++;
            var aberta = new Monte(); g[ini] = 0; pai[ini] = -1; marca[ini] = geracao; aberta.Por(ini, 0);
            bool achou = false;
            while (aberta.N > 0)
            {
                float f; int c = aberta.Tirar(out f); if (c == fim) { achou = true; break; }
                int cx = c % L, cz = c / L; if (f > g[c] + H(cx, cz, fim) + .01f) continue;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue; int x = cx + dx, z = cz + dz; if (!Dentro(x, z)) continue;
                    int k = z * L + x; if (!livre[k]) continue;
                    if (dx != 0 && dz != 0 && (!livre[cz * L + x] || !livre[z * L + cx])) continue;
                    float ng = g[c] + (dx != 0 && dz != 0 ? 1.4142f : 1f);
                    if (marca[k] == geracao && ng >= g[k]) continue;
                    marca[k] = geracao; g[k] = ng; pai[k] = c; aberta.Por(k, ng + H(x, z, fim));
                }
            }
            if (!achou) return saida;
            var bruto = new List<Ponto>(); for (int c = fim; c >= 0; c = pai[c]) bruto.Add(Centro(c % L, c / L));
            bruto.Reverse();
            for (int i = 0; i < bruto.Count;)               // corta caminho em linha reta quando possivel
            {
                int j = Math.Min(bruto.Count - 1, i + 60); while (j > i + 1 && !RetaLivre(bruto[i], bruto[j])) j -= 2;
                j = Math.Max(j, i + 1); if (j >= bruto.Count) break; saida.Add(bruto[j]); i = j;
            }
            if (saida.Count == 0) saida.Add(Centro(fim % L, fim / L));
            return saida;
        }
        float H(int x, int z, int fim) { int a = Math.Abs(x - fim % L), b = Math.Abs(z - fim / L); return Math.Max(a, b) + .4142f * Math.Min(a, b); }
        int Idx(Ponto p) { return Math.Max(0, Math.Min(P - 1, Cz(p.Z))) * L + Math.Max(0, Math.Min(L - 1, Cx(p.X))); }
        Ponto LivreVizinho(Ponto p)
        {
            int cx = Cx(p.X), cz = Cz(p.Z);
            for (int r = 1; r < 8; r++) for (int z = cz - r; z <= cz + r; z++) for (int x = cx - r; x <= cx + r; x++)
                if (Dentro(x, z) && livre[z * L + x]) return Centro(x, z);
            return p;
        }
        public bool RetaLivre(Ponto a, Ponto b)
        {
            int n = Math.Max(1, (int)(a.Dist(b) / (Celula * .5f)));
            for (int i = 0; i <= n; i++) { float t = i / (float)n; if (!livre[Idx(new Ponto(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t))]) return false; }
            return true;
        }

        // ---------- esconderijos: pontos que poucos lugares da casa enxergam ----------
        void AcharEsconderijos()
        {
            Esconderijos.Clear(); int ini = Idx(MaisProximoLivre(Contagem)); if (!livre[ini]) ini = Idx(LivreVizinho(Contagem));
            var alc = new bool[L * P]; var fila = new Queue<int>(); alc[ini] = true; fila.Enqueue(ini);
            while (fila.Count > 0)
            {
                int c = fila.Dequeue(), x = c % L, z = c / L;
                int[] v = { x > 0 ? c - 1 : -1, x < L - 1 ? c + 1 : -1, z > 0 ? c - L : -1, z < P - 1 ? c + L : -1 };
                foreach (int k in v) if (k >= 0 && livre[k] && !alc[k]) { alc[k] = true; fila.Enqueue(k); }
            }
            for (int i = 0; i < livre.Length; i++) livre[i] &= alc[i];     // bolsoes isolados nao contam
            var vistas = new List<Ponto>(); int s = Math.Max(1, (int)(1.0f / Celula));
            for (int z = s / 2; z < P; z += s) for (int x = s / 2; x < L; x += s) if (livre[z * L + x]) vistas.Add(Centro(x, z));
            var cand = new List<KeyValuePair<float, Ponto>>(); int q = Math.Max(1, (int)(.4f / Celula));
            for (int z = 0; z < P; z += q) for (int x = 0; x < L; x += q)
            {
                if (!livre[z * L + x]) continue; var c = Centro(x, z); float soma = 0; int n = 0;
                foreach (var o in vistas) { float d = o.Dist(c); if (d > 7f) continue; n++; soma += Exposicao(o, 1.6f, c, true) / (1f + d * .15f); }
                cand.Add(new KeyValuePair<float, Ponto>(soma / Math.Max(1, n) + Claridade(c) * .05f, c));
            }
            cand.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var c in cand)
            {
                if (Esconderijos.Count >= 40) break; bool perto = false;
                foreach (var e in Esconderijos) if (e.Dist(c.Value) < 1.3f) { perto = true; break; }
                if (!perto) Esconderijos.Add(c.Value);
            }
        }

        class Monte                                     // fila de prioridade minima
        {
            readonly List<KeyValuePair<float, int>> a = new List<KeyValuePair<float, int>>(); public int N { get { return a.Count; } }
            public void Por(int v, float f)
            {
                a.Add(new KeyValuePair<float, int>(f, v)); int i = a.Count - 1;
                while (i > 0) { int p = (i - 1) / 2; if (a[p].Key <= a[i].Key) break; Troca(p, i); i = p; }
            }
            public int Tirar(out float f)
            {
                var t = a[0]; f = t.Key; a[0] = a[a.Count - 1]; a.RemoveAt(a.Count - 1); int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, r = l + 1, m = i; if (l < a.Count && a[l].Key < a[m].Key) m = l; if (r < a.Count && a[r].Key < a[m].Key) m = r;
                    if (m == i) break; Troca(i, m); i = m;
                }
                return t.Value;
            }
            void Troca(int i, int j) { var t = a[i]; a[i] = a[j]; a[j] = t; }
        }
    }
}
