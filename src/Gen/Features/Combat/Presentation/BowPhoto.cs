// Traducido de features/combat/presentation/bow_photo.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;


/// <summary>
/// `--foto-arco &lt;carpeta&gt;` y `--foto-armas &lt;carpeta&gt;` (herramientas de
/// desarrollo, `combate.md` §18.18 y §18.23): con `--prueba`, ponen el
/// arma en la mano y pasan solas por sus poses, 3 s cada una, y escriben
/// el nombre de cada una en `estado.txt` de la carpeta; un script de
/// afuera saca la captura al cambiar. Al final escriben «fin» y cierran
/// el juego. No tocan el guardado (`--prueba`).
/// - `--foto-arco`: el arco (reposo, encajando, a medias, a tope, recién
///   suelto) en 1.ª y 3.ª persona.
/// - `--foto-armas`: reposo, golpe y bloqueo de cada arma y herramienta,
///   y el arco en reposo, tensado y en 3.ª persona.
/// - `--foto-mano`: cada arma mirando al suelo (§18.27).
/// - `--foto-balde`: el balde colgado del asa, vacío, lleno, echando,
///   mirando al suelo y en 3.ª persona (§18.28).
/// </summary>
public static partial class BowPhoto
{
    /// <summary>La carpeta de `estado.txt` (null: apagado).</summary>
    public static string Dir;
    public static bool Forge;
    /// <summary>El guion de todas las armas (`--foto-armas`) en vez del del arco.</summary>
    public static bool Weapons = false;
    /// <summary>El guion de la mano contra el suelo (`--foto-mano`, §18.27).</summary>
    public static bool Ground = false;
    /// <summary>El guion del balde (`--foto-balde`, §18.28).</summary>
    public static bool Bucket = false;
    /// <summary>El paso de ahora (null: todavía no empieza o ya terminó).</summary>
    public static string _name;
    /// <summary>
    /// `--foto-balde` (§18.28, `water.md` §12.12): el balde con la boca
    /// arriba al frente, lleno, echando de verdad (el chorro queda a media
    /// caída), el charco que dejó, en 3.ª persona y mirando al suelo (al
    /// final: la cámara se queda abajo).
    /// </summary>
    public static readonly DartList<(string, string, WeaponPose, double?, bool)> BucketSteps = DartList<(string, string, WeaponPose, double?, bool)>.Of(new (string, string, WeaponPose, double?, bool)[]
    {
        ("inicio", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("balde_frente", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("balde_agua_frente", LiquidItems.BaldeAgua, (WeaponPose)(null), (double?)(null), false),
        ("balde_agua_echa", LiquidItems.BaldeAgua, (WeaponPose)(null), (double?)(null), false),
        ("charco", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("balde_agua_3p", LiquidItems.BaldeAgua, (WeaponPose)(null), (double?)(null), true),
        ("balde_agua_echa_3p", LiquidItems.BaldeAgua, (WeaponPose)(null), (double?)(null), true),
        ("charco_3p", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), true),
        ("canal_cava", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("canal", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("canal_lleva", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("rio_llega", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("rio", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("rio_lleva", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
        ("balde_agua_suelo", LiquidItems.BaldeAgua, (WeaponPose)(null), (double?)(null), false),
        ("balde_suelo", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false),
    });
    /// <summary>
    /// `--foto-mano` (§18.27): cada arma mirando al suelo todo lo que deja
    /// la cámara (~63°), en reposo y a media pasada; la mano no debe entrar
    /// en el pasto.
    /// </summary>
    public static readonly DartList<(string, string, WeaponPose, double?, bool)> GroundSteps = D.Build(new DartList<(string, string, WeaponPose, double?, bool)>(), l1_ =>
    {
        l1_.Add(("inicio", CombatItems.Espada, WeaponPose.Rest, (double?)(null), false));
        foreach (var it2_ in DartList<(string, string, SwingKind)>.Unmodifiable(new (string, string, SwingKind)[]
        {
            ("espada", CombatItems.Espada, SwingKind.Light1),
            ("mandoble", CombatItems.Mandoble, SwingKind.Heavy),
            ("lanza", CombatItems.Lanza, SwingKind.Light3),
            ("escudo", CombatItems.EspadaEscudo, SwingKind.Light1),
        }))
        {
            var name = it2_.Item1;
            var id = it2_.Item2;
            var strike = it2_.Item3;
            l1_.AddAll(DartList<(string, string, WeaponPose, double?, bool)>.Of(new (string, string, WeaponPose, double?, bool)[]
            {
                ($"suelo_{name}_reposo", id, WeaponPose.Rest, (double?)(null), false),
                ($"suelo_{name}_golpe", id, WeaponPose.SwingFrame(strike, 0.45), (double?)(null), false),
            }));
        }
        l1_.Add(("suelo_hacha", Items.Hacha, (WeaponPose)(null), (double?)(null), false));
        l1_.Add(("suelo_hacha_golpe", Items.Hacha, (WeaponPose)(null), ChopSwing.ImpactAt, false));
        l1_.Add(("suelo_azada", FarmItems.Azada, (WeaponPose)(null), (double?)(null), false));
        l1_.Add(("suelo_arco_tenso", CombatItems.Arco, WeaponPose.Bow(1.0), (double?)(null), false));
    });
    /// <summary>`--foto-forja`: hojas a la medida y los cuatro escudos, en la mano y en el cuerpo (`forja_y_hechizos.md` §2.5).</summary>
    public static readonly DartList<(string, string, WeaponPose, double?, bool)> ForgeSteps = D.Build(new DartList<(string, string, WeaponPose, double?, bool)>(), l_ =>
    {
        l_.Add(("inicio", (string)(null), (WeaponPose)(null), (double?)(null), false));
        foreach (var (name, id) in new[] { ("katana", "forja_50311230"), ("daga", "forja_01002020"), ("pesada", "forja_83010030"), ("cobre", "forja_32000120") })
        {
            var swing = WeaponPose.SwingFrame(SwingKind.Light1, 0.45, ForgedBlade.Of(id).IsNimble);
            l_.Add(($"{name}_reposo", id, WeaponPose.Rest, (double?)(null), false));
            l_.Add(($"{name}_golpe", id, swing, (double?)(null), false));
            if (name is "katana" or "pesada") l_.Add(($"{name}_3p", id, WeaponPose.Rest, (double?)(null), true));
        }
        for (var s = 1; s <= 4; s++)
        {
            l_.Add(($"escudo{s}_reposo", $"forja_3200003{s}", WeaponPose.Rest, (double?)(null), false));
            l_.Add(($"escudo{s}_bloqueo", $"forja_3200003{s}", new WeaponPose(off: 1.0), (double?)(null), false));
            l_.Add(($"escudo{s}_3p", $"forja_3200003{s}", new WeaponPose(off: 1.0), (double?)(null), true));
        }
    });
    /// <summary>El guion del arco. La primera, sin arco: el inicio mirando al claro.</summary>
    public static readonly DartList<(string, string, WeaponPose, double?, bool)> BowSteps = D.Build(new DartList<(string, string, WeaponPose, double?, bool)>(), l3_ =>
    {
        l3_.Add(("inicio", (string)(null), (WeaponPose)(null), (double?)(null), false));
        foreach (var it4_ in DartList<(string, double, double, bool)>.Unmodifiable(new (string, double, double, bool)[]
        {
            ("reposo", 0.0, 0.0, false),
            ("encaja", 0.12, 0.0, false),
            ("medio", 0.5, 0.0, false),
            ("tenso", 1.0, 0.0, false),
            ("suelta", 0.0, 0.85, false),
            ("vuelve", 0.0, 0.15, false),
            ("reposo_3p", 0.0, 0.0, true),
            ("tenso_3p", 1.0, 0.0, true),
        }))
        {
            var name = it4_.Item1;
            double draw = it4_.Item2;
            double release = it4_.Item3;
            bool third = it4_.Item4;
            l3_.Add((name, CombatItems.Arco, WeaponPose.Bow(draw, release: release), (double?)(null), third));
        }
    });
    /// <summary>El bloqueo con el arma sola (la hoja cruzada al frente).</summary>
    public static readonly WeaponPose Block = new WeaponPose(x: -0.04, y: 0.06, z: 0.02, roll: 1.25);
    /// <summary>
    /// El guion de todas las armas: reposo, golpe (a media pasada) y
    /// bloqueo; las herramientas, reposo y golpe.
    /// </summary>
    public static readonly DartList<(string, string, WeaponPose, double?, bool)> WeaponSteps = D.Build(new DartList<(string, string, WeaponPose, double?, bool)>(), l5_ =>
    {
        l5_.Add(("inicio", (string)(null), (WeaponPose)(null), (double?)(null), false));
        foreach (var it6_ in DartList<(string, string, SwingKind)>.Unmodifiable(new (string, string, SwingKind)[]
        {
            ("espada", CombatItems.Espada, SwingKind.Light1),
            ("mandoble", CombatItems.Mandoble, SwingKind.Heavy),
            ("lanza", CombatItems.Lanza, SwingKind.Light3),
            ("maza", CombatItems.Maza, SwingKind.Light2),
        }))
        {
            var name = it6_.Item1;
            var id = it6_.Item2;
            var strike = it6_.Item3;
            l5_.AddAll(DartList<(string, string, WeaponPose, double?, bool)>.Of(new (string, string, WeaponPose, double?, bool)[]
            {
                ($"{name}_reposo", id, WeaponPose.Rest, (double?)(null), false),
                ($"{name}_golpe", id, WeaponPose.SwingFrame(strike, 0.45), (double?)(null), false),
                ($"{name}_bloqueo", id, Block, (double?)(null), false),
            }));
        }
        l5_.Add(("escudo_reposo", CombatItems.EspadaEscudo, WeaponPose.Rest, (double?)(null), false));
        l5_.Add(("escudo_golpe", CombatItems.EspadaEscudo, WeaponPose.SwingFrame(SwingKind.Light1, 0.45), (double?)(null), false));
        l5_.Add(("escudo_bloqueo", CombatItems.EspadaEscudo, new WeaponPose(off: 1.0), (double?)(null), false));
        foreach (var it7_ in DartList<(string, string)>.Unmodifiable(new (string, string)[]
        {
            ("hacha", Items.Hacha),
            ("pico", DigItems.Pico),
            ("azada", FarmItems.Azada),
            ("martillo", BuildMaterials.Martillo),
        }))
        {
            var name = it7_.Item1;
            var id = it7_.Item2;
            l5_.AddAll(DartList<(string, string, WeaponPose, double?, bool)>.Of(new (string, string, WeaponPose, double?, bool)[]
            {
                ($"{name}_reposo", id, (WeaponPose)(null), (double?)(null), false),
                ($"{name}_golpe", id, (WeaponPose)(null), ChopSwing.ImpactAt, false),
            }));
        }
        l5_.Add(("balde_vacio", LiquidItems.Balde, (WeaponPose)(null), (double?)(null), false));
        l5_.Add(("balde_lleno", LiquidItems.BaldeAgua, (WeaponPose)(null), (double?)(null), false));
        l5_.Add(("balde_lleno_echa", LiquidItems.BaldeAgua, (WeaponPose)(null), (double?)(null), false));
        l5_.Add(("arco_reposo", CombatItems.Arco, WeaponPose.Bow(0.0), (double?)(null), false));
        l5_.Add(("arco_tenso", CombatItems.Arco, WeaponPose.Bow(1.0), (double?)(null), false));
        l5_.Add(("arco_reposo_3p", CombatItems.Arco, WeaponPose.Bow(0.0), (double?)(null), true));
        l5_.Add(("arco_tenso_3p", CombatItems.Arco, WeaponPose.Bow(1.0), (double?)(null), true));
    });
    /// <summary>Espera a que cargue el mundo antes de empezar (s).</summary>
    public const double WarmUp = 14.0;
    /// <summary>Espera a que cargue el mundo antes de empezar (s).</summary>
    public const double Hold = 3.0;
    public static double _t = 0.0;
    public static long _shown = -2;
    /// <summary>La pose del arma que manda (null: la del juego).</summary>
    public static WeaponPose Pose;
    /// <summary>El momento del golpe de herramienta que manda (null: el del juego).</summary>
    public static double? SwingT;

    public static bool On
    {
        get => Dir is not null;
    }

    /// <summary>El nombre del paso de ahora (null: no empezó o ya terminó).</summary>
    public static string Step
    {
        get => _name;
    }

    /// <summary>Hace cuánto empezó el paso de ahora (s).</summary>
    public static double StepAge
    {
        get => (_shown < 0) ? 0.0 : _t - _startOf(_shown);
    }

    /// <summary>
    /// Lo que dura el paso [name] (s): el viaje al río espera a que cargue
    /// el terreno de allá (`water.md` §12.13).
    /// </summary>
    public static double HoldOf(string name)
    {
        return (name == "rio_llega") ? 10.0 : Hold;
    }

    /// <summary>Cuándo empieza el paso [i] (s desde que se abrió).</summary>
    public static double _startOf(long i)
    {
        double t = WarmUp;
        var all = Steps;
        for (long k = 0; k < i && k < all.Length; k++)
        {
            t += HoldOf(all[k].Item1);
        }
        return t;
    }

    public static DartList<(string, string, WeaponPose, double?, bool)> Steps
    {
        get => Bucket ? BucketSteps : Ground ? GroundSteps : Forge ? ForgeSteps : Weapons ? WeaponSteps : BowSteps;
    }

    /// <summary>
    /// Con `--foto-mano`, la cámara mira al suelo todo lo que se puede
    /// (después de la primera foto, que mira al frente); con `--foto-balde`,
    /// en los pasos «suelo».
    /// </summary>
    public static bool LookDown
    {
        get => (Ground && _shown >= 1) || (Bucket && ((_name is { } t8_ ? DartString.Contains(t8_, "suelo") : default(bool?)) ?? false));
    }

    /// <summary>
    /// Con `--foto-balde`, en los pasos «…echa» y «charco…» la cámara mira
    /// un poco abajo (rad; null: la del juego), para ver el chorro y el
    /// charco (`water.md` §12.12).
    /// </summary>
    public static double? Pitch
    {
        get
        {
            var n = _name;
            if ((!Bucket) || (n is null))
            {
                return null;
            }
            if (DartString.Contains(n, "echa"))
            {
                return 0.42;
            }
            if (DartString.StartsWith(n, "charco"))
            {
                return 0.6;
            }
            if (DartString.StartsWith(n, "canal"))
            {
                return 0.5;
            }
            if (DartString.StartsWith(n, "rio"))
            {
                return 0.35;
            }
            return null;
        }
    }

    /// <summary>
    /// La inclinación del balde que manda en las fotos (null: la del
    /// juego): a tope en los pasos «balde…echa» (`--foto-balde` y
    /// `--foto-armas`).
    /// </summary>
    public static double? PourTilt
    {
        get
        {
            var n = _name;
            return ((n is not null) && DartString.StartsWith(n, "balde") && DartString.Contains(n, "echa")) ? (double?)(HangPose.PourAngle) : (double?)(null);
        }
    }

    /// <summary>
    /// Avanza el guion. [equip] pone el arma en la mano; [thirdPerson]
    /// cambia la cámara.
    /// </summary>
    public static void Tick(double dt, System.Action<string> equip, System.Action<bool> thirdPerson)
    {
        if (!On)
        {
            return;
        }
        _t += dt;
        if (_t < WarmUp)
        {
            return;
        }
        var all = Steps;
        long i = 0;
        for (double t = WarmUp; i < all.Length; i++)
        {
            t += HoldOf(all[i].Item1);
            if (_t < t)
            {
                break;
            }
        }
        if (i >= all.Length)
        {
            if (_shown != all.Length)
            {
                _shown = all.Length;
                _name = null;
                Pose = null;
                SwingT = null;
                _write("fin");
                DartFuture.Delayed(new DartDuration(seconds: 2L), () => D.Exit(0L));
            }
            return;
        }
        var (name, item, p, swing, third) = all[i];
        _name = name;
        Pose = p;
        SwingT = swing;
        if (i != _shown)
        {
            _shown = i;
            if (item is not null)
            {
                equip(item);
            }
            thirdPerson(third);
            // La captura se saca a la mitad del paso (el cambio de cámara y
            // el fundido ya terminaron); en uno largo, al final.
            long at = D.Round(((HoldOf(name) - Hold) * 1000L)) + 1600;
            DartFuture.Delayed(new DartDuration(milliseconds: at), () => { _write(name); });
        }
    }

    public static void _write(string s)
    {
        try
        {
            new DartFile($"{D.S(Dir)}{DartPlatform.PathSeparator}estado.txt").WriteAsStringSync(s);
        }
        catch (System.Exception _)
        {
        }
    }
}
