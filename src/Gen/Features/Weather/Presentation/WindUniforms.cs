// Traducido de features/weather/presentation/wind_uniforms.dart.
#nullable disable
namespace Worldloom.Features.Weather.Presentation;


/// <summary>
/// Las ráfagas cercanas para los shaders (`clima.md` §11.3): hasta
/// [maxFronts] frentes de [WindField] alrededor de la cámara, ya pasados a
/// números chicos (relativos a [origin]) para que la GPU no pierda
/// precisión a 12 500 u del centro. Los usan el pasto
/// (`grass_tiles.fmat`) y los árboles y arbustos (`scenery.fmat`), con la
/// misma cuenta que [WindField.gustAt]:
///
/// `fase = a − (p − origen)·eje × eje.w × l`; ráfaga = `pico · sen²(π·fase)
/// · franja`, con la franja de costado como en [GustFront.lateral].
/// </summary>
public partial class WindUniforms
{
    public const long MaxFronts = 4;
    /// <summary>xyz: el rumbo del viento; w: 1 / velocidad del frente.</summary>
    public readonly Vector4 Axis = new Vector4(default(Vector4.CtorZero));
    /// <summary>xyz: el eje de costado; w: el viento de fondo (0..1).</summary>
    public readonly Vector4 Side = new Vector4(default(Vector4.CtorZero));
    /// <summary>xyz: el origen (la cámara); w: el período de las franjas (u).</summary>
    public readonly Vector4 Origin = new Vector4(default(Vector4.CtorZero));
    /// <summary>
    /// Por frente: la fase en el origen, 1 / largo (s), la cumbre (0 = no
    /// hay) y el corrimiento de su franja (0..1) y su medio ancho (u).
    /// </summary>
    public readonly Vector4 Phase = new Vector4(default(Vector4.CtorZero));
    public readonly Vector4 InvLength = new Vector4(default(Vector4.CtorZero));
    public readonly Vector4 Peak = new Vector4(default(Vector4.CtorZero));
    public readonly Vector4 Offset = new Vector4(default(Vector4.CtorZero));
    public readonly Vector4 HalfWidth = Vector4.All(1.0);
    /// <summary>
    /// Las olas de la brisa (§11.7): xyz el rumbo en el suelo de la cámara,
    /// w la amplitud con el fondo de ahí; y las fases en la cámara
    /// (principal, marejada, costado) con el costado en `wave_side`.
    /// </summary>
    public readonly WindWaves Waves = new WindWaves();
    public readonly Vector4 WaveAxis = Vector4.Create(1.0, 0.0, 0.0, 0.45);
    public readonly Vector4 WaveSide = Vector4.Create(0.0, 0.0, 1.0, 0.0);
    public readonly Vector4 WavePhase = new Vector4(default(Vector4.CtorZero));
    /// <summary>Sube cada vez que cambian (para no reescribir los materiales).</summary>
    public long Version = 0;
    public readonly DartExpando<long> _applied = new DartExpando<long>();

    /// <summary>
    /// Arma los frentes que tocan algo a menos de [radius] u de [camera] al
    /// tiempo [time] con el fondo [base].
    /// </summary>
    public void Pack(Vector3 camera, double time, double @base, long seed = 0, double radius = 90.0)
    {
        var dir = WindField.Direction;
        var ax = WindField.SideAxis;
        Axis.SetValues(dir.X, dir.Y, dir.Z, 1L / WindField.FrontSpeed);
        Side.SetValues(ax.X, ax.Y, ax.Z, @base);
        Origin.SetValues(camera.X, camera.Y, camera.Z, WindField.SidePeriod);
        Waves.Advance(camera, time, dir);
        var wa = Waves.Axis;
        var ws = Waves.Side;
        WaveAxis.SetValues(wa.X, wa.Y, wa.Z, WindWaves.Amplitude(@base));
        WaveSide.SetValues(ws.X, ws.Y, ws.Z, 0.0);
        WavePhase.SetValues(Waves.Along, Waves.Across, 0.0, 0.0);
        double tau = WindField.FrontTime(camera, time);
        double sideHere = camera.Dot(ax);
        var fronts = WindField.FrontsNear(camera, time, @base, radius: radius, seed: seed);
        for (long i = 0; i < MaxFronts; i++)
        {
            GustFront f = (i < fronts.Length) ? (GustFront)(fronts[i]) : (GustFront)(null);
            double x = (sideHere / WindField.SidePeriod) + ((f is { } t1_ ? ((double?)t1_.SideOffset) : default(double?)) ?? 0L);
            Phase[i] = (f is null) ? -1.0 : (tau - f.Start) / f.Length;
            InvLength[i] = (f is null) ? 0.0 : 1L / f.Length;
            Peak[i] = (f is { } t2_ ? ((double?)t2_.Peak) : default(double?)) ?? 0.0;
            Offset[i] = x - System.Math.Floor((double)x);
            HalfWidth[i] = (f is { } t3_ ? ((double?)t3_.HalfWidth) : default(double?)) ?? 1.0;
        }
        Version++;
    }

    /// <summary>
    /// Los pone en [m] si es un material con viento (los que no declaran
    /// `gust_axis` se saltan: escribirles lanza y congela el cuadro).
    /// </summary>
    public void ApplyTo(PreprocessedMaterial m)
    {
        if (_applied.Get(m) == Version)
        {
            return;
        }
        _applied[m] = Version;
        if (m.Parameters.HasParameter("wave_origin"))
        {
            // El suelo: solo la mancha que pasa.
            m.Parameters.SetVec4("wave_origin", Origin);
            m.Parameters.SetVec4("wave_axis", WaveAxis);
            m.Parameters.SetVec4("wave_side", WaveSide);
            m.Parameters.SetVec4("wave_phase", WavePhase);
        }
        if (!m.Parameters.HasParameter("gust_axis"))
        {
            return;
        }
        var o4_ = m.Parameters;
        o4_.SetVec4("gust_axis", Axis);
        o4_.SetVec4("gust_side", Side);
        o4_.SetVec4("gust_origin", Origin);
        o4_.SetVec4("gust_phase", Phase);
        o4_.SetVec4("gust_inv_length", InvLength);
        o4_.SetVec4("gust_peak", Peak);
        o4_.SetVec4("gust_offset", Offset);
        o4_.SetVec4("gust_half_width", HalfWidth);
        o4_.SetVec4("wave_axis", WaveAxis);
        o4_.SetVec4("wave_side", WaveSide);
        o4_.SetVec4("wave_phase", WavePhase);
    }
}
