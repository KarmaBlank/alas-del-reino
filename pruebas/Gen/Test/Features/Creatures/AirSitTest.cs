// Traducido de test/features/creatures/air_sit_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AirSitTestLib
{

    /// <summary>
    /// `criaturas.md` §4.3.4: por el aire el jinete se endereza según
    /// `airAmount`, que no se prende y apaga con cada aletazo (volando,
    /// «planea» va entre uno y otro: con `glideAmount` el jinete cabeceaba
    /// ~27° dos veces por segundo, medido en el juego) y que también sube en
    /// las planeadoras sin alas de plumas (membrana, vela).
    /// </summary>
    public static void MainOf()
    {
        var all = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            l1_.AddAll(CreatureFamilyLib.ClassicSpecies);
            l1_.AddAll(PlanetCodex.Generate(1234L).Species);
        });
        var fliers = all.Where((SpeciesDef s) => s.FliesMounted).Take(4L);
        var gliders = all.Where((SpeciesDef s) => (s.LegCount == 4) && (s.AirStyle == AirStyle.Glide) && (s.GlidePart != GlidePart.ShortWings)).Take(3L);
        foreach (var s in fliers)
        {
            Comprobar.Test($"{s.Name}: aleteando, el jinete no cabecea con cada aletazo", () =>
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 3L), position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                b.Airborne = true;
                double lo = 1.0;
                double hi = 0.0;
                for (long i = 0; i < 240; i++)
                {
                    // Un aletazo cada 0,5 s: empuja y luego planea.
                    double t = D.Mod((((double)i / 60) * 2L), 1L);
                    b.FlapDrive = (t < 0.3) ? 1L - (t / 0.3) : 0.0;
                    b.Gliding = t >= 0.3;
                    b.Step((double)1L / 60L);
                    if (i >= 120)
                    {
                        if (b.AirAmount < lo)
                        {
                            lo = b.AirAmount;
                        }
                        if (b.AirAmount > hi)
                        {
                            hi = b.AirAmount;
                        }
                    }
                }
                Comprobar.Expect(lo, Comprobar.GreaterThan(0.9));
                Comprobar.Expect(hi - lo, Comprobar.LessThan(0.05));
            });
        }
        foreach (var s in gliders)
        {
            Comprobar.Test($"{s.Name} ({s.GlidePart.EnumName}): planeando, el jinete se endereza", () =>
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 3L), position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                b.Airborne = true;
                b.Gliding = true;
                for (long i = 0; i < 90; i++)
                {
                    b.Step((double)1L / 60L);
                }
                Comprobar.Expect(b.AirAmount, Comprobar.GreaterThan(0.9));
                b.Airborne = false;
                for (long i = 0; i < 90; i++)
                {
                    b.Step((double)1L / 60L);
                }
                Comprobar.Expect(b.AirAmount, Comprobar.LessThan(0.1));
            });
        }
        Comprobar.Test("hay de las dos", () =>
        {
            Comprobar.Expect(fliers, Comprobar.IsNotEmpty);
            Comprobar.Expect(gliders, Comprobar.IsNotEmpty);
        });
    }
}
