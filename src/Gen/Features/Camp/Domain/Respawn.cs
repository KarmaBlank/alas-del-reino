// Traducido de features/camp/domain/respawn.dart.
#nullable disable
namespace Worldloom.Features.Camp.Domain;


/// <summary>Un lugar donde reaparecer: una fogata o un lecho (`recursos.md` §9.4).</summary>
public partial class RespawnSpot
{
    public readonly long PlaceId;
    public readonly string Type;
    public readonly Vector3 Position;
    public readonly Vector3 Up;

    public RespawnSpot(long placeId, string type, Vector3 position, Vector3 up)
    {
        this.PlaceId = placeId;
        this.Type = type;
        this.Position = position;
        this.Up = up;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "i", PlaceId },
            { "o", Type },
            { "p", DartList<double>.Of(new double[] { Position.X, Position.Y, Position.Z }) },
            { "u", DartList<double>.Of(new double[] { Up.X, Up.Y, Up.Z }) },
        };
    }

    public static RespawnSpot FromJson(object m)
    {
        if (!(D.IsMap(m)))
        {
            return null;
        }
        Vector3 v(object l)
        {
            return ((D.IsList(l)) && (D.AsList<object>(l).Length == 3)) ? (Vector3)(Vector3.Create((D.Num(D.AsList<object>(l)[0])), (D.Num(D.AsList<object>(l)[1])), (D.Num(D.AsList<object>(l)[2])))) : (Vector3)(null);
        }
        var p = v(D.AsMap<object, object>(m)["p"]);
        var u = v(D.AsMap<object, object>(m)["u"]);
        var id = D.AsMap<object, object>(m)["i"];
        var type = D.AsMap<object, object>(m)["o"];
        if ((p is null) || (u is null) || (!(D.IsNum(id))) || (!(type is string)))
        {
            return null;
        }
        return new RespawnSpot(D.ToInt(D.Num(id)), ((string)type), p, u);
    }
}

/// <summary>
/// Los últimos lugares donde descansaste o dormiste, en un mundo. Manda
/// **el último que siga en pie**; si no queda ninguno, el prado inicial
/// (null).
/// </summary>
public partial class RespawnBook
{
    public const long Keep = 5;
    /// <summary>Del más viejo al más nuevo.</summary>
    public readonly DartList<RespawnSpot> Spots;

    public RespawnBook(DartList<RespawnSpot> spots = null)
    {
        this.Spots = spots ?? new DartList<RespawnSpot>();
    }

    /// <summary>Descansaste junto a [s], dormiste en él o lo fijaste.</summary>
    public void Set(RespawnSpot s)
    {
        Spots.RemoveWhere((RespawnSpot o) => o.PlaceId == s.PlaceId);
        Spots.Add(s);
        while (Spots.Length > Keep)
        {
            Spots.RemoveAt(0L);
        }
    }

    /// <summary>El punto de reaparición: el último cuyo lugar todavía existe.</summary>
    public RespawnSpot Current(System.Func<long, bool> exists)
    {
        for (long i = Spots.Length - 1; i >= 0; i--)
        {
            if (exists(Spots[i].PlaceId))
            {
                return Spots[i];
            }
        }
        return null;
    }

    public bool IsCurrent(long placeId, System.Func<long, bool> exists)
    {
        return (Current(exists) is { } t1_ ? ((long?)t1_.PlaceId) : default(long?)) == placeId;
    }

    public DartList<object> ToJson()
    {
        return D.Build(new DartList<object>(), l2_ =>
        {
            foreach (var s in Spots)
            {
                l2_.Add(s.ToJson());
            }
        });
    }

    public static RespawnBook FromJson(object data)
    {
        return new RespawnBook(D.Build(new DartList<RespawnSpot>(), l3_ =>
        {
            if (D.IsList(data))
            {
                foreach (var e in D.AsList<object>(data))
                {
                    if (RespawnSpot.FromJson(e) is { } t4_) l3_.Add(t4_);
                }
            }
        }));
    }
}
