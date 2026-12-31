#nullable disable
using Worldloom.Features.Colossi.Data;
using Worldloom.Features.Colossi.Domain;
namespace Worldloom.Test;

/// <summary>El claro del lomo (`colosales.md` §10.5).</summary>
public static class ClaroTestLib
{
    public static void MainOf()
    {
        Comprobar.Test("cada titán con claro tiene su jardín, igual en toda máquina y sin tapar la piedra", () =>
        {
            foreach (var k in ColossusKind.Values)
            {
                if (k.Plaza <= 0) continue;
                ColossusYard a = new(k, 7), b = new(k, 7);
                Comprobar.Expect(a.Kinds.Count == b.Kinds.Count && a.Props.Length == b.Props.Length, true);
                long tris = (a.Ground.Indices.Length + a.Built.Indices.Length) / 3, near = 0;
                for (var i = 0; i < a.Kinds.Count; i++)
                {
                    var (m, n) = (a.Kinds[i], b.Kinds[i]);
                    Comprobar.Expect(System.Linq.Enumerable.SequenceEqual(m.Copies, n.Copies), true);
                    var cost = m.Mesh.Indices.Length / 3 * (m.Copies.Length / YardKind.Stride);
                    if (m.Near) near += cost; else tris += cost;
                    foreach (var v in m.Mesh.Positions) if (!float.IsFinite(v)) throw new System.Exception("vértice sin número");
                    for (var c = 0; c < m.Copies.Length; c += YardKind.Stride)
                    {
                        double x = m.Copies[c], z = m.Copies[c + 2];
                        Comprobar.Expect(k.Radial(x / k.Scale, z / k.Scale) < k.Plaza, true);
                        Comprobar.Expect((x - k.Stone.X) * (x - k.Stone.X) + (z - k.Stone.Z) * (z - k.Stone.Z) > 9, true);
                    }
                }
                System.Console.WriteLine($"  {k.EnumName}: {tris} triángulos, {near} de pasto, {a.Props.Length / 9} choques");
                Comprobar.Expect(tris < 300000, true);
                Comprobar.Expect(near < 900000, true);
                Comprobar.Expect(a.Props.Length / 9 < 260, true);
            }
        });
    }
}
