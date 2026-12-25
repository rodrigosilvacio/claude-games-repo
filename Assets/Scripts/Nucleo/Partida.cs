using System;
using System.Collections.Generic;

namespace Esconde.Nucleo
{
    public enum Fase { Contando, Procurando, Fim }
    public enum Papel { Escondido, Procurador }
    public enum Dificuldade { Facil, Normal, Dificil }

    /// <summary>Todos os numeros de equilibrio do jogo ficam aqui.</summary>
    public class Regras
    {
        public float Contagem = 10f, TempoLimite = 120f;
        public float VelAndar = 2.0f, VelCorrer = 4.4f, VelAgachado = 1.1f, VelBusca = 1.45f, VelInvestiga = 3.0f;
        public float Alcance = 10f, MeioAngulo = 52f, Percepcao = .85f, Esquece = .45f, RaioRuido = 6.5f, PausaAoAchar = 3f; public int PontosPorComodo = 3;
        public static Regras Para(Dificuldade d)
        {
            var r = new Regras();
            if (d == Dificuldade.Facil) { r.VelBusca = 1.25f; r.Percepcao = .4f; r.RaioRuido = 3.5f; r.PausaAoAchar = 5f; r.Alcance = 7.5f; r.PontosPorComodo = 2; }
            if (d == Dificuldade.Dificil) { r.VelBusca = 2.3f; r.Percepcao = 2.2f; r.RaioRuido = 8.5f; r.Alcance = 15f; r.PausaAoAchar = 1.5f; }
            return r;
        }
    }

    public struct Comando { public float X, Z; public bool Correr, Agachar; public float YawOlhar; }   // X,Z: direcao no mundo, modulo ate 1

    public class Agente
    {
        public int Id; public string Nome; public Papel Papel; public bool Humano;
        public Ponto Pos; public float Yaw, Vel; public bool Agachado, Encontrado;
        public float Suspeita, EncontradoEm;                // 0..1; em 1 foi encontrado
        internal List<Ponto> Rota; internal int Passo; internal Ponto? Esconderijo; internal float Pensa; internal bool Correndo;
        public float AlturaOlho { get { return Agachado ? 0.95f : 1.62f; } }
    }

    public class Partida
    {
        public readonly Mapa Mapa; public readonly Regras R; public readonly List<Agente> Agentes = new List<Agente>();
        public Agente Procurador, Jogador; public Fase Fase = Fase.Contando; public float Relogio;
        public event Action<Agente> AoEncontrar; public event Action<Fase> AoMudarFase;
        readonly Random sorte; readonly float[] visitado; int pontos; float giro = 1, pausa; Ponto a0; float olhar; Ponto? alerta; float alertaAte; int alvo = -1; float t;
        public static readonly string[] Nomes = { "Caio", "Duda", "Téo", "Lia", "Beto", "Max" };

        public Partida(Mapa mapa, Regras r, Papel papelDoJogador, int semente, bool comHumano = true)
        {
            Mapa = mapa; R = r; sorte = new Random(semente); visitado = new float[Math.Max(1, mapa.Comodos.Count)]; a0 = mapa.Contagem;
            for (int i = 0; i < visitado.Length; i++) visitado[i] = -99;
            for (int i = 0; i < 6; i++)
            {
                var a = new Agente { Id = i, Nome = Nomes[i], Papel = i == 5 ? Papel.Procurador : Papel.Escondido };
                double ang = i * Math.PI * 2 / 5;
                a.Pos = i == 5 ? mapa.MaisProximoLivre(mapa.Contagem)
                    : mapa.MaisProximoLivre(new Ponto(mapa.Contagem.X + (float)Math.Cos(ang) * 1.3f, mapa.Contagem.Z + (float)Math.Sin(ang) * 1.3f));
                a.Yaw = mapa.YawContagem; Agentes.Add(a);
            }
            Procurador = Agentes[5];
            if (comHumano) { Jogador = papelDoJogador == Papel.Procurador ? Procurador : Agentes[0]; Jogador.Humano = true; Jogador.Nome = "Você"; }
        }

        public int Restantes { get { int n = 0; foreach (var a in Agentes) if (a.Papel == Papel.Escondido && !a.Encontrado) n++; return n; } }
        public float TempoRestante { get { return Math.Max(0, Fase == Fase.Contando ? R.Contagem - Relogio : Fase == Fase.Procurando ? R.TempoLimite - Relogio : 0); } }
        public bool JogadorVenceu { get { return Jogador != null && Fase == Fase.Fim && (Jogador.Papel == Papel.Procurador ? Restantes == 0 : !Jogador.Encontrado); } }

        public void Avancar(float dt, Comando c)
        {
            if (Fase == Fase.Fim) return;
            t += dt; Relogio += dt;
            foreach (var a in Agentes)
            {
                a.Vel = 0; if (a.Encontrado) continue;
                if (a.Humano) MoverHumano(a, c, dt);
                else if (a.Papel == Papel.Escondido) PensarEscondido(a, dt);
                else if (Fase == Fase.Procurando && t >= pausa) PensarProcurador(a, dt);
            }
            if (Fase == Fase.Contando) { if (Relogio >= R.Contagem) Mudar(Fase.Procurando); return; }
            if (Procurador.Humano || t >= pausa) Perceber(dt);
            if (Restantes == 0 || Relogio >= R.TempoLimite) Mudar(Fase.Fim);
        }
        void Mudar(Fase f) { Fase = f; if (f == Fase.Procurando) Relogio = 0; if (AoMudarFase != null) AoMudarFase(f); }

        void MoverHumano(Agente a, Comando c, float dt)
        {
            if (a.Papel == Papel.Procurador && Fase == Fase.Contando) return;      // quem conta nao sai do lugar
            float m = (float)Math.Sqrt(c.X * c.X + c.Z * c.Z); if (m > 1) { c.X /= m; c.Z /= m; m = 1; }
            a.Agachado = c.Agachar && a.Papel == Papel.Escondido;
            float v = a.Agachado ? R.VelAgachado : c.Correr ? R.VelCorrer : R.VelAndar; if (a.Papel == Papel.Procurador && c.Correr) v = R.VelInvestiga + .4f;
            a.Correndo = c.Correr && !a.Agachado && m > .1f;
            var antes = a.Pos; if (m > .05f) a.Pos = Mapa.Mover(a.Pos, c.X * v * dt, c.Z * v * dt);
            a.Vel = antes.Dist(a.Pos) / Math.Max(dt, 1e-5f);
            if (a.Papel == Papel.Procurador) a.Yaw = c.YawOlhar; else if (m > .05f) a.Yaw = Girar(a.Yaw, Rumo(c.X, c.Z), 720 * dt);
        }

        // ---------- quem se esconde ----------
        void PensarEscondido(Agente a, float dt)
        {
            if (a.Esconderijo == null) EscolherEsconderijo(a, Fase == Fase.Contando ? R.VelCorrer * (R.TempoRestanteDe(Relogio) - .5f) : 9f);
            bool chegou = !Seguir(a, a.Agachado ? R.VelAgachado : Fase == Fase.Contando ? R.VelCorrer * .95f : a.Correndo ? R.VelCorrer : R.VelAndar, dt);
            if (chegou) { a.Agachado = true; a.Correndo = false; }
            if (Fase != Fase.Procurando) return;
            a.Pensa -= dt; if (a.Pensa > 0) return; a.Pensa = .8f + (float)sorte.NextDouble();
            float d = a.Pos.Dist(Procurador.Pos); bool visto = Mapa.Exposicao(Procurador.Pos, 1.62f, a.Pos, a.Agachado) > 0;
            if (chegou && ((visto && a.Suspeita > .25f && a.Suspeita < .8f) || (!visto && d < 3.2f && sorte.NextDouble() < .25)))
            { a.Agachado = false; a.Correndo = visto; EscolherEsconderijo(a, 11f); }     // foge ou troca de lugar
        }
        void EscolherEsconderijo(Agente a, float alcance)
        {
            float melhor = -1e9f; Ponto? esc = null;
            for (int i = 0; i < Mapa.Esconderijos.Count; i++)
            {
                var e = Mapa.Esconderijos[i]; float d = e.Dist(a.Pos); if (d * 1.35f > alcance) continue;
                bool ocupado = false; foreach (var o in Agentes) if (o != a && o.Esconderijo != null && o.Esconderijo.Value.Dist(e) < 1f) ocupado = true;
                if (ocupado) continue;
                float nota = (float)sorte.NextDouble() * 6f - i * .06f + Math.Min(8f, e.Dist(Procurador.Pos)) * .7f;
                if (Fase == Fase.Procurando && Mapa.Exposicao(Procurador.Pos, 1.62f, e, true) > 0) nota -= 6;
                if (nota > melhor) { melhor = nota; esc = e; }
            }
            a.Esconderijo = esc ?? a.Pos; a.Rota = Mapa.Caminho(a.Pos, a.Esconderijo.Value); a.Passo = 0;
        }

        // ---------- quem procura (so usa o que viu ou ouviu, nunca a posicao real) ----------
        void PensarProcurador(Agente a, float dt)
        {
            Agente foco = null; foreach (var h in Agentes) if (h.Papel == Papel.Escondido && !h.Encontrado && h.Suspeita > .2f && (foco == null || h.Suspeita > foco.Suspeita)) foco = h;
            if (foco != null && Mapa.Exposicao(a.Pos, 1.62f, foco.Pos, foco.Agachado) > 0) { alerta = foco.Pos; alertaAte = t + 5; a.Rota = null; }
            else foreach (var h in Agentes)
                    if (h.Papel == Papel.Escondido && !h.Encontrado && h.Correndo && h.Vel > 2.5f && h.Pos.Dist(a.Pos) < R.RaioRuido && (alerta == null || t > alertaAte - 3.5f))
                    { alerta = new Ponto(h.Pos.X + Ruido(), h.Pos.Z + Ruido()); alertaAte = t + 5; a.Rota = null; }
            if (olhar > 0 && alerta == null) { olhar -= dt; a.Yaw += 95f * dt * giro; return; }     // para e olha em volta
            if (a.Rota == null)
            {
                Ponto dest;
                if (alerta != null) dest = alerta.Value;
                else
                {
                    if (alvo < 0 || pontos <= 0)                       // proximo comodo: o que nao ve ha mais tempo, com preferencia pelos perto
                    {
                        float melhor = -1e9f; int novo = 0;
                        for (int i = 0; i < visitado.Length; i++)
                        { var c = Centro(i); float n = Math.Min(90, t - visitado[i]) * .35f - c.Dist(a.Pos) * .5f + (float)sorte.NextDouble() * 9f; if (i == alvo) n -= 40; if (n > melhor) { melhor = n; novo = i; } }
                        alvo = novo; pontos = R.PontosPorComodo; visitado[alvo] = t;
                    }
                    pontos--; dest = PontoNoComodo(alvo, a.Pos);
                }
                a.Rota = Mapa.Caminho(a.Pos, dest); a.Passo = 0;
            }
            bool andou = Seguir(a, alerta != null ? R.VelInvestiga : R.VelBusca, dt);
            if (!andou) { a.Rota = null; alerta = null; olhar = 1.3f; giro = sorte.Next(2) * 2 - 1; }
        }
        Ponto Centro(int i)
        {
            if (Mapa.Comodos.Count == 0) return a0; var c = Mapa.Comodos[i]; return new Ponto((c[0] + c[2]) / 2, (c[1] + c[3]) / 2);
        }
        Ponto PontoNoComodo(int i, Ponto de)                            // ponto livre do comodo, longe de onde ja esta
        {
            float[] c = Mapa.Comodos.Count > 0 ? Mapa.Comodos[i] : new[] { 0f, 0f, Mapa.L * Mapa.Celula, Mapa.P * Mapa.Celula }; var r = de; float melhor = -1;
            for (int k = 0; k < 12; k++)
            {
                var q = new Ponto(c[0] + (c[2] - c[0]) * (float)sorte.NextDouble(), c[1] + (c[3] - c[1]) * (float)sorte.NextDouble()); if (!Mapa.Cabe(q, Mapa.RaioCorpo)) continue;
                float n = Math.Min(4f, q.Dist(de)) + (float)sorte.NextDouble() * 2; if (n > melhor) { melhor = n; r = q; }
            }
            return r;
        }
        float Ruido() { return ((float)sorte.NextDouble() - .5f) * 2.4f; }

        void Perceber(float dt)
        {
            var p = Procurador;
            foreach (var a in Agentes)
            {
                if (a.Papel != Papel.Escondido || a.Encontrado) continue;
                float g = Percepcao(p, a);
                a.Suspeita = Math.Max(0, Math.Min(1, a.Suspeita + (g > 0 ? g : -R.Esquece) * dt));
                if (a.Suspeita >= 1) { a.Encontrado = true; a.EncontradoEm = Relogio; a.Agachado = false; a.Rota = null; if (!p.Humano) { pausa = t + R.PausaAoAchar; alerta = null; p.Rota = null; }
                    if (AoEncontrar != null) AoEncontrar(a); }
            }
        }
        /// <summary>Velocidade com que o procurador percebe alguem: distancia, angulo, postura, movimento e luz.</summary>
        public float Percepcao(Agente p, Agente a)
        {
            float d = p.Pos.Dist(a.Pos), ang = Math.Abs(Dif(p.Yaw, Rumo(a.Pos.X - p.Pos.X, a.Pos.Z - p.Pos.Z))); float meio = p.Humano ? 24f : R.MeioAngulo;
            if (d > R.Alcance || (ang > meio && d > 1.0f)) return 0;
            float exp = Mapa.Exposicao(p.Pos, p.AlturaOlho, a.Pos, a.Agachado); if (exp <= 0) return 0;
            float perto = 1f - d / (R.Alcance * 1.1f); float luz = .45f + .55f * Math.Min(1f, Mapa.Claridade(a.Pos) * 2f);
            return R.Percepcao * exp * (.25f + 2.2f * perto * perto) * (a.Agachado ? .65f : 1f) * (a.Vel > .3f ? 1.3f : 1f) * Math.Max(luz, d < 2f ? 1f : 0f);
        }

        // ---------- auxiliares ----------
        bool Seguir(Agente a, float v, float dt)
        {
            if (a.Rota == null || a.Passo >= a.Rota.Count) return false;
            var d = a.Rota[a.Passo]; float dist = a.Pos.Dist(d), passo = v * dt;
            if (dist > .01f) a.Yaw = Girar(a.Yaw, Rumo(d.X - a.Pos.X, d.Z - a.Pos.Z), 420 * dt);
            if (dist <= passo) { a.Pos = d; a.Passo++; } else a.Pos = new Ponto(a.Pos.X + (d.X - a.Pos.X) / dist * passo, a.Pos.Z + (d.Z - a.Pos.Z) / dist * passo);
            a.Vel = v; return true;
        }
        public static float Rumo(float x, float z) { return (float)(Math.Atan2(x, z) * 180 / Math.PI); }
        public static float Dif(float a, float b) { float d = (b - a) % 360; if (d > 180) d -= 360; if (d < -180) d += 360; return d; }
        static float Girar(float a, float b, float max) { float d = Dif(a, b); return a + Math.Max(-max, Math.Min(max, d)); }
    }

    static class Extensao { public static float TempoRestanteDe(this Regras r, float relogio) { return Math.Max(1f, r.Contagem - relogio); } }
}
