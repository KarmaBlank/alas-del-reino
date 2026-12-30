// Traducido de test/features/building/town_houses_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class TownHousesTestLib
{

    /// <summary>Las casas de `aldeas_y_liga.md` §17: se arman con las reglas del jugador.</summary>
    public static void MainOf()
    {
        System.Func<double, double, double> slope(double s)
        {
            return (double x, double z) => (x + z) * s * 0.7;
        }
        foreach (var b in TownHouses.All)
        {
            Comprobar.Group(b.Name, () =>
            {
                Comprobar.Test("piezas del catálogo, dentro de la huella y del tope", () =>
                {
                    Comprobar.Expect(b.Pieces.Length, Comprobar.LessThanOrEqualTo(Blueprint.MaxPieces));
                    const double e = 0.000001;
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces)
                    {
                        Comprobar.Expect(Pieces.Of(p.Type), Comprobar.IsNotNull, reason: p.Type);
                        Comprobar.Expect(p.X, Comprobar.InInclusiveRange(-e, b.Width * BaseRules.Cell + e));
                        Comprobar.Expect(p.Z, Comprobar.InInclusiveRange(-e, b.Depth * BaseRules.Cell + e));
                    }
                });
                Comprobar.Test("ninguna pieza donde ya hay otra", () =>
                {
                    var seen = new DartMap<string, string>();
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in b.Pieces)
                    {
                        var d = Pieces.Of(p.Type);
                        if (d.Snap == Snap.Free)
                        {
                            continue;
                        }
                        bool beam = BuildSupport.Beam(p.Type) || (p.Type == Pieces.VigaDiagonal) || (p.Type == Pieces.VigaDiagonal45);
                        var key = ($"{D.S(d.Snap)} {D.S((d.Snap == Snap.Cell) ? (object)(d.Layer) : (object)(beam))} " + $"{D.ToStringAsFixed(p.X, 2L)} {D.ToStringAsFixed(p.Z, 2L)} " + $"{D.ToStringAsFixed(p.H, 2L)}");
                        Comprobar.Expect(seen[key], Comprobar.IsNull, reason: $"{p.Type} en {key}");
                        seen[key] = p.Type;
                    }
                });
                Comprobar.Test("se sostiene en plano y en ladera", () =>
                {
                    foreach (double s in DartList<double>.Of(new double[] { 0.0, 0.08, 0.15, 0.25 }))
                    {
                        var seat = PlanSeat.Seat(b, 0L, 0.0, 0.0, slope(s));
                        Comprobar.Expect(seat.Why, Comprobar.IsNull, reason: $"pendiente {D.S(s)}");
                        Comprobar.Expect(PlanSeat.LooseOf(seat, slope(s)), Comprobar.IsEmpty, reason: $"pendiente {D.S(s)}");
                    }
                });
            });
        }
        Comprobar.Test("la puerta que da a un patio del plano también lleva escalones", () =>
        {
            foreach (var b in TownHouses.All.Take(4L))
            {
                Comprobar.Expect(PlanSeat.DoorsOf(b.Pieces, b.Width, b.Depth, 0.0, 0.0, 0.0), Comprobar.IsNotEmpty, reason: b.Name);
                var seat = PlanSeat.Seat(b, 0L, 0.0, 0.0, slope(0.15));
                // Las de tierra (la del sabio) llevan la escalera de madera.
                Comprobar.Expect(seat.Pieces.Map((System.Func<(double H, string Type, double X, double Yaw, double Z), string>)(((double H, string Type, double X, double Yaw, double Z) p) => p.Type)), Comprobar.Contains(b.Earthy ? PlanSeat.WoodStep : PlanSeat.StoneStep), reason: b.Name);
            }
        });
    }
}
