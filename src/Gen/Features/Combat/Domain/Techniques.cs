// Traducido de features/combat/domain/techniques.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Clases de técnica (`combate.md` §6.2).</summary>
public sealed partial class TechniqueKind : DartEnum
{
    /// <summary>Cuesta 0 Pulso y da +1.</summary>
    public static readonly TechniqueKind Basic = new("basic", 0);
    /// <summary>Golpe a una.</summary>
    public static readonly TechniqueKind Strike = new("strike", 1);
    /// <summary>A todas las del otro bando.</summary>
    public static readonly TechniqueKind Area = new("area", 2);
    /// <summary>Embestida: rompe (quiebra a una fisurada). No se puede hundida.</summary>
    public static readonly TechniqueKind Charge = new("charge", 3);
    /// <summary>Solo salvajes: apunta a un jugador con marca de 1 s.</summary>
    public static readonly TechniqueKind AtPlayer = new("atPlayer", 4);

    public static readonly DartList<TechniqueKind> Values = DartList<TechniqueKind>.Unmodifiable(new TechniqueKind[] { Basic, Strike, Area, Charge, AtPlayer });

    private TechniqueKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una técnica: datos fijos.</summary>
public partial class Technique
{
    public readonly string Id;
    public readonly string Name;
    public readonly CreatureElement Element;
    public readonly TechniqueKind Kind;

    public Technique(string id, string name, CreatureElement element, TechniqueKind kind)
    {
        this.Id = id;
        this.Name = name;
        this.Element = element;
        this.Kind = kind;
    }

    public double Power
    {
        get => ((double)(Kind switch
        {
            var c1_ when c1_ == TechniqueKind.Basic => 1.0,
            var c2_ when c2_ == TechniqueKind.Strike => 1.4,
            var c3_ when c3_ == TechniqueKind.Area => 0.8,
            var c4_ when c4_ == TechniqueKind.Charge => 1.8,
            var c5_ when c5_ == TechniqueKind.AtPlayer => 1.2,
        }));
    }

    public long Pulse
    {
        get => ((long)(Kind switch
        {
            var c6_ when c6_ == TechniqueKind.Basic => 0L,
            var c7_ when (c7_ == TechniqueKind.Strike || c7_ == TechniqueKind.AtPlayer) => 1L,
            var c8_ when (c8_ == TechniqueKind.Area || c8_ == TechniqueKind.Charge) => 2L,
        }));
    }

    public bool Physical
    {
        get => (Kind == TechniqueKind.Charge) || (Element == CreatureElement.Earth) || (Element == CreatureElement.Stone);
    }

    /// <summary>Puntos de quiebre a cada blanco (Ecos: físico 6, mágico 4).</summary>
    public double BreakPoints
    {
        get => Physical ? 6.0 : 4.0;
    }

    /// <summary>Si quiebra a una fisurada.</summary>
    public bool Breaks
    {
        get => Kind == TechniqueKind.Charge;
    }

    /// <summary>Nivel en que se aprende.</summary>
    public long Level
    {
        get => ((long)(Kind switch
        {
            var c9_ when ((c9_ == TechniqueKind.Basic || c9_ == TechniqueKind.Strike) || c9_ == TechniqueKind.AtPlayer) => 1L,
            var c10_ when c10_ == TechniqueKind.Area => 5L,
            var c11_ when c11_ == TechniqueKind.Charge => 10L,
        }));
    }
}

/// <summary>El catálogo (`combate.md` §6.2): 4 por elemento y una al jugador.</summary>
public static partial class Techniques
{
    public static readonly CreatureElement _f = CreatureElement.Fire;
    public static readonly CreatureElement _w = CreatureElement.Water;
    public static readonly CreatureElement _v = CreatureElement.Wind;
    public static readonly CreatureElement _p = CreatureElement.Plant;
    public static readonly CreatureElement _t = CreatureElement.Earth;
    public static readonly CreatureElement _s = CreatureElement.Stone;
    public static readonly CreatureElement _l = CreatureElement.Light;
    public static readonly TechniqueKind _b = TechniqueKind.Basic;
    public static readonly TechniqueKind _k = TechniqueKind.Strike;
    public static readonly TechniqueKind _a = TechniqueKind.Area;
    public static readonly TechniqueKind _c = TechniqueKind.Charge;
    public static readonly TechniqueKind _j = TechniqueKind.AtPlayer;
    public static readonly DartList<Technique> All = DartList<Technique>.Unmodifiable(new Technique[]
    {
        new Technique("chispa", "Chispa", _f, _b),
        new Technique("llamarada", "Llamarada", _f, _k),
        new Technique("anillo_fuego", "Anillo de fuego", _f, _a),
        new Technique("carga_ignea", "Carga ígnea", _f, _c),
        new Technique("brasa_lanzada", "Brasa lanzada", _f, _j),
        new Technique("salpicon", "Salpicón", _w, _b),
        new Technique("chorro", "Chorro", _w, _k),
        new Technique("oleada", "Oleada", _w, _a),
        new Technique("marea_embiste", "Marea que embiste", _w, _c),
        new Technique("geiser", "Géiser", _w, _j),
        new Technique("soplo", "Soplo", _v, _b),
        new Technique("cuchilla_aire", "Cuchilla de aire", _v, _k),
        new Technique("remolino", "Remolino", _v, _a),
        new Technique("picada", "Picada", _v, _c),
        new Technique("rafaga_baja", "Ráfaga baja", _v, _j),
        new Technique("hojarasca", "Hojarasca", _p, _b),
        new Technique("latigo_liana", "Látigo de liana", _p, _k),
        new Technique("nube_esporas", "Nube de esporas", _p, _a),
        new Technique("raiz_embiste", "Raíz que embiste", _p, _c),
        new Technique("semilla_salta", "Semilla saltarina", _p, _j),
        new Technique("terron", "Terrón", _t, _b),
        new Technique("zarpazo_barro", "Zarpazo de barro", _t, _k),
        new Technique("temblor", "Temblor", _t, _a),
        new Technique("avalancha", "Avalancha", _t, _c),
        new Technique("pisoton", "Pisotón", _t, _j),
        new Technique("guijarro", "Guijarro", _s, _b),
        new Technique("puno_roca", "Puño de roca", _s, _k),
        new Technique("lluvia_piedras", "Lluvia de piedras", _s, _a),
        new Technique("cabezazo", "Cabezazo de piedra", _s, _c),
        new Technique("roca_lanzada", "Roca lanzada", _s, _j),
        new Technique("destello", "Destello", _l, _b),
        new Technique("rayo_luz", "Rayo de luz", _l, _k),
        new Technique("aurora", "Aurora", _l, _a),
        new Technique("lanza_luz", "Lanza de luz", _l, _c),
        new Technique("fogonazo", "Fogonazo", _l, _j),
    });
    public static readonly DartMap<string, Technique> _byId = D.Build(new DartMap<string, Technique>(), l12_ =>
    {
        foreach (var t in All)
        {
            l12_[t.Id] = t;
        }
    });

    public static Technique ById(string id)
    {
        return _byId[id];
    }

    /// <summary>Las de [element] en orden de aprendizaje (sin la del jugador).</summary>
    public static DartList<Technique> OfElement(CreatureElement element)
    {
        return D.Build(new DartList<Technique>(), l13_ =>
        {
            foreach (var t in All)
            {
                if ((t.Element == element) && (t.Kind != TechniqueKind.AtPlayer))
                {
                    l13_.Add(t);
                }
            }
        });
    }

    /// <summary>La técnica «al jugador» de [element].</summary>
    public static Technique AtPlayer(CreatureElement element)
    {
        return All.FirstWhere((Technique t) => (t.Element == element) && (t.Kind == TechniqueKind.AtPlayer));
    }

    /// <summary>
    /// Las que sabe una criatura de estos [elements] a [level], en orden de
    /// aprendizaje (la básica del primer elemento siempre primero).
    /// </summary>
    public static DartList<Technique> Known(DartList<CreatureElement> elements, long level)
    {
        DartList<Technique> @out = new DartList<Technique>();
        foreach (var kind in DartList<TechniqueKind>.Of(new TechniqueKind[] { _b, _k, _a, _c }))
        {
            foreach (var e in elements)
            {
                var t = OfElement(e).FirstWhere((Technique t2) => t2.Kind == kind);
                if (t.Level <= level)
                {
                    @out.Add(t);
                }
            }
        }
        return @out;
    }

    /// <summary>
    /// Las cuatro que lleva (las cuatro últimas aprendidas, con la básica
    /// del primer elemento siempre dentro).
    /// </summary>
    public static DartList<Technique> Loadout(DartList<CreatureElement> elements, long level)
    {
        var k = Known(elements, level);
        if (k.Length <= 4)
        {
            return k;
        }
        var basic = ((Technique)(object)k.First);
        var rest = k.Sublist(k.Length - 3);
        return D.Build(new DartList<Technique>(), l14_ =>
        {
            l14_.Add(basic);
            l14_.AddAll(rest);
        });
    }
}
