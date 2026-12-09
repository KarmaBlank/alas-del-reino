/// Qué hace la E (`recursos.md` §5.1, `mount.md` §15). El aviso de abajo
/// y la tecla usan esta misma regla: lo que dice el aviso es lo que hace
/// la E; si la E no puede hacer nada, no sale aviso de E.
///
/// Montar no tiene regla aparte por cercanía (`mount.md` §15.7): el ave y
/// la compañera son objetivos más, y solo se montan si están bajo el
/// punto de mira ([focus]).
enum InteractChoice {
  /// Lo que tienes enfrente y al alcance de la fase 3 (talar, recoger…).
  target,

  /// El objetivo de otro sistema bajo el punto de mira, al alcance (su
  /// acción; montar el ave o la compañera es una de estas).
  focus,

  /// Algo delante pero lejos («acércate»): la E no hace nada, y tampoco
  /// llama al ave (`mount.md` §15).
  approach,

  /// Nada a mano: la E llama al ave si está lejos (o no hace nada).
  call,
}

/// La regla, en orden: lo de enfrente al alcance, luego «acércate»,
/// luego llamar.
InteractChoice interactChoice({
  required bool hasTarget,
  required bool hasFocus,
  required bool focusInReach,
}) {
  if (hasTarget) return InteractChoice.target;
  if (hasFocus && focusInReach) return InteractChoice.focus;
  if (hasFocus) return InteractChoice.approach;
  return InteractChoice.call;
}
