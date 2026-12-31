// Traducido de features/weather/presentation/shelter_uniforms.dart.
#nullable disable
namespace Worldloom.Features.Weather.Presentation;


/// <summary>
/// El mapa de techos de la lluvia en la GPU (`clima.md` §10.11): una
/// textura de un byte por columna y el marco donde vale. Lo leen
/// `rain.fmat` (las gotas y los copos) y `terrain.fmat` (las
/// salpicaduras). Se arma de a filas cada cuadro y se sube solo cuando
/// hay un mapa nuevo.
/// </summary>
public partial class ShelterUniforms
{
    /// <summary>
    /// Lejos de esto del origen, el mapa se rearma entero de una vez (un
    /// salto de cámara); si no, de a filas.
    /// </summary>
    public const double _jump = 3.0;
    public static long _sumUs = 0;
    public static long _count = 0;
    public static long _worstUs = 0;
    public readonly RainShelter Shelter = new RainShelter();
    /// <summary>Se crea con el primer mapa (las pruebas sin GPU nunca llegan).</summary>
    public Texture2D _texture;
    public long _uploaded = -1;
    public bool _empty = true;
    /// <summary>x, y, z: el eje 1 del mapa; w: su lado (u).</summary>
    public readonly Vector4 Axis1 = Vector4.Create(1.0, 0.0, 0.0, 12.0);
    /// <summary>x, y, z: el eje 2; w: el alto máximo que guarda un byte (u).</summary>
    public readonly Vector4 Axis2 = Vector4.Create(0.0, 0.0, 1.0, RainShelter.Range);
    /// <summary>El origen del mapa (la cámara al armarlo) y su arriba.</summary>
    public readonly Vector3 Origin = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Up = Vector3.Create(0.0, 1.0, 0.0);
    /// <summary>
    /// Cuánto techo hay sobre la cámara (0 al aire, 1 bajo techo), del mapa
    /// listo: para lo que no tiene el mapa (más allá de su borde).
    /// </summary>
    public double CameraCover = 0.0;
    /// <summary>
    /// El mapa en alturas (u) para `rain.fmat`: 4 columnas por vec4, fila
    /// por fila (`shelter_q0..63`). Ahí no va en textura: con un sampler el
    /// material de la lluvia dejaba de dibujarse.
    /// </summary>
    private DartList<Vector4> QuadsLate;
    private bool QuadsLateSet;
    public DartList<Vector4> Quads
    {
        get
        {
            if (!QuadsLateSet) { QuadsLate = DartList<Vector4>.Generate(D.DivInt((Shelter.Cells * Shelter.Cells), 4), (long _1) => Vector4.All(-RainShelter.Range)); QuadsLateSet = true; }
            return QuadsLate;
        }
        set { QuadsLate = value; QuadsLateSet = true; }
    }
    /// <summary>Sube con cada mapa nuevo.</summary>
    public long Version = 0;
    public readonly DartExpando<long> _applied = new DartExpando<long>();

    /// <summary>
    /// Avanza el mapa con la cámara en [camera]; [roofAt] null: no hay nada
    /// que tape (se vacía una vez).
    /// </summary>
    /// <summary>
    /// Con [dt], el mapa avanza al paso de la cámara (uno entero cada 0,4 u de
    /// andar, entre 0,05 y 0,5 s), no de los cuadros: a 200 FPS se rehacía 37
    /// veces por segundo y costaba 1,2 ms por cuadro (`clima.md` §10.11).
    /// </summary>
    public void Update(Vector3 camera, System.Func<Vector3, double?> roofAt, double? dt = null)
    {
        var watch = new DartStopwatch();
        watch.Start();
        long rows = 3;
        if (dt is { } step && step > 0)
        {
            double speed = _seen is null ? 0 : _seen.DistanceTo(camera) / step;
            _owed = System.Math.Min(Shelter.Cells, _owed + step * Shelter.Cells / System.Math.Clamp(0.4 / System.Math.Max(speed, 0.01), 0.05, 0.5));
            rows = (long)_owed;
            _owed -= rows;
        }
        (_seen ??= new Vector3(default(Vector3.CtorZero))).SetFrom(camera);
        _update(camera, roofAt, rows);
        long us = watch.ElapsedMicroseconds;
        _sumUs += us;
        _count++;
        if (us > _worstUs)
        {
            _worstUs = us;
        }
    }

    /// <summary>
    /// Lo que costó armar el mapa por cuadro desde la última vez (para las
    /// fotos): «media µs (peor µs)». Lo vuelve a cero.
    /// </summary>
    public static string TakeCost()
    {
        double avg = (_count == 0) ? (double)(0L) : (double)((double)_sumUs / _count);
        var line = $"{D.ToStringAsFixed(avg, 0L)} µs (peor {_worstUs} µs)";
        _sumUs = _count = _worstUs = 0L;
        return line;
    }

    Vector3 _seen;
    double _owed;

    public void _update(Vector3 camera, System.Func<Vector3, double?> roofAt, long rows)
    {
        if (roofAt is null)
        {
            if (!_empty)
            {
                Shelter.Clear();
                _empty = true;
                _upload(camera);
            }
            CameraCover = 0.0;
            return;
        }
        _empty = false;
        if (Shelter.Origin.DistanceTo(camera) > _jump)
        {
            Shelter.Build(camera, roofAt);
            _upload(camera);
        }
        else if (rows > 0 && Shelter.Step(camera, roofAt, rows))
        {
            _upload(camera);
        }
        CameraCover = 1L - Shelter.OpenAt(camera);
    }

    public void _upload(Vector3 camera)
    {
        if (_uploaded == Shelter.Version)
        {
            return;
        }
        _uploaded = Shelter.Version;
        byte[] map = Shelter.Map;
        for (long k = 0; k < Quads.Length; k++)
        {
            Quads[k].SetValues(RainShelter.Decode((long)map[k * 4]), RainShelter.Decode((long)map[k * 4 + 1]), RainShelter.Decode((long)map[k * 4 + 2]), RainShelter.Decode((long)map[k * 4 + 3]));
        }
        var t = _texture;
        if (t is null)
        {
            _texture = Texture2D.FromData(Shelter.Map, Shelter.Cells, Shelter.Cells, format: DataTextureFormat.R8);
        }
        else
        {
            t.GpuTexture.Overwrite(DartByteData.SublistView(Shelter.Map));
        }
        var e1 = Shelter.E1;
        var e2 = Shelter.E2;
        Axis1.SetValues(e1.X, e1.Y, e1.Z, Shelter.Span);
        Axis2.SetValues(e2.X, e2.Y, e2.Z, RainShelter.Range);
        Origin.SetFrom(_empty ? camera : Shelter.Origin);
        Up.SetFrom(Shelter.Up);
        Version++;
    }

    /// <summary>Pone el mapa en [m] si lo declara (`shelter_map`) y cambió.</summary>
    public void ApplyTo(PreprocessedMaterial m)
    {
        var t = _texture;
        if ((t is null) || (_applied.Get(m) == Version))
        {
            return;
        }
        _applied[m] = Version;
        var p = m.Parameters;
        if (p.HasParameter("shelter_q0"))
        {
            for (long k = 0; k < Quads.Length; k++)
            {
                p.SetVec4($"shelter_q{k}", Quads[k]);
            }
        }
        else if (p.HasParameter("shelter_map"))
        {
            p.SetTexture("shelter_map", t.GpuTexture, sampler: t.SampledSampler);
        }
        else
        {
            return;
        }
        if (p.HasParameter("shelter_cover"))
        {
            p.SetFloat("shelter_cover", CameraCover);
        }
        p.SetVec4("shelter_axis1", Axis1);
        p.SetVec4("shelter_axis2", Axis2);
        p.SetVec3("shelter_origin", Origin);
        p.SetVec3("shelter_up", Up);
    }
}
