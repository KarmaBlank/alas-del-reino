// Traducido de features/planet/presentation/terrain_occlusion.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;


/// <summary>
/// Le dice al motor qué queda detrás del terreno (`rendimiento.md` §10.11).
/// El horizonte se arma en un hilo propio, que nace en la carga y guarda el
/// planeta (mandarlo en cada pedido copiaría el atlas), y vale un trecho
/// alrededor de la cámara: el siguiente se pide a mitad de camino.
/// </summary>
public partial class TerrainOcclusion : Occlusion
{
    /// <summary>Las casillas nuevas que se preguntan por cuadro, como mucho.</summary>
    public const long _perFrame = 1500;
    /// <summary>Desde más alto casi nada se tapa.</summary>
    public const double MaxHeight = 60.0;
    public static readonly bool _off = DartPlatform.Environment["ALAS_TAPAR"] == "0";
    public readonly PlanetConfig Config;
    public TerrainHorizon _now;
    public TerrainHorizon _before;
    public long _version = 0;
    public bool _building = false;
    public DartSet<long> _sinks = new DartSet<long>();
    public double[] _holes;
    public long _epoch = 0;
    public long _budget = 0;
    public readonly Vector3 _eye = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _velocity = new Vector3(default(Vector3.CtorZero));
    public double _speed = 0.0;
    public readonly DartReceivePort _replies = new DartReceivePort("horizonte");
    public DartSendPort _ask;
    public long _asked = 0;
    public bool GrantedField = false;
    public override bool Granted => GrantedField;

    public TerrainOcclusion(PlanetConfig config)
    {
        this.Config = config;
        _replies.Listen(_reply);
        DartIsolate.Spawn(_main, (_replies.SendPort, Config), debugName: "horizonte", onError: _replies.SendPort);
    }

    /// <summary>
    /// Un cuadro con la cámara en [eye]. [trust]: el terreno de
    /// alrededor ya es el definitivo y la cámara va por fuera y a baja altura.
    /// </summary>
    public void Frame(Vector3 eye, double dt, DartSet<long> sinks, bool trust)
    {
        if (_off)
        {
            return;
        }
        if (dt > 0L)
        {
            // Suavizada: el paso y el golpe sacuden la cámara.
            double k = 1L - System.Math.Exp((-dt) * 8L);
            _velocity.AddScaled(((eye - _eye) / dt) - _velocity, k);
            if (!(_velocity.Length2 < 1e6))
            {
                _velocity.SetZero();
            }
        }
        _speed = _velocity.Length;
        Occlusion.Active = this;
        _budget = _perFrame;
        _eye.SetFrom(eye);
        if (!D.Identical(sinks, _sinks))
        {
            // Cada aviso trae un conjunto nuevo, casi siempre con lo mismo.
            bool same = CollectionsLib.SetEquals<long>(sinks, _sinks);
            _sinks = sinks;
            if (!same)
            {
                _holes = null;
                _drop();
            }
        }
        if (!trust)
        {
            _drop();
            return;
        }
        if (_building)
        {
            return;
        }
        var now = _now;
        if ((now is not null) && eye.DistanceToSquared(now.Eye) < ((now.Slack * now.Slack) / 4L))
        {
            return;
        }
        // Cuanto menos margen, más atrapa (con 1 u, casi el doble que con 4,5):
        // el justo para un par de décimas de segundo, y adelantado hacia donde
        // va la cámara.
        double slack = D.Clamp((double)(0.6 + _speed * 0.12), 0.6, 6.0);
        Vector3 ahead = (_speed > 0.5) ? _velocity * ((slack * 0.4) / _speed) : _velocity * 0.0;
        _build(eye + ahead, slack);
    }

    public void _drop()
    {
        if ((_now is null) && (!_building))
        {
            return;
        }
        _now = _before = null;
        _version++;
        _epoch++;
    }

    public void _build(Vector3 eye, double slack)
    {
        var ask = _ask;
        if (ask is null)
        {
            return;
        }
        _building = true;
        _asked = _epoch;
        ask.Send((eye, slack, (_holes ??= _centers())));
    }

    public void _reply(object m)
    {
        if (m is DartSendPort)
        {
            _ask = ((DartSendPort)m);
            return;
        }
        _building = false;
        if (!(m is TerrainHorizon))
        {
            // Sin horizonte se dibuja todo.
            PrintLib.DebugPrint($"horizonte: {D.S(m)}", default);
            _ask = null;
            return;
        }
        if (_asked != _epoch)
        {
            return;
        }
        _before = _now;
        _now = ((TerrainHorizon)m);
        _version++;
    }

    public double[] _centers()
    {
        double[] @out = new double[_sinks.Length * 3];
        long i = 0;
        const double w = 0.000244140625;
        foreach (long c in _sinks)
        {
            var p = VoxelGrid.Direction(VoxelGrid.FaceOfChunk(c), (-1L) + (VoxelGrid.CiOf(c) + 0.5) * w, (-1L) + (VoxelGrid.CjOf(c) + 0.5) * w) * Config.Radius;
            @out[i++] = p.X;
            @out[i++] = p.Y;
            @out[i++] = p.Z;
        }
        return @out;
    }

    public static void _main((DartSendPort, PlanetConfig) start)
    {
        var (reply, config) = start;
        var inbox = new DartReceivePort();
        var sampler = new TerrainSampler(config);
        reply.Send(inbox.SendPort);
        inbox.Listen((object m) =>
        {
            if (m is null)
            {
                inbox.Close();
                return;
            }
            var (eye, slack, holes) = ((Vector3, double, double[]))m;
            reply.Send(TerrainHorizon.Build(eye: eye, slack: slack, radius: config.Radius, ground: (double x, double y, double z) => config.Radius + sampler.Elevation(x, y, z) * config.MaxElevation, holes: holes));
        });
    }

    public void Dispose()
    {
        _drop();
        if (_ask is { } t1_) t1_.Send(null);
        _replies.Close();
        if (D.Identical(Occlusion.Active, this))
        {
            Occlusion.Active = null;
        }
    }

    /// <summary>Para la cuenta de `ALAS_TAPADO`: si hay horizonte vigente.</summary>
    public string State
    {
        get => (_now is null) ? "sin" : $"con v{_version}";
    }

    public override long Version
    {
        get => _version;
    }

    public override bool Accepts(Vector3 eye)
    {
        return (_now is { } t2_ ? t2_.Accepts(eye) : default(bool?)) ?? false;
    }

    public override bool StillHolds(long version)
    {
        return (version == (_version - 1)) && ((_before is { } t3_ ? t3_.Accepts(_eye) : default(bool?)) ?? false);
    }

    public override bool Spend(long count)
    {
        // Una malla con más casillas que el tope pasa sola, no nunca.
        GrantedField = _budget > 0;
        if (Granted)
        {
            _budget -= count;
        }
        return Granted;
    }

    public override bool Hides(double x0, double y0, double z0, double x1, double y1, double z1)
    {
        return _now.Hides(x0, y0, z0, x1, y1, z1);
    }
}
