/// Cuánto se esconde la hierba con la cámara bajo tierra (`grass_v2.md`,
/// «Bajo tierra»), de 0 (entera) a 1 (sin briznas).
///
/// La hierba vive en la superficie natural y sus briznas son de dos caras;
/// el terreno de arriba, visto desde abajo, no se dibuja (una cara) y la
/// roca sin mallar tampoco. Desde una cueva se veía todo el prado de
/// arriba flotando en lo negro, pegado a las paredes de un pozo
/// (2026-12-16). La hierba se encoge (el mismo fundido que al volar alto)
/// cuando:
///
/// - [deep] (`WorldGame.deepCave`, ya suavizado): hondo en la cueva y con
///   roca encima, lo mismo que pone la cáscara y deja de dibujar la
///   superficie;
/// - [cover] (roca encima, 0..1) a más de [coverFrom]–[coverFull] u bajo el
///   suelo natural ([depth]): una cueva poco honda bajo una entrada;
/// - [depth] pasa de [depthFrom]–[depthFull] u aunque no haya techo: el
///   fondo de un pozo natural (más hondo que todo hoyo del pico, 12 u).
///
/// Un hoyo del pico a cielo abierto (hasta 12 u) o un túnel a menos de
/// [coverFrom] u bajo el suelo conservan la hierba de afuera.
double grassBuried({
  required double deep,
  required double cover,
  required double depth,
}) {
  final roofed = cover.clamp(0.0, 1.0) * _smooth(coverFrom, coverFull, depth);
  final pit = _smooth(depthFrom, depthFull, depth);
  var k = deep.clamp(0.0, 1.0);
  if (roofed > k) k = roofed;
  if (pit > k) k = pit;
  return k;
}

/// Hondura (u bajo el suelo natural) desde la que el techo de roca empieza
/// a esconder la hierba, y donde ya la esconde entera.
const coverFrom = 3.0, coverFull = 8.0;

/// Hondura sin techo desde la que se esconde (pasa el hoyo más hondo del
/// pico, 12 u, `picar.md` §1).
const depthFrom = 14.0, depthFull = 18.0;

double _smooth(double e0, double e1, double x) {
  final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
  return t * t * (3 - 2 * t);
}
