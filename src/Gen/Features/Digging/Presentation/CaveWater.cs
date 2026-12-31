// Traducido de features/digging/presentation/cave_water.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>
/// El agua de las cuevas (`water.md` §20): la misma de los lagos
/// (`lake.fmat`), con la luz de la cueva en lugar del cielo. Una sola para
/// las pozas de las salas y los lagos de los acuíferos.
/// </summary>
public partial class CaveWater
{
    /// <summary>Lo que refleja de canto y de frente: la roca en penumbra.</summary>
    public static readonly Vector3 _side = Vector3.Create(0.030, 0.034, 0.042);
    public static readonly Vector3 _above = Vector3.Create(0.016, 0.019, 0.025);
    public PreprocessedMaterial Material;
    public bool _loading = false;
    /// <summary>
    /// El espejo de estos lagos (`water.md` §20): el mismo de los de arriba, en el
    /// plano del lago más cercano. De ahí cuelgan todos, en coordenadas del mundo.
    /// </summary>
    public readonly Node Root = new Node(name: "lagos-de-cueva");
    public readonly Node Lakes = new Node(name: "lagos-de-cueva-mundo");
    readonly PlanarReflectorComponent _mirror = new(LandmarkRenderer.MirrorScale, RenderLayersLib.KRenderLayerAll & ~RenderLayers.Ocean & ~RenderLayers.Clouds, slot: 1) { Enabled = false };
    /// <summary>Un punto del lago del espejo.</summary>
    Vector3 _at;
    public bool Mirroring => _mirror.Enabled;

    /// <summary>El lago más cercano a la vista ([at], un punto de él), o null: sin espejo.</summary>
    public void Reflect(Vector3 at, Vector3 camera)
    {
        bool on = at is not null && Material is not null && camera.Length > at.Length + 0.05;
        if (on && (_at is null || _at.DistanceToSquared(at) > 1e-6))
        {
            _at = at.Clone();
            var up = at.Normalized();
            var frame = LandmarkRenderer._frameAt(up, at);
            Root.LocalTransform = frame;
            Lakes.LocalTransform = Matrix4.Inverted(frame);
            Material.Parameters.SetVec3("mirror_center", at);
            Material.Parameters.SetVec3("mirror_up", up);
        }
        if (on == _mirror.Enabled) return;
        _mirror.Enabled = on;
        Material?.Parameters.SetFloat("mirror_on", on ? 1.0 : 0.0);
    }

    public async Task Load()
    {
        if (_loading)
        {
            return;
        }
        _loading = true;
        var o1_ = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/lake.fmat");
        o1_.Parameters.SetVec3("sky_horizon", _side);
        o1_.Parameters.SetVec3("sky_zenith", _above);
        // Menos luz que de noche (0): el agua tiene el mismo color, pero en la
        // penumbra su propio tono no tapa lo que refleja.
        o1_.Parameters.SetFloat("daylight", -0.06);
        o1_.Parameters.SetFloat("lake_wind", 0.0);
        o1_.Parameters.SetFloat("mirror_on", 0.0);
        o1_.Parameters.SetFloat("water_shadow", 0.0);
        Root.AddComponent(_mirror);
        Root.Add(Lakes);
        o1_.Parameters.SetVec4("cloud_shell", Vector4.Create(12550.0, 12670.0, 12500.0, 0.0));
        Material = o1_;
    }

    /// <summary>
    /// Los rizos, los anillos de lo que toca el agua y la cámara. Es el lago de
    /// arriba con la luz del día en cero: ni sol ni luna (el sol «arriba» la
    /// deja bajo el suelo).
    /// </summary>
    public void Step(double clock, Vector3 camera, RippleUniforms ripples)
    {
        var m = Material;
        if (m is null)
        {
            return;
        }
        var o2_ = m.Parameters;
        o2_.SetFloat("time", D.Mod(clock, 1000L));
        o2_.SetVec3("camera_pos", camera);
        o2_.SetVec3("sun_dir", camera.Normalized());
        ripples.ApplyTo(m);
    }
}
