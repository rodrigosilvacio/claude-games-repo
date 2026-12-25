using System.Collections.Generic;
using Esconde.Nucleo;
using UnityEngine;

namespace Esconde.Jogo
{
    /// <summary>Ponto de entrada: monta tudo por codigo, entao a cena fica vazia.</summary>
    public class Jogo : MonoBehaviour
    {
        Mapa mapa; Partida partida; CameraJogo cam; Interface ui; Sons sons; GameObject elenco; readonly List<Personagem> pessoas = new List<Personagem>(); readonly Vector4[] corpos = new Vector4[6];
        bool agachar, jogando; int ultimo; float girar, fimEm = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Comecar() { if (FindAnyObjectByType<Jogo>() == null) new GameObject("Jogo").AddComponent<Jogo>(); }

        void Start()
        {
            QualitySettings.skinWeights = SkinWeights.FourBones; QualitySettings.antiAliasing = 4; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; QualitySettings.shadows = ShadowQuality.Disable;
            RenderSettings.fog = false; mapa = Mapa.Ler(Resources.Load<TextAsset>("Casa/mapa").bytes); Personagem.Mapa = mapa; Casa.Montar();
            var o = new GameObject("Camera"); var c = o.AddComponent<Camera>(); c.fieldOfView = 62; c.nearClipPlane = .05f; c.farClipPlane = 60; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.01f, .012f, .02f); c.allowMSAA = true; c.allowHDR = false;
            o.AddComponent<AudioListener>(); cam = o.AddComponent<CameraJogo>(); cam.Mapa = mapa; sons = gameObject.AddComponent<Sons>();
            ui = new GameObject("Interface").AddComponent<Interface>(); ui.AoJogar = Jogar; ui.AoMenu = Menu; ui.Montar(); Menu();
        }

        void Elenco()
        {
            if (elenco != null) Destroy(elenco); elenco = new GameObject("Elenco"); pessoas.Clear();
            foreach (var a in partida.Agentes)
            {
                var p = Personagem.Criar(a, elenco.transform); var ag = a;
                p.AoPisar = () => { if (!ag.Agachado) sons.Passo(Vector3.Distance(cam.transform.position, p.transform.position), ag.Vel > 2.6f); }; pessoas.Add(p);
            }
        }
        void Menu() { jogando = false; fimEm = -1; partida = new Partida(mapa, new Regras { Contagem = 6 }, Papel.Escondido, Random.Range(0, 99999), false); Elenco(); ui.MostrarMenu(); Soltar(); }
        void Jogar(Papel papel, Dificuldade d)
        {
            partida = new Partida(mapa, Regras.Para(d), papel, Random.Range(0, 99999)); Elenco(); jogando = true; agachar = false; ultimo = 0; fimEm = -1; cam.Yaw = mapa.YawContagem + (papel == Papel.Escondido ? 180 : 0); cam.Pitch = papel == Papel.Escondido ? 12 : 0;
            partida.AoEncontrar += a => { sons.Achou(); ui.Avisar(a.Humano ? "Acharam você" : a.Nome + " foi achado" + (a.Id == 1 || a.Id == 3 ? "a" : "")); if (a.Humano) agachar = false; };
            partida.AoMudarFase += f => { if (f == Fase.Procurando) { sons.Inicio(); ui.Avisar(papel == Papel.Escondido ? "Lá vem quem procura" : "Pronto ou não, lá vou eu"); } else { sons.Fim(partida.JogadorVenceu); fimEm = Time.time + 1.4f; } };
            ui.MostrarHud(); Prender();
        }
        static void Prender() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        static void Soltar() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); var cmd = new Comando(); bool ativo = jogando && partida.Fase != Fase.Fim, preso = Cursor.lockState == CursorLockMode.Locked;
            if (ativo && !preso) { ui.Pausar(true); if (Input.GetMouseButtonDown(0)) Prender(); Desenhar(0); return; }
            ui.Pausar(false);
            if (ativo)
            {
                cam.Olhar(Mathf.Clamp(Input.GetAxisRaw("Mouse X"), -25, 25) * 1.9f, Mathf.Clamp(Input.GetAxisRaw("Mouse Y"), -25, 25) * 1.6f);
                if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl)) agachar = !agachar;
                float x = (T(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) - (T(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0), z = (T(KeyCode.W, KeyCode.UpArrow) ? 1 : 0) - (T(KeyCode.S, KeyCode.DownArrow) ? 1 : 0);
                var v = Quaternion.Euler(0, cam.Yaw, 0) * new Vector3(x, 0, z); cmd.X = v.x; cmd.Z = v.z; cmd.Correr = T(KeyCode.LeftShift, KeyCode.RightShift); if (cmd.Correr && v.sqrMagnitude > .1f) agachar = false; cmd.Agachar = agachar; cmd.YawOlhar = cam.Yaw;
            }
            partida.Avancar(dt, cmd);
            if (jogando && partida.Fase == Fase.Contando) { int n = Mathf.FloorToInt(partida.Relogio) + 1; if (n != ultimo) { ultimo = n; sons.Toque(); } }
            if (ativo && partida.Jogador.Papel == Papel.Escondido && !partida.Jogador.Encontrado && partida.Fase == Fase.Procurando) sons.Coracao(Mathf.Max(partida.Jogador.Suspeita, Mathf.Clamp01(1 - partida.Jogador.Pos.Dist(partida.Procurador.Pos) / 6f)), dt);
            if (!jogando && partida.Fase == Fase.Fim) { Menu(); return; }
            if (fimEm > 0 && Time.time > fimEm) { fimEm = -1; ui.MostrarFim(partida); Soltar(); }
            if (ativo) ui.Atualizar(partida); Desenhar(dt);
        }
        static bool T(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b); }

        void Desenhar(float dt)
        {
            for (int i = 0; i < pessoas.Count; i++) { pessoas[i].Atualizar(partida, dt); var a = pessoas[i].Agente; corpos[i] = new Vector4(a.Pos.X, a.Agachado ? .45f : .85f, a.Pos.Z, 1); }
            Shader.SetGlobalVectorArray("_Corpos", corpos);
            bool livre = !jogando || partida.Fase == Fase.Fim; var foco = !jogando || partida.Jogador.Encontrado ? partida.Procurador : partida.Jogador;
            if (jogando && partida.Fase == Fase.Fim) { foco = partida.Jogador; girar += dt * 14; cam.Yaw = foco.Yaw + 180 + girar; cam.Pitch = 10; }
            else if (livre || partida.Jogador.Encontrado) { if (!jogando) { cam.Yaw = Mathf.LerpAngle(cam.Yaw, foco.Yaw, dt * 1.2f); cam.Pitch = 9; } girar = 0; } else girar = 0;
            bool primeira = jogando && partida.Fase != Fase.Fim && partida.Jogador.Papel == Papel.Procurador; if (jogando && partida.Jogador.Papel == Papel.Procurador) pessoas[5].gameObject.SetActive(!primeira); cam.Seguir(foco, primeira, dt);
        }
    }
}
