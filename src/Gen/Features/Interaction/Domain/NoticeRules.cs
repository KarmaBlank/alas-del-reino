// Traducido de features/interaction/domain/notice_rules.dart.
#nullable disable
namespace Worldloom.Features.Interaction.Domain;


/// <summary>Solo avisos que sirven (`ui.md` R11, §12). Dart puro.</summary>
public static partial class NoticeRules
{
    /// <summary>
    /// Un aviso de arriba igual no vuelve hasta esto después de la última
    /// vez que se pidió (s).
    /// </summary>
    public const double RepeatWindow = 6.0;
    /// <summary>
    /// Lo más larga que puede ser una tecla: lo mismo que `parseKeyHints`
    /// (`ui_components.dart`), para que lo que pinta como tecla y lo que
    /// cuenta como acción no se separen.
    /// </summary>
    public const long MaxKeyLength = 14;
    public static readonly DartRegExp _sep = new DartRegExp("\\s+·\\s+");

    /// <summary>
    /// Si [part] es una acción con su tecla, escrita como en los specs:
    /// la tecla, **dos espacios** y la acción (`'Clic  Talar'`, `'Mantén E
    /// Arrancar'`, `'H  Enlazar'`, `'RT  Golpe'`). Sin los dos espacios es
    /// texto suelto (un estado, un nombre).
    /// </summary>
    public static bool IsAction(string part)
    {
        var p = DartString.TrimLeft(part);
        long i = DartString.IndexOf(p, "  ");
        if (i <= 0 || i > MaxKeyLength)
        {
            return false;
        }
        return DartString.IsNotEmpty(DartString.Trim(DartString.Substring(p, i)));
    }

    /// <summary>
    /// Lo que va bajo la mira: de `'A  ·  B'` quedan solo las partes que
    /// son una acción con su tecla; sin ninguna, nada (null).
    /// </summary>
    public static string Prompt(string text)
    {
        if (text is null)
        {
            return null;
        }
        var kept = D.Build(new DartList<string>(), l1_ =>
        {
            foreach (var p in DartString.Split(DartString.Trim(text), _sep))
            {
                if (IsAction(p))
                {
                    l1_.Add(DartString.Trim(p));
                }
            }
        });
        return kept.IsEmpty ? (string)(null) : (string)(kept.Join("  ·  "));
    }
}

/// <summary>
/// La cuenta de los avisos de arriba (`ui.md` §12, punto 4): el mismo
/// texto no sale otra vez hasta [window] s después del último intento,
/// así que hacer clic en lo mismo una y otra vez no lo repite.
/// </summary>
public partial class NoticeLog
{
    public readonly double Window;
    public readonly DartMap<string, double> _last = new DartMap<string, double>();

    public NoticeLog(double window = 6.0)
    {
        this.Window = window;
    }

    /// <summary>Si [text] puede salir ahora ([now] en s). Siempre anota el intento.</summary>
    public bool Admit(string text, double now)
    {
        double? prev = _last.Get(text);
        _last[text] = now;
        if (_last.Length > 64)
        {
            _last.RemoveWhere((string _1, double t) => now - t > Window);
        }
        return (prev is null) || now - prev.Value > Window;
    }

    public void Clear()
    {
        _last.Clear();
    }
}
