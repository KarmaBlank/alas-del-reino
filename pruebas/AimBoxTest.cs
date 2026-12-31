#nullable disable
namespace Worldloom.Test;

using Worldloom.Features.Building.Data;
using Worldloom.Features.Building.Domain;

/// <summary>La caja de apuntar es la de lo que se ve, y nada queda tomado al borrar (`construccion_v3.md` §3.2).</summary>
public static class AimBoxTestLib
{
    static void Ok(bool c, string why) { if (!c) throw new System.Exception(why); }

    public static void MainOf()
    {
        Comprobar.Test("la caja de los techos y las paredes no sobra", () =>
        {
            foreach (var d in Pieces.All)
            {
                if (d.Layer != CellLayer.Roof && d.Snap != Snap.Edge) continue;
                var m = PieceMeshes.Build(d.Id);
                var (lo, hi) = PieceRecords.AimBox(d);
                double a = 1e9, b = -1e9;
                for (int i = 1; i < m.Positions.Length; i += 3) { a = System.Math.Min(a, m.Positions[i]); b = System.Math.Max(b, m.Positions[i]); }
                Ok(a - lo.Y < 0.2 && hi.Y - b < 0.2, $"{d.Id}: modelo {a:F2}..{b:F2}, caja {lo.Y:F2}..{hi.Y:F2}");
            }
        });
        var at = Vector3.Create(0, 12500, 0);
        var up = Vector3.Create(0, 1, 0);
        Comprobar.Test("se apunta a través del establo, y no a través de su techo", () =>
        {
            var b = new BuildBase(1, at, up, "x");
            var p = new PieceRecord(id: 2, @base: 1, type: Pieces.Establo, x: 0, z: 0, h: 0, yaw: 0, author: "", born: 0);
            var side = b.Frame.ToWorld(0.3, 5, 0.9);
            var down = b.Frame.ToWorld(0.3, 0.1, 5);
            Ok(PieceRecords.RayHit(b, p, down, b.Frame.Up * -1.0, 20) is { } t && t.Item1 > 3 && t.Item2.Dot(b.Frame.Up) > 0.3, "desde arriba pega en el techo");
            Ok(PieceRecords.RayHit(b, p, side, b.Frame.North * -1.0, 20) is null, "de costado, bajo el techo, pasa");
        });
        Comprobar.Test("al quitar un plano sin construir, su obra no queda tomando el lugar", () =>
        {
            foreach (bool whole in new[] { true, false })
            {
                var host = new BuildState();
                var auth = new BuildAuthority(host);
                void Do(DartMap<string, object> r) { foreach (var c in auth.Handle(r, 1.0)) host.Apply(c); }
                Do(new DartMap<string, object>
                {
                    { "k", "proyectar" }, { "j", "1" }, { "nombre", "Techito" },
                    { "fb", new DartMap<string, object> { { "c", BuildStateLib.BuildVecJson(at) }, { "u", BuildStateLib.BuildVecJson(up) } } },
                    { "p", new DartList<object> { new DartList<object> { Pieces.Pared, 0.35, 0.0, 0.0, 0.0 } } },
                });
                Ok(host.Scaffolds.Length == 1 && host.BaseAt(at) is not null, "proyectado");
                long sc = host.Scaffolds.Keys.First;
                var saved = host.ToJson();
                Do(whole ? new DartMap<string, object> { { "k", "quitar_andamio" }, { "i", sc } }
                         : new DartMap<string, object> { { "k", "quitar_pendiente" }, { "i", sc }, { "x", host.Scaffolds[sc].Pending.Keys.First } });
                Ok(host.Scaffolds.IsEmpty && host.Bases.IsEmpty && host.BaseAt(at) is null, "la obra vacía sigue ahí");
                // Un mundo viejo que la guardó vacía se cura al abrirlo.
                saved["andamios"] = new DartList<object>();
                var old = new BuildState();
                old.LoadJson(saved);
                Ok(old.Bases.IsEmpty, "la obra vacía vuelve al abrir");
            }
        });
    }
}
