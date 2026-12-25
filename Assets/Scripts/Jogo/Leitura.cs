using System.IO;
using System.Text;
using UnityEngine;

namespace Esconde.Jogo
{
    /// <summary>Leitura dos binarios gerados pelos scripts em ferramentas/.</summary>
    public static class Leitura
    {
        public static BinaryReader Abrir(string recurso)
        {
            var t = Resources.Load<TextAsset>(recurso);
            if (t == null) throw new FileNotFoundException("Recurso ausente: " + recurso);
            return new BinaryReader(new MemoryStream(t.bytes));
        }
        public static string Texto(this BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }
        public static Vector2 V2(this BinaryReader r) { return new Vector2(r.ReadSingle(), r.ReadSingle()); }
        public static Vector3 V3(this BinaryReader r) { return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
        public static Quaternion Q(this BinaryReader r) { return new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
        public static int[] Inteiros(this BinaryReader r, int n) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = r.ReadInt32(); return a; }
        public static Shader Sombreador(string nome) { return Resources.Load<Shader>("Shaders/" + nome); }
    }
}
