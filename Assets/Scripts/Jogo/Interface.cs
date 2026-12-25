using System;
using System.Collections.Generic;
using Esconde.Nucleo;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Esconde.Jogo
{
    /// <summary>Toda a interface, criada por codigo.</summary>
    public class Interface : MonoBehaviour
    {
        static readonly Color Papel_ = new Color(.96f, .93f, .87f), Fundo = new Color(.055f, .05f, .047f, .86f), Ambar = new Color(.96f, .69f, .27f), Vermelho = new Color(.86f, .27f, .2f), Suave = new Color(.96f, .93f, .87f, .62f);
        Font forte, normal; Transform tela; GameObject menu, hud, fim, pausa; Text relogio, contagem, aviso, dica, titFim, subFim, nomeFim; Image olho, fundoOlho, venda, borda; Text rotuloOlho;
        readonly List<Text> nomes = new List<Text>(); float avisoAte; public Action<Papel, Dificuldade> AoJogar; public Action AoMenu;
        Papel papel = Papel.Escondido; Dificuldade dif = Dificuldade.Normal; readonly List<Button> bp = new List<Button>(), bd = new List<Button>(); Text descricao;

        public void Montar()
        {
            forte = Resources.Load<Font>("Fontes/BarlowCondensed-SemiBold"); normal = Resources.Load<Font>("Fontes/BarlowCondensed-Medium");
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; var s = gameObject.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600, 900); s.matchWidthOrHeight = 1; gameObject.AddComponent<GraphicRaycaster>();
            var ev = new GameObject("Eventos"); ev.AddComponent<EventSystem>(); ev.AddComponent<StandaloneInputModule>(); tela = transform;
            borda = Caixa(tela, "Borda", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear); borda.sprite = Vinheta(); borda.color = new Color(0, 0, 0, .55f);
            MontarHud(); MontarMenu(); MontarFim(); MontarPausa(); Mostrar(menu);
        }

        void MontarHud()
        {
            hud = Grupo("Hud"); venda = Caixa(hud.transform, "Venda", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(.02f, .018f, .016f, .97f));
            relogio = Escrever(hud.transform, "", 64, forte, Papel_, new Vector2(.5f, 1), new Vector2(0, -58), new Vector2(400, 80), TextAnchor.MiddleCenter);
            contagem = Escrever(hud.transform, "", 300, forte, Papel_, new Vector2(.5f, .5f), new Vector2(0, 70), new Vector2(700, 360), TextAnchor.MiddleCenter);
            aviso = Escrever(hud.transform, "", 38, normal, Papel_, new Vector2(.5f, .5f), new Vector2(0, -150), new Vector2(1200, 60), TextAnchor.MiddleCenter);
            dica = Escrever(hud.transform, "", 24, normal, Suave, new Vector2(.5f, 0), new Vector2(0, 36), new Vector2(1300, 34), TextAnchor.MiddleCenter);
            for (int i = 0; i < 5; i++) nomes.Add(Escrever(hud.transform, "", 30, normal, Papel_, new Vector2(0, 1), new Vector2(170, -52 - i * 38), new Vector2(270, 38), TextAnchor.MiddleLeft));
            fundoOlho = Caixa(hud.transform, "Medidor", new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-170, 84), new Vector2(170, 92), new Color(1, 1, 1, .16f));
            olho = Caixa(fundoOlho.transform, "Nivel", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero, Ambar);
            rotuloOlho = Escrever(hud.transform, "", 26, normal, Papel_, new Vector2(.5f, 0), new Vector2(0, 116), new Vector2(600, 34), TextAnchor.MiddleCenter);
        }

        void MontarMenu()
        {
            menu = Grupo("Menu"); var p = Caixa(menu.transform, "Painel", Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(620, 0), Fundo).transform; var ce = new Vector2(0, 1);
            Escrever(p, "Esconde-\nEsconde", 118, forte, Papel_, ce, new Vector2(310, -170), new Vector2(480, 240), TextAnchor.MiddleLeft).lineSpacing = .8f;
            Escrever(p, "Dez segundos para sumir.\nDois minutos para não ser achado.", 30, normal, Suave, ce, new Vector2(310, -326), new Vector2(480, 80), TextAnchor.MiddleLeft);
            bp.Add(Botao(p, "Me esconder", new Vector2(187, -430), new Vector2(234, 58), () => Escolher(Papel.Escondido, dif))); bp.Add(Botao(p, "Procurar", new Vector2(433, -430), new Vector2(234, 58), () => Escolher(Papel.Procurador, dif)));
            descricao = Escrever(p, "", 25, normal, Suave, ce, new Vector2(310, -496), new Vector2(480, 64), TextAnchor.UpperLeft);
            string[] n = { "Fácil", "Normal", "Difícil" }; for (int i = 0; i < 3; i++) { var d = (Dificuldade)i; bd.Add(Botao(p, n[i], new Vector2(146 + i * 164, -572), new Vector2(152, 50), () => Escolher(papel, d))); }
            var j = Botao(p, "Jogar", new Vector2(310, -668), new Vector2(480, 74), () => AoJogar(papel, dif)); Pintar(j, Ambar, new Color(.1f, .07f, .03f)); j.GetComponentInChildren<Text>().fontSize = 40;
            Escrever(p, "WASD anda   Mouse olha   Shift corre   C agacha", 24, normal, Suave, ce, new Vector2(310, -760), new Vector2(480, 34), TextAnchor.MiddleLeft);
            Escolher(papel, dif);
        }
        void Escolher(Papel p, Dificuldade d)
        {
            papel = p; dif = d; for (int i = 0; i < 2; i++) Marcar(bp[i], (int)p == i); for (int i = 0; i < 3; i++) Marcar(bd[i], (int)d == i);
            descricao.text = p == Papel.Escondido ? "Você e mais quatro se escondem. Fuja da luz e do olhar de quem procura." : "Conte até dez e encontre os cinco. Mantenha a pessoa no centro da visão.";
        }

        void MontarFim()
        {
            fim = Grupo("Fim"); var p = Caixa(fim.transform, "Faixa", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 330), Fundo).transform; var m = new Vector2(.5f, 1);
            titFim = Escrever(p, "", 86, forte, Papel_, m, new Vector2(0, -68), new Vector2(1300, 100), TextAnchor.MiddleCenter); subFim = Escrever(p, "", 32, normal, Suave, m, new Vector2(0, -136), new Vector2(1300, 40), TextAnchor.MiddleCenter);
            nomeFim = Escrever(p, "", 30, normal, Papel_, m, new Vector2(0, -182), new Vector2(1400, 40), TextAnchor.MiddleCenter);
            Pintar(Botao(p, "Jogar de novo", new Vector2(-145, -264), new Vector2(270, 64), () => AoJogar(papel, dif), m), Ambar, new Color(.1f, .07f, .03f)); Marcar(Botao(p, "Menu", new Vector2(145, -264), new Vector2(270, 64), () => AoMenu(), m), false);
        }
        void MontarPausa()
        {
            pausa = Grupo("Pausa"); Caixa(pausa.transform, "Escuro", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, .6f));
            Escrever(pausa.transform, "Clique para continuar", 60, forte, Papel_, new Vector2(.5f, .5f), Vector2.zero, new Vector2(900, 80), TextAnchor.MiddleCenter); pausa.SetActive(false);
        }

        public void Mostrar(GameObject g) { menu.SetActive(g == menu); hud.SetActive(g == hud); fim.SetActive(g == fim); }
        public void MostrarMenu() { Mostrar(menu); }
        public void MostrarHud() { Mostrar(hud); avisoAte = 0; }
        public void Pausar(bool p) { if (pausa.activeSelf != p) pausa.SetActive(p); }
        public void Avisar(string s, float seg = 2.6f) { aviso.text = s; avisoAte = Time.time + seg; }

        public void Atualizar(Partida p)
        {
            bool conta = p.Fase == Fase.Contando, procura = p.Jogador.Papel == Papel.Procurador;
            venda.enabled = conta && procura; contagem.text = conta ? Mathf.Clamp(Mathf.FloorToInt(p.Relogio) + 1, 1, 10).ToString() : "";
            contagem.fontSize = procura ? 300 : 170; float r = p.TempoRestante; relogio.text = conta ? "" : string.Format("{0}:{1:00}", (int)r / 60, (int)r % 60); relogio.color = r < 15 && !conta ? Vermelho : Papel_;
            if (Time.time > avisoAte) aviso.text = conta ? (procura ? "Não vale espiar" : "Esconda-se") : "";
            dica.text = conta && !procura ? "Shift corre   C agacha" : "";
            for (int i = 0; i < 5; i++) { var a = p.Agentes[i]; nomes[i].text = a.Nome + (a.Encontrado ? "   achado" : ""); nomes[i].color = a.Encontrado ? new Color(.86f, .4f, .33f, .75f) : a.Humano ? Ambar : Papel_; }
            float n = 0; if (procura) foreach (var a in p.Agentes) if (!a.Encontrado && a.Papel == Papel.Escondido) n = Mathf.Max(n, a.Suspeita); if (!procura) n = p.Jogador.Encontrado ? 0 : p.Jogador.Suspeita;
            fundoOlho.gameObject.SetActive(!conta && n > .01f); ((RectTransform)olho.transform).anchorMax = new Vector2(n, 1); olho.color = Color.Lerp(Ambar, Vermelho, n);
            rotuloOlho.text = conta ? "" : procura ? (n > .01f ? "Tem alguém aí" : "") : p.Jogador.Encontrado ? "Acharam você. Assista até o fim." : n > .6f ? "Estão te vendo" : n > .01f ? "Alguém olhou para cá" : "";
        }

        public void MostrarFim(Partida p)
        {
            Mostrar(fim); bool v = p.JogadorVenceu, procura = p.Jogador.Papel == Papel.Procurador; titFim.text = v ? "Você venceu" : "Você perdeu"; titFim.color = v ? Ambar : Vermelho;
            subFim.text = procura ? (v ? "Todos foram encontrados." : p.Restantes == 1 ? "Uma pessoa escapou." : p.Restantes + " pessoas escaparam.") : v ? "O tempo acabou e ninguém te achou." : "Encontraram você em " + Mathf.CeilToInt(p.Jogador.EncontradoEm) + " segundos.";
            var l = new List<string>(); foreach (var a in p.Agentes) if (a.Papel == Papel.Escondido && !a.Encontrado) l.Add(a.Nome); nomeFim.text = l.Count == 0 ? "Vitória de quem procurou: ninguém escapou" : "Escaparam: " + string.Join(", ", l.ToArray());
        }

        // ---------- pecas ----------
        GameObject Grupo(string n) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(tela, false); Esticar((RectTransform)g.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); return g; }
        static void Esticar(RectTransform r, Vector2 a, Vector2 b, Vector2 min, Vector2 max) { r.anchorMin = a; r.anchorMax = b; r.offsetMin = min; r.offsetMax = max; }
        Image Caixa(Transform p, string n, Vector2 a, Vector2 b, Vector2 min, Vector2 max, Color c) { var i = new GameObject(n, typeof(RectTransform)).AddComponent<Image>(); i.transform.SetParent(p, false); Esticar(i.rectTransform, a, b, min, max); i.color = c; i.raycastTarget = false; return i; }
        Text Escrever(Transform p, string s, int tam, Font f, Color c, Vector2 anc, Vector2 pos, Vector2 dim, TextAnchor al)
        {
            var t = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>(); t.transform.SetParent(p, false); t.font = f; t.fontSize = tam; t.color = c; t.text = s; t.alignment = al; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; var r = t.rectTransform; r.anchorMin = r.anchorMax = anc; r.sizeDelta = dim; r.anchoredPosition = pos;
            if (p == hud?.transform) { var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .7f); o.effectDistance = new Vector2(1.5f, -1.5f); } return t;
        }
        Button Botao(Transform p, string s, Vector2 pos, Vector2 dim, Action f, Vector2? anc = null)
        {
            var i = Caixa(p, s, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Color.white); i.raycastTarget = true; var r = i.rectTransform; r.anchorMin = r.anchorMax = anc ?? new Vector2(0, 1); r.sizeDelta = dim; r.anchoredPosition = pos;
            var b = i.gameObject.AddComponent<Button>(); var cores = b.colors; cores.highlightedColor = new Color(.86f, .86f, .86f); cores.pressedColor = new Color(.7f, .7f, .7f); cores.selectedColor = Color.white; b.colors = cores; b.onClick.AddListener(() => f());
            Escrever(i.transform, s, 30, forte, Papel_, new Vector2(.5f, .5f), Vector2.zero, dim, TextAnchor.MiddleCenter); return b;
        }
        static void Pintar(Button b, Color fundo, Color texto) { b.GetComponent<Image>().color = fundo; b.GetComponentInChildren<Text>().color = texto; }
        static void Marcar(Button b, bool on) { Pintar(b, on ? Papel_ : new Color(.24f, .22f, .2f, 1), on ? new Color(.1f, .09f, .08f) : Papel_); }
        static Sprite Vinheta()
        {
            const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = x / (n - 1f) * 2 - 1, v = y / (n - 1f) * 2 - 1; c[y * n + x] = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, (Mathf.Sqrt(u * u + v * v) - .75f) / .75f)); }
            t.SetPixels(c); t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
        }
    }
}
