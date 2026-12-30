// Traducido de features/coop/domain/remote_player.dart.
#nullable disable
namespace Worldloom.Features.Coop.Domain;


/// <summary>
/// Otro jugador de la sala, visto desde aquí (`coop.md` §6).
///
/// Guarda los últimos estados que llegaron y dibuja **100 ms atrás**,
/// entre dos de ellos, igual que el dibujo local entre pasos de física.
/// Si falta un paquete, sigue la última velocidad como mucho 150 ms y
/// luego espera. Si el otro salta lejos (lag), se desliza en 0,3 s.
/// </summary>
public partial class RemotePlayer
{
    /// <summary>Retraso con el que se dibuja.</summary>
    public const double Delay = 0.1;
    /// <summary>Cuánto se sigue la última velocidad sin datos nuevos.</summary>
    public const double MaxExtrapolation = 0.15;
    /// <summary>
    /// Un salto mayor que esto entre estados seguidos se desliza en vez de
    /// teletransportar.
    /// </summary>
    public const double JumpDistance = 30.0;
    public const double GlideTime = 0.3;
    public const long _capacity = 32;
    public readonly long Id;
    public string Name;
    public long _birdSeed;
    public BirdGenome Genome;
    /// <summary>
    /// Lo que lleva puesto (`combate.md` §18.34, mensaje `f7equipo`):
    /// armadura y complemento (null: nada).
    /// </summary>
    public string Armor;
    /// <summary>
    /// Lo que lleva puesto (`combate.md` §18.34, mensaje `f7equipo`):
    /// armadura y complemento (null: nada).
    /// </summary>
    public string Trinket;
    /// <summary>Ida y vuelta con este jugador, en ms (solo si es conexión directa).</summary>
    public double? PingMs;
    public readonly DartList<Stamped> _buffer = new DartList<Stamped>();
    public readonly DartList<Stamped> _spare = new DartList<Stamped>();
    /// <summary>Diferencia estimada entre su reloj y el nuestro (suyo − nuestro).</summary>
    public double? _offset;
    public double? _renderTime;
    public long _lastSeq = -1;
    /// <summary>Lo que se dibuja este cuadro (tras [update]).</summary>
    public RideState View;
    // Deslizamiento tras un salto grande.
    public readonly Vector3 _glideFrom = new Vector3(default(Vector3.CtorZero));
    public double _glideLeft = 0.0;
    public readonly Vector3 _lastShown = new Vector3(default(Vector3.CtorZero));
    public bool _shownOnce = false;

    public RemotePlayer(long id, string name, long birdSeed)
    {
        this.Id = id;
        this.Name = name;
        this._birdSeed = birdSeed;
        this.Genome = BirdGenome.FromSeed(birdSeed);
        View = _blank();
    }

    public long BirdSeed
    {
        get => _birdSeed;
    }

    /// <summary>Cambió de ave: lo que se dibuja usa la nueva desde ya.</summary>
    public void SetBird(long seed)
    {
        if (seed == _birdSeed)
        {
            return;
        }
        _birdSeed = seed;
        Genome = BirdGenome.FromSeed(seed);
        View.Bird.Genome = Genome;
        foreach (var s in _buffer)
        {
            s.State.Bird.Genome = Genome;
        }
    }

    /// <summary>Si ya llegó al menos un estado (antes no se dibuja).</summary>
    public bool HasState
    {
        get => _buffer.IsNotEmpty;
    }

    public RideState _blank()
    {
        return new RideState(rider: new FlightState(position: Vector3.Create(0.0, 1.0, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0)), bird: new BirdState(genome: Genome, body: new FlightState(position: Vector3.Create(0.0, 1.0, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0))));
    }

    /// <summary>Llegó un estado a la hora local [now] (segundos).</summary>
    public void Receive(byte[] bytes, double now)
    {
        Stamped slot = _spare.IsNotEmpty ? _spare.RemoveLast() : new Stamped(_blank());
        (long Seq, double Time)? meta = PlayerSnapshot.Decode(bytes, slot.State);
        if (meta is null)
        {
            _spare.Add(slot);
            return;
        }
        // Viejo o repetido (el canal no garantiza orden): se descarta, salvo
        // que el otro haya reiniciado la cuenta.
        if (meta.Value.Seq <= _lastSeq && _lastSeq - meta.Value.Seq < 1000)
        {
            _spare.Add(slot);
            return;
        }
        _lastSeq = meta.Value.Seq;
        slot.Time = meta.Value.Time;
        slot.State.Bird.Genome = Genome;
        // El reloj: lo que menos tardó en llegar es la mejor estimación; si
        // el camino se vuelve más lento, se adapta despacio.
        double sample = meta.Value.Time - now;
        double? offset = _offset;
        _offset = ((offset is null) || sample > offset.Value) ? sample : offset.Value + (sample - offset.Value) * 0.02;
        long i = _buffer.Length;
        while (i > 0 && _buffer[i - 1].Time > slot.Time)
        {
            i--;
        }
        _buffer.Insert(i, slot);
        while (_buffer.Length > _capacity)
        {
            _spare.Add(_buffer.RemoveAt(0L));
        }
    }

    /// <summary>Calcula [view] para la hora local [now]; [dt] es el tiempo del cuadro.</summary>
    public void Update(double now, double dt)
    {
        double? offset = _offset;
        if (_buffer.IsEmpty || (offset is null))
        {
            return;
        }
        // Reloj de dibujo: avanza con el cuadro y se acerca suave a donde
        // debería ir; si la estimación del reloj del otro cambia de golpe
        // (llegó un paquete más rápido), no salta.
        double want = now + offset.Value - Delay;
        double? clock = _renderTime;
        if ((clock is null) || System.Math.Abs((want - clock.Value)) > 0.5)
        {
            _renderTime = want;
        }
        else
        {
            _renderTime = clock.Value + dt + (want - clock.Value - dt) * D.Clamp((double)(2L * dt), 0.0, 1.0);
        }
        double t = _renderTime.Value;
        // Los dos estados que rodean a t.
        long b = 0;
        while (b < _buffer.Length && _buffer[b].Time < t)
        {
            b++;
        }
        if (b == 0)
        {
            View.SetFrom(((Stamped)(object)_buffer.First).State);
        }
        else if (b == _buffer.Length)
        {
            var last = ((Stamped)(object)_buffer.Last);
            View.SetFrom(last.State);
            double over = D.Clamp((double)(t - last.Time), 0.0, MaxExtrapolation);
            _extrapolate(View.Rider, over);
            _extrapolate(View.Bird.Body, over);
        }
        else
        {
            var a = _buffer[b - 1];
            var c = _buffer[b];
            double span = c.Time - a.Time;
            View.SetLerp(a.State, c.State, (span > 1e-6) ? (t - a.Time) / span : 1.0);
            // Lo que ya pasó no hace falta (se deja uno de margen).
            while (b > 2)
            {
                _spare.Add(_buffer.RemoveAt(0L));
                b--;
            }
        }
        View.Bird.Genome = Genome;
        _glide(dt);
    }

    public void _extrapolate(FlightState f, double seconds)
    {
        if (seconds <= 0L)
        {
            return;
        }
        f.Position.AddScaled(f.Velocity, seconds);
    }

    /// <summary>Un salto grande (lag, reaparecer) se desliza en [glideTime].</summary>
    public void _glide(double dt)
    {
        var active = View.Active;
        Vector3 target = View.Mounted ? View.Bird.Body.Position : View.Rider.Position;
        if (!_shownOnce)
        {
            _shownOnce = true;
            _lastShown.SetFrom(target);
            return;
        }
        if (_lastShown.DistanceTo(target) > JumpDistance && _glideLeft <= 0L)
        {
            _glideFrom.SetFrom(_lastShown);
            _glideLeft = GlideTime;
        }
        if (_glideLeft > 0L)
        {
            _glideLeft -= dt;
            double k = D.Clamp((double)(1L - (_glideLeft / GlideTime)), 0.0, 1.0);
            double ease = k * k * (3L - 2L * k);
            var shown = _glideFrom + ((target - _glideFrom) * ease);
            var shift = shown - target;
            View.Rider.Position.Add(shift);
            View.Bird.Body.Position.Add(shift);
            _lastShown.SetFrom(shown);
        }
        else
        {
            _lastShown.SetFrom((active == View.Bird.Body) ? View.Bird.Body.Position : View.Rider.Position);
        }
    }
}

public partial class Stamped
{
    public readonly RideState State;
    public double Time = 0.0;

    public Stamped(RideState state)
    {
        this.State = state;
    }
}
