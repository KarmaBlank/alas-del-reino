#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Features.Sky.Presentation;

/// <summary>
/// Lleva las nubes del planeta ([SkyClouds], `clouds.md` §19) al dibujo: cada medio
/// segundo mira cuáles hay, en cada cuadro las pone donde están y aparte dibuja su
/// sombra en el suelo.
/// </summary>
public sealed class CloudKeeper
{
    readonly SkyClouds _sky;
    readonly CloudPass _pass;
    List<SkyClouds.One> _now = [];
    readonly List<SkyClouds.Put> _put = [];
    double _listed = double.NegativeInfinity, _drawn = double.NegativeInfinity;
    Task<CloudShade.Plane> _drawing;
    long _version;
    V _at, _x, _y;

    public CloudKeeper(CloudPass pass, long seed, double sea)
    {
        (_pass, _sky) = (pass, new(seed, sea));
        CloudShapes.Prepare();
        CloudShade.Now = null;
    }

    static V N(Vector3 v) => new((float)v.X, (float)v.Y, (float)v.Z);

    /// <summary>Cuánta nube hay en [p]: 0 aire limpio, 1 adentro.</summary>
    public double At(Vector3 p) => System.Math.Clamp(0.5 - SkyClouds.Edge(CloudShapes.Ready, _put, N(p)) / 8, 0, 1);

    public void Update(Vector3 eye, double time, SkyRig sky, System.Func<Vector3, double> charge, bool weather = true)
    {
        // Recién llega el clima del lugar: las de antes no eran las de aquí.
        if (weather != _weather) { _weather = weather; _shown.Clear(); _listed = double.NegativeInfinity; }
        var e = N(eye);
        if (System.Math.Abs(time - _listed) > 0.5)
        {
            _listed = time;
            _now = _sky.Around(e, time, p => charge(Vector3.Create(p.X, p.Y, p.Z)));
            Ease(time);
        }
        _sky.Place(_now, time, _put);
        var list = _pass.Clouds;
        void Set(int i, double x, double y, double z, double w) => (list[i * 4], list[i * 4 + 1], list[i * 4 + 2], list[i * 4 + 3]) = ((float)x, (float)y, (float)z, (float)w);
        Set(0, CloudShapes.Ready is null ? 0 : _put.Count, System.Math.Clamp(0.5 - SkyClouds.Edge(CloudShapes.Ready, _put, e) / 12, 0, 1), sky.CloudDusk, sky.Daylight);
        Set(1, sky.SkyHorizon.X, sky.SkyHorizon.Y, sky.SkyHorizon.Z, sky.Daylight > 0.02 ? 0 : sky.MoonGlow);
        Set(2, sky.SkyZenith.X, sky.SkyZenith.Y, sky.SkyZenith.Z, 0);
        Set(3, sky.SunColor.X, sky.SunColor.Y, sky.SunColor.Z, 0);
        for (var i = 0; i < _put.Count; i++)
        {
            var c = _put[i];
            Set(4 + i * 3, c.At.X, c.At.Y, c.At.Z, c.Cloud.Size);
            Set(5 + i * 3, c.Side.X, c.Side.Y, c.Side.Z, c.Cloud.Shape);
            Set(6 + i * 3, (1 - c.Cloud.Grown) * SkyClouds.Shrink, c.Cloud.Charge, c.Cloud.Grown, 0);
        }
        Shade(e, time, N(sky.LightDirection.Normalized()));
    }

    readonly Dictionary<int, SkyClouds.One> _shown = [];
    bool _weather;
    double _easedAt = double.NegativeInfinity;

    /// <summary>
    /// El clima puede cambiar de golpe (al cargar el mapa, al cruzar a una cordillera): la
    /// nube igual se forma y se deshace de a poco, en medio minuto.
    /// </summary>
    void Ease(double time)
    {
        var step = time - _easedAt;
        _easedAt = time;
        if (step is < 0 or > 10) _shown.Clear();
        var fresh = _shown.Count == 0;
        var pace = (float)(step / 30);
        var left = new Dictionary<int, SkyClouds.One>(_shown);
        for (var i = 0; i < _now.Count; i++)
        {
            var c = _now[i];
            left.Remove(c.Spot);
            if (!fresh)
            {
                var was = _shown.TryGetValue(c.Spot, out var w) ? w.Grown : 0;
                c = c with { Grown = System.Math.Clamp(c.Grown, was - pace, was + pace), Charge = w.Spot == c.Spot && was > 0 ? System.Math.Clamp(c.Charge, w.Charge - pace, w.Charge + pace) : c.Charge };
                _now[i] = c;
            }
            _shown[c.Spot] = c;
        }
        foreach (var (spot, c) in left)
        {
            if (c.Grown <= pace || _now.Count >= SkyClouds.Most) { _shown.Remove(spot); continue; }
            _now.Add(_shown[spot] = c with { Grown = c.Grown - pace });
        }
    }

    void Shade(V eye, double time, V sun)
    {
        if (_drawing is { IsCompleted: true })
        {
            if (_drawing.IsCompletedSuccessfully) CloudShade.Now = _drawing.Result;
            _drawing = null;
        }
        if (_drawing != null || CloudShapes.Ready is not { } shapes || System.Math.Abs(time - _drawn) < 0.4) return;
        _drawn = time;
        // El plano no sigue a la cámara paso a paso: si no, la orilla de las sombras titilaría.
        if (V.Distance(eye, _at) > 700)
        {
            var up = V.Normalize(eye);
            (_at, _x) = (eye, V.Normalize(V.Cross(up, System.Math.Abs(up.Y) < 0.9f ? V.UnitY : V.UnitX)));
            _y = V.Cross(up, _x);
        }
        _drawing = WorkerPool.Heavy.Run(CloudShade.Draw, new CloudShade.Order(shapes, _put.ToArray(), _at, _x, _y, sun, ++_version));
    }
}
