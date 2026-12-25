using System.Collections.Generic;
using Esconde.Nucleo;
using UnityEngine;
using UnityEngine.Rendering;

namespace Esconde.Jogo
{
    public class Clipe { public int Quadros; public float Duracao, Velocidade; public Vector3[] Raiz; public Quaternion[] Giros; }

    /// <summary>Avatar com esqueleto e mistura de animacoes. A posicao vem sempre da simulacao.</summary>
    public class Personagem : MonoBehaviour
    {
        static readonly string[] Modelos = { "Male_Adult_04", "Female_Adult_01", "Male_Adult_12", "Female_Adult_08", "Male_Adult_06", "Male_Adult_07" };
        static readonly Dictionary<string, Dictionary<string, Clipe>> cache = new Dictionary<string, Dictionary<string, Clipe>>();
        Transform[] ossos; Dictionary<string, Clipe> clipes; SkinnedMeshRenderer pele; MaterialPropertyBlock bloco;
        string atual = "parado"; Clipe a, b; float ta, tb, mistura = 1; Color luz = Color.white;
        public Agente Agente; public System.Action AoPisar;

        public static Personagem Criar(Agente ag, Transform pai)
        {
            string nome = Modelos[ag.Id]; var o = new GameObject(ag.Nome); o.transform.SetParent(pai, false);
            var p = o.AddComponent<Personagem>(); p.Agente = ag; p.clipes = Clipes(nome[0] == 'M' ? "m" : "f"); p.MontarMalha(nome);
            p.a = p.b = p.clipes["parado"]; p.ta = Random.value * 5; p.Posicionar(1); return p;
        }

        static Dictionary<string, Clipe> Clipes(string g)
        {
            Dictionary<string, Clipe> d; if (cache.TryGetValue(g, out d)) return d; d = new Dictionary<string, Clipe>();
            using (var r = Leitura.Abrir("Personagens/anim_" + g))
            {
                int nb = r.ReadInt32(); for (int i = 0; i < nb; i++) r.Texto();
                int nc = r.ReadInt32();
                for (int k = 0; k < nc; k++)
                {
                    string n = r.Texto(); var c = new Clipe { Quadros = r.ReadInt32(), Duracao = r.ReadSingle(), Velocidade = r.ReadSingle() }; r.ReadSingle();
                    c.Raiz = new Vector3[c.Quadros]; for (int i = 0; i < c.Quadros; i++) c.Raiz[i] = r.V3();
                    c.Giros = new Quaternion[c.Quadros * nb]; const float s = 1f / 32767f;
                    for (int i = 0; i < c.Giros.Length; i++) c.Giros[i] = new Quaternion(r.ReadInt16() * s, r.ReadInt16() * s, r.ReadInt16() * s, r.ReadInt16() * s);
                    d[n] = c;
                }
            }
            cache[g] = d; return d;
        }

        void MontarMalha(string nome)
        {
            using (var r = Leitura.Abrir("Personagens/" + nome))
            {
                int nb = r.ReadInt32(); ossos = new Transform[nb]; var bind = new Matrix4x4[nb]; var mundo = new Matrix4x4[nb];
                for (int i = 0; i < nb; i++)
                {
                    string on = r.Texto(); int pai = r.ReadInt32(); var t = new GameObject(on).transform; var pos = r.V3(); var q = r.Q();
                    t.SetParent(pai < 0 ? transform : ossos[pai], false); t.localPosition = pos; t.localRotation = q; ossos[i] = t;
                    var l = Matrix4x4.TRS(pos, q, Vector3.one); mundo[i] = pai < 0 ? l : mundo[pai] * l; bind[i] = mundo[i].inverse;
                }
                int nv = r.ReadInt32(); var v = new Vector3[nv]; var n = new Vector3[nv]; var u = new Vector2[nv]; var bw = new BoneWeight[nv];
                for (int i = 0; i < nv; i++) { v[i] = r.V3(); n[i] = r.V3(); u[i] = r.V2(); }
                for (int i = 0; i < nv; i++) { bw[i].weight0 = r.ReadSingle(); bw[i].weight1 = r.ReadSingle(); bw[i].weight2 = r.ReadSingle(); bw[i].weight3 = r.ReadSingle(); }
                for (int i = 0; i < nv; i++) { bw[i].boneIndex0 = r.ReadInt32(); bw[i].boneIndex1 = r.ReadInt32(); bw[i].boneIndex2 = r.ReadInt32(); bw[i].boneIndex3 = r.ReadInt32(); }
                var m = new Mesh { name = nome, vertices = v, normals = n, uv = u, boneWeights = bw, bindposes = bind }; int ns = r.ReadInt32(); m.subMeshCount = ns;
                var mats = new Material[ns]; var sh = Leitura.Sombreador("Pessoa");
                for (int s = 0; s < ns; s++)
                {
                    string parte = r.Texto(); m.SetTriangles(r.Inteiros(r.ReadInt32()), s); var mat = new Material(sh);
                    mat.mainTexture = Resources.Load<Texture2D>("Personagens/" + nome + "_" + parte);
                    var nm = Resources.Load<Texture2D>("Personagens/" + nome + "_" + parte + "_n"); if (nm != null) mat.SetTexture("_Normal", nm);
                    mat.SetFloat("_Pele", parte == "head" ? 1 : 0);
                    if (parte == "opacity") { mat.SetFloat("_Recorte", 1); mat.SetFloat("_Lados", (float)CullMode.Off); }
                    mats[s] = mat;
                }
                m.RecalculateTangents(); m.RecalculateBounds();
                pele = new GameObject("Pele").AddComponent<SkinnedMeshRenderer>(); pele.transform.SetParent(transform, false);
                pele.sharedMesh = m; pele.bones = ossos; pele.sharedMaterials = mats; pele.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(2.2f, 2.4f, 2.2f));
                pele.quality = SkinQuality.Bone4; pele.shadowCastingMode = ShadowCastingMode.Off; bloco = new MaterialPropertyBlock();
            }
        }

        void Tocar(string nome)
        {
            if (nome == atual) return; atual = nome; b = a; tb = ta; a = clipes[nome]; ta = nome == "correr" || nome == "andar" ? tb / b.Duracao % 1f * a.Duracao : 0; mistura = 0;
        }

        /// <summary>Chamado a cada quadro, depois da simulacao.</summary>
        public void Atualizar(Partida jogo, float dt)
        {
            var ag = Agente; float ritmo = 1; string c;
            if (jogo.Fase == Fase.Fim) c = ag.Papel == Papel.Escondido ? (ag.Encontrado ? "triste" : "vitoria") : (jogo.Restantes == 0 ? "vitoria" : "triste");
            else if (ag.Encontrado) c = "triste";
            else if (ag.Vel > 2.6f) c = "correr";
            else if (ag.Vel > .1f) c = "andar";
            else if (ag.Agachado) c = "agachado";
            else c = ag.Papel == Papel.Procurador && jogo.Fase == Fase.Procurando ? "procura" : "parado";
            Tocar(c); if (a.Velocidade > .1f) ritmo = Mathf.Clamp(ag.Vel / a.Velocidade, .6f, 2.2f);
            float antes = ta / a.Duracao; ta += dt * ritmo; tb += dt; mistura = Mathf.Min(1, mistura + dt * 5);
            if (a.Velocidade > .1f && Mathf.Floor(antes * 2) != Mathf.Floor(ta / a.Duracao * 2) && AoPisar != null) AoPisar();
            Posicionar(dt); if (pele.isVisible) Posar();
        }

        void Posicionar(float dt)
        {
            transform.SetPositionAndRotation(new Vector3(Agente.Pos.X, 0, Agente.Pos.Z), Quaternion.Euler(0, Agente.Yaw, 0));
            // andar agachado: abaixa o corpo usando a animacao de andar
            float alvo = Agente.Agachado && Agente.Vel > .1f ? 1 : 0; curvado = Mathf.MoveTowards(curvado, alvo, dt * 5);
            var cor = Luz(Agente.Pos); luz = Color.Lerp(luz, cor, Mathf.Clamp01(dt * 6)); bloco.SetVector("_LuzLocal", new Vector4(luz.r, luz.g, luz.b, 1)); pele.SetPropertyBlock(bloco);
        }
        float curvado; public static Mapa Mapa;
        static Color Luz(Ponto p)
        {
            int x = Mathf.Clamp((int)((p.X - Mapa.X0) / Mapa.Celula), 0, Mapa.L - 1), z = Mathf.Clamp((int)((p.Z - Mapa.Z0) / Mapa.Celula), 0, Mapa.P - 1), i = (z * Mapa.L + x) * 3;
            float r = Mapa.Luz[i] / 255f, g = Mapa.Luz[i + 1] / 255f, b = Mapa.Luz[i + 2] / 255f; return new Color(4 * r * r, 4 * g * g, 4 * b * b, 1);
        }

        void Posar()
        {
            int n = ossos.Length, a0, a1, b0, b1; float fa, fb; Quadro(a, ta, out a0, out a1, out fa); Quadro(b, tb, out b0, out b1, out fb);
            float w = mistura * mistura * (3 - 2 * mistura);
            var raiz = Vector3.Lerp(Vector3.Lerp(b.Raiz[b0], b.Raiz[b1], fb), Vector3.Lerp(a.Raiz[a0], a.Raiz[a1], fa), w); raiz.y -= curvado * .28f; ossos[0].localPosition = raiz;
            for (int i = 0; i < n; i++)
            {
                var q = Misturar(a.Giros[a0 * n + i], a.Giros[a1 * n + i], fa);
                if (w < 1) q = Misturar(Misturar(b.Giros[b0 * n + i], b.Giros[b1 * n + i], fb), q, w);
                ossos[i].localRotation = q;
            }
            if (curvado > 0)
                foreach (var t in ossos)
                {
                    if (t.name == "Bip01 Spine1" || t.name == "Bip01 Spine2") t.rotation = Quaternion.AngleAxis(22 * curvado, transform.right) * t.rotation;
                    else if (t.name.EndsWith("Thigh")) t.rotation = Quaternion.AngleAxis(-42 * curvado, transform.right) * t.rotation;
                    else if (t.name.EndsWith("Calf")) t.rotation = Quaternion.AngleAxis(78 * curvado, transform.right) * t.rotation;
                    else if (t.name.EndsWith("Foot")) t.rotation = Quaternion.AngleAxis(-36 * curvado, transform.right) * t.rotation;
                }
        }
        static void Quadro(Clipe c, float t, out int i, out int j, out float f)
        { float x = Mathf.Repeat(t / c.Duracao, 1f) * (c.Quadros - 1); i = Mathf.Min((int)x, c.Quadros - 2); j = i + 1; f = x - i; }
        static Quaternion Misturar(Quaternion p, Quaternion q, float t)
        {
            float s = p.x * q.x + p.y * q.y + p.z * q.z + p.w * q.w < 0 ? -t : t, u = 1 - t;
            float x = p.x * u + q.x * s, y = p.y * u + q.y * s, z = p.z * u + q.z * s, w = p.w * u + q.w * s, m = 1f / Mathf.Sqrt(x * x + y * y + z * z + w * w);
            return new Quaternion(x * m, y * m, z * m, w * m);
        }
    }
}
