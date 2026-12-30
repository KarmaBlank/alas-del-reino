// Traducido de features/combat/domain/remote_charge.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// La carga de hechizo de los demás en el coop (`combate.md` §18.33): quien
/// carga manda `f7carga` con el hechizo y cuánto lleva (a 5 Hz) y uno sin
/// hechizo al soltar o cancelar. Los demás ven las motas que se juntan en
/// su mano. Si deja de llegar (se cortó la sala), se apaga sola. Dart puro.
/// </summary>
public partial class RemoteCharges
{
    /// <summary>Cada cuánto manda quien carga (s).</summary>
    public const double SendEvery = 0.2;
    /// <summary>Sin mensajes por este tiempo, la carga se apaga (s).</summary>
    public const double Stale = 0.7;
    public readonly DartMap<long, (double Charge, double Seen, string Spell)> _by = new DartMap<long, (double Charge, double Seen, string Spell)>();

    /// <summary>
    /// El mensaje de quien carga [spell] con [charge] (0–1); sin [spell],
    /// que ya no carga.
    /// </summary>
    public static DartMap<string, object> Message(string spell, double charge)
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_["k"] = "f7carga";
            if (spell is { } t2_) l1_["s"] = t2_;
            if (spell is not null)
            {
                l1_["c"] = DartDouble.Parse(D.ToStringAsFixed(D.Clamp((double)charge, 0.0, 1.0), 2L));
            }
        });
    }

    /// <summary>Aplica el mensaje [d] de [from] a la hora [now] (s).</summary>
    public void Apply(long from, DartMap<string, object> d, double now)
    {
        var s = d["s"];
        if (!(s is string))
        {
            _by.RemoveOrNull(from);
            return;
        }
        double c = D.Clamp((double)((D.NumOrNull(d["c"])) ?? 0L), 0.0, 1.0);
        _by[from] = (Charge: c, Seen: now, Spell: ((string)s));
    }

    /// <summary>Se fue de la sala.</summary>
    public void Forget(long from)
    {
        _by.RemoveOrNull(from);
    }

    /// <summary>Las cargas vivas a la hora [now] (y olvida las viejas).</summary>
    public IEnumerable<(double Charge, long From, string Spell)> Active(double now)
    {
        _by.RemoveWhere((long _1, (double Charge, double Seen, string Spell) v) => now - v.Seen > Stale);
        return D.Build(new DartList<(double Charge, long From, string Spell)>(), l3_ =>
        {
            foreach (var it4_ in _by.Entries)
            {
                long k = it4_.Key;
                (double Charge, double Seen, string Spell) v = it4_.Value;
                l3_.Add((Charge: v.Charge, From: k, Spell: v.Spell));
            }
        });
    }
}

/// <summary>Quien carga: decide cuándo mandar (Dart puro).</summary>
public partial class ChargeSender
{
    public double _acc = 0.0;
    public string _sent;

    /// <summary>
    /// Con [spell] cargando (null: no carga) y [charge], tras [dt] s: el
    /// mensaje a mandar ahora o null.
    /// </summary>
    public DartMap<string, object> Tick(double dt, string spell, double charge)
    {
        if (spell is null)
        {
            if (_sent is null)
            {
                return null;
            }
            _sent = null;
            _acc = 0.0;
            return RemoteCharges.Message(null, 0.0);
        }
        _acc += dt;
        if ((_sent == spell) && _acc < RemoteCharges.SendEvery)
        {
            return null;
        }
        _sent = spell;
        _acc = 0.0;
        return RemoteCharges.Message(spell, charge);
    }
}
