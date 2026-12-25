using UnityEngine;
using UnityEngine.Rendering;

namespace Esconde.Jogo
{
    /// <summary>Monta a casa: malhas e luz global pre-calculadas no Blender (ferramentas/casa.py).</summary>
    public static class Casa
    {
        public static GameObject Montar()
        {
            var raiz = new GameObject("Casa"); var sh = Leitura.Sombreador("Casa");
            Shader.SetGlobalTexture("_Ambiente", Resources.Load<Texture2D>("Casa/ambiente"));
            using (var r = Leitura.Abrir("Casa/casa"))
            {
                int n = r.ReadInt32();
                for (int k = 0; k < n; k++)
                {
                    string nome = r.Texto(); int mapaDeLuz = r.ReadInt32(); int recorte = r.ReadInt32(); float brilho = r.ReadSingle();
                    int nv = r.ReadInt32(); var p = new Vector3[nv]; var nr = new Vector3[nv]; var tg = new Vector4[nv]; var u = new Vector2[nv]; var u2 = new Vector2[nv];
                    for (int i = 0; i < nv; i++) { p[i] = r.V3(); nr[i] = r.V3(); var t = r.V3(); tg[i] = new Vector4(t.x, t.y, t.z, r.ReadSingle()); u[i] = r.V2(); u2[i] = r.V2(); }
                    var cor = new Color32[nv]; for (int i = 0; i < nv; i++) { var b = r.ReadBytes(4); cor[i] = new Color32(b[0], b[1], b[2], b[3]); }
                    var idx = r.Inteiros(r.ReadInt32());
                    var m = new Mesh { name = nome, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                    m.vertices = p; m.normals = nr; m.tangents = tg; m.uv = u; m.uv2 = u2; m.colors32 = cor; m.triangles = idx; m.RecalculateBounds(); m.UploadMeshData(true);
                    var o = new GameObject(nome); o.transform.SetParent(raiz.transform, false); o.isStatic = true;
                    o.AddComponent<MeshFilter>().sharedMesh = m;
                    var mat = new Material(sh); mat.mainTexture = Resources.Load<Texture2D>("Casa/" + nome);
                    var nm = Resources.Load<Texture2D>("Casa/" + nome + "_n"); if (nm != null) mat.SetTexture("_Normal", nm);
                    var ru = Resources.Load<Texture2D>("Casa/" + nome + "_r"); if (ru != null) mat.SetTexture("_Rugosidade", ru);
                    if (mapaDeLuz >= 0) mat.SetTexture("_Luz", Resources.Load<Texture2D>("Casa/luz_" + mapaDeLuz));
                    mat.SetFloat("_LuzNoVertice", mapaDeLuz < 0 ? 1 : 0); mat.SetFloat("_Recorte", recorte); mat.SetFloat("_Brilho", brilho);
                    if (recorte == 1) mat.SetFloat("_Lados", (float)CullMode.Off);
                    var mr = o.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            }
            return raiz;
        }
    }
}
