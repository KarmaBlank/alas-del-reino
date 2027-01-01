// Traducido de features/guide/presentation/practice_controller.dart.
#nullable disable
namespace Worldloom.Features.Guide.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// El claro de práctica y su armero (`tutorial_combate.md` §2 y §5): lo
/// busca cuando hay mundo, pone las piezas, abre la tira de estilos con
/// E y le pasa al circuito lo que pasa en el combate.
/// </summary>
public partial class PracticeController
{
    /// <summary>
    /// Se toma el armero a menos de esto (u) y la tira se cierra lejos
    /// (§2.1: el aviso desde 3 u).
    /// </summary>
    public const double Reach = 3.0;
    /// <summary>
    /// Se toma el armero a menos de esto (u) y la tira se cierra lejos
    /// (§2.1: el aviso desde 3 u).
    /// </summary>
    public const double CloseAt = 4.5;
    /// <summary>
    /// Las armas de pelea que el estilo elegido puede desplazar de la
    /// barra.
    /// </summary>
    public static readonly DartSet<string> _weaponIds = D.Build(new DartSet<string>(), l1_ =>
    {
        l1_.Add(CombatItems.Espada);
        l1_.Add(CombatItems.Lanza);
        l1_.Add(CombatItems.Maza);
        foreach (var s in CourseStyle.Values)
        {
            l1_.Add(s.ItemId);
        }
    });
    public readonly WorldGame Game;
    public readonly CombatController Combat;
    public readonly CampController Camp;
    public readonly GuideController Guide;
    /// <summary>La tira de 4 estilos abierta (E en el armero).</summary>
    public readonly ValueNotifier<bool> Choosing = new ValueNotifier<bool>(false);
    public DartTimer _timer;
    public ClearingLayout _layout;
    public long? _seed;

    public PracticeController(WorldGame game, CombatController combat, CampController camp, GuideController guide)
    {
        this.Game = game;
        this.Combat = combat;
        this.Camp = camp;
        this.Guide = guide;
        var o2_ = Combat;
        o2_.Course = (() => Guide.Course);
        o2_.OnCourse = Guide.CourseChanged;
        o2_.HighlightBars = (() => ((bool)(object)Guide.HighlightBars.Value));
        _timer = DartTimer.Periodic(new DartDuration(milliseconds: 250L), (DartTimer _1) => { _tick(); });
    }

    /// <summary>Dónde está el armero (null mientras se busca el claro).</summary>
    public Vector3 RackAt
    {
        get => (_layout is { } t3_ ? t3_.Rack : default(Vector3));
    }

    public Vector3 _me
    {
        get
        {
            var s = Game.LocalState;
            // Mientras carga todavía no hay viajero: la excepción apagaba el reloj del claro.
            return s?.Rider is null || s.Mounted ? (Vector3)(null) : (Vector3)(s.Rider.Position);
        }
    }

    /// <summary>El armero como objetivo de la E (`recursos.md` §5.1): abre la tira.</summary>
    public IEnumerable<InteractOffer> InteractOffers()
    {
        var r = RackAt;
        if (r is null)
        {
            yield break;
        }
        yield return new InteractOffer(key: ("armero", 0L), point: r + (r.Normalized() * 0.35), radius: 0.45, reach: Reach, label: "E  Elegir estilo", name: "Armero", act: () =>
        {
            Choosing.Value = !((bool)(object)Choosing.Value);
            return true;
        });
    }

    /// <summary>Esc cierra la tira.</summary>
    public bool Close()
    {
        if (!((bool)(object)Choosing.Value))
        {
            return false;
        }
        Choosing.Value = false;
        return true;
    }

    /// <summary>
    /// 1–4 en la tira ([index] 0–3; −1 si no es un número): toma ese
    /// estilo. true si la tecla era de la tira.
    /// </summary>
    public bool Choose(long index)
    {
        if ((!((bool)(object)Choosing.Value)) || index < 0)
        {
            return false;
        }
        if (index >= CourseStyle.Values.Length)
        {
            return true;
        }
        var s = CourseStyle.Values[index];
        var c = Guide.Course;
        if (c.Style == s)
        {
            Camp.Say($"Ya llevas {DartString.ToLowerCase(s.Label)}");
            return true;
        }
        (CourseStyle Give, CourseStyle Take)? r = c.Pick(s);
        if (r is null)
        {
            Camp.Say("Ya usaste tu cambio · los otros estilos se fabrican");
            return true;
        }
        var inv = Camp.Inventory;
        var take = r.Value.Take;
        if (take is not null)
        {
            inv.Remove(take.ItemId, 1L);
        }
        inv.Add(s.ItemId, 1L);
        if (s == CourseStyle.Bow)
        {
            inv.Add(CombatItems.Flecha, 20L);
        }
        // A la barra y a la mano (§5): con la barra llena, toma el lugar de
        // otra arma de pelea (la espada del kit) o, si no hay, de lo que
        // llevas en la mano.
        long? slot = inv.BringToBar(s.ItemId, swapWith: () =>
        {
            for (long i = 0; i < Inventory.HotbarSize; i++)
            {
                if (_weaponIds.Contains((inv.Slots[i] is { } t4_ ? t4_.Id : default(string))))
                {
                    return i;
                }
            }
            return D.L(Camp.Selected.Value);
        });
        if (slot is not null)
        {
            Camp.Select(slot.Value);
        }
        Camp.Say((take is null) ? $"Tomaste {DartString.ToLowerCase(s.Label)}" : $"Cambiaste a {DartString.ToLowerCase(s.Label)}");
        Choosing.Value = false;
        Guide.CourseChanged();
        return true;
    }

    public void _tick()
    {
        if (((bool)(object)Choosing.Value) && (!_nearRackWide))
        {
            Choosing.Value = false;
        }
        long? seed = Game.PlanetSeed;
        if (seed != _seed)
        {
            // Otro mundo (o ninguno): se quita el claro y se busca de nuevo.
            _seed = seed;
            _place(null);
        }
        var r = RackAt;
        var me = _me;
        Guide.ApproachClearing(((r is null) || (me is null)) ? (double?)(null) : (double?)(me.DistanceTo(r)));
        if ((_layout is not null) || (seed is null))
        {
            return;
        }
        // Del terreno y la semilla, el mismo que despeja la escenografía
        // (también en `--prueba`: queda a 12–24 u del inicio).
        _place(PracticeSite.Of(Game.FlightWorld.Sampler));
    }

    public bool _nearRackWide
    {
        get
        {
            var r = RackAt;
            var me = _me;
            return (r is not null) && (me is not null) && me.DistanceTo(r) < CloseAt;
        }
    }

    /// <summary>Pone (o quita) las piezas, cada una con los pies en el suelo.</summary>
    public void _place(ClearingLayout l)
    {
        _layout = l;
        if (l is null)
        {
            Combat.Clearing(null);
            Combat.View.Rack(null);
            return;
        }
        Vector3 ground(Vector3 p2)
        {
            var d = p2.Normalized();
            return d * Game.FlightWorld.SurfaceRadius(d);
        }
        (Vector3 Arm, Vector3 DummyA, Vector3 DummyB, Vector3 Rack) p = D.Let<(Vector3, Vector3, Vector3, Vector3), (Vector3 Arm, Vector3 DummyA, Vector3 DummyB, Vector3 Rack)>((ground(l.Rack), ground(l.DummyA), ground(l.DummyB), ground(l.ArmDummy)), static r_ => (Arm: r_.Item4, DummyA: r_.Item2, DummyB: r_.Item3, Rack: r_.Item1));
        Combat.Clearing((Arm: p.Arm, DummyA: p.DummyA, DummyB: p.DummyB, Facing: l.Forward));
        Combat.View.Rack(p.Rack, facing: l.Forward);
    }

    public void Dispose()
    {
        if (_timer is { } t5_) t5_.Cancel();
        Choosing.Dispose();
    }
}
