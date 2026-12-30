// Traducido de features/camp/domain/local_lights.dart.
#nullable disable
namespace Worldloom.Features.Camp.Domain;


/// <summary>
/// Una luz local pedida este cuadro (antorcha o fogata, `recursos.md`
/// §9.2). Se reusa de un cuadro al otro (sin reservar memoria).
/// </summary>
public partial class LocalLightRequest
{
    public readonly Vector3 Position;
    /// <summary>Alcance (u): la luz llega a 0 ahí, sin escalón.</summary>
    public double Range;
    public readonly Vector3 Color;
    public double Intensity;
    /// <summary>
    /// Peso para elegirla entre las demás (null: su [intensity]). Lo que
    /// parpadea (luciérnagas) da un peso parejo: así no entra y sale del
    /// grupo con cada destello (`lighting.md`, «Luz de verdad»).
    /// </summary>
    public double? Weight;

    public LocalLightRequest(Vector3 position, double range, Vector3 color, double intensity)
    {
        this.Position = position;
        this.Range = range;
        this.Color = color;
        this.Intensity = intensity;
    }

    public void SetFrom(LocalLightRequest o)
    {
        Position.SetFrom(o.Position);
        Range = o.Range;
        Color.SetFrom(o.Color);
        Intensity = o.Intensity;
        Weight = o.Weight;
    }
}

/// <summary>
/// Una luz que se dibuja: lo pedido por última vez (copiado) y su
/// fundido.
/// </summary>
public partial class LocalLightSlot
{
    public readonly object Key;
    public readonly LocalLightRequest Light;
    public double Fade = 0.0;

    public LocalLightSlot(object key, LocalLightRequest l)
    {
        this.Key = key;
        this.Light = new LocalLightRequest(l.Position.Clone(), l.Range, l.Color.Clone(), l.Intensity);
    }

    /// <summary>Intensidad con el fundido.</summary>
    public double ShownIntensity
    {
        get => Light.Intensity * Fade;
    }
}

/// <summary>
/// Elige hasta [limit] luces (§9.2; `lighting.md`, «Luz de verdad»):
/// las de mayor peso (su intensidad) / distancia² a la cámara. Cada una entra y sale con fundido de
/// [fadeTime]; una que deja de pedirse se apaga con fundido en su último
/// lugar. Sin ordenar listas ni reservar memoria en cada cuadro: las
/// mejores salen de una pasada. Dart puro.
/// </summary>
public partial class LocalLightPicker
{
    /// <summary>Tope absoluto (Alta) y el de siempre (Baja).</summary>
    public const long MaxLights = 12;
    /// <summary>Tope absoluto (Alta) y el de siempre (Baja).</summary>
    public const long DefaultLimit = 4;
    public const double FadeTime = 0.5;
    public long _limit = DefaultLimit;
    // Lo pedido este cuadro: claves y pedidos reusados, [_n] en uso.
    public readonly DartList<object> _keys = new DartList<object>();
    public readonly DartList<LocalLightRequest> _asked = new DartList<LocalLightRequest>();
    public long _n = 0;
    // Las mejores de este cuadro (índices en lo pedido), de mejor a peor.
    public readonly DartList<long> _top = DartList<long>.Filled(MaxLights, -1L);
    public readonly DartList<double> _topScore = DartList<double>.Filled(MaxLights, 0.0);
    public long _topN = 0;
    /// <summary>Los lugares ocupados (a lo sumo [limit]).</summary>
    public readonly DartList<LocalLightSlot> Slots = new DartList<LocalLightSlot>();

    /// <summary>
    /// Cuántas a la vez (según la calidad, 1..[maxLights]). Si baja, las
    /// que sobran se apagan con fundido.
    /// </summary>
    public long Limit
    {
        get => _limit;
        set
        {
            _limit = D.Clamp(@value, 1L, MaxLights);
        }
    }

    /// <summary>
    /// El pedido de [key] para este cuadro, para llenarlo en su lugar (el
    /// mismo objeto si ya se pidió este cuadro).
    /// </summary>
    public LocalLightRequest Ask(object key)
    {
        long i = _indexOf(key);
        if (i >= 0)
        {
            return _asked[i];
        }
        if (_n == _asked.Length)
        {
            _keys.Add(key);
            _asked.Add(new LocalLightRequest(new Vector3(default(Vector3.CtorZero)), 0.0, new Vector3(default(Vector3.CtorZero)), 0.0));
        }
        else
        {
            _keys[_n] = key;
        }
        var o1_ = _asked[_n++];
        o1_.Weight = null;
        return o1_;
    }

    /// <summary>Pide la luz [key] este cuadro (copia [light]).</summary>
    public void Submit(object key, LocalLightRequest light)
    {
        Ask(key).SetFrom(light);
    }

    public long _indexOf(object key)
    {
        for (long i = 0; i < _n; i++)
        {
            if (D.Eq(_keys[i], key))
            {
                return i;
            }
        }
        return -1;
    }

    public bool _inTop(object key)
    {
        for (long t = 0; t < _topN; t++)
        {
            if (D.Eq(_keys[_top[t]], key))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Avanza [dt] con la cámara en [camera] y olvida lo pedido.</summary>
    public void Step(double dt, Vector3 camera)
    {
        // Las mejores [limit], de una pasada.
        long cap = _limit;
        _topN = 0L;
        for (long i = 0; i < _n; i++)
        {
            var l = _asked[i];
            double w = l.Weight ?? l.Intensity;
            if (w <= 0L)
            {
                continue;
            }
            double sc = w / System.Math.Max(l.Position.DistanceToSquared(camera), 1e-4);
            long at = _topN;
            while (at > 0 && _topScore[at - 1] < sc)
            {
                at--;
            }
            if (at >= cap)
            {
                continue;
            }
            long last = System.Math.Min(_topN, cap - 1);
            for (long k = last; k > at; k--)
            {
                _top[k] = _top[k - 1];
                _topScore[k] = _topScore[k - 1];
            }
            _top[at] = i;
            _topScore[at] = sc;
            if (_topN < cap)
            {
                _topN++;
            }
        }
        double rate = dt / FadeTime;
        for (long k = Slots.Length - 1; k >= 0; k--)
        {
            var s = Slots[k];
            long i = _indexOf(s.Key);
            if (i >= 0)
            {
                s.Light.SetFrom(_asked[i]);
            }
            bool top = _inTop(s.Key);
            bool up = i >= 0 && top;
            s.Fade = D.Clamp((double)(s.Fade + (up ? rate : -rate)), 0.0, 1.0);
            if (s.Fade <= 0L && (!top))
            {
                Slots.RemoveAt(k);
            }
        }
        for (long t = 0; t < _topN; t++)
        {
            if (Slots.Length >= cap)
            {
                break;
            }
            var key = _keys[_top[t]];
            bool has = false;
            foreach (var s in Slots)
            {
                if (D.Eq(s.Key, key))
                {
                    has = true;
                    break;
                }
            }
            // Nace en 0 y sube en los cuadros que siguen.
            if (!has)
            {
                Slots.Add(new LocalLightSlot(key, _asked[_top[t]]));
            }
        }
        _n = 0L;
    }
}
