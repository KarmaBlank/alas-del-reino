// Traducido de test/features/creatures/companion_reach_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CompanionReachTestLib
{

    /// <summary>
    /// `criaturas.md` §7.3.9: la que no puede seguirte por donde vas vuelve
    /// a descansar sola al pasar su radio; las de medio mixto te siguen.
    /// </summary>
    public static void MainOf()
    {
        var all = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Implemented).ToList();
        SpeciesDef first(CompanionMedium m)
        {
            return all.FirstWhere((SpeciesDef s) => CompanionReach.MediumOf(s) == m);
        }
        Comprobar.Test("cada medio tiene especies", () =>
        {
            foreach (var m in CompanionMedium.Values)
            {
                Comprobar.Expect(first(m), Comprobar.IsNotNull, reason: m.EnumName);
            }
            // Las de agua montables son de agua; las anfibias te siguen.
            foreach (var s in all)
            {
                if (s.Mount == MountKind.Water)
                {
                    Comprobar.Expect(CompanionReach.MediumOf(s), CompanionMedium.Water);
                }
                if (s.Mount == MountKind.Amphibious)
                {
                    Comprobar.Expect(CompanionReach.MediumOf(s), CompanionMedium.Any);
                }
            }
        });
        Comprobar.Test("la acuática se guarda si te vas por tierra, no antes", () =>
        {
            var s = first(CompanionMedium.Water);
            const double far = 41.0;
            Comprobar.Expect(CompanionReach.Rests(s, overWater: false, dist: far), Comprobar.IsTrue);
            Comprobar.Expect(CompanionReach.Rests(s, overWater: false, dist: 10.0), Comprobar.IsFalse);
            Comprobar.Expect(CompanionReach.Rests(s, overWater: true, dist: far), Comprobar.IsFalse);
        });
        Comprobar.Test("la terrestre se guarda si cruzas agua lejos de ella", () =>
        {
            var s = first(CompanionMedium.Land);
            const double far = 41.0;
            Comprobar.Expect(CompanionReach.Rests(s, overWater: true, dist: far), Comprobar.IsTrue);
            Comprobar.Expect(CompanionReach.Rests(s, overWater: true, dist: 10.0), Comprobar.IsFalse);
            Comprobar.Expect(CompanionReach.Rests(s, overWater: false, dist: far), Comprobar.IsFalse);
        });
        Comprobar.Test("las de medio mixto nunca se guardan solas", () =>
        {
            var s = first(CompanionMedium.Any);
            foreach (bool water in DartList<bool>.Of(new bool[] { false, true }))
            {
                Comprobar.Expect(CompanionReach.Rests(s, overWater: water, dist: 500.0), Comprobar.IsFalse);
            }
        });
    }
}
