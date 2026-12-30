// Traducido de features/creatures/presentation/codice_photo.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// `--foto-codice &lt;carpeta&gt;` (`codice_v2.md` §7): con el mundo cargado,
/// cumple unas tareas del Códice (cruza los hitos de 5 y 20), muestra las
/// pistas y abre el libro en el Códice y en el Diario. Anuncia cada vista
/// en `estado.txt` para la captura de afuera.
/// </summary>
public static partial class CodicePhoto
{
    /// <summary>Carpeta (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static CreatureController Creatures;
    public static CodexHintsController Hints;
    /// <summary>El mundo lo pone a true cuando ya cargó los sombreadores.</summary>
    public static System.Func<bool> Ready;

    public static void Start()
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        double clock = 0.0;
        double at = 0.0;
        long step = 0;
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 100L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            clock += D.Clamp((double)(now.Difference(last).InMicroseconds / 1e6), 0.0, 0.5);
            last = now;
            var c = Creatures;
            var h = Hints;
            if ((c is null) || (h is null) || (!((Ready is { } t1_ ? t1_() : default(bool?)) ?? false)))
            {
                clock = 0.0;
                return;
            }
            if (clock - at < 4L)
            {
                return;
            }
            at = clock;
            switch (step++)
            {
                case 0:
                    if (clock < 16L)
                    {
                        step = 0L;
                        // que el mundo se asiente
                        return;
                    }
                    // Unas especies vistas cerca y 22 tareas (hitos de 5 y 20).
                    var me = c.Game.LocalState.Active.Position;
                    long n = 0;
                    foreach (var s in CreatureFamilyLib.CodexSpecies)
                    {
                        if ((!s.Implemented) || n >= 22)
                        {
                            continue;
                        }
                        c.Codex.MarkSeen(s.Number, at: DartList<double>.Of(new double[] { me.X, me.Y, me.Z }));
                        foreach (var task in CodexResearch.TasksOf(s).Take(2L))
                        {
                            if (n++ >= 22)
                            {
                                break;
                            }
                            c.ResearchTask(s.Number, task);
                        }
                    }
                    h.FinishSurvey();
                    h.Refresh();
                    break;
                case 1:
                    _write(d, "estado.txt", "1_pistas");
                    break;
                case 2:
                    c.CodexPage.Value = 1L;
                    if (!((bool)(object)c.CodexOpen.Value))
                    {
                        c.ToggleCodex();
                    }
                    c.CodexPage.Value = 1L;
                    break;
                case 3:
                    _write(d, "estado.txt", "2_codice");
                    break;
                case 4:
                    c.CodexPage.Value = 2L;
                    break;
                case 5:
                    _write(d, "estado.txt", "3_diario");
                    break;
                default:
                    _write(d, "estado.txt", "fin");
                    t.Cancel();
                    break;
            }
        });
    }

    public static void _write(string dir, string name, string text)
    {
        try
        {
            new DartDirectory(dir).CreateSync(recursive: true);
            new DartFile($"{dir}{DartPlatform.PathSeparator}{name}").WriteAsStringSync(text);
        }
        catch (System.Exception _)
        {
        }
    }
}
