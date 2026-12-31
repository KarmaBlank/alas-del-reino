// Traducido de features/menu/domain/character_sheet.dart.
#nullable disable
namespace Worldloom.Features.Menu.Domain;


/// <summary>
/// Las dos ranuras de la pantalla de personaje (`ui.md` §13.7,
/// `combate.md` §6). La mano es la barra: aquí no va.
/// </summary>
public sealed partial class GearSlotOfCharacterSheet : DartEnum
{
    public static readonly GearSlotOfCharacterSheet Armor = new("armor", 0, "Armadura");
    public static readonly GearSlotOfCharacterSheet Trinket = new("trinket", 1, "Complemento");

    public static readonly DartList<GearSlotOfCharacterSheet> Values = DartList<GearSlotOfCharacterSheet>.Unmodifiable(new GearSlotOfCharacterSheet[] { Armor, Trinket });
    public readonly string Label;

    public GearSlotOfCharacterSheet(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }
}

/// <summary>
/// Lo que dice la pantalla de personaje. Dart puro: los textos salen de
/// los números de [Equipment], así nunca se desfasan de `combate.md`.
/// </summary>
public static partial class CharacterSheet
{

    /// <summary>La ranura donde va [id], o null si no es equipo.</summary>
    public static GearSlotOfCharacterSheet SlotOf(string id)
    {
        return Equipment.IsArmor(id) ? GearSlotOfCharacterSheet.Armor : Equipment.IsTrinket(id) ? (GearSlotOfCharacterSheet)(GearSlotOfCharacterSheet.Trinket) : (GearSlotOfCharacterSheet)(null);
    }

    /// <summary>El nombre del objeto.</summary>
    public static string Name(string id)
    {
        foreach (var d in CombatItems.All)
        {
            if (d.Id == id)
            {
                return d.Name;
            }
        }
        return id;
    }

    public static string _pct(double f)
    {
        return $"{D.Round((f * 100L))} %";
    }

    /// <summary>
    /// Lo que hace [id] puesto en su ranura, una línea por efecto. Sin
    /// nada en la ranura, lo que eso significa.
    /// </summary>
    public static DartList<string> Effects(GearSlotOfCharacterSheet slot, string id)
    {
        if (id is null)
        {
            return (slot == GearSlotOfCharacterSheet.Armor) ? DartList<string>.Of(new string[] { "Ropa de viaje: no resta daño" }) : DartList<string>.Of(new string[] { "Sin complemento" });
        }
        var e = new Equipment();
        e.Wear(id);
        return D.Build(new DartList<string>(), l1_ =>
        {
            if (e.DamageReduction > 0L)
            {
                l1_.Add($"Resta {_pct(e.DamageReduction)} del daño");
            }
            if (e.WalkFactor < 1L)
            {
                l1_.Add($"Caminas {_pct(1L - e.WalkFactor)} más lento");
            }
            if (e.FallFactor < 1L)
            {
                l1_.Add($"Las caídas hacen {_pct(1L - e.FallFactor)} menos");
            }
            if (e.MeleeFactor > 1L)
            {
                l1_.Add($"+{_pct(e.MeleeFactor - 1L)} de daño cuerpo a cuerpo");
            }
            if (e.PostureRelief > 0L)
            {
                l1_.Add($"Bloquear sube la postura {_pct(e.PostureRelief)} menos");
            }
            if (e.RegenDelay is var s2_ && s2_ is { } t3_ && t3_ is var d)
            {
                l1_.Add($"La vida vuelve tras {D.Round(d)} s sin daño (no 5)");
            }
            if (e.AbilityFactor > 1L)
            {
                l1_.Add($"La habilidad de tu criatura carga {_pct(e.AbilityFactor - 1L)} más rápido");
            }
            if (e.HawkEye)
            {
                l1_.Add("El arco tensa más rápido y la flecha cae la mitad");
            }
        });
    }

    /// <summary>«1,15» (coma decimal, sin ceros de más).</summary>
    public static string _num(double v)
    {
        string t = (v == D.RoundToDouble(v)) ? D.ToStringAsFixed(v, 0L) : D.ToStringAsFixed(v, ((v * 10L) == D.RoundToDouble((v * 10L))) ? 1L : 2L);
        return DartString.ReplaceAll(t, ".", ",");
    }

    /// <summary>Cómo se lleva un arma, para la tarjeta de la mano.</summary>
    public static string KindLabel(WeaponKind k)
    {
        return ((string)(k switch
        {
            var c4_ when c4_ == WeaponKind.OneHand => "A una mano",
            var c5_ when c5_ == WeaponKind.Shield => "Con escudo",
            var c6_ when c6_ == WeaponKind.TwoHand => "A dos manos",
            var c7_ when c7_ == WeaponKind.Bow => "Arco",
            var c8_ when c8_ == WeaponKind.Caster => "Hechizos",
        }));
    }

    /// <summary>
    /// Cómo pega lo que llevas en la mano ([id] de la casilla elegida de
    /// la barra; null: nada), con los números de [Weapons] (`combate.md`
    /// §4.5). Lo que no es arma pega como los puños.
    /// </summary>
    public static DartList<string> HandLines(string id)
    {
        // El arco no golpea: dice cuánto pesa su flecha y qué tan lejos sale.
        if (BowTiers.Of(id) is var s9_ && s9_ is { } t10_ && t10_ is var b)
        {
            return DartList<string>.Of(new string[]
            {
                $"Arco · Daño de la flecha ×{_num(b.Damage)}",
                ($"Velocidad de la flecha: {_num(b.MinSpeed)} a " + $"{_num(b.MaxSpeed)} según cuánto tensas"),
            });
        }
        var w = Weapons.Of(id);
        if (D.Identical(w, Weapons.Fists))
        {
            return D.Build(new DartList<string>(), l11_ =>
            {
                if (id is not null)
                {
                    l11_.Add("No es un arma: pegas con los puños");
                }
                l11_.Add($"Daño {_num(w.Damage)} · Velocidad ×{_num(w.Speed)}");
            });
        }
        return DartList<string>.Of(new string[]
        {
            $"{KindLabel(w.Kind)} · Daño {_num(w.Damage)}",
            $"Velocidad ×{_num(w.Speed)} · Alcance {_num(w.Reach)}",
        });
    }

    /// <summary>Lo que hace una herramienta por su tier (`ToolTiers`).</summary>
    public static DartList<string> _toolLines((string Id, ToolKind Kind, long Tier) t)
    {
        return ((DartList<string>)(t.Kind switch
        {
            var c12_ when c12_ == ToolKind.Axe => DartList<string>.Of(new string[] { $"Tala ×{_num(ToolTiers.Power(t.Id))}" }),
            var c13_ when c13_ == ToolKind.Pick => DartList<string>.Of(new string[]
            {
                ($"Pica ×{_num(ToolTiers.Power(t.Id))} · " + $"{((string)(t.Tier switch
                {
                    var c14_ when c14_ >= ToolTiers.Iron => "Rompe todo, hasta el cristal",
                    var c15_ when c15_ == ToolTiers.Copper => "Rompe hasta el hierro",
                    _ => "Rompe piedra, cobre y carbón",
                }))}"),
            }),
            var c17_ when c17_ == ToolKind.Hoe => DartList<string>.Of(new string[]
            {
                $"Ara {((string)(ToolTiers.HoeStamp(t.Id, (0L, 0L)).Length switch
                {
                    1 => "1 casilla",
                    var n => $"{n} casillas",
                }))} por clic",
            }),
            var c19_ when c19_ == ToolKind.Can => DartList<string>.Of(new string[]
            {
                ($"Riega {ToolTiers.CanSide(t.Id)}×{ToolTiers.CanSide(t.Id)} · " + $"{ToolTiers.CanCharges(t.Id)} cargas"),
            }),
        }));
    }

    /// <summary>
    /// Para qué sirve [id], en líneas cortas con sus números: la ficha de
    /// la mochila y el detalle de la receta (`inventario.md` §1). Vacío si
    /// no es equipo, arma ni herramienta. Con [armor] y [trinket] puestos,
    /// dice contra qué se compara.
    /// </summary>
    public static DartList<string> ItemLines(string id, string armor = null, string trinket = null)
    {
        var slot = SlotOf(id);
        if (slot is not null)
        {
            string worn = (slot == GearSlotOfCharacterSheet.Armor) ? armor : trinket;
            return D.Build(new DartList<string>(), l20_ =>
            {
                l20_.AddAll(Effects(slot, id));
                if (worn == id)
                {
                    l20_.Add("Lo llevas puesto");
                }
                else
                {
                    if (worn is not null)
                    {
                        l20_.Add($"Llevas {Name(worn)}: {DartString.ToLowerCase(Effects(slot, worn).Join(", "))}");
                    }
                    else
                    {
                        l20_.Add("Se pone en la mochila: Ctrl+clic");
                    }
                }
            });
        }
        (string Id, ToolKind Kind, long Tier)? tool = ToolTiers.Of(id);
        return D.Build(new DartList<string>(), l21_ =>
        {
            if (tool is not null)
            {
                l21_.AddAll(_toolLines(tool.Value));
            }
            if (!D.Identical(Weapons.Of(id), Weapons.Fists))
            {
                l21_.AddAll(HandLines(id));
            }
        });
    }

    /// <summary>
    /// Lo que se puede poner de la mochila ([count] por id): armaduras
    /// primero, en el orden del catálogo, y solo lo que tienes.
    /// </summary>
    public static DartList<string> Wearables(System.Func<string, long> count)
    {
        return D.Build(new DartList<string>(), l22_ =>
        {
            foreach (var id in D.Build(new DartList<string>(), l23_ =>
            {
                l23_.AddAll(CombatItems.Armors);
                l23_.AddAll(CombatItems.Trinkets);
            }))
            {
                if (count(id) > 0)
                {
                    l22_.Add(id);
                }
            }
        });
    }
}
