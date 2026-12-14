import 'package:flutter/widgets.dart';

/// Si se está escribiendo en un campo de texto (un buscador, el nombre de
/// la sala…): mientras tanto las teclas no mueven al viajero ni disparan
/// atajos (`inventario.md` §2.1). El foco de un campo es el Focus de
/// adentro de su EditableText: se busca hacia arriba. [except] es el foco
/// del juego, que nunca cuenta como campo.
abstract final class TypingGuard {
  static FocusNode? typingIn({FocusNode? except}) {
    final f = FocusManager.instance.primaryFocus;
    final ctx = f?.context;
    if (f == null || f == except || ctx == null) return null;
    final inField =
        ctx.widget is EditableText ||
        ctx.findAncestorWidgetOfExactType<EditableText>() != null;
    return inField ? f : null;
  }
}
