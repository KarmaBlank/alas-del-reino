// Traducido de test/features/building/v2_place_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Sala de prueba de la colocación v2 (`construccion.md` §3, §4, §6, §10):
/// el anfitrión decide y dos jugadores aplican lo mismo.
/// </summary>
public partial class V2PlaceTestRoom
{
    public readonly BuildState Host = new BuildState();
    public readonly BuildState Guest = new BuildState();
    public BuildAuthority Authority;

    public V2PlaceTestRoom()
    {
        Authority = new BuildAuthority(Host);
    }

    public DartList<DartMap<string, object>> Ask(DartMap<string, object> req)
    {
        var @out = Authority.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(req);
            l1_["j"] = "1";
        }), 100.0);
        foreach (var c in @out)
        {
            Host.Apply(c, me: "1");
            Guest.Apply(c, me: "2");
        }
        return @out;
    }

    /// <summary>Construye [type]; sin [base], funda en [at] con la primera pieza.</summary>
    public DartList<DartMap<string, object>> Build(string type, double x, double z, long? @base = default, Vector3 at = null, double h = 0.0, double yaw = 0.0, bool free = false, long? replace = default, DartList<double> tilt = null)
    {
        var def = Pieces.Of(type);
        return Ask(D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["k"] = "construir";
            if (@base is { } t3_) l2_["b"] = t3_;
            if (@base is null)
            {
                l2_["fb"] = new DartMap<string, DartList<double>>
                {
                    { "c", BuildStateLib.BuildVecJson(at) },
                    { "u", BuildStateLib.BuildVecJson(at.Normalized()) },
                };
            }
            l2_["o"] = type;
            l2_["x"] = x;
            l2_["z"] = z;
            l2_["h"] = h;
            l2_["g"] = yaw;
            if (free)
            {
                l2_["l"] = true;
            }
            if (tilt is { } t4_) l2_["n"] = t4_;
            if (replace is { } t5_) l2_["reemplaza"] = t5_;
            l2_["inv"] = def.Cost;
            l2_["cofres"] = new DartMap<string, object>();
        }));
    }
}
public static partial class V2PlaceTestLib
{
    public static readonly Vector3 _here = Vector3.Create(0.0, 12500.0, 0.0);

    public static void MainOf()
    {
        const double c = 0.7;
        const double l = 0.735;
        Comprobar.Group("Fundar con la primera pieza (§4)", () =>
        {
            Comprobar.Test("la primera pieza funda la obra y queda en ella", () =>
            {
                var r = new V2PlaceTestRoom();
                var @out = r.Build(Pieces.Suelo, c / 2L, c / 2L, at: V2PlaceTestLib._here);
                Comprobar.Expect(@out.Map((System.Func<DartMap<string, object>, object>)((DartMap<string, object> e) => e["k"])), DartList<string>.Of(new string[] { "fundada", "construida" }));
                var @base = ((BuildBase)(object)r.Host.Bases.Values.Single);
                Comprobar.Expect(@base.Campfire, Comprobar.IsNull);
                var p = ((PieceRecord)(object)r.Host.Pieces.Values.Single);
                Comprobar.Expect(p.Base, @base.Id);
                Comprobar.Expect(r.Guest.Pieces.Length, 1L);
                Comprobar.Expect(((BuildBase)(object)r.Guest.Bases.Values.Single).Name, @base.Name);
            });
            Comprobar.Test("sin zonas (v3 §6): funda pegada a otra obra, hasta 256", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.Suelo, c / 2L, c / 2L, at: V2PlaceTestLib._here);
                var near = V2PlaceTestLib._here + Vector3.Create(9.0, 0.0, 0.0);
                Comprobar.Expect(r.Host.FoundProblem(near), Comprobar.IsNull);
                Comprobar.Expect(r.Build(Pieces.Suelo, c / 2L, c / 2L, at: near), Comprobar.HasLength(2L));
                Comprobar.Expect(r.Host.Bases, Comprobar.HasLength(2L));
                Comprobar.Expect(BaseRules.MaxBases, 256L);
            });
        });
        Comprobar.Group("Colocar (§3)", () =>
        {
            Comprobar.Test("con grilla: dos piezas no comparten lugar; arriba sí", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.Pared, c / 2L, 0.0, at: V2PlaceTestLib._here);
                long b = ((BuildBase)(object)r.Host.Bases.Values.Single).Id;
                Comprobar.Expect(r.Build(Pieces.Pared, c / 2L, 0.0, @base: b), Comprobar.IsEmpty);
                Comprobar.Expect(r.Build(Pieces.Pared, c / 2L, 0.0, @base: b, h: l), Comprobar.HasLength(1L));
                var top = r.Host.Pieces.Values.FirstWhere((PieceRecord p) => p.H > 0.1);
                Comprobar.Expect(top.Level, 1L);
                Comprobar.Expect(top.Slot, Comprobar.IsNot(((PieceRecord)(object)r.Host.Pieces.Values.First).Slot));
            });
            Comprobar.Test("libre: se enciman, pero no dos iguales en el mismo punto", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.Pared, c / 2L, 0.0, at: V2PlaceTestLib._here);
                long b = ((BuildBase)(object)r.Host.Bases.Values.Single).Id;
                // Encimada a la de la grilla (a 0,1 u), vale.
                Comprobar.Expect(r.Build(Pieces.Pared, 0.3, 0.1, @base: b, free: true), Comprobar.HasLength(1L));
                Comprobar.Expect(r.Build(Pieces.Pared, 0.31, 0.1, @base: b, free: true), Comprobar.IsEmpty);
                var free = ((PieceRecord)(object)r.Host.Pieces.Values.Where((PieceRecord p) => p.Free).Single);
                Comprobar.Expect(free.Slot, Comprobar.IsNull);
                Comprobar.Expect(free.X, Comprobar.CloseTo(0.3, 1e-9), reason: "no se vuelve a encajar");
            });
            Comprobar.Test("sin reglas de soporte: una pared flotando vale", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.Suelo, c / 2L, c / 2L, at: V2PlaceTestLib._here);
                long b = ((BuildBase)(object)r.Host.Bases.Values.Single).Id;
                Comprobar.Expect(r.Build(Pieces.Pared, 1.0, 0.0, @base: b, h: 3L * l), Comprobar.HasLength(1L));
            });
        });
        Comprobar.Group("Escaleras se colocan (§7.1)", () =>
        {
            (bool Ground, double H, double Nx, double Ny, double Nz, double X, double Z) aim(double x, double h, double z, double nx, double ny, double nz, bool ground = false)
            {
                return (Ground: ground, H: h, Nx: nx, Ny: ny, Nz: nz, X: x, Z: z);
            }
            var stair = Pieces.Of(Pieces.Escalera);
            double flat(double x, double z)
            {
                return 0.0;
            }
            Comprobar.Test("en el suelo, sobre un suelo y en el piso de arriba", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.Suelo, c / 2L, c / 2L, at: V2PlaceTestLib._here);
                long b = ((BuildBase)(object)r.Host.Bases.Values.Single).Id;
                // Sobre un suelo del nivel 0 (antes: «Ya hay algo aquí»).
                Comprobar.Expect(r.Build(Pieces.Escalera, c / 2L, c / 2L, @base: b), Comprobar.HasLength(1L));
                // En el terreno, al lado.
                Comprobar.Expect(r.Build(Pieces.Escalera, 1.5 * c, c / 2L, @base: b), Comprobar.HasLength(1L));
                // Arriba: sobre un piso del nivel 1.
                r.Build(Pieces.Suelo, 2.5 * c, c / 2L, @base: b, h: l);
                Comprobar.Expect(r.Build(Pieces.Escalera, 2.5 * c, c / 2L, @base: b, h: l), Comprobar.HasLength(1L));
                // Un suelo debajo de una escalera ya puesta también entra.
                Comprobar.Expect(r.Build(Pieces.Suelo, 1.5 * c, c / 2L, @base: b), Comprobar.HasLength(1L));
            });
            Comprobar.Test("no con un bloque, ni dos escaleras en la misma celda", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.BloquePiedra, c / 2L, c / 2L, at: V2PlaceTestLib._here);
                long b = ((BuildBase)(object)r.Host.Bases.Values.Single).Id;
                Comprobar.Expect(r.Build(Pieces.Escalera, c / 2L, c / 2L, @base: b), Comprobar.IsEmpty);
                Comprobar.Expect(r.Build(Pieces.Escalera, 1.5 * c, c / 2L, @base: b), Comprobar.HasLength(1L));
                Comprobar.Expect(r.Build(Pieces.EscaleraSillar, 1.5 * c, c / 2L, @base: b), Comprobar.IsEmpty);
                Comprobar.Expect(r.Build(Pieces.MedioMadera, 1.5 * c, c / 2L, @base: b), Comprobar.IsEmpty);
                // Encima del bloque, en el nivel 1, sí.
                Comprobar.Expect(r.Build(Pieces.Escalera, c / 2L, c / 2L, @base: b, h: l), Comprobar.HasLength(1L));
            });
            Comprobar.Test("el martillo: mirando un suelo, una pared o el piso de arriba", () =>
            {
                // La tapa de un suelo del nivel 0: la escalera va en su celda.
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(stair, aim(0.3, 0.05, 0.3, 0.0, 1.0, 0.0), 0.0, grid: true, groundAt: flat);
                Comprobar.Expect((p.X, p.Z, p.Level), (c / 2L, c / 2L, 0L));
                // La cara de una pared (borde z = 0, mirando a −z): la celda de
                // este lado, contra la pared.
                p = BuildGrid.Place(stair, aim(0.3, 0.4, -0.03, 0.0, 0.0, -1.0), System.Math.PI, grid: true, groundAt: flat);
                Comprobar.Expect((p.X, p.Z, p.Level), (c / 2L, (-c) / 2L, 0L));
                // La tapa de un piso alto: nivel 1.
                p = BuildGrid.Place(stair, aim(0.3, l + 0.05, 0.3, 0.0, 1.0, 0.0), 0.0, grid: true, groundAt: flat);
                Comprobar.Expect(p.Level, 1L);
                Comprobar.Expect(p.H, Comprobar.CloseTo(l, 1e-9));
            });
        });
        Comprobar.Group("Caminos (§6)", () =>
        {
            Comprobar.Test("otro material en el mismo lugar lo reemplaza y devuelve", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.CaminoTierra, c / 2L, c / 2L, at: V2PlaceTestLib._here, tilt: DartList<double>.Of(new double[] { 0.1, 0.0 }));
                long b = ((BuildBase)(object)r.Host.Bases.Values.Single).Id;
                var old = ((PieceRecord)(object)r.Host.Pieces.Values.Single);
                Comprobar.Expect(old.Tilt.Value.Item1, Comprobar.CloseTo(0.1, 1e-9));
                // El mismo material no se repite.
                Comprobar.Expect(r.Build(Pieces.CaminoTierra, c / 2L, c / 2L, @base: b), Comprobar.IsEmpty);
                var @out = r.Build(Pieces.CaminoGrava, c / 2L, c / 2L, @base: b, replace: old.Id);
                Comprobar.Expect(@out.Map((System.Func<DartMap<string, object>, object>)((DartMap<string, object> e) => e["k"])), DartList<string>.Of(new string[] { "desarmada", "construida" }));
                Comprobar.Expect(((PieceRecord)(object)r.Host.Pieces.Values.Single).Type, Pieces.CaminoGrava);
                Comprobar.Expect(((PieceRecord)(object)r.Guest.Pieces.Values.Single).Type, Pieces.CaminoGrava);
            });
        });
        Comprobar.Group("Guardado y coop (§10)", () =>
        {
            Comprobar.Test("nivel, modo libre e inclinación sobreviven al JSON", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.CaminoTierra, c / 2L, c / 2L, at: V2PlaceTestLib._here, tilt: DartList<double>.Of(new double[] { 0.05, -0.1 }));
                long b = ((BuildBase)(object)r.Host.Bases.Values.Single).Id;
                r.Build(Pieces.Pared, 0.33, 0.07, @base: b, h: 0.5, free: true);
                r.Build(Pieces.Pared, c / 2L, 0.0, @base: b, h: l);
                var copy = new BuildState();
                copy.LoadJson(r.Host.ToJson());
                foreach (var p in r.Host.Pieces.Values)
                {
                    var q = copy.Pieces[p.Id];
                    Comprobar.Expect(q.Free, p.Free);
                    Comprobar.Expect(q.H, p.H);
                    Comprobar.Expect(q.Slot, p.Slot);
                    Comprobar.Expect(q.Tilt, p.Tilt);
                }
            });
            Comprobar.Test("las piezas de v1 (sin l ni n) quedan con grilla en el nivel 0", () =>
            {
                var p = PieceRecord.FromJson(new DartMap<string, object>
                {
                    { "i", 1L },
                    { "b", 1L },
                    { "o", Pieces.Pared },
                    { "x", 0.2 },
                    { "z", 0.0 },
                    { "h", 0.13 },
                    { "g", 0.0 },
                    { "j", "1" },
                    { "t", 0.0 },
                });
                Comprobar.Expect(p.Free, Comprobar.IsFalse);
                Comprobar.Expect(p.Tilt, Comprobar.IsNull);
                Comprobar.Expect(p.Level, 0L);
                Comprobar.Expect(p.Slot, "e:0:0:0:0");
            });
            Comprobar.Test("deshacer un desarmar devuelve la pieza con su nivel y modo", () =>
            {
                var r = new V2PlaceTestRoom();
                r.Build(Pieces.Suelo, c / 2L, c / 2L, at: V2PlaceTestLib._here);
                long b = ((BuildBase)(object)r.Host.Bases.Values.Single).Id;
                r.Build(Pieces.Pared, 0.3, 0.1, @base: b, h: 0.6, free: true);
                var p = r.Host.Pieces.Values.FirstWhere((PieceRecord p2) => p2.Free);
                r.Ask(new DartMap<string, object> { { "k", "desarmar" }, { "i", p.Id } });
                Comprobar.Expect(r.Host.Pieces.ContainsKey(p.Id), Comprobar.IsFalse);
                var e = r.Host.UndoTarget().Value.Entry;
                r.Ask(new DartMap<string, object>
                {
                    { "k", "deshacer" },
                    { "e", e.Id },
                    { "inv", p.Def.Cost },
                    { "cofres", new DartMap<string, object>() },
                });
                var back = r.Host.Pieces.Values.FirstWhere((PieceRecord q) => q.Type == p.Type);
                Comprobar.Expect(back.Free, Comprobar.IsTrue);
                Comprobar.Expect(back.H, Comprobar.CloseTo(0.6, 1e-9));
            });
        });
    }
}
