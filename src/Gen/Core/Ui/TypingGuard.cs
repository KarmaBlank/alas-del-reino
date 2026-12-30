// Traducido de core/ui/typing_guard.dart.
#nullable disable
namespace Worldloom.Core.Ui;


/// <summary>
/// Si se está escribiendo en un campo de texto (un buscador, el nombre de
/// la sala…): mientras tanto las teclas no mueven al viajero ni disparan
/// atajos (`inventario.md` §2.1). El foco de un campo es el Focus de
/// adentro de su EditableText: se busca hacia arriba. [except] es el foco
/// del juego, que nunca cuenta como campo.
/// </summary>
public static partial class TypingGuard
{

    public static FocusNode TypingIn(FocusNode except = null)
    {
        var f = FocusManager.Instance.PrimaryFocus;
        var ctx = (f is { } t1_ ? t1_.Context : default(BuildContext));
        if ((f is null) || (f == except) || (ctx is null))
        {
            return null;
        }
        bool inField = (ctx.Widget is EditableText) || (ctx.FindAncestorWidgetOfExactType<EditableText>() is not null);
        return inField ? (FocusNode)(f) : (FocusNode)(null);
    }
}
