// Traducido de test/features/combat/style_balance_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class StyleBalanceTestLib
{

    public static void MainOf()
    {
        Comprobar.Test("ningún estilo pasa de ±15 % del daño por segundo medio (§17.8)", () =>
        {
            var dps = D.Build(new DartMap<FightStyle, double>(), l1_ =>
            {
                foreach (var s in FightStyle.Values)
                {
                    l1_[s] = StyleBalance.Dps(s);
                }
            });
            double mean = dps.Values.Reduce((double a, double b) => a + b) / dps.Length;
            D.Print(D.Also(D.Build(new DartMap<string, string>(), l3_ =>
            {
                foreach (var e in dps.Entries)
                {
                    l3_[((FightStyle)(object)e.Key).EnumName] = D.ToStringAsFixed(D.R(e.Value), 2L);
                }
            }), o2_ => { o2_["media"] = D.ToStringAsFixed(mean, 2L); }));
            foreach (var e in dps.Entries)
            {
                Comprobar.Expect(System.Math.Abs((D.R(e.Value) - mean)) / mean, Comprobar.LessThanOrEqualTo(0.15), reason: $"{((FightStyle)(object)e.Key).EnumName}: {D.ToStringAsFixed(D.R(e.Value), 2L)} vs media {D.ToStringAsFixed(mean, 2L)}");
            }
        });
    }
}
