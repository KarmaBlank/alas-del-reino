// Traducido de features/farm/domain/craft_crew.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>
/// Las ayudantes que fabrican (`granja.md` §9.7), sin motor gráfico: qué
/// viaje lleva cada una, adónde va (una pieza: cofre o estación) y cuándo
/// atiende. La vista pone las posiciones y dibuja.
/// </summary>
public partial class CraftCrew
{
    /// <summary>Sin pedir meta en tanto (s), el viaje se suelta.</summary>
    public const double Drop = 30.0;
    /// <summary>Las estaciones de una base con trabajo (`estaciones.md` §4.1).</summary>
    public System.Func<long, IEnumerable<StationJob>> Jobs;
    /// <summary>Manda un pedido a las estaciones (`est_atender`).</summary>
    public System.Action<DartMap<string, object>> Request;
    /// <summary>Los cofres de una base, del más viejo al más nuevo.</summary>
    public System.Func<long, DartList<long>> Chests = (long _1) => new DartList<long>();
    public readonly DartMap<string, CraftTrip> _trips = new DartMap<string, CraftTrip>();
    /// <summary>Las de esta PC (mandan `est_atender`).</summary>
    public readonly DartSet<string> _mine = new DartSet<string>();
    /// <summary>
    /// Cuándo pidió meta por última vez cada una, cuándo llegó y cuándo
    /// vuelve a mirar la cola.
    /// </summary>
    public readonly DartMap<string, double> _seen = new DartMap<string, double>();
    /// <summary>
    /// Cuándo pidió meta por última vez cada una, cuándo llegó y cuándo
    /// vuelve a mirar la cola.
    /// </summary>
    public readonly DartMap<string, double> _since = new DartMap<string, double>();
    /// <summary>
    /// Cuándo pidió meta por última vez cada una, cuándo llegó y cuándo
    /// vuelve a mirar la cola.
    /// </summary>
    public readonly DartMap<string, double> _think = new DartMap<string, double>();
    /// <summary>Las criaturas de fuego (su llama calienta el horno).</summary>
    public readonly DartSet<string> _fire = new DartSet<string>();
    /// <summary>Las que atienden sin pasear: quién → estación.</summary>
    public readonly DartMap<string, long> _remote = new DartMap<string, long>();
    public double _t = 0.0;

    public static bool _isFire(string who, DartSet<FarmJob> jobs)
    {
        return DartString.StartsWith(who, "c:") && jobs.Contains(FarmJob.Smelt);
    }

    public CraftTrip TripOf(string who)
    {
        return _trips[who];
    }

    public IEnumerable<CraftTrip> Trips
    {
        get => _trips.Values;
    }

    /// <summary>Quién atiende sin pasear y en qué estación.</summary>
    public DartMap<string, long> Remote
    {
        get => DartMap<string, long>.Unmodifiable(_remote);
    }

    /// <summary>
    /// La pieza adonde va [who] (de nombre [name], semilla [seed]) en
    /// [base] con [jobs]: el cofre o la estación. null: no tiene trabajo de
    /// estación (que haga la huerta o pasee). [mine]: esta PC la hace
    /// trabajar.
    /// </summary>
    public long? Target(string who, string name, long seed, long @base, DartSet<FarmJob> jobs, bool mine)
    {
        _seen[who] = _t;
        if (_isFire(who, jobs))
        {
            _fire.Add(who);
        }
        else
        {
            _fire.Remove(who);
        }
        var knows = HelperJobs.Stations(jobs);
        var t = _trips[who];
        if ((t is not null) && ((t.Base != @base) || (!knows.Contains(t.Kind))))
        {
            End(who);
            t = null;
        }
        if (t is null)
        {
            if (knows.IsEmpty)
            {
                return null;
            }
            if ((_think.Get(who) ?? (-1.0)) > _t)
            {
                return null;
            }
            _think[who] = _t + CraftTrips.Rethink;
            var open = (this.Jobs is { } t1_ ? t1_(@base) : default(IEnumerable<StationJob>));
            if (open is null)
            {
                return null;
            }
            var job = CraftTrips.Pick(open, knows, who, seed);
            if (job is null)
            {
                return null;
            }
            // La leñera no pide materiales: va directo.
            DartList<long> cs = (job.Kind == CraftStation.Woodpile) ? new DartList<long>() : Chests(@base);
            t = new CraftTrip(helper: who, @base: @base, station: job.Station, kind: job.Kind, label: "", chest: cs.IsEmpty ? (long?)(null) : (long?)(D.L(cs.First)));
            if (t.Chest is null)
            {
                t.Leg = CraftLeg.Work;
            }
            _trips[who] = t;
            if (mine)
            {
                _mine.Add(who);
            }
            long? was = _remote.RemoveOrNull(who);
            if ((was is not null) && mine)
            {
                if (Request is { } t2_) t2_(CraftTrips.Attend(was.Value, who, false));
            }
            // Sin cofre va directo a la estación: ya atiende al llegar.
            if (t.Leg == CraftLeg.Work)
            {
                _attend(t, true);
            }
        }
        _relabel(t, name);
        return ((long?)(t.Leg switch
        {
            var c3_ when (c3_ == CraftLeg.Fetch || c3_ == CraftLeg.Deliver) => t.Chest,
            var c4_ when c4_ == CraftLeg.Work => t.Station,
        }));
    }

    /// <summary>
    /// [who] llegó a la meta: avanza su viaje (y manda `est_atender`).
    /// true si iba de viaje de estación.
    /// </summary>
    public bool Arrive(string who)
    {
        var t = _trips[who];
        if (t is null)
        {
            return false;
        }
        var was = t.Leg;
        double dt = _t - (_since.Get(who) ?? _t);
        _since[who] = _t;
        bool over = CraftTrips.Arrive(t, dt: (was == CraftLeg.Work) ? dt : 0.0);
        if ((was == CraftLeg.Fetch) && (t.Leg == CraftLeg.Work))
        {
            _attend(t, true);
        }
        if (over)
        {
            End(who);
        }
        return true;
    }

    /// <summary>
    /// La estación [station] terminó una unidad y la dejó en [chest]
    /// (`est_hecho`): la que la atendía lleva el bulto ahí.
    /// </summary>
    public void Done(long station, long? chest)
    {
        foreach (var t in _trips.Values)
        {
            if ((t.Station != station) || (t.Leg != CraftLeg.Work))
            {
                continue;
            }
            if (chest is null)
            {
                return;
            }
            _attend(t, false);
            CraftTrips.Done(t, chest.Value);
            return;
        }
    }

    /// <summary>
    /// Las de esta PC que no pasean: atienden sin moverse (§9.7). Las que
    /// no están en [helpers] dejan de atender.
    /// </summary>
    public void SyncRemote(IEnumerable<(long Base, DartSet<FarmJob> Jobs, long Seed, string Who)> helpers)
    {
        var keep = new DartSet<string>();
        foreach ((long Base, DartSet<FarmJob> Jobs, long Seed, string Who) h in helpers)
        {
            if (_trips.ContainsKey(h.Who))
            {
                continue;
            }
            keep.Add(h.Who);
            long? at = _remote.Get(h.Who);
            var open = (Jobs is { } t5_ ? t5_(h.Base) : default(IEnumerable<StationJob>));
            if (open is null)
            {
                continue;
            }
            var job = CraftTrips.Pick(open, HelperJobs.Stations(h.Jobs), h.Who, h.Seed);
            if ((job is { } t6_ ? ((long?)t6_.Station) : default(long?)) == at)
            {
                continue;
            }
            if (at is not null)
            {
                if (Request is { } t7_) t7_(CraftTrips.Attend(at.Value, h.Who, false));
            }
            if (job is null)
            {
                _remote.RemoveOrNull(h.Who);
            }
            else
            {
                _remote[h.Who] = job.Station;
                if (Request is { } t8_) t8_(CraftTrips.Attend(job.Station, h.Who, true, fire: _isFire(h.Who, h.Jobs)));
            }
        }
        foreach (var w in _remote.Keys.ToList())
        {
            if (keep.Contains(w))
            {
                continue;
            }
            if (Request is { } t9_) t9_(CraftTrips.Attend(_remote.RemoveOrNull(w).Value, w, false));
        }
    }

    /// <summary>Avanza el reloj; suelta los viajes que nadie pidió en [drop] s.</summary>
    public void Tick(double dt)
    {
        _t += dt;
        foreach (var w in _trips.Keys.ToList())
        {
            if (_t - (_seen.Get(w) ?? _t) > Drop)
            {
                End(w);
            }
        }
    }

    /// <summary>Termina el viaje de [who] (deja de atender si atendía).</summary>
    public void End(string who)
    {
        var t = _trips.Remove(who);
        if ((t is not null) && (t.Leg == CraftLeg.Work))
        {
            _attend(t, false);
        }
        _mine.Remove(who);
        _since.RemoveOrNull(who);
    }

    /// <summary>Suelta todo (al cambiar de mundo).</summary>
    public void Clear()
    {
        foreach (var w in _trips.Keys.ToList())
        {
            End(w);
        }
        SyncRemote(new DartList<(long Base, DartSet<FarmJob> Jobs, long Seed, string Who)>());
    }

    public void _attend(CraftTrip t, bool on)
    {
        if (!_mine.Contains(t.Helper))
        {
            return;
        }
        if (Request is { } t10_) t10_(CraftTrips.Attend(t.Station, t.Helper, on, fire: _fire.Contains(t.Helper)));
    }

    public void _relabel(CraftTrip t, string name)
    {
        foreach (var j in (Jobs is { } t11_ ? t11_(t.Base) : default(IEnumerable<StationJob>)) ?? new DartList<StationJob>())
        {
            if (j.Station != t.Station)
            {
                continue;
            }
            t.Label = CraftTrips.Label(name, j.Label, keep: j.Keep, have: j.Have);
            return;
        }
        if (DartString.IsEmpty(t.Label))
        {
            t.Label = name;
        }
    }
}
