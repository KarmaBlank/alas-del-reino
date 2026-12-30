// Traducido de test/features/map/map_places_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Map;
using Building = global::Worldloom.Features.Villages.Domain.Building;

public static partial class MapPlacesTestLib
{

    /// <summary>`mapa_y_marcas.md` §5.3.</summary>
    public static void MainOf()
    {
        Village village(long id, VillageKind kind)
        {
            return new Village(id: id, name: $"Lugar{id}", kind: kind, culture: ((CultureId)(object)CultureId.Values.First), continentId: 0L, x: 1.0, y: 0.0, z: 0.0, ground: 0.0, radius: 10.0, buildings: new DartList<Building>(), people: new DartList<Villager>(), level: 1L);
        }
        var all = DartList<Village>.Of(new Village[]
        {
            village(0L, VillageKind.Ruin),
            village(1L, VillageKind.Town),
            village(2L, VillageKind.Metropolis),
            village(3L, VillageKind.Hamlet),
            village(4L, VillageKind.Camp),
        });
        Comprobar.Test("nada se anota antes de entrar", () =>
        {
            Comprobar.Expect(MapPlaces.Of(villages: all, visited: new DartSet<long>(), shrines: new DartList<Vector3>()), Comprobar.IsEmpty);
        });
        Comprobar.Test("al entrar, solo los importantes, del más al menos", () =>
        {
            var got = MapPlaces.Of(villages: all, visited: DartSet<long>.Of(new long[] { 0L, 1L, 2L, 3L, 4L }), shrines: DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, 500.0, 0.0) }));
            Comprobar.Expect(got.Map((System.Func<MapPlace, MapPlaceKind>)((MapPlace p) => p.Kind)), DartList<MapPlaceKind>.Of(new MapPlaceKind[]
            {
                MapPlaceKind.Ciudad,
                MapPlaceKind.Pueblo,
                MapPlaceKind.Ruina,
                MapPlaceKind.Santuario,
            }));
            Comprobar.Expect(got[2].Name, "Ruinas de Lugar0");
            Comprobar.Expect(((MapPlace)(object)got.Last).Dir.Length, Comprobar.CloseTo(1L, 1e-9));
        });
    }
}
