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
    public static readonly Vector3 _side = Vector3.Create(0.10, 0.12, 0.17);
    public static readonly Vector3 _above = Vector3.Create(0.045, 0.055, 0.08);
    /// <summary>El color propio del lago a la luz de la cueva.</summary>
    public static readonly Vector3 _own = Vector3.Create(0.035, 0.16, 0.17);
    public PreprocessedMaterial Material;
    public bool _loading = false;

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
        o1_.Parameters.SetVec3("shallow_color", _own);
        o1_.Parameters.SetFloat("daylight", 1.0);
        o1_.Parameters.SetFloat("lake_wind", 0.12);
        o1_.Parameters.SetFloat("mirror_on", 0.0);
        o1_.Parameters.SetFloat("water_shadow", 0.0);
        o1_.Parameters.SetVec4("cloud_shell", Vector4.Create(12550.0, 12670.0, 12500.0, 0.0));
        Material = o1_;
    }

    /// <summary>
    /// Los rizos, los anillos de lo que toca el agua y la cámara. El sol va
    /// bajo el suelo: acá no brilla.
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
        o2_.SetVec3("sun_dir", -camera.Normalized());
        ripples.ApplyTo(m);
    }
}
