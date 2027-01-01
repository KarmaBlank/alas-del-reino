// Traducido de features/combat/domain/combat_net.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Mensajes de la sala para criaturas y peleas (`combate.md` §10). Viajan
/// por `sendGame` como mapas; aquí se arman y se leen (Dart puro).
/// </summary>
public static partial class CombatNet
{

    /// <summary>Zona abierta con su pelea y qué criatura es cada salvaje.</summary>
    public static DartMap<string, object> Zone(FightZone z, ActionFight f, DartMap<string, string> wildKeys)
    {
        return new DartMap<string, object>
        {
            { "k", "f6zona" },
            { "z", z.ToJson() },
            { "b", f.ToJson() },
            { "wk", wildKeys },
        };
    }

    /// <summary>Estado de la pelea con los eventos nuevos (a 10 Hz).</summary>
    public static DartMap<string, object> Battle(ActionFight f, DartList<FightEvent> events)
    {
        return new DartMap<string, object>
        {
            { "k", "f6bat" },
            { "b", f.ToJson() },
            { "ev", D.Build(new DartList<DartMap<string, object>>(), l1_ =>
            {
                foreach (var e in events)
                {
                    l1_.Add(e.ToJson());
                }
            }) },
        };
    }

    public static DartMap<string, object> End(long zoneId, FightResult r)
    {
        return new DartMap<string, object> { { "k", "f6fin" }, { "z", zoneId }, { "r", r.Index } };
    }

    /// <summary>Un golpe tuyo (arma o flecha) a una salvaje: tu PC lo resolvió.</summary>
    public static DartMap<string, object> Damage(long zoneId, string wild, PlayerHit h)
    {
        return new DartMap<string, object> { { "k", "f6dano" }, { "z", zoneId }, { "w", wild }, { "h", h.ToJson() } };
    }

    /// <summary>Cómo te fue contra el golpe de [wild] (parry, bloqueo, golpe).</summary>
    public static DartMap<string, object> Guard(long zoneId, string wild, GuardResult r, double poise = WildPosture.ParryPoise)
    {
        return new DartMap<string, object> { { "k", "f6golpe" }, { "z", zoneId }, { "w", wild }, { "r", r.Index }, { "q", poise } };
    }

    /// <summary>Tu Barrera subió, giró o bajó ([aim] null).</summary>
    public static DartMap<string, object> Ward(long zoneId, Vector3 aim)
    {
        return new DartMap<string, object> { { "k", "f6barr" }, { "z", zoneId }, { "a", aim is null ? null : DartList<double>.Of(new double[] { aim.X, aim.Y, aim.Z }) } };
    }

    /// <summary>El golpe de [wild] alcanzó a tu montura (no esquivó).</summary>
    public static DartMap<string, object> MountHit(long zoneId, string wild, double weight)
    {
        return new DartMap<string, object> { { "k", "f6mont" }, { "z", zoneId }, { "w", wild }, { "p", weight } };
    }

    /// <summary>Q: sueltas la habilidad de tu criatura contra [wild].</summary>
    public static DartMap<string, object> Ability(long zoneId, string wild)
    {
        return D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["k"] = "f6hab";
            l2_["z"] = zoneId;
            if (wild is { } t3_) l2_["w"] = t3_;
        });
    }

    /// <summary>
    /// Un hechizo de apoyo (`combate.md` §17.6): curar y el aura los
    /// aplica cada PC a su jugador si está cerca de [at]; sanar y vigor
    /// los aplica el anfitrión a la criatura de quien lo lanzó.
    /// </summary>
    public static DartMap<string, object> Spell(string id, DartList<double> at, double charge, long? zoneId = default)
    {
        return D.Build(new DartMap<string, object>(), l4_ =>
        {
            l4_["k"] = "f6hech";
            l4_["s"] = id;
            l4_["p"] = at;
            l4_["c"] = charge;
            if (zoneId is { } t5_) l4_["z"] = t5_;
        });
    }

    /// <summary>Montado: la montura hace [move] contra [targets].</summary>
    public static DartMap<string, object> MountMove(long zoneId, global::Worldloom.Features.Combat.Domain.MountMove move, DartList<string> targets)
    {
        return new DartMap<string, object> { { "k", "f6mov" }, { "z", zoneId }, { "m", move.Index }, { "t", targets } };
    }

    /// <summary>V en la pelea: tu criatura nueva (null: ninguna).</summary>
    public static DartMap<string, object> Swap(long zoneId, DartMap<string, object> creature, bool mounted = false)
    {
        return new DartMap<string, object> { { "k", "f6cria" }, { "z", zoneId }, { "c", creature }, { "m", mounted } };
    }

    /// <summary>Entras (con tu criatura, si la traes) o sales.</summary>
    public static DartMap<string, object> Enter(long zoneId, DartMap<string, object> creature, bool mounted = false)
    {
        return new DartMap<string, object> { { "k", "f6entra" }, { "z", zoneId }, { "c", creature }, { "m", mounted } };
    }

    public static DartMap<string, object> Leave(long zoneId)
    {
        return new DartMap<string, object> { { "k", "f6sale" }, { "z", zoneId } };
    }

    /// <summary>
    /// Abres una pelea: tu golpe conectó ([hit] o [move]) o el tajo de la
    /// salvaje te conectó ([ambush]).
    /// </summary>
    public static DartMap<string, object> Challenge(string wildKey, DartMap<string, object> creature, bool ambush, bool mounted = false, bool air = false, PlayerHit hit = null, global::Worldloom.Features.Combat.Domain.MountMove move = null, DartList<string> targets = null)
    {
        targets ??= new DartList<string>();
        return D.Build(new DartMap<string, object>(), l6_ =>
        {
            l6_["k"] = "f6reto";
            l6_["w"] = wildKey;
            l6_["c"] = creature;
            l6_["m"] = mounted;
            l6_["em"] = ambush;
            l6_["ai"] = air;
            if (hit is not null)
            {
                l6_["h"] = hit.ToJson();
            }
            if (move is not null)
            {
                l6_["mv"] = move.Index;
            }
            if (targets.IsNotEmpty)
            {
                l6_["mt"] = targets;
            }
        });
    }

    /// <summary>
    /// Salvajes del anfitrión: estados de 16 bytes en base64, con su clave,
    /// especie y semilla (así el invitado arma el mismo cuerpo). Las
    /// posiciones van relativas a [origin] (el jugador del anfitrión).
    /// </summary>
    public static DartMap<string, object> Wilds(DartList<double> origin, DartList<(string Key, long Seed, long Species, WildCreatureState State)> list)
    {
        return new DartMap<string, object>
        {
            { "k", "f7salv" },
            { "o", origin },
            { "s", D.Build(new DartList<DartList<object>>(), l7_ =>
            {
                foreach ((string Key, long Seed, long Species, WildCreatureState State) w in list)
                {
                    l7_.Add(DartList<object>.Of(new object[] { w.Key, w.Species, w.Seed, D.Base64Encode(w.State.Encode()) }));
                }
            }) },
        };
    }

    public static (DartList<double>, DartList<(string Key, long Seed, long Species, WildCreatureState State)>) ReadWilds(DartMap<string, object> d)
    {
        return (D.Build(new DartList<double>(), l8_ =>
        {
            foreach (var v in ((D.AsList<object>(d["o"])) ?? DartList<long>.Unmodifiable(new long[] { 0L, 0L, 0L }).Cast<object>()))
            {
                l8_.Add((D.Num(v)));
            }
        }), D.Build(new DartList<(string Key, long Seed, long Species, WildCreatureState State)>(), l9_ =>
        {
            foreach (var e in ((D.AsList<object>(d["s"])) ?? new DartList<object>()))
            {
                l9_.Add((Key: (string)(D.AsList<object>(e))[0], Seed: D.Whole(D.AsList<object>(e)[2]), Species: D.Whole(D.AsList<object>(e)[1]), State: WildCreatureState.Decode(DartTyped.Uint8ListFromList(D.Base64Decode((string)D.AsList<object>(e)[3])))));
            }
        }));
    }

    /// <summary>Lo que un invitado hace con una salvaje (`doma_ganada.md` §6).</summary>
    public static DartMap<string, object> Tame(string key, TameMode mode, DartList<double> at)
    {
        return new DartMap<string, object> { { "k", "f7doma" }, { "w", key }, { "m", mode.Index }, { "p", at } };
    }

    /// <summary>null si el aviso no se entiende (otra versión).</summary>
    public static (DartList<double> At, string Key, TameMode Mode)? ReadTame(DartMap<string, object> d)
    {
        var key = d["w"];
        var mode = d["m"];
        var at = d["p"];
        if ((!(key is string)) || (!(D.IsNum(mode))) || (!(D.IsList(at))) || (D.AsList<object>(at).Length != 3))
        {
            return null;
        }
        long i = D.Whole(mode);
        if (i < 0 || i >= TameMode.Values.Length || D.AsList<object>(at).Any((object v) => !(D.IsNum(v))))
        {
            return null;
        }
        return (At: D.Build(new DartList<double>(), l10_ =>
        {
            foreach (var v in D.AsList<object>(at))
            {
                l10_.Add((D.Num(v)));
            }
        }), Key: ((string)key), Mode: TameMode.Values[i]);
    }

    /// <summary>La compañera de un jugador (12 bytes en base64).</summary>
    public static DartMap<string, object> Companion(CompanionSnapshot c)
    {
        return new DartMap<string, object> { { "k", "f7comp" }, { "c", D.Base64Encode(c.Encode()) } };
    }

    public static CompanionSnapshot ReadCompanion(DartMap<string, object> d)
    {
        return CompanionSnapshot.Decode(DartTyped.Uint8ListFromList(D.Base64Decode((string)d["c"])));
    }
}
