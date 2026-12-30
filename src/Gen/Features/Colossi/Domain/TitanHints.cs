// Traducido de features/colossi/domain/titan_hints.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// Las pistas para encontrar titanes jugando (`colosales.md` §11.8.1):
/// qué marca la brújula y de quién hablan en las aldeas. Dart puro.
/// </summary>
public static partial class TitanHints
{
    /// <summary>Hasta dónde marca la brújula a uno de tierra (u).</summary>
    public const double LandReach = 3000.0;
    /// <summary>Hasta dónde marca la brújula a uno de mar o de cielo (u).</summary>
    public const double FarReach = 9000.0;
    /// <summary>A cuánto del centro de una aldea se oyen los rumores (u).</summary>
    public const double VillageReach = 600.0;

    public static double ReachOf(TitanRealm realm)
    {
        return (realm == TitanRealm.Tierra) ? LandReach : FarReach;
    }

    /// <summary>
    /// Los índices de [titans] que marca la brújula desde [me]: los que
    /// están al alcance de su reino y, de cada reino, el más cercano visto o
    /// rumoreado a cualquier distancia. Sin repetir, en el orden de
    /// [titans].
    /// </summary>
    public static DartList<long> Marked(DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)> titans, Vector3 me)
    {
        var @out = new DartSet<long>();
        var known = new DartMap<TitanRealm, long>();
        for (long i = 0; i < titans.Length; i++)
        {
            (Vector3 At, TitanRealm Realm, bool Rumored, bool Seen) t = titans[i];
            double d = t.At.DistanceTo(me);
            if (d <= ReachOf(t.Realm))
            {
                @out.Add(i);
            }
            if ((!t.Seen) && (!t.Rumored))
            {
                continue;
            }
            long? best = known.Get(t.Realm);
            if ((best is null) || d < titans[best.Value].At.DistanceTo(me))
            {
                known[t.Realm] = i;
            }
        }
        @out.AddAll(known.Values);
        var o1_ = @out.ToList();
        o1_.Sort();
        return o1_;
    }

    /// <summary>
    /// A quién toca el rumor desde [me]: de cada reino, el más cercano que
    /// ni se vio ni era rumor (índices de [titans], en el orden de los
    /// reinos).
    /// </summary>
    public static DartList<long> Rumors(DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)> titans, Vector3 me)
    {
        return D.Build(new DartList<long>(), l2_ =>
        {
            foreach (var realm in TitanRealm.Values)
            {
                if (_nearest(titans, me, realm) is { } t3_) l2_.Add(t3_);
            }
        });
    }

    public static long? _nearest(DartList<(Vector3 At, TitanRealm Realm, bool Rumored, bool Seen)> titans, Vector3 me, TitanRealm realm)
    {
        long? best = default;
        double bestD = DartDouble.Infinity;
        for (long i = 0; i < titans.Length; i++)
        {
            (Vector3 At, TitanRealm Realm, bool Rumored, bool Seen) t = titans[i];
            if ((t.Realm != realm) || t.Seen || t.Rumored)
            {
                continue;
            }
            double d = t.At.DistanceTo(me);
            if (d < bestD)
            {
                bestD = d;
                best = i;
            }
        }
        return best;
    }

    /// <summary>Cómo se mueve uno de [realm], para el aviso del rumor.</summary>
    public static string Verb(TitanRealm realm)
    {
        return ((string)(realm switch
        {
            var c4_ when c4_ == TitanRealm.Tierra => "camina por tierra",
            var c5_ when c5_ == TitanRealm.Mar => "nada en el mar",
            var c6_ when c6_ == TitanRealm.Cielo => "vuela sobre las nubes",
        }));
    }

    /// <summary>«unos 14 km» / «unos 800 m».</summary>
    public static string About(double meters)
    {
        return (meters >= 950L) ? $"unos {D.Round((meters / 1000L))} km" : $"unos {D.Round((meters / 100L)) * 100} m";
    }

    /// <summary>
    /// Hacia dónde queda [at] visto desde [me] (el norte es +Y del
    /// planeta, como el mapa, `mapa_y_marcas.md` §4): «al norte», «al
    /// sureste»…
    /// </summary>
    public static string Toward(Vector3 me, Vector3 at)
    {
        var up = me.Normalized();
        var north = Vector3.Create(0.0, 1.0, 0.0) - (up * up.Y);
        if (north.Length2 < 1e-10)
        {
            north = Vector3.Create(1.0, 0.0, 0.0) - (up * up.X);
        }
        north.Normalize();
        var east = up.Cross(north);
        var t = at - (up * at.Dot(up));
        double a = System.Math.Atan2(t.Dot(east), t.Dot(north));
        var names = DartList<string>.Unmodifiable(new string[]
        {
            "al norte",
            "al noreste",
            "al este",
            "al sureste",
            "al sur",
            "al suroeste",
            "al oeste",
            "al noroeste",
        });
        long k = D.Mod(((D.Mod(D.Round((a / (System.Math.PI / 4L))), 8)) + 8), 8);
        return names[k];
    }

    /// <summary>
    /// El aviso de los rumores: «En la aldea hablan de titanes: una Isla
    /// viva nada en el mar a unos 14 km al norte y ….». La brújula no los
    /// marca (`mapa_y_marcas.md` §2): se buscan mirando, y se marcan.
    /// </summary>
    public static string RumorText(DartList<(double D, string Label, TitanRealm Realm, string Toward)> heard)
    {
        var parts = D.Build(new DartList<string>(), l7_ =>
        {
            foreach ((double D, string Label, TitanRealm Realm, string Toward) h in heard)
            {
                l7_.Add($"una {h.Label} {Verb(h.Realm)} a {About(h.D)} {h.Toward}");
            }
        });
        string list = (parts.Length <= 1) ? parts.Join() : $"{parts.Sublist(0L, parts.Length - 1).Join(", ")} y {((string)(object)parts.Last)}";
        return $"En la aldea hablan de titanes: {list}.";
    }
}
