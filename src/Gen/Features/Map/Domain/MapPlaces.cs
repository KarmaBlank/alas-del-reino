// Traducido de features/map/domain/map_places.dart.
#nullable disable
namespace Worldloom.Features.Map.Domain;


/// <summary>
/// Los lugares importantes que el mapa grande anota solo
/// (`mapa_y_marcas.md` §5.3), de más a menos importante.
/// </summary>
public sealed partial class MapPlaceKind : DartEnum
{
    public static readonly MapPlaceKind Ciudad = new("ciudad", 0);
    public static readonly MapPlaceKind Pueblo = new("pueblo", 1);
    public static readonly MapPlaceKind Ruina = new("ruina", 2);
    public static readonly MapPlaceKind Santuario = new("santuario", 3);

    public static readonly DartList<MapPlaceKind> Values = DartList<MapPlaceKind>.Unmodifiable(new MapPlaceKind[] { Ciudad, Pueblo, Ruina, Santuario });

    private MapPlaceKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Un lugar donde ya entraste: dónde (dirección unitaria), qué es y cómo
/// se llama (vacío: sin nombre).
/// </summary>
public partial class MapPlace
{
    public readonly MapPlaceKind Kind;
    public readonly Vector3 Dir;
    public readonly string Name;

    public MapPlace(MapPlaceKind kind, Vector3 dir, string name = "")
    {
        this.Kind = kind;
        this.Dir = dir;
        this.Name = name;
    }
}

public static partial class MapPlaces
{

    /// <summary>
    /// Qué es [v] en el mapa, o null si no se anota: los caseríos y los
    /// campamentos, si te interesan, los marcas tú.
    /// </summary>
    public static MapPlaceKind KindOf(VillageKind v)
    {
        return ((MapPlaceKind)(v switch
        {
            var c1_ when (c1_ == VillageKind.City || c1_ == VillageKind.Metropolis) => MapPlaceKind.Ciudad,
            var c2_ when (c2_ == VillageKind.Village || c2_ == VillageKind.Town) => MapPlaceKind.Pueblo,
            var c3_ when c3_ == VillageKind.Ruin => MapPlaceKind.Ruina,
            var c4_ when (c4_ == VillageKind.Hamlet || c4_ == VillageKind.Camp) => null,
        }));
    }

    /// <summary>
    /// Solo donde ya entraste: los asentamientos de [visited] y los
    /// santuarios despiertos ([shrines], sus pies).
    /// </summary>
    public static DartList<MapPlace> Of(IEnumerable<Village> villages, DartSet<long> visited, IEnumerable<Vector3> shrines)
    {
        var o5_ = D.Build(new DartList<MapPlace>(), l6_ =>
        {
            foreach (var v in villages)
            {
                if (visited.Contains(v.Id))
                {
                    if (KindOf(v.Kind) is var s7_ && s7_ is { } t8_ && t8_ is var kind)
                    {
                        l6_.Add(new MapPlace(kind, v.Direction, (kind == MapPlaceKind.Ruina) ? $"Ruinas de {v.Name}" : v.Name));
                    }
                }
            }
            foreach (var s in shrines)
            {
                l6_.Add(new MapPlace(MapPlaceKind.Santuario, s.Normalized()));
            }
        });
        o5_.Sort((MapPlace a, MapPlace b) => D.Compare(a.Kind.Index, b.Kind.Index));
        return o5_;
    }
}
