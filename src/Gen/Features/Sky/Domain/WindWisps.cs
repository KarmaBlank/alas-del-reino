// Traducido de features/sky/domain/wind_wisps.dart.
#nullable disable
namespace Worldloom.Features.Sky.Domain;


/// <summary>
/// Hilos de viento (`clouds.md` §9): soplos blancos, cortos y curvos que
/// pasan cerca del viajero a favor del viento, como en las películas de
/// Ghibli. Pocos y espaciados: se ve que sopla, sin llamar la atención.
///
/// Aquí solo se decide dónde nace cada hilo y cuánto lleva de vida; el
/// shader (`wind_wisps.fmat`) lo dibuja y lo mueve.
/// </summary>
public partial class WindWisps
{
    /// <summary>
    /// Por debajo de esta brisa es calma, y en calma solo esta parte de
    /// los hilos que tocaba nacer nace (0,06 hasta 2026-12-13: en calma
    /// casi nunca se veía uno; `clima.md` §11.7).
    /// </summary>
    public const double CalmBelow = 0.15;
    /// <summary>
    /// Por debajo de esta brisa es calma, y en calma solo esta parte de
    /// los hilos que tocaba nacer nace (0,06 hasta 2026-12-13: en calma
    /// casi nunca se veía uno; `clima.md` §11.7).
    /// </summary>
    public const double CalmChance = 0.5;
    /// <summary>Más lejos que esto (u) del viajero, renace junto a él.</summary>
    public const double Reach = 24.0;
    public readonly long Count;
    public readonly DartRandom _rng;
    public readonly DartList<double> _born = new DartList<double>();
    public readonly DartList<double> _life = new DartList<double>();
    public readonly DartList<double> _next = new DartList<double>();
    public readonly DartList<Vector3> _origin = new DartList<Vector3>();
    public readonly DartList<bool> _wasLive = new DartList<bool>();
    public readonly DartList<double> _births = new DartList<double>();
    public bool _placed = false;
    double _last = double.NegativeInfinity;

    public WindWisps(long count = 8, long seed = 3)
    {
        this.Count = count;
        this._rng = new DartRandom(seed);
        for (long i = 0; i < Count; i++)
        {
            // Escalonados: no nacen todos juntos.
            _born.Add((-_rng.NextDouble()) * 6L);
            _life.Add(_newLife());
            _next.Add(_born[i] + _life[i] + _rest());
            _origin.Add(new Vector3(default(Vector3.CtorZero)));
            _wasLive.Add(false);
        }
    }

    /// <summary>
    /// La vida (s) de cada hilo que empezó a verse desde la última vez, y
    /// los olvida (el soplo de `audio.md` §10.4).
    /// </summary>
    public DartList<double> TakeBirths()
    {
        var @out = DartList<double>.Of(_births);
        _births.Clear();
        return @out;
    }

    /// <summary>Cuánto dura un hilo y cuánto espera hasta el siguiente.</summary>
    public double _newLife()
    {
        return 2.6 + _rng.NextDouble() * 1.8;
    }

    public double _rest()
    {
        return 0.5 + _rng.NextDouble() * 3.5;
    }

    /// <summary>
    /// Avanza al tiempo [time]: los hilos que terminaron renacen alrededor de
    /// [center] (el viajero), del lado de donde viene el viento.
    ///
    /// [breeze]: la ráfaga que pasa (0..1); null, el reloj de `Breeze`.
    /// [look]: hacia dónde mira la cámara; tres de cada cuatro pasan por delante.
    /// </summary>
    public void Update(double time, Vector3 center, Vector3 wind, double? breeze = default, Vector3 look = null)
    {
        var up = center.Normalized();
        var w = (wind - (up * wind.Dot(up)));
        if (w.Length2 < 1e-8)
        {
            return;
        }
        w.Normalize();
        var side = up.Cross(w);
        // Nacen sobre todo con la brisa (`Breeze`); en calma, de vez en
        // cuando uno suelto.
        double gust = breeze ?? Breeze.At(time);
        // Otro mundo, otra hora: con el reloj hacia atrás quedaban esperando
        // minutos a que llegara el tiempo de antes.
        if (System.Math.Abs(time - _last) > 5.0) _placed = false;
        _last = time;
        for (long i = 0; i < Count; i++)
        {
            // Lejos del viajero (se fue volando) también renace.
            bool far = _origin[i].DistanceTo(center) > Reach;
            if ((!_placed) || far || time >= _next[i])
            {
                if (gust < CalmBelow && _rng.NextDouble() > CalmChance)
                {
                    // Calma: esperar un poco y volver a probar, sin verse.
                    _born[i] = time - 1e4;
                    _next[i] = time + 1L + _rng.NextDouble() * 2L;
                    _origin[i].SetFrom(center);
                    continue;
                }
                // Al empezar o al quedar lejos, escalonados para que no aparezcan
                // todos a la vez.
                _born[i] = time + (((!_placed) || far) ? (double)(_rng.NextDouble() * 3L) : (double)(0L));
                _life[i] = _newLife();
                _next[i] = _born[i] + _life[i] + ((gust >= CalmBelow) ? 0.2 + _rng.NextDouble() : _rest());
                var ahead = look is null ? null : look - (up * look.Dot(up));
                if (ahead is not null && ahead.Length2 > 1e-4 && _rng.NextDouble() < 0.75)
                {
                    // La mitad del camino cae delante de los ojos.
                    ahead.Normalize();
                    var mid = center + (ahead * (3.5 + _rng.NextDouble() * 8.0)) + (ahead.Cross(up) * ((_rng.NextDouble() - 0.5) * 9.0));
                    _origin[i] = mid - (w * 6.0) + (up * (0.4 + _rng.NextDouble() * 1.6));
                    continue;
                }
                _origin[i] = center + (w * ((-11.0) + _rng.NextDouble() * 12.0)) + (side * ((-8.0) + _rng.NextDouble() * 16.0)) + (up * (0.5 + _rng.NextDouble() * 2.0));
            }
        }
        _placed = true;
        for (long i = 0; i < Count; i++)
        {
            double age = (time - _born[i]) / _life[i];
            bool live = age >= 0L && age < 1L;
            if (live && (!_wasLive[i]) && _births.Length < 16)
            {
                _births.Add(_life[i]);
            }
            _wasLive[i] = live;
        }
    }

    /// <summary>
    /// Cada hilo: dónde nació (xyz) y su edad de 0 a 1 (w; fuera de 0..1
    /// no se ve).
    /// </summary>
    public DartList<Vector4> Active(double time)
    {
        return D.Build(new DartList<Vector4>(), l1_ =>
        {
            for (long i = 0; i < Count; i++)
            {
                l1_.Add(Vector4.Create(_origin[i].X, _origin[i].Y, _origin[i].Z, (time - _born[i]) / _life[i]));
            }
        });
    }
}
