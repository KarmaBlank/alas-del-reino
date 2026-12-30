// Traducido de features/planet/presentation/terrain_look.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;

public static partial class TerrainLookLib
{
    public static readonly DartExpando<Vector3> _eyes = new DartExpando<Vector3>();

    /// <summary>
    /// Los parámetros de luz y estilo de `terrain.fmat`, que comparten el
    /// terreno, las rocas y los árboles (así todo se ve del mismo mundo).
    /// </summary>
    public static void SetTerrainLook(PreprocessedMaterial material, Vector3 camera, Vector3 sunDirection = null, Vector3 fillColor = null, Vector3 rimColor = null, Vector3 bounceColor = null, double? time = default)
    {
        TerrainLookLib.EyeOf(material).SetFrom(camera);
        var p = material.Parameters;
        p.SetVec3("camera", camera);
        p.SetVec3("pattern_origin", TerrainLookLib.PatternOriginOf(camera));
        if (time is not null)
        {
            p.SetFloat("time", time.Value);
        }
        if (sunDirection is not null)
        {
            p.SetVec3("sun_dir", sunDirection);
        }
        if (fillColor is not null)
        {
            p.SetVec3("fill_color", fillColor);
        }
        if (rimColor is not null)
        {
            p.SetVec3("rim_color", rimColor);
        }
        if (bounceColor is not null)
        {
            p.SetVec3("bounce_color", bounceColor);
        }
    }

    /// <summary>
    /// La cámara con la que [material] mide su fundido por distancia (el mismo
    /// vector siempre, al día; NaN hasta la primera vez): con ella el motor se
    /// salta lo que el shader pintaría en cero (`rendimiento.md` §10.8).
    /// </summary>
    public static Vector3 EyeOf(PreprocessedMaterial material)
    {
        return (TerrainLookLib._eyes[material] ??= Vector3.All(DartDouble.Nan));
    }

    /// <summary>
    /// Origen del moteado del pasto (`pattern_origin`): la cámara redondeada
    /// a 64 u. Lo que se mande al shader en coordenadas del moteado (las
    /// huellas en la nieve, `clima.md` §10.8) se resta de aquí.
    /// </summary>
    public static Vector3 PatternOriginOf(Vector3 camera)
    {
        return Vector3.Create(System.Math.Floor((double)(camera.X / 64L)) * 64L, System.Math.Floor((double)(camera.Y / 64L)) * 64L, System.Math.Floor((double)(camera.Z / 64L)) * 64L);
    }
}
