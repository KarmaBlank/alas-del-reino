// Traducido de features/weather/presentation/rain_renderer.dart.
#nullable disable
namespace Worldloom.Features.Weather.Presentation;


/// <summary>
/// Lluvia y nieve alrededor de la cámara (`clima.md` §10.3): una sola malla
/// fija de [drops] rectángulos que mueve `rain.fmat`. Una llamada de
/// dibujo; sin lluvia el nodo no se dibuja.
/// </summary>
public partial class RainRenderer
{
    /// <summary>Gotas en la caja (con lluvia plena se ven todas).</summary>
    public const long Drops = 6000;
    /// <summary>
    /// `WL_GOTAS_FUERTES=1`: gotas opacas, solo para revisar en fotos
    /// dónde caen (`clima.md` §10.11).
    /// </summary>
    public static readonly bool _strong = DartPlatform.Environment["WL_GOTAS_FUERTES"] == "1";
    public readonly PreprocessedMaterial _material;
    public readonly RainBox _box = new RainBox();
    /// <summary>
    /// El nodo (la malla va de 0 a B; se pone en la esquina de la caja para
    /// que el recorte por vista la encuentre).
    /// </summary>
    public readonly Node Root;
    public readonly Vector3 _lastCamera = new Vector3(default(Vector3.CtorZero));
    public bool _hasLast = false;
    public readonly Vector3 _camVel = new Vector3(default(Vector3.CtorZero));

    public struct CtorPrivate { }
    public RainRenderer(CtorPrivate _, PreprocessedMaterial _material, Node root)
    {
        this._material = _material;
        this.Root = root;
    }

    public static async Task<RainRenderer> Create()
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/rain.fmat");
        double box = new RainBox().Size;
        float[] positions = new float[Drops * 4 * 3];
        float[] normals = new float[Drops * 4 * 3];
        float[] colors = new float[Drops * 4 * 4];
        uint[] indices = new uint[Drops * 6];
        // Siempre las mismas gotas (no importa la semilla del mundo: es solo
        // el dibujo de la lluvia).
        var rnd = new DartRandom(1234L);
        for (long i = 0; i < Drops; i++)
        {
            double x = rnd.NextDouble() * box;
            double y = rnd.NextDouble() * box;
            double z = rnd.NextDouble() * box;
            double seed = rnd.NextDouble();
            double seed2 = rnd.NextDouble();
            for (long k = 0; k < 4; k++)
            {
                long v = i * 4 + k;
                positions[v * 3] = (float)(x);
                positions[v * 3 + 1] = (float)(y);
                positions[v * 3 + 2] = (float)(z);
                normals[v * 3 + 1] = (float)(1.0);
                colors[v * 4] = (float)((k < 2) ? 0.0 : 1.0);
                colors[v * 4 + 1] = (float)(D.IsEven(k) ? -1.0 : 1.0);
                colors[v * 4 + 2] = (float)(seed);
                colors[v * 4 + 3] = (float)(seed2);
            }
            long b = i * 4;
            indices.SetAll(i * 6, DartList<long>.Of(new long[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 }));
        }
        var data = MeshData.Build(positions: positions, normals: normals, colors: colors, indices: D.Wide(indices));
        var node = new Node(name: "rain", mesh: new Mesh(MeshGeometry.FromMeshData(data), material));
        node.ShadowCastingMode = ShadowCastingMode.Off;
        // Fuera del espejo del agua (como las nubes).
        node.Layers = RenderLayers.Clouds;
        node.Visible = false;
        return new RainRenderer(default(RainRenderer.CtorPrivate), material, node);
    }

    /// <summary>
    /// Avanza la lluvia: [rain] y [snow] 0..1, [wind] 0..1 (el viento del
    /// clima), [color] la luz que reciben las gotas (cielo), [hidden] la
    /// apaga (bajo el agua).
    /// </summary>
    public void Update(double dt, double time, Vector3 camera, double rain, double snow, double wind, Vector3 color, ShelterUniforms shelter = null, bool hidden = false)
    {
        double amount = System.Math.Max(rain, snow);
        bool on = amount > 0.01 && (!hidden);
        Root.Visible = on;
        // La velocidad de la cámara (para estirar las gotas al volar).
        if (_hasLast && dt > 0L)
        {
            var v = (camera - _lastCamera);
            v.Scale(1L / dt);
            // Un salto (teletransporte, cambio de cámara) no cuenta.
            if (v.Length > 80L)
            {
                v.SetZero();
            }
            _camVel.SetFrom(_camVel + ((v - _camVel) * System.Math.Min(1.0, dt * 8L)));
        }
        _lastCamera.SetFrom(camera);
        _hasLast = true;
        if (!on)
        {
            return;
        }
        // Bajo techo no caen (`clima.md` §10.11).
        if (shelter is { } t1_) t1_.ApplyTo(_material);
        var up = camera.Normalized();
        double snowy = (amount > 0L) ? snow / amount : 0.0;
        double fall = RainBox.RainFall + (RainBox.SnowFall - RainBox.RainFall) * snowy;
        // El viento del clima, a favor del de las nubes y sin componente
        // vertical; los copos se lo llevan más.
        var w = CloudField.Wind - (up * CloudField.Wind.Dot(up));
        if (w.Length2 > 0L)
        {
            w.Normalize();
        }
        w.Scale((0.3 + 1.6 * wind) * (1L + snowy));
        _box.Update(dt, up, w, fall);
        var rel = _box.Velocity - _camVel;
        double box = _box.Size;
        Root.LocalTransform = Matrix4.Translation(camera - Vector3.All(box / 2L));
        // Lluvia fina: pocas gotas y tenues; tormenta: todas.
        double shown = System.Math.Min(1.0, 0.15 + 0.85 * amount);
        var o2_ = _material.Parameters;
        o2_.SetVec3("center", camera);
        o2_.SetVec3("shift", _box.Shift(camera));
        o2_.SetVec3("velocity", rel);
        o2_.SetVec4("params", Vector4.Create(box, shown, snowy, RainBox.Streak(rel.Length)));
        o2_.SetVec4("tint", Vector4.Create(color.X, color.Y, color.Z, System.Math.Min(1.0, (0.22 + 0.2 * amount) * (_strong ? 3L : 1L))));
        o2_.SetFloat("time", time);
    }
}
