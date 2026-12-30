// Traducido de features/guide/domain/guide.dart.
#nullable disable
namespace Worldloom.Features.Guide.Domain;


/// <summary>
/// Lo que el inicio necesita saber del juego para ver si cumpliste un
/// paso (`guia.md` §2). Lo arma la presentación; aquí no se toca el mundo.
/// </summary>
public partial class GuideSnapshot
{
    /// <summary>Unidades caminadas a pie.</summary>
    public readonly double Walked;
    /// <summary>Cuántos objetos llevas y si ya abriste la mochila.</summary>
    public readonly long Items;
    public readonly bool BagOpened;
    /// <summary>Ya hizo una herramienta o una fogata: sabe recoger y fabricar.</summary>
    public readonly bool Settled;

    public GuideSnapshot(double walked = 0.0, long items = 0, bool bagOpened = false, bool settled = false)
    {
        this.Walked = walked;
        this.Items = items;
        this.BagOpened = bagOpened;
        this.Settled = settled;
    }
}

/// <summary>
/// Un paso del inicio: qué hacer, con qué teclas y cuándo se da por
/// hecho. [id] es lo que se guarda (el orden puede cambiar).
/// </summary>
public partial class GuideStep
{
    public readonly string Id;
    public readonly string Title;
    public readonly string Body;
    public readonly string Keys;
    public readonly System.Func<GuideSnapshot, bool> Done;

    public GuideStep(string id, string title, string body, string keys, System.Func<GuideSnapshot, bool> done)
    {
        this.Id = id;
        this.Title = title;
        this.Body = body;
        this.Keys = keys;
        this.Done = done;
    }
}

/// <summary>El avance por los pasos. [index] == número de pasos: guía terminada.</summary>
public partial class Guide
{
    /// <summary>
    /// A cuánto del armero aparece el circuito (u) y a cuánto se esconde:
    /// antes de elegir arma y después (los muñecos y la línea de tiro).
    /// </summary>
    public const double CourseNear = 9.0;
    /// <summary>
    /// A cuánto del armero aparece el circuito (u) y a cuánto se esconde:
    /// antes de elegir arma y después (los muñecos y la línea de tiro).
    /// </summary>
    public const double CourseFar = 14.0;
    /// <summary>
    /// A cuánto del armero aparece el circuito (u) y a cuánto se esconde:
    /// antes de elegir arma y después (los muñecos y la línea de tiro).
    /// </summary>
    public const double CourseFarArmed = 35.0;
    /// <summary>Id guardado cuando la guía terminó.</summary>
    public const string Fin = "fin";
    /// <summary>Cuántos pasos tenía la guía antes de guardar ids (2026-12-06).</summary>
    public const long LegacyLength = 9;
    public readonly DartList<GuideStep> Steps;
    public long Index;
    public bool Hidden;
    /// <summary>
    /// El circuito de combate (`tutorial_combate.md`): no es un paso, sale
    /// al acercarte al claro (`guia.md` §2.2).
    /// </summary>
    public readonly CombatCourse Course;
    /// <summary>Los avisos de primera vez (`guia.md` §2.1).</summary>
    public readonly FirstTips Tips;
    /// <summary>Estás en el claro de práctica (lo dice [PracticeController]).</summary>
    public bool NearClearing = false;

    public Guide(long index = 0, bool hidden = false, DartList<GuideStep> steps = null, CombatCourse course = null, FirstTips tips = null)
    {
        this.Index = index;
        this.Hidden = hidden;
        this.Steps = steps ?? GuideLib.GuideSteps;
        this.Course = course ?? new CombatCourse();
        this.Tips = tips ?? new FirstTips();
    }

    /// <summary>Se está en el circuito ahora.</summary>
    public bool InCourse
    {
        get => NearClearing && Course.Active;
    }

    /// <summary>
    /// Entra o sale del claro con histéresis; [distance] al armero (null:
    /// sin claro o montado). Devuelve si cambió.
    /// </summary>
    public bool Approach(double? distance)
    {
        double limit = (!NearClearing) ? CourseNear : (Course.Style is null) ? CourseFar : CourseFarArmed;
        bool near = (distance is not null) && distance.Value < limit;
        if (near == NearClearing)
        {
            return false;
        }
        NearClearing = near;
        return true;
    }

    public bool Finished
    {
        get => Index >= Steps.Length;
    }

    public GuideStep Current
    {
        get => Finished ? (GuideStep)(null) : (GuideStep)(Steps[Index]);
    }

    /// <summary>
    /// Avanza por todos los pasos que ya están hechos. Devuelve si cambió
    /// el paso.
    /// </summary>
    public bool Update(GuideSnapshot s)
    {
        long from = Index;
        while ((!Finished) && Steps[Index].Done(s))
        {
            Index++;
        }
        return Index != from;
    }

    /// <summary>Se guarda el **id** del paso (el orden cambió el 2026-12-07).</summary>
    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "paso", Index },
            { "id", (Current is { } t1_ ? t1_.Id : default(string)) ?? Fin },
            { "oculta", Hidden },
            { "combate", Course.ToJson() },
            { "avisos", Tips.Seen.ToList() },
        };
    }

    public static Guide FromJson(DartMap<string, object> j)
    {
        bool hidden = D.Eq(j["oculta"], true);
        var id = j["id"];
        long index = default;
        if (id is string)
        {
            if (((string)id) == Fin)
            {
                index = GuideLib.GuideSteps.Length;
            }
            else
            {
                // Los 13 pasos de antes del 2026-12-28 (`guia.md` §2): el circuito
                // iba segundo; los que ya no existen venían al final.
                long i = GuideLib.GuideSteps.IndexWhere((GuideStep s) => s.Id == ((((string)id) == "combate") ? "recoge" : ((string)id)));
                index = (i < 0) ? GuideLib.GuideSteps.Length : i;
            }
        }
        else
        {
            // Guardado viejo (solo el número, con el orden de antes): si la había
            // terminado sigue terminada; si no, vuelve al principio y [update]
            // salta sola lo que ya está hecho.
            long old = ((D.NumOrNull(j["paso"])) is { } t2_ ? D.ToInt(t2_) : default(long?)) ?? 0;
            index = (old >= LegacyLength) ? GuideLib.GuideSteps.Length : 0L;
        }
        // Sin `combate`: si aún no pasó del principio, el circuito entero; si
        // no, es un guardado viejo (`tutorial_combate.md` §5).
        var c = j["combate"];
        var seen = j["avisos"];
        return new Guide(index: index, hidden: hidden, course: CombatCourse.FromJson((D.IsMap(c)) ? (DartMap<string, object>)(D.AsMap<string, object>(c)) : (DartMap<string, object>)(null), fresh: index <= 1), tips: new FirstTips(seen: (D.IsList(seen)) ? (DartSet<string>)(D.Build(new DartSet<string>(), l3_ =>
        {
            l3_.AddAll(D.WhereType<string>(D.AsList<object>(seen)));
        })) : (DartSet<string>)(null), prime: !(D.IsList(seen))));
    }
}
public static partial class GuideLib
{
    /// <summary>
    /// Los dos pasos rápidos de `guia.md` §2 (dueño, 2026-12-28). Lo demás
    /// lo dicen los avisos de primera vez (`first_tips.dart`).
    /// </summary>
    public static readonly DartList<GuideStep> GuideSteps = DartList<GuideStep>.Of(new GuideStep[]
    {
        new GuideStep("camina", "Camina y mira", "Da unos pasos por el mundo. Ojo: las caídas altas lastiman.", "WASD caminar · Shift correr · Espacio saltar · clic: mirar con el mouse", (GuideSnapshot s) => s.Walked >= 15L),
        new GuideStep("recoge", "Recoge y abre tu mochila", ("Junta ramas, piedras y hierba del suelo. Cada cosa nueva te enseña " + "qué puedes hacer con ella: míralo en la mochila."), "E recoger · mantén E arrancar hierba · Tab mochila y recetas", (GuideSnapshot s) => (s.Items >= 3 && s.BagOpened) || s.Settled),
    });
}
