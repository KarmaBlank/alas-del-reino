// Traducido de features/fire/presentation/fire_controller.dart.
#nullable disable
namespace Worldloom.Features.Fire.Presentation;


/// <summary>
/// El fuego en el mundo (`fuego.md`): el campo de celdas, lo que arde en
/// cada punto (bioma, árboles, agua y bases) y su vista. Avanza con el
/// cuadro del campamento.
///
/// Coop (`fuego.md` §6): manda el anfitrión. Él simula y manda lo que
/// prende y se apaga (`f8fuego`); el invitado solo lo aplica y le pide
/// prender (`f8prende`). Se guarda con el mundo y viaja en `f3mundo`.
/// </summary>
public partial class FireController
{
    /// <summary>El de la partida que se ve (para las fotos).</summary>
    public static FireController Live;
    /// <summary>La llama sobre el centro del cuerpo y adelante (u).</summary>
    public const double TorchHeight = 0.3;
    /// <summary>La llama sobre el centro del cuerpo y adelante (u).</summary>
    public const double TorchReach = 0.2;
    public const double TorchCatch = 0.6;
    /// <summary>
    /// Hasta dónde llega la antorcha al pasto con el clic (u desde el
    /// cuerpo) y cuánto hay que mirar hacia abajo (rad).
    /// </summary>
    public const double TorchGround = 0.6;
    /// <summary>
    /// Hasta dónde llega la antorcha al pasto con el clic (u desde el
    /// cuerpo) y cuánto hay que mirar hacia abajo (rad).
    /// </summary>
    public const double TorchLookDown = 0.45;
    public const double _fogata = 0.35;
    /// <summary>Cuánto más allá del radio de una base no entra el fuego (u, §4).</summary>
    public const double BaseMargin = 2.0;
    /// <summary>Cuánto lleva la antorcha tocando un árbol (s) y cuánto hace falta.</summary>
    public double _torchTouch = 0.0;
    public readonly WorldGame Game;
    public readonly CampController Camp;
    public readonly FireView View = new FireView();
    /// <summary>El suelo protegido (bases y su margen, `fuego.md` §4): no arde.</summary>
    public System.Func<Vector3, bool> ProtectedAt;
    /// <summary>La lluvia (0–1) en un punto del mundo (`clima.md`).</summary>
    public System.Func<Vector3, double> RainAt;
    /// <summary>Las puntas de las flechas encendidas en vuelo (las pone el combate).</summary>
    public System.Func<IEnumerable<Vector3>> BurningArrows;
    public FireField _field;
    public long? _seed;
    public double _time = 0.0;
    /// <summary>Lo guardado que llegó antes que el planeta.</summary>
    public DartMap<string, object> _pending;
    /// <summary>
    /// Quien se prende antes que el suelo (los braseros de un templo,
    /// `mazmorras.md` §2) y las llamas fijas que prenden flechas.
    /// </summary>
    public readonly DartList<System.Func<Vector3, bool>> Igniters = new DartList<System.Func<Vector3, bool>>();
    public System.Func<IEnumerable<Vector3>> ExtraSources;
    /// <summary>
    /// Las celdas de árbol que arden (clave → centro): al apagarse, el
    /// árbol se quema (§7.1).
    /// </summary>
    public readonly DartMap<long, Vector3> _treeCells = new DartMap<long, Vector3>();

    public FireController(WorldGame game, CampController camp)
    {
        this.Game = game;
        this.Camp = camp;
        Live = this;
        Game.Scene.Add(View.Root);
        Camp.FrameHooks.Add(_frame);
        System.Action<long, DartMap<string, object>> prev = Camp.Coop.OnGame;
        Camp.Coop.OnGame = (long from, DartMap<string, object> data) =>
        {
            if (!_onGame(from, data))
            {
                if (prev is { } t1_) t1_(from, data);
            }
        };
        Camp.WorldExtra("fuego", save: () => (_field is { } t2_ ? t2_.ToJson() : default(DartMap<string, object>)), load: _load);
        // Clic con la antorcha prendida mirando al pasto cercano: lo prende
        // (§5).
        System.Func<ItemStack, bool> prevUse = Camp.OnUse;
        Camp.OnUse = (ItemStack hand) => _torchUse(hand) || ((prevUse is { } t3_ ? t3_(hand) : default(bool?)) ?? false);
    }

    /// <summary>
    /// Dónde va la llama de la antorcha prendida en el mundo (null: no
    /// hay). Se estima desde el cuerpo: la de la vista en 1.ª persona está
    /// achicada cerca de la cámara (`combate.md` §18.27).
    /// </summary>
    public Vector3 TorchFlame
    {
        get
        {
            if (!Camp.TorchLit)
            {
                return null;
            }
            var r = Game.LocalState.Rider;
            var up = r.Position.Normalized();
            var f = r.Forward - (up * r.Forward.Dot(up));
            if (f.Length2 < 1e-8)
            {
                return null;
            }
            f = f.Normalized();
            return r.Position + (up * TorchHeight) + (f * TorchReach);
        }
    }

    public bool _torchUse(ItemStack hand)
    {
        if (((hand is { } t5_ ? t5_.Id : default(string)) != Items.Antorcha) || (!Camp.TorchLit))
        {
            return false;
        }
        if (Game.LookPitch < TorchLookDown)
        {
            return false;
        }
        var r = Game.LocalState.Rider;
        var up = r.Position.Normalized();
        var f = Game.CameraHeading - (up * Game.CameraHeading.Dot(up));
        if (f.Length2 < 1e-8)
        {
            return false;
        }
        f = f.Normalized();
        return Ignite(r.Position + (f * TorchGround));
    }

    /// <summary>La antorcha que toca un árbol lo prende al rato (§5).</summary>
    public void _torchTrees(double dt)
    {
        var t = TorchFlame;
        (object Key, bool Rock)? hit = (t is null) ? ((object Key, bool Rock)?)(null) : ((object Key, bool Rock)?)(Game.FlightWorld.Obstacles.Touching(t, FireField.TorchRadius));
        if ((hit is null) || hit.Value.Rock || (hit.Value.Key is DartRecord))
        {
            _torchTouch = 0.0;
            return;
        }
        _torchTouch += dt;
        if (_torchTouch < TorchCatch)
        {
            return;
        }
        _torchTouch = -3.0;
        Ignite(t);
    }

    /// <summary>El campo (null hasta que hay planeta).</summary>
    public FireField Field
    {
        get => _field;
    }

    public void _load(object json)
    {
        var j = ((D.AsMap<object, object>(json)) is { } t6_ ? t6_.Cast<string, object>() : default(DartMap<string, object>));
        var f = _field;
        if (f is null)
        {
            _pending = j;
            return;
        }
        if (j is null)
        {
            f.Reset();
        }
        else
        {
            f.LoadJson(j);
        }
    }

    public bool _guest
    {
        get
        {
            var s = Camp.Coop.Session;
            return (s is not null) && (!s.IsHost);
        }
    }

    public void _frame(double dt)
    {
        _time += dt;
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (_seed != seed.Value)
        {
            _seed = seed.Value;
            _field = new FireField(seed: seed.Value, fuelAt: _fuelAt, toGround: _toGround);
            var p = _pending;
            _pending = null;
            if (p is not null)
            {
                _field.LoadJson(p);
            }
        }
        var f = _field;
        f.Follower = _guest;
        _torchTrees(dt);
        _send(f);
        var arrows = (BurningArrows is { } t7_ ? t7_() : default(IEnumerable<Vector3>)) ?? new DartList<Vector3>();
        if ((!f.Active) && f.Burned.IsEmpty && arrows.IsEmpty)
        {
            f.Update(dt);
            if (View.Draws > 0)
            {
                View.Update(f, arrows, _time);
            }
            return;
        }
        Vector3 at = f.Burning.IsEmpty ? Game.CameraPosition : ((FireCell)(object)f.Burning.Values.First).Center;
        f.Update(dt, rain: (RainAt is { } t8_ ? t8_(at) : default(double?)) ?? 0.0);
        View.Update(f, arrows, _time);
    }

    /// <summary>La lluvia donde cae algo.</summary>
    public double RainNear(Vector3 p)
    {
        return (RainAt is { } t9_ ? t9_(p) : default(double?)) ?? 0.0;
    }

    /// <summary>
    /// Prende el suelo en [p] (una flecha encendida que cae). true si
    /// prendió algo. El invitado se lo pide al anfitrión y dice que sí si
    /// aquí hay qué arda.
    /// </summary>
    public bool Ignite(Vector3 p)
    {
        foreach (var f2 in Igniters)
        {
            if (f2(p))
            {
                return true;
            }
        }
        var f = _field;
        if (f is null)
        {
            return false;
        }
        var s = Camp.Coop.Session;
        if ((s is not null) && (!s.IsHost))
        {
            double rain = RainNear(p);
            if (rain >= FireField.RainDouses)
            {
                return false;
            }
            var g = _toGround(p.Clone());
            if (_fuelAt(g) == FireFuel.None)
            {
                return false;
            }
            s.SendGame(new DartMap<string, object>
            {
                { "k", "f8prende" },
                { "p", DartList<double>.Of(new double[] { p.X, p.Y, p.Z }) },
            });
            return true;
        }
        bool lit = f.Ignite(p, rain: RainNear(p));
        if (lit)
        {
            _send(f);
        }
        return lit;
    }

    /// <summary>El anfitrión manda lo que cambió (y marca el mundo para guardar).</summary>
    public void _send(FireField f)
    {
        if (f.Follower)
        {
            return;
        }
        var e = f.TakeEvents();
        if (e.IsEmpty)
        {
            return;
        }
        foreach (var burnt in FireField.TreesBurnt(e, _treeCells))
        {
            Camp.BurnTreeNear(burnt);
        }
        Camp.MarkWorldDirty();
        if (Camp.Coop.Session is { } t10_) t10_.SendGame(new DartMap<string, object> { { "k", "f8fuego" }, { "s", f.Step }, { "e", e } });
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "f8")))
        {
            return false;
        }
        var s = Camp.Coop.Session;
        var f = _field;
        if ((s is null) || (f is null))
        {
            return true;
        }
        switch (((string)k))
        {
            case "f8prende":
                if (!s.IsHost)
                {
                    return true;
                }
                var p = ((D.AsList<object>(d["p"])) is { } t11_ ? t11_.Cast<double>() : default(DartList<double>));
                if ((p is null) || p.Length < 3)
                {
                    return true;
                }
                Ignite(Vector3.Create(p[0], p[1], p[2]));
                break;
            case "f8fuego":
                if (s.IsHost)
                {
                    return true;
                }
                f.ApplyEvents((D.AsList<object>(d["e"])) ?? new DartList<object>(), ((D.NumOrNull(d["s"])) is { } t12_ ? D.ToInt(t12_) : default(long?)) ?? f.Step);
                break;
        }
        return true;
    }

    /// <summary>
    /// Lo que prende las flechas a ≤ [r] de [p]: las fogatas colocadas,
    /// la antorcha prendida y las celdas que arden (`fuego.md` §5).
    /// </summary>
    public DartList<(Vector3 Center, double Radius)> SourcesNear(Vector3 p, double r)
    {
        DartList<(Vector3 Center, double Radius)> @out = new DartList<(Vector3 Center, double Radius)>();
        var t = TorchFlame;
        if ((t is not null) && t.DistanceToSquared(p) <= r * r)
        {
            @out.Add((Center: t, Radius: FireField.TorchRadius));
        }
        foreach (var c in Camp.Placed)
        {
            if (c.Type != Items.Fogata)
            {
                continue;
            }
            if (c.Position.DistanceToSquared(p) > r * r)
            {
                continue;
            }
            @out.Add((Center: c.Position + (c.Up * 0.1), Radius: _fogata));
        }
        foreach (var s in (ExtraSources is { } t13_ ? t13_() : default(IEnumerable<Vector3>)) ?? new DartList<Vector3>())
        {
            if (s.DistanceToSquared(p) <= r * r)
            {
                @out.Add((Center: s, Radius: _fogata));
            }
        }
        var f = _field;
        if (f is not null)
        {
            foreach ((Vector3 Center, double Radius) s in f.Sources)
            {
                if (s.Center.DistanceToSquared(p) <= r * r)
                {
                    @out.Add(s);
                }
            }
        }
        return @out;
    }

    public Vector3 _toGround(Vector3 p)
    {
        var d = p.Normalized();
        d.Scale(Game.FlightWorld.SurfaceRadius(d));
        return d;
    }

    /// <summary>Qué arde en el punto del suelo [g] (`fuego.md` §1 y §4).</summary>
    public FireFuel _fuelAt(Vector3 g)
    {
        if ((ProtectedAt is { } t14_ ? t14_(g) : default(bool?)) ?? false)
        {
            return FireFuel.None;
        }
        var w = Game.FlightWorld;
        var up = g.Normalized();
        // Bajo el mar no arde (el fuego no cruza el agua).
        if (w.IsWater(up) && w.SeaRadius > g.Length - 0.05)
        {
            return FireFuel.None;
        }
        // Un árbol en la celda: madera y hojas. Lo construido no arde.
        (object Key, bool Rock)? hit = w.Obstacles.Touching(g + (up * 0.3), FireField.Cell * 0.55);
        if (hit is not null)
        {
            if ((hit.Value.Key is DartRecord) || hit.Value.Rock)
            {
                return FireFuel.None;
            }
            return FireFuel.Tree;
        }
        // El muestreador pide la dirección (unitaria), no el punto: con el
        // punto el bioma salía cualquiera y el pasto no prendía nunca.
        return FuelOfBiome(w.Sampler.Sample(up.X, up.Y, up.Z).Biome);
    }

    /// <summary>Lo que arde en cada bioma, sin árboles (`fuego.md` §1).</summary>
    public static FireFuel FuelOfBiome(Biome b)
    {
        return ((FireFuel)(b switch
        {
            var c15_ when ((((c15_ == Biome.Meadow || c15_ == Biome.Forest) || c15_ == Biome.ColdForest) || c15_ == Biome.Tundra) || c15_ == Biome.Hills) => FireFuel.Grass,
            var c16_ when (c16_ == Biome.DryGrass || c16_ == Biome.Plateau) => FireFuel.DryGrass,
            _ => FireFuel.None,
        }));
    }
}
