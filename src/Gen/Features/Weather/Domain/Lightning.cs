// Traducido de features/weather/domain/lightning.dart.
#nullable disable
namespace Worldloom.Features.Weather.Domain;


/// <summary>
/// Un rayo: dónde cae ([ground], al nivel del mar bajo su celda), cuándo
/// ([time], reloj del mundo) y su azar ([seed], para el dibujo).
/// </summary>
public partial class LightningStrike
{
    public readonly Vector3 Ground;
    public readonly double Time;
    public readonly long Seed;
    /// <summary>Un rayo de aviso (solo lo ve este jugador; `StormHazard`).</summary>
    public readonly bool Warning;

    public LightningStrike(Vector3 ground, double time, long seed, bool warning = false)
    {
        this.Ground = ground;
        this.Time = time;
        this.Seed = seed;
        this.Warning = warning;
    }

    public override bool Equals(object other)
    {
        return (other is LightningStrike) && (((LightningStrike)other).Seed == Seed) && (((LightningStrike)other).Time == Time);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Seed, Time));
    }

    public static bool operator ==(LightningStrike a, LightningStrike b) => D.Eq(a, b);
    public static bool operator !=(LightningStrike a, LightningStrike b) => !D.Eq(a, b);
}

/// <summary>
/// Los rayos de las tormentas (`clima.md` §4, §10.4). Deterministas: salen
/// de (semilla, tiempo, lugar) como el resto del clima, así en coop todos
/// ven el mismo rayo en el mismo lugar sin mandarlo por la red.
///
/// El mundo se parte en celdas de [cell] u y el tiempo en turnos de [slot]
/// s. En cada turno, cada celda tira un dado: cae un rayo con
/// probabilidad [rate] × (qué tan de tormenta está ahí).
/// </summary>
public partial class LightningField
{
    /// <summary>Hasta dónde se buscan rayos (u): más lejos el destello ya no se ve.</summary>
    public const double Reach = 2800.0;
    /// <summary>
    /// Rapidez del trueno (u/s). El sonido real (~69 u/s con 5 m/u) haría
    /// esperar 40 s el trueno de un rayo lejano: se acorta para que se sienta
    /// que es de ese rayo.
    /// </summary>
    public const double SoundSpeed = 150.0;
    /// <summary>Cuánto dura el destello (s).</summary>
    public const double FlashTime = 0.55;
    /// <summary>
    /// La intensidad del clima en un lugar y momento (la de
    /// `WeatherState.intensityAt`, con el clima forzado si hay).
    /// </summary>
    public readonly System.Func<Vector3, double, double> IntensityAt;
    public readonly double Cell;
    public readonly double Slot;
    public readonly double Rate;

    public LightningField(System.Func<Vector3, double, double> intensityAt, double cell = 800.0, double slot = 2.0, double rate = 0.008)
    {
        this.IntensityAt = intensityAt;
        this.Cell = cell;
        this.Slot = slot;
        this.Rate = rate;
    }

    /// <summary>
    /// Los rayos del turno [n] cerca de [viewer], sobre la esfera de radio
    /// [seaRadius].
    /// </summary>
    public DartList<LightningStrike> StrikesInSlot(long n, Vector3 viewer, double seaRadius)
    {
        DartList<LightningStrike> @out = new DartList<LightningStrike>();
        var up = viewer.Normalized();
        var c = viewer / Cell;
        long cx = D.Floor(c.X);
        long cy = D.Floor(c.Y);
        long cz = D.Floor(c.Z);
        long span = D.Ceil((Reach / Cell));
        for (long x = cx - span; x <= cx + span; x++)
        {
            for (long y = cy - span; y <= cy + span; y++)
            {
                for (long z = cz - span; z <= cz + span; z++)
                {
                    // Solo las celdas que cortan la superficie del planeta.
                    var center = Vector3.Create((x + 0.5) * Cell, (y + 0.5) * Cell, (z + 0.5) * Cell);
                    if (System.Math.Abs((center.Length - seaRadius)) > Cell * 0.5)
                    {
                        continue;
                    }
                    // Y solo las de este lado (el planeta tapa el resto).
                    if (center.Normalized().Dot(up) < 0.9)
                    {
                        continue;
                    }
                    double roll = _hash(x, y, z, n);
                    if (roll > Rate)
                    {
                        continue;
                    }
                    double t = (n + _hash(x, y, z, n + 977)) * Slot;
                    double storm = _smooth(WeatherField.StormFrom, 0.95, IntensityAt(center, t));
                    if (roll > Rate * storm)
                    {
                        continue;
                    }
                    // Un punto al azar dentro de la celda, llevado al nivel del mar.
                    var p = center + (Vector3.Create(_hash(x, y, z, n + 11) - 0.5, _hash(x, y, z, n + 23) - 0.5, _hash(x, y, z, n + 37) - 0.5) * Cell);
                    if ((p - viewer).Length > Reach)
                    {
                        continue;
                    }
                    @out.Add(new LightningStrike(ground: p.Normalized() * seaRadius, time: t, seed: D.ToInt((_hash(x, y, z, n + 51) * 0x7fffffffL))));
                }
            }
        }
        return @out;
    }

    /// <summary>El turno de [t].</summary>
    public long SlotOf(double t)
    {
        return D.Floor((t / Slot));
    }

    /// <summary>
    /// Cuánto alumbra el rayo [s] a quien está en [viewer] al tiempo [t]
    /// (0..1): dos o tres pulsos rápidos que se apagan; más tenue de lejos.
    /// </summary>
    public static double Flash(LightningStrike s, Vector3 viewer, double t)
    {
        double age = t - s.Time;
        if (age < 0L || age > FlashTime)
        {
            return 0.0;
        }
        double d = (s.Ground - viewer).Length;
        double near = 1L / (1L + (d / 700L) * (d / 700L));
        // Pulsos: fuerte, se apaga, vuelve más débil (como un rayo de verdad).
        double k = age / FlashTime;
        double pulses = System.Math.Exp((-k) * 5L) * (0.55 + 0.45 * System.Math.Abs(System.Math.Cos(k * System.Math.PI * (5 + (D.Mod(s.Seed, 3))))));
        return D.Clamp((double)(near * pulses), 0.0, 1.0);
    }

    /// <summary>Segundos que tarda en llegar el trueno de un rayo a [distance] u.</summary>
    public static double ThunderDelay(double distance)
    {
        return distance / SoundSpeed;
    }

    /// <summary>Qué tan fuerte suena el trueno a [distance] u (0..1).</summary>
    public static double ThunderLoudness(double distance)
    {
        return 1L / (1L + (distance / 900L) * (distance / 900L));
    }

    public static double _hash(long x, long y, long z, long s)
    {
        long h = (x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177) & 0xffffffffL;
        h = ((h ^ (D.Shr(h, 13))) * 1274126177) & 0xffffffffL;
        h = (h ^ (D.Shr(h, 16))) & 0xffffffffL;
        return h / 4294967296.0;
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}

/// <summary>
/// Lo que pasa con el jugador en una tormenta (`clima.md` §9: tormentas
/// bonitas y con poco riesgo). En el suelo los rayos no hacen daño. Solo
/// quien vuela por encima de la base de las nubes en plena tormenta
/// recibe primero dos rayos de aviso cerca y, si sigue ahí, uno que le
/// pega. Es de cada jugador (en coop cada PC decide lo suyo).
/// </summary>
public partial class StormHazard
{
    /// <summary>Segundos expuesto hasta el primer aviso, el segundo y el golpe.</summary>
    public const double FirstWarning = 6.0;
    /// <summary>Segundos expuesto hasta el primer aviso, el segundo y el golpe.</summary>
    public const double SecondWarning = 11.0;
    /// <summary>Segundos expuesto hasta el primer aviso, el segundo y el golpe.</summary>
    public const double HitAt = 16.0;
    /// <summary>Daño del golpe (de 100): duele pero no mata con vida llena.</summary>
    public const double Damage = 35.0;
    /// <summary>Tormenta desde la que hay peligro.</summary>
    public const double StormFrom = 0.75;
    public double _exposed = 0.0;
    public long _step = 0;

    /// <summary>Cuánto lleva expuesto (s).</summary>
    public double Exposed
    {
        get => _exposed;
    }

    /// <summary>
    /// Avanza [dt] s. [altitude] y [cloudBase] en u sobre el mar. Devuelve
    /// lo que pasó en este paso.
    /// </summary>
    public StormEvent Step(double dt, double altitude, double cloudBase, double storm)
    {
        bool risky = storm >= StormFrom && altitude > cloudBase - 5L;
        if (!risky)
        {
            // Bajar o salir de la tormenta calma el peligro (el doble de rápido).
            _exposed = System.Math.Max(0.0, _exposed - 2L * dt);
            if (_exposed < FirstWarning)
            {
                _step = 0L;
            }
            return StormEvent.None;
        }
        _exposed += dt;
        if ((_step == 0) && _exposed >= FirstWarning)
        {
            _step = 1L;
            return StormEvent.Warning;
        }
        if ((_step == 1) && _exposed >= SecondWarning)
        {
            _step = 2L;
            return StormEvent.Warning;
        }
        if ((_step == 2) && _exposed >= HitAt)
        {
            // Vuelve a empezar: otro golpe solo tras otros dos avisos.
            _step = 0L;
            _exposed = 0.0;
            return StormEvent.Hit;
        }
        return StormEvent.None;
    }
}

public sealed partial class StormEvent : DartEnum
{
    public static readonly StormEvent None = new("none", 0);
    public static readonly StormEvent Warning = new("warning", 1);
    public static readonly StormEvent Hit = new("hit", 2);

    public static readonly DartList<StormEvent> Values = DartList<StormEvent>.Unmodifiable(new StormEvent[] { None, Warning, Hit });

    private StormEvent(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un trueno que acaba de llegar a los oídos del jugador (para el audio,
/// `clima.md` §10.4).
/// </summary>
public partial class ThunderCue
{
    /// <summary>0..1 (cerca, un estallido; lejos, un retumbo bajo).</summary>
    public readonly double Loudness;
    /// <summary>A cuántas u cayó el rayo.</summary>
    public readonly double Distance;

    public ThunderCue(double loudness, double distance)
    {
        this.Loudness = loudness;
        this.Distance = distance;
    }

    /// <summary>Cerca (&lt; 400 u): estallido seco; lejos: retumbo.</summary>
    public bool Close
    {
        get => Distance < 400L;
    }
}

/// <summary>
/// La agenda de rayos que ve un jugador: pide los de cada turno a
/// [LightningField], dice cuáles empiezan, cuánto alumbran ahora y qué
/// truenos llegan (con su retraso por la distancia).
/// </summary>
public partial class LightningSchedule
{
    public readonly LightningField Field;
    public readonly double SeaRadius;
    public long? _slot;
    public readonly DartList<LightningStrike> _pending = new DartList<LightningStrike>();
    public readonly DartList<LightningStrike> _recent = new DartList<LightningStrike>();
    public readonly DartList<ThunderCue> _thunder = new DartList<ThunderCue>();
    public readonly DartList<LightningStrike> _flashing = new DartList<LightningStrike>();

    public LightningSchedule(LightningField @field, double seaRadius)
    {
        this.Field = @field;
        this.SeaRadius = seaRadius;
    }

    /// <summary>
    /// Avanza al tiempo [t] (el anterior era [prevT]) con el jugador en
    /// [viewer]. Devuelve los rayos que empezaron en este paso (para
    /// dibujarlos).
    /// </summary>
    public DartList<LightningStrike> Update(Vector3 viewer, double prevT, double t)
    {
        long n = Field.SlotOf(t);
        if (n != _slot)
        {
            _slot = n;
            // Los del turno que empieza (si se saltó el reloj, solo este).
            var o1_ = _pending;
            o1_.RemoveWhere((LightningStrike s) => s.Time < prevT);
            o1_.AddAll(Field.StrikesInSlot(n, viewer, SeaRadius));
        }
        DartList<LightningStrike> started = new DartList<LightningStrike>();
        _pending.RemoveWhere((LightningStrike s) =>
        {
            if (s.Time > t)
            {
                return false;
            }
            if (s.Time > prevT - 0.5)
            {
                started.Add(s);
            }
            return true;
        });
        _recent.AddAll(started);
        // Truenos que llegan ahora.
        _recent.RemoveWhere((LightningStrike s) =>
        {
            double d = (s.Ground - viewer).Length;
            double arrive = s.Time + LightningField.ThunderDelay(d);
            if (arrive > t)
            {
                return t - s.Time > 40L;
            }
            if (arrive > prevT - 0.5)
            {
                _thunder.Add(new ThunderCue(loudness: LightningField.ThunderLoudness(d), distance: d));
            }
            return true;
        });
        var o2_ = _flashing;
        o2_.RemoveWhere((LightningStrike s) => t - s.Time > LightningField.FlashTime);
        o2_.AddAll(started);
        return started;
    }

    /// <summary>
    /// Un rayo que solo ve este jugador (aviso de `StormHazard`); también
    /// destella y truena.
    /// </summary>
    public void AddLocal(LightningStrike s)
    {
        _flashing.Add(s);
        _recent.Add(s);
    }

    /// <summary>Cuánto alumbran ahora los rayos (0..1).</summary>
    public double Flash(Vector3 viewer, double t)
    {
        double f = 0.0;
        foreach (var s in _flashing)
        {
            f = System.Math.Max(f, LightningField.Flash(s, viewer, t));
        }
        return f;
    }

    /// <summary>Los truenos que llegaron desde la última vez (y los olvida).</summary>
    public DartList<ThunderCue> TakeThunder()
    {
        var @out = DartList<ThunderCue>.Of(_thunder);
        _thunder.Clear();
        return @out;
    }
}
