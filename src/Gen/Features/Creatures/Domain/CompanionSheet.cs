// Traducido de features/creatures/domain/companion_sheet.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Cuándo se usa una habilidad (`criaturas.md` §17.8).</summary>
public sealed partial class AbilityUse : DartEnum
{
    /// <summary>A pie: ella la usa sola (`combate.md` §7.2).</summary>
    public static readonly AbilityUse OnFoot = new("onFoot", 0);
    /// <summary>Montado, clic izquierdo (`combate.md` §9).</summary>
    public static readonly AbilityUse MountedPrimary = new("mountedPrimary", 1);
    /// <summary>Montado, clic derecho.</summary>
    public static readonly AbilityUse MountedSecondary = new("mountedSecondary", 2);
    /// <summary>Montado, Q: la cargada.</summary>
    public static readonly AbilityUse MountedCharged = new("mountedCharged", 3);
    /// <summary>A pie, Q: la que tú le mandas soltar (`combate.md` §7.3).</summary>
    public static readonly AbilityUse Release = new("release", 4);

    public static readonly DartList<AbilityUse> Values = DartList<AbilityUse>.Unmodifiable(new AbilityUse[] { OnFoot, MountedPrimary, MountedSecondary, MountedCharged, Release });

    private AbilityUse(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una técnica de la compañera, explicada para el menú.</summary>
public partial class AbilityInfo
{
    public readonly string Id;
    public readonly string Name;
    public readonly CreatureElement Element;
    public readonly TechniqueKind Kind;
    /// <summary>Nivel en que se aprende.</summary>
    public readonly long LearnedAt;
    /// <summary>Cuándo se usa (vacío: la sabe pero no la lleva a mano).</summary>
    public readonly DartSet<AbilityUse> Uses;
    /// <summary>Qué hace.</summary>
    public readonly string What;
    /// <summary>Para qué te sirve o te ayuda.</summary>
    public readonly string Helps;
    /// <summary>Elementos contra los que pega más fuerte (×1,5).</summary>
    public readonly DartList<CreatureElement> StrongAgainst;

    public AbilityInfo(string id, string name, CreatureElement element, TechniqueKind kind, long learnedAt, DartSet<AbilityUse> uses, string what, string helps, DartList<CreatureElement> strongAgainst)
    {
        this.Id = id;
        this.Name = name;
        this.Element = element;
        this.Kind = kind;
        this.LearnedAt = learnedAt;
        this.Uses = uses;
        this.What = what;
        this.Helps = helps;
        this.StrongAgainst = strongAgainst;
    }

    /// <summary>Texto corto de cada uso, para el menú.</summary>
    public static string UseLabel(AbilityUse u)
    {
        return ((string)(u switch
        {
            var c1_ when c1_ == AbilityUse.OnFoot => "A pie: la usa sola",
            var c2_ when c2_ == AbilityUse.MountedPrimary => "Montado: clic izquierdo",
            var c3_ when c3_ == AbilityUse.MountedSecondary => "Montado: clic derecho",
            var c4_ when c4_ == AbilityUse.MountedCharged => "Montado: Z (cargada)",
            var c5_ when c5_ == AbilityUse.Release => "A pie: Q, tú la sueltas",
        }));
    }
}

/// <summary>Lo que hace fuera de pelea (§17.8). [ready] falso: «pronto».</summary>
public partial class FieldAbility
{
    public readonly string Name;
    public readonly string What;
    public readonly bool Ready;

    public FieldAbility(string name, string what, bool ready = true)
    {
        this.Name = name;
        this.What = what;
        this.Ready = ready;
    }
}

/// <summary>Una casilla de equipo, para el menú.</summary>
public partial class SlotView
{
    public readonly GearSlot Slot;
    /// <summary>Cuál de los dos amuletos.</summary>
    public readonly long Index;
    public readonly string Label;
    /// <summary>La silla no sirve en una que no se monta.</summary>
    public readonly bool Usable;
    /// <summary>Lo puesto (null: nada).</summary>
    public readonly GearPiece Worn;
    /// <summary>Lo que se le puede poner en esta casilla.</summary>
    public readonly DartList<GearPiece> Options;

    public SlotView(GearSlot slot, string label, bool usable, GearPiece worn, DartList<GearPiece> options, long index = 0)
    {
        this.Slot = slot;
        this.Label = label;
        this.Usable = usable;
        this.Worn = worn;
        this.Options = options;
        this.Index = index;
    }
}

/// <summary>Una mejora, para el menú.</summary>
public partial class UpgradeView
{
    public const long MaxRank = 5;
    public readonly CreatureStat Stat;
    public readonly string Label;
    public readonly string Describe;
    /// <summary>Rango actual (0–5) y hasta dónde deja el vínculo.</summary>
    public readonly long Rank;
    /// <summary>Rango actual (0–5) y hasta dónde deja el vínculo.</summary>
    public readonly long Cap;
    public readonly bool CanRaise;

    public UpgradeView(CreatureStat stat, string label, string describe, long rank, long cap, bool canRaise)
    {
        this.Stat = stat;
        this.Label = label;
        this.Describe = describe;
        this.Rank = rank;
        this.Cap = cap;
        this.CanRaise = canRaise;
    }

    /// <summary>Lo que suma ahora (p. ej. 0,10 = +10 %).</summary>
    public double Bonus
    {
        get => Rank * CreatureUpgrades.PerRank;
    }
}

/// <summary>
/// Lo de la doma v2 que el menú de criaturas lee de una compañera
/// (`criaturas.md` §17.9): progreso, vínculo, equipo, mejoras y
/// habilidades. Una foto: se arma de nuevo al cambiar algo.
/// </summary>
public partial class CompanionSheet
{
    public const long MaxLevel = 30;
    public const long MaxHearts = 5;
    public readonly global::Worldloom.Features.Creatures.Domain.Companion Companion;

    public struct CtorPrivate { }
    public CompanionSheet(CtorPrivate _, global::Worldloom.Features.Creatures.Domain.Companion companion)
    {
        this.Companion = companion;
    }

    /// <summary>La ficha de [c].</summary>
    public static CompanionSheet Of(global::Worldloom.Features.Creatures.Domain.Companion c)
    {
        return new CompanionSheet(default(CompanionSheet.CtorPrivate), c);
    }

    public SpeciesDef Species
    {
        get => Companion.Species;
    }

    public string Name
    {
        get => Companion.Name;
    }

    public string SpeciesName
    {
        get => Species.Name;
    }

    public long Number
    {
        get => Species.Number;
    }

    public DartList<CreatureElement> Elements
    {
        get => Species.Elements;
    }

    public DartList<string> ElementLabels
    {
        get => D.Build(new DartList<string>(), l6_ =>
        {
            foreach (var e in Elements)
            {
                l6_.Add(global::Worldloom.Features.Combat.Domain.Elements.Label(e));
            }
        });
    }

    /// <summary>'cría', 'joven' o 'adulta'.</summary>
    public string Stage
    {
        get => Companion.Stage;
    }

    public bool Rideable
    {
        get => Species.Rideable;
    }

    /// <summary>
    /// Qué hace, en una línea (`loop_criaturas.md` §5.1): las que se montan
    /// te llevan; las demás te acompañan, pelean a tu lado y ayudan.
    /// </summary>
    public string Role
    {
        get => Rideable ? "Se monta: te lleva y pelea contigo montada" : "Te acompaña: te sigue, pelea a tu lado y ayuda con su habilidad";
    }

    /// <summary>Potenciales de montura en estrellas 1–5 (vacío si no se monta).</summary>
    public DartList<long> Stars
    {
        get => Companion.Genome.StatPotentials;
    }

    // ── Progreso (§17.5) ──
    public long Level
    {
        get => Companion.Level;
    }

    public long Xp
    {
        get => Companion.Xp;
    }

    public long XpToNext
    {
        get => Companion.XpToNext;
    }

    /// <summary>0–1 hacia el nivel siguiente (1 en el máximo).</summary>
    public double LevelProgress
    {
        get => (XpToNext == 0) ? 1.0 : D.Clamp((double)((double)Xp / XpToNext), 0.0, 1.0);
    }

    /// <summary>Lo que aprenderá y en qué nivel.</summary>
    public DartList<(long Level, string Name)> NextTechniques
    {
        get
        {
            var now = D.Build(new DartSet<string>(), l7_ =>
            {
                foreach (var t in Techniques.Known(Elements, Level))
                {
                    l7_.Add(t.Id);
                }
            });
            return D.Build(new DartList<(long Level, string Name)>(), l8_ =>
            {
                foreach (var t in Techniques.Known(Elements, MaxLevel))
                {
                    if (!now.Contains(t.Id))
                    {
                        l8_.Add((Level: t.Level, Name: t.Name));
                    }
                }
            });
        }
    }

    // ── Vínculo (§17.4) ──
    public double Bond
    {
        get => Companion.Bond;
    }

    public long Hearts
    {
        get => Companion.Hearts;
    }

    public double HeartProgress
    {
        get => global::Worldloom.Features.Creatures.Domain.Hearts.Progress(Bond);
    }

    /// <summary>Los corazones en texto: `♥♥♥♡♡`.</summary>
    public string HeartsLabel
    {
        get => Companion.HeartsLabel;
    }

    // ── Equipo (§17.7) ──
    public DartList<SlotView> Slots
    {
        get
        {
            var body = GearBody.Of(Species);
            SlotView view(GearSlot s, long i = 0)
            {
                return new SlotView(slot: s, index: i, label: (s == GearSlot.Amulet) ? $"{GearItems.Label(s)} {i + 1}" : GearItems.Label(s), usable: (s != GearSlot.Saddle) || Species.Rideable, worn: GearItems.ById(Companion.Gear.Worn(s, i)), options: GearItems.Options(s, body));
            }
            return D.Build(new DartList<SlotView>(), l9_ =>
            {
                l9_.Add(view(GearSlot.Saddle));
                l9_.Add(view(GearSlot.Bags));
                for (long i = 0; i < Gear.AmuletSlots; i++)
                {
                    l9_.Add(view(GearSlot.Amulet, i));
                }
            });
        }
    }

    // ── Mejoras (§17.6) ──
    public long Points
    {
        get => Companion.UpgradePoints;
    }

    public DartList<UpgradeView> Upgrades
    {
        get => D.Build(new DartList<UpgradeView>(), l10_ =>
        {
            foreach (var s in CreatureStat.Values)
            {
                l10_.Add(new UpgradeView(stat: s, label: CreatureUpgrades.Label(s), describe: CreatureUpgrades.Describe(s), rank: Companion.Upgrades.Rank(s), cap: CreatureUpgrades.CapFor(Bond), canRaise: Companion.Upgrades.CanRaise(s, Level, Bond)));
            }
        });
    }

    /// <summary>Lo que suman mejoras y equipo.</summary>
    public CompanionBoosts Boosts
    {
        get => CompanionBoosts.Of(Companion);
    }

    /// <summary>Las técnicas que lleva, con cuándo se usa cada una.</summary>
    public DartList<AbilityInfo> Abilities
    {
        get
        {
            var loadout = Techniques.Loadout(Elements, Level);
            var basic = MountMoves.TechniqueFor(MountMove.Basic, loadout);
            var second = MountMoves.TechniqueFor(MountMove.Second, loadout);
            var charged = MountMoves.TechniqueFor(MountMove.Charged, loadout);
            var strongest = MountMoves.Strongest(loadout);
            return D.Build(new DartList<AbilityInfo>(), l11_ =>
            {
                foreach (var t in loadout)
                {
                    l11_.Add(new AbilityInfo(id: t.Id, name: t.Name, element: t.Element, kind: t.Kind, learnedAt: t.Level, uses: D.Build(new DartSet<AbilityUse>(), l12_ =>
                    {
                        if ((t == basic) || (t == second))
                        {
                            l12_.Add(AbilityUse.OnFoot);
                        }
                        if (t == strongest)
                        {
                            l12_.Add(AbilityUse.Release);
                        }
                        if (Rideable && (t == basic))
                        {
                            l12_.Add(AbilityUse.MountedPrimary);
                        }
                        if (Rideable && (t == second))
                        {
                            l12_.Add(AbilityUse.MountedSecondary);
                        }
                        if (Rideable && (t == charged))
                        {
                            l12_.Add(AbilityUse.MountedCharged);
                        }
                    }), what: _what(t), helps: _helps(t.Kind), strongAgainst: D.Build(new DartList<CreatureElement>(), l13_ =>
                    {
                        foreach (var e in CreatureElement.Values)
                        {
                            if (global::Worldloom.Features.Combat.Domain.Elements.WeakTo[e].Contains(t.Element))
                            {
                                l13_.Add(e);
                            }
                        }
                    })));
                }
            });
        }
    }

    public static string _what(Technique t)
    {
        var el = DartString.ToLowerCase(global::Worldloom.Features.Combat.Domain.Elements.Label(t.Element));
        return ((string)(t.Kind switch
        {
            var c14_ when c14_ == TechniqueKind.Basic => $"Golpe corto y rápido de {el} al frente.",
            var c15_ when c15_ == TechniqueKind.Strike => $"Lanza {el} contra una salvaje, hasta 12 u.",
            var c16_ when c16_ == TechniqueKind.Area => $"Golpea con {el} a todas las salvajes a 3 u a su alrededor.",
            var c17_ when c17_ == TechniqueKind.Charge => $"Embiste 6 u con {el} y arrolla lo que toca; las tambalea 1,5 s.",
            var c18_ when c18_ == TechniqueKind.AtPlayer => "Solo la usan las salvajes.",
        }));
    }

    public static string _helps(TechniqueKind k)
    {
        return ((string)(k switch
        {
            var c19_ when c19_ == TechniqueKind.Basic => "Daño parejo y seguido mientras tú peleas; carga su habilidad.",
            var c20_ when c20_ == TechniqueKind.Strike => "Para pegarle a la que está lejos o a la que tú golpeaste.",
            var c21_ when c21_ == TechniqueKind.Area => "Cuando te rodean varias a la vez.",
            var c22_ when c22_ == TechniqueKind.Charge => "Suéltala sobre una que tambaleaste: la quiebra y hace ×1,5.",
            var c23_ when c23_ == TechniqueKind.AtPlayer => "",
        }));
    }

    /// <summary>
    /// Lo que hace fuera de pelea: llevarte (si se monta) y la de su
    /// elemento.
    /// </summary>
    public DartList<FieldAbility> FieldAbilities
    {
        get => D.Build(new DartList<FieldAbility>(), l24_ =>
        {
            if (((FieldAbility)(Species.Ways.Air switch
            {
                var c26_ when c26_ == AirStyle.Fly && (Species.Mount != MountKind.Air) => new FieldAbility("Vuela con jinete", "Espacio: despega y aletea. W sube, S baja, C desciende."),
                var c27_ when c27_ == AirStyle.Glide => new FieldAbility("Planea con jinete", "Salta desde lo alto y planea; sube en las corrientes y con Shift."),
                _ => null,
            })) is { } t25_) l24_.Add(t25_);
            if (((FieldAbility)(Species.Mount switch
            {
                var c30_ when c30_ == MountKind.Land => new FieldAbility("Se monta: tierra", "Te lleva corriendo y saltando."),
                var c31_ when c31_ == MountKind.Water => new FieldAbility("Se monta: agua", "Te lleva nadando y buceando; respiras montado."),
                var c32_ when c32_ == MountKind.Air => new FieldAbility("Se monta: aire", "Te lleva volando."),
                var c33_ when c33_ == MountKind.Amphibious => new FieldAbility("Se monta: agua y tierra", "Te lleva por tierra y por agua, despacio."),
                var c34_ when c34_ == MountKind.None => null,
            })) is { } t29_) l24_.Add(t29_);
            l24_.Add(((FieldAbility)(((CreatureElement)(object)Elements.First) switch
            {
                var c35_ when c35_ == CreatureElement.Fire => new FieldAbility("Calor", "Enciende la fogata y te abriga de noche.", ready: false),
                var c36_ when c36_ == CreatureElement.Light => new FieldAbility("Luz", "Alumbra a su alrededor de noche y en las cuevas.", ready: false),
                var c37_ when (c37_ == CreatureElement.Stone || c37_ == CreatureElement.Earth) => new FieldAbility("Rompe rocas", "Parte piedras grandes y saca piedra y mineral.", ready: false),
                var c38_ when c38_ == CreatureElement.Plant => new FieldAbility("Buscadora", "Encuentra bayas y hierbas cerca.", ready: false),
                var c39_ when c39_ == CreatureElement.Water => new FieldAbility("Agua", "Apaga fuegos y riega lo que siembras.", ready: false),
                var c40_ when c40_ == CreatureElement.Wind => new FieldAbility("Viento", "Te empuja para planear más lejos.", ready: false),
            })));
        });
    }
}
