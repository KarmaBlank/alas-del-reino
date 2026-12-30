// Traducido de features/wildlife/domain/wild_spawner.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Un animal que nace en una celda (`pesca_y_cocina.md` §3.2). Todo sale
/// de la semilla del mundo y la celda: igual en cualquier máquina.
/// </summary>
public partial class AnimalSpawn
{
    /// <summary>Id estable (para la caza en coop y el guardado).</summary>
    public readonly long Id;
    public readonly AnimalDef Def;
    public readonly SurfaceCell Cell;
    /// <summary>Casa dentro de la celda (0–1 en cada lado).</summary>
    public readonly double Fu;
    /// <summary>Casa dentro de la celda (0–1 en cada lado).</summary>
    public readonly double Fv;
    /// <summary>Tamaño relativo (±10 %) y tono (±8 % de brillo).</summary>
    public readonly double Size;
    /// <summary>Tamaño relativo (±10 %) y tono (±8 % de brillo).</summary>
    public readonly double Shade;
    public readonly long Seed;
    /// <summary>
    /// Id del primero de su grupo: los de una manada comparten el número
    /// (§13.3).
    /// </summary>
    public readonly long Group;

    public AnimalSpawn(long id, AnimalDef def, SurfaceCell cell, double fu, double fv, double size, double shade, long seed, long group = -1)
    {
        this.Id = id;
        this.Def = def;
        this.Cell = cell;
        this.Fu = fu;
        this.Fv = fv;
        this.Size = size;
        this.Shade = shade;
        this.Seed = seed;
        this.Group = group;
    }
}

public static partial class WildSpawner
{
    /// <summary>Cuánto más allá del alcance se queda uno vivo (u).</summary>
    public const double LeaveMargin = 6.0;
    /// <summary>Un animal cazado vuelve a nacer a los 600 s de edad del mundo.</summary>
    public const double RespawnSec = 600.0;
    /// <summary>Parte de las celdas sin animales (antes 0,45).</summary>
    public const double EmptyCell = 0.3;
    /// <summary>Cerca de una base nace con esta parte de la probabilidad.</summary>
    public const double NearBaseChance = 0.4;

    /// <summary>
    /// Si un animal a [dist] u del jugador se va: solo lejos de verdad, y
    /// si además su casa ya no está cerca ([homeNear]) o se fue muy lejos
    /// (`fauna_por_planeta.md` §8.3).
    /// </summary>
    public static bool Leaves(double dist, double range, bool homeNear)
    {
        return dist > range + (homeNear ? 3L * LeaveMargin : LeaveMargin);
    }

    public static DartRandom _rand(long worldSeed, SurfaceCell c, long salt)
    {
        return new DartRandom(CreatureGenomeLib.MixSeed(worldSeed, c.Face * 1000003 + c.I, c.J, salt));
    }

    /// <summary>Número de la celda que elige bosque o pradera.</summary>
    public static double CellRoll(long worldSeed, SurfaceCell c)
    {
        return _rand(worldSeed, c, 0x4ab17a7L).NextDouble();
    }

    /// <summary>
    /// Los animales de [c] con el suelo a [heightAboveSea] u sobre el mar en
    /// su centro. [nearBase]: hay una fogata o un lecho a &lt; 20 u.
    /// </summary>
    public static DartList<AnimalSpawn> SpawnsIn(long worldSeed, SurfaceCell c, double heightAboveSea, bool nearBase = false)
    {
        var habitat = Animals.HabitatAt(heightAboveSea, CellRoll(worldSeed, c));
        if (habitat is null)
        {
            return new DartList<AnimalSpawn>();
        }
        var kinds = Animals.LivingIn(habitat);
        if (kinds.IsEmpty)
        {
            return new DartList<AnimalSpawn>();
        }
        var r = _rand(worldSeed, c, 0xfa0aL);
        double g = r.NextDouble();
        // 30 % sin animales, 50 % un grupo, 20 % dos (antes 45/40/15): ~0,9
        // grupos por celda en vez de 0,7 (`pesca_y_cocina.md` §13.6).
        long groups = (g < EmptyCell) ? 0L : ((g < 0.8) ? 1L : 2L);
        if (nearBase && r.NextDouble() >= NearBaseChance)
        {
            groups = 0L;
        }
        long @base = (CreatureGenomeLib.MixSeed(worldSeed, c.Face, c.I, c.J) & 0x3ffffff) * 16;
        DartList<AnimalSpawn> @out = new DartList<AnimalSpawn>();
        for (long gi = 0; gi < groups; gi++)
        {
            var def = kinds[r.NextInt(kinds.Length)];
            long n = def.GroupMin + r.NextInt(def.GroupMax - def.GroupMin + 1);
            double cu = 0.2 + 0.6 * r.NextDouble();
            double cv = 0.2 + 0.6 * r.NextDouble();
            long group = @base + @out.Length;
            // Las manadas grandes se abren más (≤ ~2,5 u del centro).
            double spread = (n > 4) ? 0.15 : 0.09;
            for (long k = 0; k < n && @out.Length < 10; k++)
            {
                // Los del grupo, a ≤ ~1,5 u del centro del grupo (celda de 16 u).
                double ou = (r.NextDouble() * 2L - 1L) * spread;
                double ov = (r.NextDouble() * 2L - 1L) * spread;
                @out.Add(new AnimalSpawn(id: @base + @out.Length, def: def, cell: c, fu: D.Clamp((double)(cu + ou), 0.02, 0.98), fv: D.Clamp((double)(cv + ov), 0.02, 0.98), size: 0.9 + 0.2 * r.NextDouble(), shade: 0.92 + 0.16 * r.NextDouble(), seed: r.NextInt(D.Shl(1L, 30)), group: group));
            }
        }
        return @out;
    }
}

/// <summary>Reglas de las trampas (§3.5).</summary>
public static partial class TrapRule
{
    public const double FillSec = 240.0;
    public const double FillSecNearBase = 480.0;

    public static bool Ready(double since, double age, bool nearBase = false)
    {
        return age - since >= (nearBase ? FillSecNearBase : FillSec);
    }

    /// <summary>
    /// El animal chico que cae en la trampa [trapId] puesta en [since],
    /// según el hábitat del lugar.
    /// </summary>
    public static AnimalDef CatchOf(long trapId, double since, AnimalHabitat habitat)
    {
        var small = D.Build(new DartList<AnimalDef>(), l1_ =>
        {
            foreach (var a in Animals.All)
            {
                if (a.Small && ((habitat is null) || a.Habitats.Contains(habitat)))
                {
                    l1_.Add(a);
                }
            }
        });
        if (small.IsEmpty)
        {
            return Animals.Rabbit;
        }
        long h = CreatureGenomeLib.MixSeed(trapId, D.Floor(since), 0x7abL);
        return small[D.Mod(h, small.Length)];
    }
}

/// <summary>
/// Lo que cambió en la fauna de un mundo (§9): cazados y peces agarrados
/// (id → edad en que reaparecen) y trampas (id → edad en que se pusieron
/// o se vaciaron). Lo guarda quien juega solo o es anfitrión.
/// </summary>
public partial class WildState
{
    public readonly DartMap<long, double> DeadUntil = new DartMap<long, double>();
    public readonly DartMap<long, double> TrapSince = new DartMap<long, double>();
    /// <summary>Sube con cada cambio (para redibujar).</summary>
    public long Revision = 0;

    public bool Alive(long id, double age)
    {
        double? u = DeadUntil.Get(id);
        return (u is null) || age >= u.Value;
    }

    public void Kill(long id, double until)
    {
        DeadUntil[id] = until;
        Revision++;
    }

    public void SetTrap(long id, double since)
    {
        TrapSince[id] = since;
        Revision++;
    }

    /// <summary>Olvida lo que ya reapareció (para que el guardado no crezca).</summary>
    public void Prune(double age)
    {
        long before = DeadUntil.Length;
        DeadUntil.RemoveWhere((long _1, double u) => u <= age);
        if (DeadUntil.Length != before)
        {
            Revision++;
        }
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "version", 1L },
            { "muertos", D.Build(new DartMap<string, double>(), l2_ =>
            {
                foreach (var e in DeadUntil.Entries)
                {
                    l2_[$"{D.L(e.Key)}"] = D.R(e.Value);
                }
            }) },
            { "trampas", D.Build(new DartMap<string, double>(), l3_ =>
            {
                foreach (var e in TrapSince.Entries)
                {
                    l3_[$"{D.L(e.Key)}"] = D.R(e.Value);
                }
            }) },
        };
    }

    public void LoadJson(DartMap<string, object> j)
    {
        DeadUntil.Clear();
        TrapSince.Clear();
        void read(object m, DartMap<long, double> into)
        {
            if (!(D.IsMap(m)))
            {
                return;
            }
            D.AsMap<object, object>(m).ForEach((object k, object v) =>
            {
                long? id = DartInt.TryParse($"{D.S(k)}");
                if ((id is not null) && (D.IsNum(v)) && double.IsFinite(D.Num(v)))
                {
                    into[id.Value] = D.Num(v);
                }
            });
        }
        read(j["muertos"], DeadUntil);
        read(j["trampas"], TrapSince);
        Revision++;
    }
}
