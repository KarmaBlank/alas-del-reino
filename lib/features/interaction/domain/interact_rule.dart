/// Qué hace la E (`recursos.md` §5.1, `mount.md` §15). El aviso de abajo
/// y la tecla usan esta misma regla: si sale «E Montar», la E monta; si
/// la E no puede hacer nada, no sale aviso de E.
enum InteractChoice {
  /// Lo que tienes enfrente y al alcance de la fase 3 (talar, recoger…).
  target,

  /// El objetivo de otro sistema, al alcance (su acción).
  focus,

  /// El ave al lado y esperando: montarla, aunque no la mires de frente
  /// (es tu montura; no hace falta apuntarle).
  mount,

  /// Algo delante pero lejos («acércate»): la E no hace nada, y tampoco
  /// llama al ave (`mount.md` §15).
  approach,

  /// Nada a mano: la E llama al ave (o no hace nada si no hay ave).
  call,
}

/// La regla, en orden: lo de enfrente al alcance, luego montar si se
/// puede, luego «acércate», luego llamar.
InteractChoice interactChoice({
  required bool hasTarget,
  required bool hasFocus,
  required bool focusInReach,
  required bool canMount,
}) {
  if (hasTarget) return InteractChoice.target;
  if (hasFocus && focusInReach) return InteractChoice.focus;
  if (canMount) return InteractChoice.mount;
  if (hasFocus) return InteractChoice.approach;
  return InteractChoice.call;
}
