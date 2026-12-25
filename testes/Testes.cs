using System.Collections.Generic;
using System;
using System.IO;
using Esconde.Nucleo;

/// <summary>Testes das regras, sem Unity. Uso: dotnet run --project testes [caminho do mapa.bytes]</summary>
static class Testes
{
    static int falhas;
    static void Ok(bool c, string n) { Console.WriteLine((c ? "ok     " : "FALHOU ") + n); if (!c) falhas++; }

    static Mapa Sala()                       // sala 12x8 com uma parede alta e um sofa baixo
    {
        var m = new Mapa { L = 120, P = 80, Celula = .1f, X0 = 0, Z0 = 0, Contagem = new Ponto(2, 4) }; m.Altura = new float[9600]; m.Luz = new byte[28800];
        for (int i = 0; i < m.Luz.Length; i++) m.Luz[i] = 128;
        for (int z = 0; z < 80; z++) for (int x = 0; x < 120; x++)
        {
            float h = 0; if (x < 1 || z < 1 || x > 118 || z > 78) h = 2.8f; if (x >= 60 && x < 62 && z < 50) h = 2.8f; if (x >= 85 && x < 95 && z >= 20 && z < 45) h = .85f; m.Altura[z * 120 + x] = h;
        }
        m.Preparar(); return m;
    }

    static int Main(string[] a)
    {
        var s = Sala(); var sofaA = new Ponto(8, 3.2f); var sofaB = new Ponto(9.9f, 3.2f);
        Ok(!s.Ve(new Ponto(5, 2), 1.6f, new Ponto(8, 2), 1.6f), "parede bloqueia a visao");
        Ok(s.Exposicao(sofaA, 1.62f, sofaB, false) == 1f, "de pe atras do sofa: totalmente visivel");
        Ok(s.Exposicao(new Ponto(7, 3.2f), 1.62f, sofaB, true) < 1f, "agachado atras do sofa: menos visivel");
        Ok(s.Mover(new Ponto(5.5f, 2), 3, 0).X < 6f, "corpo nao atravessa parede");
        var r = s.Caminho(new Ponto(2, 2), new Ponto(10, 1.2f)); Ok(r.Count > 0 && r[r.Count - 1].Dist(new Ponto(10, 1.2f)) < .3f, "rota contorna a parede");
        Ok(s.Esconderijos.Count > 5, "encontra esconderijos sozinho: " + s.Esconderijos.Count);

        var p = new Partida(s, new Regras(), Papel.Escondido, 1); int fases = 0; p.AoMudarFase += f => fases++;
        Ok(p.Agentes.Count == 6 && p.Restantes == 5, "cinco se escondem e um procura");
        for (int i = 0; i < 299; i++) p.Avancar(1 / 30f, new Comando()); Ok(p.Fase == Fase.Contando, "ainda contando antes de 10 s");
        for (int i = 0; i < 3; i++) p.Avancar(1 / 30f, new Comando()); Ok(p.Fase == Fase.Procurando, "procura comeca depois de 10 s");
        while (p.Fase != Fase.Fim) p.Avancar(1 / 30f, new Comando()); Ok(fases == 2 && (p.Restantes == 0 || p.Relogio >= 120), "termina no tempo limite ou quando todos sao achados");
        Ok(p.JogadorVenceu == !p.Jogador.Encontrado, "quem se esconde vence se nao foi achado");
        var q = new Partida(s, new Regras(), Papel.Procurador, 2); var ini = q.Procurador.Pos; for (int i = 0; i < 200; i++) q.Avancar(1 / 30f, new Comando { X = 1 }); Ok(q.Procurador.Pos.Dist(ini) < .01f, "quem conta nao sai do lugar");

        if (a.Length > 0 && File.Exists(a[0])) Casa(Mapa.Ler(File.ReadAllBytes(a[0])));
        Console.WriteLine(falhas == 0 ? "TUDO CERTO" : falhas + " FALHA(S)"); return falhas == 0 ? 0 : 1;
    }

    static void Casa(Mapa m)
    {
        Ok(m.Esconderijos.Count >= 15, "casa: esconderijos " + m.Esconderijos.Count); bool rotas = true;
        foreach (var e in m.Esconderijos) if (m.Caminho(m.Contagem, e).Count == 0) rotas = false; Ok(rotas, "casa: todos os esconderijos sao alcancaveis");
        for (int k = 0; k < m.Comodos.Count; k++) { var c = m.Comodos[k]; var alvo = m.MaisProximoLivre(new Ponto((c[0] + c[2]) / 2, (c[1] + c[3]) / 2)); Ok(m.Caminho(m.Contagem, alvo).Count > 0, "casa: chega em " + m.NomesComodos[k]); }
        var medias = new List<float>();
        foreach (Dificuldade d in Enum.GetValues(typeof(Dificuldade)))
        {
            int n = 60; var h = new int[6]; float soma = 0; double pior = 0; bool dentro = true;
            for (int i = 0; i < n; i++)
            {
                var p = new Partida(m, Regras.Para(d), Papel.Escondido, i, false); var rel = new System.Diagnostics.Stopwatch();
                while (p.Fase != Fase.Fim) { rel.Restart(); p.Avancar(1 / 30f, new Comando()); pior = Math.Max(pior, rel.Elapsed.TotalMilliseconds); foreach (var g in p.Agentes) if (!m.Cabe(g.Pos, .12f)) dentro = false; }
                h[p.Restantes]++; soma += p.Restantes;
            }
            medias.Add(soma / n);
            Console.WriteLine("       " + d + ": escapam em media " + (soma / n).ToString("0.0") + " de 5  [" + string.Join(" ", h) + "]  pior quadro " + pior.ToString("0.0") + " ms"); Ok(dentro, "casa: ninguem entra em parede (" + d + ")");
            if (d == Dificuldade.Normal) Ok(soma / n > .8f && soma / n < 3.6f, "casa: dificuldade normal equilibrada");
        }
        Ok(medias[0] > medias[1] && medias[1] > medias[2], "casa: facil > normal > dificil");
    }
}
