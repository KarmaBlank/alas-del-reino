/// La tierra mojada donde se echó un balde (`water.md` §12.12): el agua
/// de celdas se escurre o se seca en segundos, pero el suelo queda oscuro
/// un rato más y se aclara de a poco (se absorbe). Dart puro.
class WetPatch {
  WetPatch(this.born);

  /// Cuándo cayó el agua (s del reloj del agua).
  final double born;

  /// Cuándo se vio agua de celdas por última vez encima (null: aún no se
  /// miró). Mientras haya agua, la mancha no se aclara.
  double? wetAt;

  /// Lo que tarda en crecer hasta su tamaño (s), su radio al nacer y el
  /// final (u).
  static const growTime = 2.5, startRadius = 0.35, fullRadius = 0.95;

  /// Lo que tarda en secarse después de que ya no hay agua encima (s).
  static const dryTime = 25.0;

  /// Lo oscura que queda (alfa de la mancha).
  static const darkness = 0.42;

  /// Tope de manchas a la vez (la más vieja se va).
  static const maxPatches = 24;

  /// El radio a [now] (crece rápido al principio: el charco se abre).
  double radius(double now) {
    final k = ((now - born) / growTime).clamp(0.0, 1.0);
    final e = 1 - (1 - k) * (1 - k);
    return startRadius + (fullRadius - startRadius) * e;
  }

  /// Lo oscura a [now]: entra en 0,2 s y se aclara en [dryTime] s desde
  /// que se fue el agua.
  double alpha(double now) {
    final enter = ((now - born) / 0.2).clamp(0.0, 1.0);
    final since = now - (wetAt ?? born);
    final dry = 1 - (since / dryTime).clamp(0.0, 1.0);
    return darkness * enter * dry * dry;
  }

  /// Ya se secó (se puede soltar).
  bool done(double now) => now - born > 0.3 && alpha(now) <= 0.002;
}
