using Esconde.Nucleo;
using UnityEngine;

namespace Esconde.Jogo
{
    /// <summary>Camera em terceira pessoa que nunca atravessa paredes; primeira pessoa para quem procura.</summary>
    public class CameraJogo : MonoBehaviour
    {
        public Mapa Mapa; public float Yaw, Pitch = 12; float dist = 2.6f; Vector3 foco; bool pronto;
        public void Olhar(float dx, float dy) { Yaw += dx; Pitch = Mathf.Clamp(Pitch - dy, -35, 60); }
        public void Seguir(Agente a, bool primeiraPessoa, float dt)
        {
            float h = a.Agachado ? .95f : 1.55f; var alvo = new Vector3(a.Pos.X, h, a.Pos.Z);
            if (!pronto || primeiraPessoa) foco = primeiraPessoa && pronto ? new Vector3(alvo.x, Mathf.Lerp(foco.y, 1.64f, dt * 8), alvo.z) : alvo; else foco = Vector3.Lerp(foco, alvo, 1 - Mathf.Exp(-14 * dt));
            pronto = true; var rot = Quaternion.Euler(Pitch, Yaw, 0);
            if (primeiraPessoa) { transform.SetPositionAndRotation(foco + rot * new Vector3(0, 0, .12f), rot); return; }
            var lado = rot * new Vector3(.38f, .1f, 0); var origem = foco; float livreLado = Livre(origem, lado); origem += lado * livreLado;
            float d = 2.6f * Livre(origem, rot * new Vector3(0, 0, -2.6f)); dist = d < dist ? d : Mathf.Lerp(dist, d, 1 - Mathf.Exp(-5 * dt));
            transform.SetPositionAndRotation(origem + rot * new Vector3(0, 0, -Mathf.Max(.25f, dist)), rot);
        }
        float Livre(Vector3 o, Vector3 v)             // fracao do trajeto sem obstaculo
        {
            const int n = 40;
            for (int i = 1; i <= n; i++)
            {
                var p = o + v * (i / (float)n + .06f);
                if (p.y < .15f || p.y > 2.6f || Bate(p)) return Mathf.Max(0, (i - 1) / (float)n - .05f);
            }
            return 1;
        }
        bool Bate(Vector3 p) { for (int k = 0; k < 4; k++) if (Mapa.AlturaEm(p.x + (k % 2 * 2 - 1) * .1f, p.z + (k / 2 * 2 - 1) * .1f) > p.y - .05f) return true; return false; }
    }
}
