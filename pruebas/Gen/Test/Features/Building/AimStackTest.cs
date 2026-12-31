// Traducido de test/features/building/aim_stack_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Apilar sobre lo construido (`construccion.md` §7.4): el rayo del
/// martillo toca las piezas y el bloque cae del lado de la cara que mira.
/// </summary>
public partial class Room
{
    public readonly BuildState Host = new BuildState();
    public BuildAuthority Authority;

    public Room()
    {
        Authority = new BuildAuthority(Host);
    }

    public DartList<DartMap<string, object>> Build(string type, double x, double z, long? @base = default, Vector3 at = null, double h = 0.0, double yaw = 0.0)
    {
        var @out = Authority.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["k"] = "construir";
            if (@base is { } t2_) l1_["b"] = t2_;
            if (@base is null)
            {
                l1_["fb"] = new DartMap<string, DartList<double>>
                {
                    { "c", BuildStateLib.BuildVecJson(at) },
                    { "u", BuildStateLib.BuildVecJson(at.Normalized()) },
                };
            }
            l1_["o"] = type;
            l1_["x"] = x;
            l1_["z"] = z;
            l1_["h"] = h;
            l1_["g"] = yaw;
            l1_["inv"] = Pieces.Of(type).Cost;
            l1_["cofres"] = new DartMap<string, object>();
            l1_["j"] = "1";
        }), 100.0);
        foreach (var c in @out)
        {
            Host.Apply(c, me: "1");
        }
        return @out;
    }
}
public static partial class AimStackTestLib
{
    // Lejos de los ejes, a radio 12 500: donde la cuenta en 32 bits duele.
    public static readonly Vector3 _here = Vector3.Create(4000.0, 11000.0, 5000.0).Normalized() * 12500.0;

    public static void MainOf()
    {
        const double c = 0.7;
        const double l = 0.735;
        var block = Pieces.Of(Pieces.BloquePiedra);
        // Lo que hace el martillo (`build_hammer.dart`): el rayo de [eye] a
        // [target] (locales de la base) contra las piezas y dónde cae el bloque.
        (Vector3 Normal, PieceRecord Piece, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) Place) aim(Room r, long @base, (double, double, double) eye, (double, double, double) target)
        {
            var b = r.Host.Bases[@base];
            var f = b.Frame;
            var e = f.ToWorld(eye.Item1, eye.Item3, eye.Item2);
            var dir = (f.ToWorld(target.Item1, target.Item3, target.Item2) - e);
            dir.Normalize();
            PieceRecord hit = default;
            Vector3 n = default;
            double best = 4.0;
            foreach (var p in r.Host.PiecesOf(@base))
            {
                (double, Vector3)? h = PieceRecords.RayHit(b, p, e, dir, best);
                if (h is not null)
                {
                    _ = (best, n, hit) = (h.Value.Item1, h.Value.Item2, p);
                }
            }
            Comprobar.Expect(hit, Comprobar.IsNotNull, reason: "el rayo no tocó ninguna pieza");
            (double H, double X, double Z) at = f.ToLocal(e + (dir * best));
            (bool Ground, double H, double Nx, double Ny, double Nz, double X, double Z) aimed = (Ground: false, H: at.H, Nx: n.Dot(f.East), Ny: n.Dot(f.Up), Nz: n.Dot(f.North), X: at.X, Z: at.Z);
            (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) place = BuildGrid.Place(block, aimed, 0.0, grid: true, groundAt: (double _1, double _2) => 0.0);
            place = r.Host.FreeAbove(@base, block, place);
            return (Normal: n, Piece: hit, Place: place);
        }
        Comprobar.Test("mirando la cara de arriba de un suelo, el bloque va apoyado en él", () =>
        {
            var r = new Room();
            r.Build(Pieces.Suelo, c / 2L, c / 2L, at: AimStackTestLib._here);
            var b = ((BuildBase)(object)r.Host.Bases.Values.Single);
            var floor = ((PieceRecord)(object)r.Host.Pieces.Values.Single);
            // De pie al lado, los ojos a 1,6 u, mirando el centro del piso.
            (Vector3 Normal, PieceRecord Piece, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) Place) a = aim(r, b.Id, ((c / 2L) - 1.3, 1.6, (c / 2L) - 0.4), (c / 2L, 0.0, c / 2L));
            Comprobar.Expect(a.Piece.Id, floor.Id);
            Comprobar.Expect(a.Normal.Dot(b.Frame.Up), Comprobar.GreaterThan(0.99), reason: "toca la cara de arriba");
            // En la celda del piso y su nivel: apoyado, no un nivel más arriba.
            Comprobar.Expect(a.Place.X, Comprobar.CloseTo(c / 2L, 1e-9));
            Comprobar.Expect(a.Place.Z, Comprobar.CloseTo(c / 2L, 1e-9));
            Comprobar.Expect(a.Place.Level, 0L);
            Comprobar.Expect(a.Place.H, Comprobar.CloseTo(floor.H, 1e-9));
            Comprobar.Expect(r.Host.PlacementProblem(b.Id, block.Id, a.Place.X, a.Place.Z, a.Place.Yaw, h: a.Place.H), Comprobar.IsNull);
            Comprobar.Expect(r.Build(block.Id, a.Place.X, a.Place.Z, @base: b.Id, h: a.Place.H), Comprobar.HasLength(1L));
            // Un segundo bloque en esa celda y nivel, no.
            Comprobar.Expect(r.Build(block.Id, c / 2L, c / 2L, @base: b.Id), Comprobar.IsEmpty);
            // Un suelo donde ya hay un bloque, sí (queda debajo).
            Comprobar.Expect(r.Build(Pieces.Suelo, 1.5 * c, c / 2L, @base: b.Id), Comprobar.HasLength(1L));
            Comprobar.Expect(r.Build(block.Id, 1.5 * c, c / 2L, @base: b.Id), Comprobar.HasLength(1L));
        });
        Comprobar.Test("sobre un bloque, el de encima; contra una pared, la celda de acá", () =>
        {
            var r = new Room();
            r.Build(Pieces.BloquePiedra, c / 2L, c / 2L, at: AimStackTestLib._here);
            var b = ((BuildBase)(object)r.Host.Bases.Values.Single);
            (Vector3 Normal, PieceRecord Piece, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) Place) top = aim(r, b.Id, ((c / 2L) - 1.3, 1.9, (c / 2L) - 0.4), (c / 2L, l, c / 2L));
            Comprobar.Expect(top.Normal.Dot(b.Frame.Up), Comprobar.GreaterThan(0.99));
            Comprobar.Expect(top.Place.Level, 1L);
            Comprobar.Expect(top.Place.H, Comprobar.CloseTo(l, 1e-9));
            Comprobar.Expect(top.Place.X, Comprobar.CloseTo(c / 2L, 1e-9));
            // Una pared en el borde x = c de la fila j = 1, mirada desde x < c.
            Comprobar.Expect(r.Build(Pieces.Pared, c, 1.5 * c, @base: b.Id, yaw: System.Math.PI / 2L), Comprobar.HasLength(1L));
            (Vector3 Normal, PieceRecord Piece, (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) Place) wall = aim(r, b.Id, ((c / 2L) - 1.2, 0.5, 1.5 * c), (c, 0.4, 1.5 * c));
            Comprobar.Expect(wall.Piece.Type, Pieces.Pared);
            Comprobar.Expect(wall.Normal.Dot(b.Frame.East), Comprobar.LessThan(-0.99));
            Comprobar.Expect(wall.Place.X, Comprobar.CloseTo(c / 2L, 1e-9));
            Comprobar.Expect(wall.Place.Z, Comprobar.CloseTo(1.5 * c, 1e-9));
            Comprobar.Expect(wall.Place.Level, 0L);
        });
        Comprobar.Test("el rayo al cielo no toca nada", () =>
        {
            var r = new Room();
            r.Build(Pieces.Suelo, c / 2L, c / 2L, at: AimStackTestLib._here);
            var b = ((BuildBase)(object)r.Host.Bases.Values.Single);
            var f = b.Frame;
            var e = f.ToWorld((c / 2L) - 1.3, (c / 2L) - 0.4, 1.6);
            var up = (f.Up + (f.East * 0.3));
            up.Normalize();
            foreach (var p in r.Host.PiecesOf(b.Id))
            {
                Comprobar.Expect(PieceRecords.RayHit(b, p, e, up, 4.0), Comprobar.IsNull);
            }
        });
        Comprobar.Test("no hay soportes: se pone en el aire, se quita lo de abajo y su lugar queda libre", () =>
        {
            var r = new Room();
            var wall = Pieces.Of(Pieces.Pared);
            r.Build(Pieces.Suelo, c / 2L, c / 2L, at: AimStackTestLib._here);
            var b = ((BuildBase)(object)r.Host.Bases.Values.Single);
            r.Host.SupportGround = (long _1) => (double _2, double _3) => -50.0;
            PieceRecord put(long level)
            {
                var made = r.Build(Pieces.Pared, c / 2L, 0.0, @base: b.Id, h: level * BuildGrid.Level);
                Comprobar.Expect(made, Comprobar.HasLength(1L), reason: $"nivel {level}");
                PieceRecord best = null;
                foreach (var p in r.Host.PiecesOf(b.Id)) if (p.Type == Pieces.Pared && (best is null || p.Id > best.Id)) best = p;
                return best;
            }
            var low = put(0L); var mid = put(1L); put(5L);
            // Lejos de todo, también.
            Comprobar.Expect(r.Build(Pieces.Suelo, 9.5 * c, c / 2L, @base: b.Id, h: 4L * BuildGrid.Level), Comprobar.HasLength(1L));
            (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) look() => r.Host.FreeAbove(b.Id, wall, (Free: false, H: low.H, Level: 0L, Slot: low.Slot, X: low.X, Yaw: low.Yaw, Z: low.Z));
            Comprobar.Expect(look().Level, 2L);
            foreach (var gone in new[] { mid, low })
            {
                Comprobar.Expect(r.Host.RemovalProblem(gone.Id), Comprobar.IsNull);
                foreach (var ch in r.Authority.Handle(new DartMap<string, object> { { "k", "desarmar" }, { "i", gone.Id }, { "j", "1" } }, 101.0)) r.Host.Apply(ch, me: "1");
                Comprobar.Expect(r.Host.Pieces.ContainsKey(gone.Id), Comprobar.IsFalse);
                Comprobar.Expect(look().Level, gone == mid ? 1L : 0L);
            }
        });
    }
}
