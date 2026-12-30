// Traducido de features/sky/presentation/cloud_shadow_params.dart.
#nullable disable
namespace Worldloom.Features.Sky.Presentation;


/// <summary>
/// La sombra del titán del cielo en el suelo (`colosales.md` §12.3): la
/// suman a la de las nubes los mismos materiales (`TitanGroundShadow` en
/// sus `.fmat`). Cada material que recibe la capa de nubes queda anotado
/// y [set] le pasa la sombra (solo si cambió).
/// </summary>
public static partial class TitanGroundShadow
{
    public static readonly DartList<DartWeakReference<PreprocessedMaterial>> _targets = new DartList<DartWeakReference<PreprocessedMaterial>>();
    public static readonly DartExpando<bool> _known = new DartExpando<bool>("sombra-titan");
    public static readonly Vector4 _ground = Vector4.Create(0.0, 1.0, 0.0, 0.0);
    public static readonly Vector4 _axis = Vector4.Create(0.0, 0.0, 1.0, 0.0);
    /// <summary>
    /// `--sombra-titan-roja` (`colosales.md` §12.7): pinta la mancha de rojo
    /// puro en el suelo, para ver si llega al material sin depender de la
    /// luz.
    /// </summary>
    public static bool DebugRed = false;
    /// <summary>
    /// `--sombra-titan-suave`: el perfil de antes (sin núcleo ni borde, sin
    /// bajar el relleno), para fotos lado a lado. Va en la fuerza + 2.
    /// </summary>
    public static bool OldProfile = false;
    /// <summary>
    /// La sombra en el agua (`water.md` §18): 0 sin, 1 el color, 2 además
    /// sin el brillo del sol. `--sombra-agua N` para fotos lado a lado.
    /// </summary>
    public static long WaterStage = 2;

    public static void Register(PreprocessedMaterial m)
    {
        if (_known.Get(m) == true)
        {
            return;
        }
        _known[m] = true;
        _targets.Add(new DartWeakReference<PreprocessedMaterial>(m));
        _apply(m);
    }

    /// <summary>
    /// [center]: dirección del centro (unitaria); [radius] en u (0: sin
    /// sombra); [forward]: rumbo (tangente, unitario); [strength]: cuánto
    /// oscurece en el centro (1 = como bajo una nube).
    /// </summary>
    public static void Set(Vector3 center, double radius, Vector3 forward, double strength)
    {
        var g = Vector4.Create(center.X, center.Y, center.Z, radius);
        // Prueba: fuerza en negativo = la mancha en rojo puro (los `.fmat`
        // usan el valor absoluto para oscurecer).
        var a = Vector4.Create(forward.X, forward.Y, forward.Z, (DebugRed ? -1L : 1L) * (OldProfile ? strength + 2L : (DebugRed ? System.Math.Max(strength, 0.001) : strength)));
        if ((g - _ground).Length2 < 1e-12 && (a - _axis).Length2 < 1e-12)
        {
            return;
        }
        _ground.SetFrom(g);
        _axis.SetFrom(a);
        _targets.RemoveWhere((DartWeakReference<PreprocessedMaterial> w) => ((PreprocessedMaterial)(object)w.Target) is null);
        foreach (var w in _targets)
        {
            var m = ((PreprocessedMaterial)(object)w.Target);
            if (m is not null)
            {
                _apply(m);
            }
        }
    }

    /// <summary>Sin sombra.</summary>
    public static void Clear()
    {
        Set(Vector3.Create(0.0, 1.0, 0.0), 0.0, Vector3.Create(0.0, 0.0, 1.0), 0.0);
    }

    public static void _apply(PreprocessedMaterial m)
    {
        var p = m.Parameters;
        if (!p.HasParameter("titan_ground"))
        {
            return;
        }
        if (p.HasParameter("water_shadow"))
        {
            p.SetFloat("water_shadow", (double)WaterStage);
        }
        p.SetVec4("titan_ground", _ground);
        p.SetVec4("titan_ground_axis", _axis);
    }
}
public static partial class CloudShadowParamsLib
{

    /// <summary>
    /// Pasa a un material con `CloudShadow` (terreno, hierba) la capa de nubes
    /// para que sus sombras caigan en el mismo lugar que las nubes que se ven.
    /// </summary>
    public static void SetCloudShadowParams(PreprocessedMaterial material, CloudField @field)
    {
        TitanGroundShadow.Register(material);
        var o1_ = material.Parameters;
        o1_.SetVec4("cloud_shell", Vector4.Create(@field.InnerRadius, @field.OuterRadius, @field.SeaRadius, @field.Coverage));
        o1_.SetFloat("cloud_scale", @field.CoverageScale);
        o1_.SetVec3("cloud_wind", CloudField.Wind);
        o1_.SetVec3("cloud_seed", @field.SeedOffset);
    }
}
