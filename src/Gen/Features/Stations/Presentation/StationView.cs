// Traducido de features/stations/presentation/station_view.dart.
#nullable disable
namespace Worldloom.Features.Stations.Presentation;


/// <summary>
/// Lo que se ve de las estaciones que trabajan (`estaciones.md` §3): la
/// barra de progreso sobre la estación, el fuego y el humo del horno y
/// las chispas del yunque. Un solo sistema de partículas para todas.
/// </summary>
public partial class StationView
{
    public static readonly UnlitMaterial _backMat = D.Also(new UnlitMaterial(), o1_ =>
    {
        o1_.AlphaMode = AlphaMode.Blend;
        o1_.BaseColorFactor = Vector4.Create(0.12, 0.1, 0.08, 0.55);
    });
    public static readonly UnlitMaterial _fillMat = D.Also(new UnlitMaterial(), o2_ => { o2_.BaseColorFactor = Vector4.Create(1.0, 0.82, 0.4, 1.0); });
    /// <summary>Ancho y grueso de la barra (u).</summary>
    public const double BarWidth = 0.22;
    /// <summary>Ancho y grueso de la barra (u).</summary>
    public const double BarThick = 0.012;
    public readonly Node Root = new Node(name: "estaciones");
    public readonly ParticleSystem Particles = new ParticleSystem();
    public Node _back;
    public Node _fill;
    public readonly DartRandom _rng = new DartRandom(7L);

    public StationView(Scene scene)
    {
        Root.Add(Particles.Root);
        Particles.Root.Layers = RenderLayers.Clouds;
        foreach (var c in Particles.Root.Children)
        {
            c.Layers = RenderLayers.Clouds;
        }
        var o3_ = new Node(name: "estacion-barra", mesh: new Mesh(new CuboidGeometry(Vector3.Create(1.0, 1.0, 1.0)), _backMat));
        o3_.ShadowCastingMode = ShadowCastingMode.Off;
        o3_.Layers = RenderLayers.Clouds;
        o3_.Visible = false;
        _back = o3_;
        var o4_ = new Node(name: "estacion-avance", mesh: new Mesh(new CuboidGeometry(Vector3.Create(1.0, 1.0, 1.0)), _fillMat));
        o4_.ShadowCastingMode = ShadowCastingMode.Off;
        o4_.Layers = RenderLayers.Clouds;
        o4_.Visible = false;
        _fill = o4_;
        var o5_ = Root;
        o5_.Add(_back);
        o5_.Add(_fill);
        scene.Add(Root);
    }

    /// <summary>
    /// La barra de la estación más cercana que trabaja: sobre [at] (el pie
    /// de la estación) a [height] u, de cara a la [camera]. null: sin barra.
    /// </summary>
    public void Bar(Vector3 at, Vector3 up, double height, double progress, Vector3 camera)
    {
        if (at is null)
        {
            _back.Visible = false;
            _fill.Visible = false;
            return;
        }
        var center = at + (up * (height + 0.08));
        // De frente a la cámara, derecha con la base.
        var toCam = camera - center;
        toCam = toCam - (up * toCam.Dot(up));
        if (toCam.Length2 < 1e-8)
        {
            toCam = Vector3.Create(1.0, 0.0, 0.0);
        }
        toCam.Normalize();
        var side = up.Cross(toCam);
        side.Normalize();
        var rot = Quaternion.FromRotation(Matrix3.Columns(side, up, toCam));
        double p = D.Clamp((double)progress, 0.0, 1.0);
        var o6_ = _back;
        o6_.Visible = true;
        o6_.Position = center;
        o6_.Rotation = rot;
        o6_.Scale = Vector3.Create(BarWidth + 0.01, BarThick + 0.008, 0.004);
        var o7_ = _fill;
        o7_.Visible = p > 0.005;
        // La parte llena crece desde la izquierda.
        o7_.Position = center + (side * ((-(BarWidth / 2L)) * (1L - p))) + (toCam * 0.003);
        o7_.Rotation = rot;
        o7_.Scale = Vector3.Create(BarWidth * p, BarThick, 0.004);
    }

    /// <summary>
    /// La boca del horno: llamas vivas (y humo por la chimenea) a razón de
    /// [rate] 0..1 (1: trabajando; bajo: brasas).
    /// </summary>
    public void KilnFire(Vector3 mouth, Vector3 chimney, Vector3 up, double rate, double dt)
    {
        if (_rng.NextDouble() < dt * 30L * rate)
        {
            Particles.Flame(mouth, up, 0.55 + 0.35 * rate, bright: 1.2);
        }
        if (_rng.NextDouble() < dt * 6L * rate)
        {
            Particles.Spark(mouth, up, 0.8);
        }
        if (_rng.NextDouble() < dt * 2.5 * rate)
        {
            Particles.Smoke(chimney, up);
        }
    }

    /// <summary>Chispas de un martillazo en el yunque: 6–10 que saltan y caen.</summary>
    public void AnvilSparks(Vector3 at, Vector3 up)
    {
        Particles.ForgeSparks(at, up, 6 + _rng.NextInt(5L));
    }

    /// <summary>Lascas de piedra en la mesa de cantero, virutas en la mesa de trabajo.</summary>
    public void Chips(Vector3 at, Vector3 up, bool stone)
    {
        Particles.Chips(at, up, up, color: stone ? (Vector3)(Vector3.Create(0.62, 0.6, 0.56)) : (Vector3)(null), count: 5L, speed: 0.4, size: 0.8);
    }

    public void Update(double dt, Vector3 camera)
    {
        Particles.Update(dt, camera);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t8_) t8_.Remove(Root);
    }
}
