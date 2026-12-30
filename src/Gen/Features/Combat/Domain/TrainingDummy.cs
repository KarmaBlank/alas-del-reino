// Traducido de features/combat/domain/training_dummy.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// El muñeco de práctica (`combate.md` §18.5): un poste con un saco de
/// paja que se queda quieto, nunca ataca y nunca se cansa. Cada golpe
/// pasa por la misma cuenta que una salvaje ([ActionFight.playerHit]:
/// combo, carga, afinidad, estados y reacciones) y queda anotado para
/// mostrar el número. Dart puro; no entra en ninguna pelea ni en la red.
/// </summary>
public partial class TrainingDummy
{
    /// <summary>Su clave entre los blancos (no choca con las de criaturas).</summary>
    public const string Key = "muneco";
    /// <summary>
    /// Radio del saco para los golpes y las flechas, su alto y la altura
    /// del centro del saco sobre los pies (u; el viajero mide ~0,5).
    /// </summary>
    public const double Radius = 0.3;
    /// <summary>
    /// Radio del saco para los golpes y las flechas, su alto y la altura
    /// del centro del saco sobre los pies (u; el viajero mide ~0,5).
    /// </summary>
    public const double Height = 0.6;
    /// <summary>
    /// Radio del saco para los golpes y las flechas, su alto y la altura
    /// del centro del saco sobre los pies (u; el viajero mide ~0,5).
    /// </summary>
    public const double Center = 0.36;
    /// <summary>Sin golpes por este tiempo, se le van los estados (s).</summary>
    public const double CalmAfter = 4.0;
    public const string _id = "w0";
    public const string _player = "prueba";
    public ActionFight _fight;
    public double _idle = 0.0;
    /// <summary>Los golpes recibidos: (daño, reacción, momento). Los últimos 20.</summary>
    public readonly DartList<(double At, long Damage, bool Reaction)> Hits = new DartList<(double At, long Damage, bool Reaction)>();
    /// <summary>Reloj propio (s), para [hits].</summary>
    public double Clock = 0.0;

    public TrainingDummy()
    {
        _reset();
    }

    public Fighter _bag
    {
        get => _fight.Fighters[_id];
    }

    public void _reset()
    {
        var o1_ = new ActionFight(zoneId: -1L, seed: 7L, wild: DartList<Fighter>.Of(new Fighter[]
        {
            new Fighter(new Combatant(id: _id, side: Side.Wild, species: 0L, seed: 0L, level: 1L, elements: new DartList<CreatureElement>(), maxHp: 100000L, atk: 0.0, def: 0.0, spd: 0.0, techniques: new DartList<string>())),
        }));
        o1_.FirstStrikePending = false;
        _fight = o1_;
        _fight.Join(_player);
    }

    /// <summary>
    /// Recibe [h]; devuelve el daño (lo mismo que le haría a una salvaje
    /// de nivel 1 sin defensa ni afinidad).
    /// </summary>
    public long Hit(PlayerHit h)
    {
        long before = _fight.Events.Length;
        long dmg = D.Round(_fight.PlayerHit(_player, _id, h));
        bool reacted = _fight.Events.Skip(before).Any((FightEvent e) => e.Kind == FightEventKind.Reaction);
        _fight.Events.Clear();
        // Nunca se cansa: vuelve a estar entero.
        _bag.C.Hp = (double)_bag.C.MaxHp;
        _idle = 0.0;
        Hits.Add((At: Clock, Damage: dmg, Reaction: reacted));
        if (Hits.Length > 20)
        {
            Hits.RemoveAt(0L);
        }
        return dmg;
    }

    /// <summary>
    /// Avanza [dt]: el reloj y, tras [calmAfter] sin golpes, se le van los
    /// estados (mojado, cargado, quemado…). Nunca ataca ni se mueve.
    /// </summary>
    public void Step(double dt)
    {
        Clock += dt;
        _idle += dt;
        var bag = _bag;
        bag.Stagger = 0.0;
        bag.Flinch = 0.0;
        bag.Broken = 0.0;
        if (_idle > CalmAfter && bag.C.Statuses.IsNotEmpty)
        {
            bag.C.Statuses.Clear();
        }
    }

    /// <summary>Los estados que tiene ahora (para el letrero).</summary>
    public IEnumerable<Status> Statuses
    {
        get => _bag.C.Statuses.Keys;
    }
}
