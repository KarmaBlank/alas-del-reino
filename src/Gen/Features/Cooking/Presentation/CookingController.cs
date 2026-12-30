// Traducido de features/cooking/presentation/cooking_controller.dart.
#nullable disable
namespace Worldloom.Features.Cooking.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Lo que hay sobre una fogata: la brocheta o la olla (una a la vez).</summary>
public partial class Station
{
    public readonly PlacedRecord Fire;
    public readonly Node Root = new Node(name: "cocina");
    public global::Worldloom.Features.Cooking.Domain.Skewer Skewer;
    public global::Worldloom.Features.Cooking.Presentation.SkewerView SkewerView;
    public StewPot Pot;
    public global::Worldloom.Features.Cooking.Presentation.PotView PotView;
    public double DripT = 0.0;
    public double SmokeT = 0.0;
    public double SteamT = 0.0;
    public double SparkAt = -1.0;
    public readonly Vector3 SparkPos = new Vector3(default(Vector3.CtorZero));

    public Station(PlacedRecord fire)
    {
        this.Fire = fire;
        var o1_ = Root;
        o1_.Position = Fire.Position;
        o1_.Rotation = CookingControllerLib._orient(Fire.Up, Fire.Yaw);
    }

    public bool Empty
    {
        get => (Skewer is null) && (Pot is null);
    }

    public Vector3 World(Vector3 local)
    {
        return Fire.Position + Root.Rotation.Rotated(local);
    }
}

/// <summary>Algo que cae de la mano a la olla.</summary>
public partial class Fall
{
    public readonly global::Worldloom.Motor.Node Node;
    public readonly string Item;
    public readonly Vector3 From;
    public readonly global::Worldloom.Features.Cooking.Presentation.Station Station;
    public double T = 0.0;

    public Fall(global::Worldloom.Motor.Node node, string item, Vector3 from, global::Worldloom.Features.Cooking.Presentation.Station station)
    {
        this.Node = node;
        this.Item = item;
        this.From = from;
        this.Station = station;
    }
}

/// <summary>
/// La cocina de las fogatas: brocheta que se gira y olla donde se echa y
/// se revuelve. Todo local de cada jugador (no viaja en el coop).
/// </summary>
public partial class CookingController
{
    /// <summary>Hasta dónde se cocina (u del cuerpo a la fogata).</summary>
    public const double Reach = 0.42;
    /// <summary>Más lejos que esto no se emiten partículas.</summary>
    public const double FxRange = 25.0;
    public const double _fallTime = 0.45;
    public readonly WorldGame Game;
    public readonly CampController Camp;
    public readonly Node Root = new Node(name: "cocinas");
    public readonly DartMap<long, Station> _stations = new DartMap<long, Station>();
    public readonly DartList<Fall> _falls = new DartList<Fall>();
    public double _clock = 0.0;
    /// <summary>La fogata en la que estás cocinando (cerca y de frente), o null.</summary>
    public Station _here;

    public CookingController(WorldGame game, CampController camp)
    {
        this.Game = game;
        this.Camp = camp;
        Game.Scene.Add(Root);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t2_) t2_.Remove(Root);
    }

    // ── Cuadro ─────────────────────────────────────────────────────────
    public void Frame(double dt)
    {
        _clock += dt;
        _here = _findHere();
        // Fogatas que ya no están: lo de arriba vuelve (la olla a la mochila).
        _stations.RemoveWhere((long id, Station s) =>
        {
            if (Camp.PlacedById(id) is not null)
            {
                return false;
            }
            if (s.Pot is not null)
            {
                Camp.Receive(new DartMap<string, long> { { Items.Olla, 1L } });
            }
            Root.Remove(s.Root);
            return true;
        });
        var cam = Game.CameraPosition;
        var particles = (Camp.CampView is { } t3_ ? t3_.Particles : default(ParticleSystem));
        foreach (var s in _stations.Values)
        {
            bool near = s.Fire.Position.DistanceTo(cam) < FxRange;
            var sk = s.Skewer;
            if (sk is not null)
            {
                sk.Step(dt);
                s.SkewerView.Update(sk);
                if (near && (particles is not null))
                {
                    _skewerFx(s, sk, dt, particles);
                }
            }
            var pot = s.Pot;
            if (pot is not null)
            {
                pot.Step(dt);
                s.PotView.Update(pot, _clock);
                if (near && (particles is not null))
                {
                    _potFx(s, pot, dt, particles);
                }
            }
        }
        _stepFalls(dt);
    }

    public Station _findHere()
    {
        if (!Camp.FreeOnFoot)
        {
            return null;
        }
        var me = Game.LocalState.Rider.Position;
        PlacedRecord best = default;
        double bestD = Reach;
        foreach (var p in Camp.Placed)
        {
            if (p.Type != Items.Fogata)
            {
                continue;
            }
            double d = p.Position.DistanceTo(me);
            if (d < bestD)
            {
                best = p;
                bestD = d;
            }
        }
        if (best is null)
        {
            return null;
        }
        return _stations[best.Id] ?? new Station(best);
    }

    public Station _keep(Station s)
    {
        if (!_stations.ContainsKey(s.Fire.Id))
        {
            _stations[s.Fire.Id] = s;
            Root.Add(s.Root);
        }
        return s;
    }

    // ── Partículas y sonido ───────────────────────────────────────────
    public void _skewerFx(Station s, Skewer sk, double dt, ParticleSystem particles)
    {
        var up = s.Fire.Up;
        double sizzle = sk.Sizzle;
        // Gotas de grasa: más cuanto más se dora la cara de abajo.
        s.DripT += dt * (0.4 + 2.6 * D.Clamp((double)sizzle, 0.0, 1.2));
        if (s.DripT >= 1L)
        {
            s.DripT = 0.0;
            var local = s.SkewerView.DripPoint(System.Math.Sin(_clock * 7.3));
            particles.Drip(s.World(local), up);
            // Cae en las brasas y salta en chispas.
            s.SparkAt = _clock + 0.18;
            s.SparkPos.SetFrom(s.World(Vector3.Create(local.X, 0.02, local.Z)));
        }
        if (s.SparkAt > 0L && _clock >= s.SparkAt)
        {
            s.SparkAt = -1.0;
            for (long k = 0; k < 3; k++)
            {
                particles.Spark(s.SparkPos, up, 0.8);
            }
            // El chisporroteo de la grasa en las brasas (`audio.md` §10).
            if (s.Fire.Position.DistanceTo(Game.CameraPosition) < 3L)
            {
                GameSounds.Play(new SfxEvent(SfxKind.SpellFire, gain: 0.08 + 0.06 * D.Clamp((double)sizzle, 0.0, 1.0), pitch: 1.6 + 0.3 * System.Math.Sin(_clock * 13L)));
            }
        }
        // Humo: blanco al dorarse, oscuro si se quema.
        double burnt = D.Clamp((double)((sk.Most - Skewer.PerfectHi) / (Skewer.BurntAt - Skewer.PerfectHi)), 0.0, 1.0);
        s.SmokeT += dt * (0.8 + 3L * D.Clamp((double)sizzle, 0.0, 1.0) + 4L * burnt);
        if (s.SmokeT >= 1L)
        {
            s.SmokeT = 0.0;
            particles.Vapor(s.World(Vector3.Create(0.0, SkewerView.Height + 0.012, 0.0)), up, strength: 0.5 + 0.5 * burnt, dark: burnt);
        }
    }

    public void _potFx(Station s, StewPot pot, double dt, ParticleSystem particles)
    {
        if (pot.IsEmpty)
        {
            return;
        }
        var up = s.Fire.Up;
        s.SteamT += dt * (2L + 14L * pot.Steam);
        if (s.SteamT >= 1L)
        {
            s.SteamT = 0.0;
            double a = _clock * 2.1;
            var off = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)) * (PotView.PotRadius * 0.5);
            double stuck = D.Clamp((double)(pot.Stuck / StewPot.BurntStuck), 0.0, 1.0);
            particles.Vapor(s.World(PotView.Surface + off), up, strength: 0.4 + 0.6 * pot.Steam, dark: stuck * 0.7);
        }
    }

    /// <summary>Clic (`pesca_y_cocina.md` §6.3, §6.4). true si lo usó.</summary>
    public bool Use(ItemStack hand)
    {
        var s = _here;
        if (s is null)
        {
            return false;
        }
        var id = (hand is { } t4_ ? t4_.Id : default(string));
        var sk = s.Skewer;
        if (sk is not null)
        {
            return _takeSkewer(s, sk);
        }
        var pot = s.Pot;
        if (pot is not null)
        {
            if ((id is not null) && _potIngredient(id))
            {
                return _drop(s, pot, id);
            }
            // Con un plato en la mano y la olla vacía, se come (no se sirve).
            if ((id is not null) && pot.IsEmpty && (Dishes.OfItem(id) is not null))
            {
                return false;
            }
            return _serve(s, pot);
        }
        if (id == Items.Olla)
        {
            return _hangPot(s);
        }
        if ((id is not null) && _skewerFood(id))
        {
            return _skewerOn(s, id);
        }
        return false;
    }

    /// <summary>E: un cuarto de vuelta a la brocheta o una revuelta a la olla.</summary>
    public bool Interact()
    {
        var s = _here;
        if (s is null)
        {
            return false;
        }
        if (s.Skewer is not null)
        {
            s.Skewer.QuarterTurn();
            return true;
        }
        if ((s.Pot is not null) && (!s.Pot.IsEmpty))
        {
            s.Pot.Stir();
            return true;
        }
        return false;
    }

    /// <summary>Rueda: gira la brocheta o revuelve.</summary>
    public bool Wheel(double steps)
    {
        var s = _here;
        if (s is null)
        {
            return false;
        }
        if (s.Skewer is not null)
        {
            s.Skewer.Turn((steps * System.Math.PI) / 4L);
            return true;
        }
        if ((s.Pot is not null) && (!s.Pot.IsEmpty))
        {
            s.Pot.Stir((System.Math.Abs(steps) * System.Math.PI) / 3L);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Clic derecho: saca la brocheta aunque esté cruda, o descuelga la
    /// olla vacía.
    /// </summary>
    public bool Cancel()
    {
        var s = _here;
        if (s is null)
        {
            return false;
        }
        var sk = s.Skewer;
        if (sk is not null)
        {
            if (sk.Grade == DishGrade.Raw)
            {
                Camp.Receive(new DartMap<string, long> { { sk.Food, 1L } });
                _clearSkewer(s);
                Camp.Say("Lo sacas crudo");
                return true;
            }
            return _takeSkewer(s, sk);
        }
        var pot = s.Pot;
        if (pot is not null)
        {
            if (!pot.IsEmpty)
            {
                Camp.Say("Sirve la olla antes de descolgarla");
                return true;
            }
            s.Root.Remove(s.PotView.Root);
            s.Pot = null;
            s.PotView = null;
            Camp.Receive(new DartMap<string, long> { { Items.Olla, 1L } });
            return true;
        }
        return false;
    }

    // ── Brocheta ──────────────────────────────────────────────────────
    public static bool _skewerFood(string id)
    {
        return (id == Items.Carne) || FishCatalog.IsFish(id) || (Dishes.ForSkewer(id, isFish: false) is not null);
    }

    public bool _skewerOn(Station s, string food)
    {
        if (Camp.Inventory.Count(Items.Palo) <= 0)
        {
            Camp.Say("Necesitas un palo para ensartarlo");
            return true;
        }
        var dish = Dishes.ForSkewer(food, isFish: FishCatalog.IsFish(food));
        if (dish is null)
        {
            return false;
        }
        Camp.Spend(new DartMap<string, long> { { food, 1L }, { Items.Palo, 1L } });
        _keep(s);
        var sk = new Skewer(food, dish);
        var v = new SkewerView(fish: FishCatalog.IsFish(food), rawColor: Dishes.RawColorOf(food));
        var o5_ = s;
        o5_.Skewer = sk;
        o5_.SkewerView = v;
        s.Root.Add(v.Root);
        v.Update(sk);
        Camp.Say("Gíralo con la rueda o E para que se dore parejo");
        return true;
    }

    public bool _takeSkewer(Station s, Skewer sk)
    {
        var g = sk.Grade;
        if (g == DishGrade.Raw)
        {
            Camp.Say("Todavía está crudo de un lado");
            return true;
        }
        var item = sk.Dish.IdFor(g);
        Camp.Receive(new DartMap<string, long> { { item, 1L } });
        Camp.Say(((string)(g switch
        {
            var c6_ when c6_ == DishGrade.Fine => $"¡En su punto! {Items.Of(item).Name}",
            var c7_ when c7_ == DishGrade.Burnt => $"Se quemó un poco: {Items.Of(item).Name}",
            _ => Items.Of(item).Name,
        })));
        _clearSkewer(s);
        return true;
    }

    public void _clearSkewer(Station s)
    {
        if (s.SkewerView is not null)
        {
            s.Root.Remove(s.SkewerView.Root);
        }
        var o9_ = s;
        o9_.Skewer = null;
        o9_.SkewerView = null;
    }

    // ── Olla ──────────────────────────────────────────────────────────
    public static bool _potIngredient(string id)
    {
        return FishCatalog.IsFish(id) || Dishes.PotIngredient(id);
    }

    public bool _hangPot(Station s)
    {
        Camp.Spend(new DartMap<string, long> { { Items.Olla, 1L } });
        _keep(s);
        var v = new PotView();
        var o10_ = s;
        o10_.Pot = new StewPot(isFish: FishCatalog.IsFish);
        o10_.PotView = v;
        s.Root.Add(v.Root);
        v.Update(s.Pot, _clock);
        Camp.Say("Echa los ingredientes de a uno con clic");
        return true;
    }

    public bool _drop(Station s, StewPot pot, string id)
    {
        if (pot.Full)
        {
            Camp.Say("La olla está llena");
            return true;
        }
        Camp.Spend(new DartMap<string, long> { { id, 1L } });
        // Cae de la mano a la olla: entra al tocar el caldo.
        var c = PotView.ColorOf(id);
        var node = new Node(name: "cae", mesh: new Mesh(new SphereGeometry(radius: 0.004, segments: 6L, rings: 4L), D.Also(new PhysicallyBasedMaterial(), o11_ => { o11_.BaseColorFactor = Vector4.Create(c.X, c.Y, c.Z, 1.0); })));
        node.ShadowCastingMode = ShadowCastingMode.Off;
        var from = Game.CameraPosition + (Game.CameraLook * 0.09) - (s.Fire.Up * 0.025);
        Root.Add(node);
        _falls.Add(new Fall(node, id, from, s));
        return true;
    }

    public void _stepFalls(double dt)
    {
        _falls.RemoveWhere((Fall f) =>
        {
            f.T += dt;
            var s = f.Station;
            var to = s.World(PotView.Surface);
            double k = D.Clamp((double)(f.T / _fallTime), 0.0, 1.0);
            var p = f.From + ((to - f.From) * k) + (s.Fire.Up * (0.04 * k * (1L - k)));
            f.Node.Position = p;
            if (k < 1L)
            {
                return false;
            }
            Root.Remove(f.Node);
            var pot = s.Pot;
            if ((pot is not null) && pot.Add(f.Item))
            {
                GameSounds.Play(new SfxEvent(SfxKind.FishPlop, gain: 0.35, bright: 0.4));
                if (Camp.CampView is { } t12_) t12_.Particles.Chips(to, s.Fire.Up, s.Fire.Up, color: Vector3.Create(0.7, 0.8, 0.85), count: 5L, speed: 0.25, size: 0.5);
            }
            else
            {
                Camp.Receive(new DartMap<string, long> { { f.Item, 1L } });
            }
            return true;
        });
    }

    public bool _serve(Station s, StewPot pot)
    {
        if (pot.IsEmpty)
        {
            Camp.Say("Echa algo a la olla");
            return true;
        }
        var dish = pot.Recipe;
        if (dish is null)
        {
            var need = pot.Missing;
            Camp.Say(need.IsEmpty ? "Eso no da ningún plato" : $"Falta: {need.Entries.Map((System.Func<DartMapEntry<string, long>, string>)((DartMapEntry<string, long> e) => $"{D.L(e.Value)} {_name(((string)(object)e.Key))}")).Join(", ")}");
            return true;
        }
        var g = pot.Grade;
        if (g == DishGrade.Raw)
        {
            Camp.Say("Todavía no está listo: revuelve y espera el vapor");
            return true;
        }
        var item = dish.IdFor(g);
        Camp.Receive(new DartMap<string, long> { { item, 1L } });
        Camp.Say(((string)(g switch
        {
            var c13_ when c13_ == DishGrade.Fine => $"¡En su punto! {Items.Of(item).Name}",
            var c14_ when c14_ == DishGrade.Burnt => $"Se pegó: {Items.Of(item).Name}",
            _ => Items.Of(item).Name,
        })));
        pot.Clear();
        return true;
    }

    public static string _name(string key)
    {
        return (key == Dishes.FishTag) ? "pez" : DartString.ToLowerCase(Items.Of(key).Name);
    }

    /// <summary>
    /// El aviso junto a la fogata (lo pide `CampController.promptFirst`
    /// antes de armar el suyo, así no se pisan).
    /// </summary>
    public string Prompt()
    {
        var s = _here;
        if (s is null)
        {
            return null;
        }
        var hand = (Camp.InHand is { } t16_ ? t16_.Id : default(string));
        var sk = s.Skewer;
        var pot = s.Pot;
        string text = default;
        if (sk is not null)
        {
            var d = SkewerLib.DonenessLabel(sk.Doneness);
            text = $"Rueda o E  Girar  ·  Clic  Sacar  ({d})";
        }
        else if (pot is not null)
        {
            if ((hand is not null) && _potIngredient(hand))
            {
                text = $"Clic  Echar {DartString.ToLowerCase(Items.Of(hand).Name)}";
            }
            else if (pot.IsEmpty)
            {
                text = "Ten un ingrediente en la mano  ·  Clic derecho  Descolgar";
            }
            else
            {
                bool ready = (pot.Recipe is not null) && pot.Cook >= StewPot.ReadyAt;
                text = $"Rueda o E  Revolver  ·  Clic  {(ready ? "Servir" : "Probar")}";
            }
        }
        else if (hand == Items.Olla)
        {
            text = "Clic  Colgar la olla";
        }
        else if ((hand is not null) && _skewerFood(hand))
        {
            text = "Clic  Ensartar y poner al fuego";
        }
        return text;
    }

    /// <summary>Solo fotos: la brocheta o la olla de la fogata [id].</summary>
    public Skewer SkewerAt(long id)
    {
        return (_stations[id] is { } t17_ ? t17_.Skewer : default(Skewer));
    }

    public StewPot PotAt(long id)
    {
        return (_stations[id] is { } t18_ ? t18_.Pot : default(StewPot));
    }

    /// <summary>Solo fotos: pone [food] al fuego sin gastar nada.</summary>
    public void DebugSkewer(PlacedRecord fire, string food)
    {
        var s = _keep(_stations[fire.Id] ?? new Station(fire));
        _clearSkewer(s);
        var dish = Dishes.ForSkewer(food, isFish: FishCatalog.IsFish(food));
        var v = new SkewerView(fish: FishCatalog.IsFish(food), rawColor: Dishes.RawColorOf(food));
        s.Skewer = new Skewer(food, dish);
        s.SkewerView = v;
        s.Root.Add(v.Root);
        v.Update(s.Skewer);
    }

    /// <summary>Solo fotos: cuelga una olla con [items].</summary>
    public void DebugPot(PlacedRecord fire, DartList<string> items)
    {
        var s = _keep(_stations[fire.Id] ?? new Station(fire));
        if (s.Pot is null)
        {
            var v = new PotView();
            s.Pot = new StewPot(isFish: FishCatalog.IsFish);
            s.PotView = v;
            s.Root.Add(v.Root);
        }
        foreach (var i in items)
        {
            s.Pot.Add(i);
        }
    }
}
public static partial class CookingControllerLib
{

    public static Quaternion _orient(Vector3 up, double yaw)
    {
        var y = Vector3.Create(0.0, 1.0, 0.0);
        var q = Quaternion.FromTwoVectors(y, up.Normalized());
        return q * Quaternion.AxisAngle(y, yaw);
    }
}
