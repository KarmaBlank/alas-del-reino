// Traducido de test/features/player/hand_mesh_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;

public static partial class HandMeshTestLib
{

    /// <summary>`combate.md` §18.24: la mano de la vista con dedos y su luz horneada.</summary>
    public static void MainOf()
    {
        var skin = Vector3.Create(0.7, 0.4, 0.3);
        var finger = Vector3.Create(0.6, 0.35, 0.25);
        Comprobar.Test("la luz horneada nunca deja una cara negra ni la quema", () =>
        {
            foreach (var n in DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(0.0, 1.0, 0.0),
                Vector3.Create(0.0, -1.0, 0.0),
                Vector3.Create(1.0, 0.0, 0.0),
                Vector3.Create(-1.0, 0.0, 0.0),
                Vector3.Create(0.0, 0.0, 1.0),
                Vector3.Create(0.0, 0.0, -1.0),
            }))
            {
                Comprobar.Expect(HandMesh.Shade(n), Comprobar.InInclusiveRange(HandMesh.Ambient, 1L));
            }
            Comprobar.Expect(HandMesh.Shade(HandMesh.Light), Comprobar.CloseTo(1L, 1e-6));
        });
        Comprobar.Test("el puño cierra el mango: dedos por delante, arriba y abajo", () =>
        {
            var m = HandMesh.Fist(skin, finger);
            var b = m.Bounds;
            // Los dedos pasan por delante del mango (+Z) y lo rodean.
            Comprobar.Expect(b.Max.Z, Comprobar.GreaterThan(0.012));
            Comprobar.Expect(b.Max.Y, Comprobar.GreaterThan(0.009));
            Comprobar.Expect(b.Min.Y, Comprobar.LessThan(-0.009));
            // Palma + 4 dedos × 3 tramos = 13 cajas de 12 triángulos.
            Comprobar.Expect(D.DivInt(m.Indices.Length, 3), 13L * 12L);
        });
        Comprobar.Test("el antebrazo es corto y fino", () =>
        {
            var m = HandMesh.Forearm(skin, finger, Vector3.Create(0.3, 0.4, 0.7));
            var b = m.Bounds;
            Comprobar.Expect(-b.Min.Z, Comprobar.CloseTo(HandMesh.ForearmLength, 1e-6));
            Comprobar.Expect(b.Max.X, Comprobar.LessThan(0.014), reason: "radio de la manga");
        });
    }
}
