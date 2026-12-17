/// Dónde algo abrió la superficie natural (las bocas y grietas de las
/// cuevas, `cuevas_v3.md` §5.2): ahí no va pasto, flor, mata, roca ni
/// árbol (`scenery_v2.md` §2, `grass_v2.md`). Puro y determinista por
/// semilla; sirve en los isolates.
abstract interface class SurfaceOpenings {
  /// Si hay alguna abertura a menos de [reach] u de la columna de
  /// (x, y, z) (barato: para descartar de una todo lo lejano).
  bool anyNear(double x, double y, double z, double reach);

  /// Si la superficie está abierta en la columna de (x, y, z) (solo
  /// cuenta la dirección), con [ground] el radio del suelo natural ahí.
  bool openAt(double x, double y, double z, double ground);
}
