// Traducido de test/features/building/town_houses_build_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class TownHousesBuildTestLib
{

    /// <summary>
    /// El jugador puede construir entera cada casa de `aldeas_y_liga.md` §17:
    /// pieza por pieza, de abajo hacia arriba, ninguna se rechaza.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("el adobe llega de borde a borde, y ningún hastial cuelga postes", () =>
        {
            float[] m = PieceMeshes.Build(Pieces.ParedAdobe).Positions;
            double lo = 0.0;
            double hi = 0.0;
            for (long i = 0; i < m.Length; i += 3L)
            {
                lo = System.Math.Min(lo, (double)m[i]);
                hi = System.Math.Max(hi, (double)m[i]);
            }
            Comprobar.Expect(lo, Comprobar.LessThanOrEqualTo(-0.3499));
            Comprobar.Expect(hi, Comprobar.GreaterThanOrEqualTo(0.3499));
            foreach (var t in DartList<string>.Of(new string[] { Pieces.Hastial45, Pieces.HastialCumbrera45, Pieces.ParedDiagonal }))
            {
                float[] p = PieceMeshes.Build(t).Positions;
                for (long i = 1; i < p.Length; i += 3L)
                {
                    Comprobar.Expect((double)p[i], Comprobar.GreaterThan(-0.05), reason: t);
                }
            }
        });
        Comprobar.Test("por debajo de una viga o un hastial alto se pasa", () =>
        {
            var b = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "x", east: Vector3.Create(1.0, 0.0, 0.0));
            foreach (var t in DartList<string>.Of(new string[]
            {
                Pieces.Hastial45,
                Pieces.Hastial45Ladrillo,
                Pieces.HastialCumbrera45,
                Pieces.VigaTroncos,
                Pieces.VigaMadera,
                Pieces.VigaDiagonal45,
            }))
            {
                float[] s = PieceRecords.Solids(b, DartList<PieceRecord>.Of(new PieceRecord[]
                {
                    new PieceRecord(id: 1L, @base: 1L, type: t, x: 0.35, z: 0.0, h: 0.735, yaw: 0.0, author: "", born: 0.0),
                }), groundAt: (double x, double z) => 0.0);
                for (long i = 0; i < s.Length; i += Obstacle.Stride)
                {
                    Comprobar.Expect((double)s[i + 1] - 12500L, Comprobar.GreaterThan(0.5), reason: t);
                }
            }
        });
        foreach (var b in TownHouses.All)
        {
            foreach (double s in DartList<double>.Of(new double[] { 0.0, 0.15 }))
            {
                Comprobar.Test($"{b.Name}: se construye entera en pendiente {D.S(s)}", () =>
                {
                    var st = new BuildState();
                    var @base = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "x", east: Vector3.Create(1.0, 0.0, 0.0));
                    st.Bases[1L] = @base;
                    // Con la esquina en la grilla, como la pone el martillo.
                    double w = (D.DivInt(b.Width, 2)) * BaseRules.Cell;
                    double d = (D.DivInt(b.Depth, 2)) * BaseRules.Cell;
                    var seat = PlanSeat.Seat(b, 0L, -w, -d, (double x, double z) => (x + z) * s * 0.7);
                    var order = seat.Pieces.ToList();
                    order.Sort(((double H, string Type, double X, double Yaw, double Z) a, (double H, string Type, double X, double Yaw, double Z) c) => D.Compare(a.H, c.H));
                    DartList<string> bad = new DartList<string>();
                    long id = 1;
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in order)
                    {
                        var why = st.PlacementProblem(1L, p.Type, p.X, p.Z, p.Yaw, h: p.H);
                        if (why is not null)
                        {
                            bad.Add(($"{p.Type} ({D.ToStringAsFixed(((p.X + w) / BaseRules.Cell), 1L)}, " + $"{D.ToStringAsFixed(((p.Z + d) / BaseRules.Cell), 1L)}, h {D.ToStringAsFixed((p.H / 0.735), 2L)}): {why}"));
                            continue;
                        }
                        st.Pieces[id] = new PieceRecord(id: id, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0);
                        id++;
                    }
                    Comprobar.Expect(bad, Comprobar.IsEmpty, reason: bad.Join("\n"));
                    Comprobar.Expect(Pieces.All, Comprobar.IsNotEmpty);
                });
            }
        }
    }
}
