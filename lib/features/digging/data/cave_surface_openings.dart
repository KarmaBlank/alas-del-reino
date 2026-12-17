import '../../planet/domain/planet_config.dart';
import '../../planet/domain/surface_openings.dart';
import '../domain/cave_surface.dart';
import 'cave_v3_switch.dart';

/// Las bocas y barrancos de las cuevas de [config] como
/// [SurfaceOpenings] (para no poner vegetación sobre ellas): el
/// [CaveSurface] de [caveSurfaceOf], uno por isolate. Sin lo picado por
/// el jugador (eso lo esconde el dibujo, `picar.md` §1).
SurfaceOpenings caveOpeningsOf(PlanetConfig config) =>
    CaveSurfaceOpenings(caveSurfaceOf(config));

class CaveSurfaceOpenings implements SurfaceOpenings {
  CaveSurfaceOpenings(this.surface);
  final CaveSurface surface;

  // [CaveSurface] no tiene todavía una pregunta de «algo cerca» que vea
  // también los barrancos: se pregunta [openAt] en cada punto (lejos de
  // todo es una búsqueda en su índice).
  @override
  bool anyNear(double x, double y, double z, double reach) => true;

  @override
  bool openAt(double x, double y, double z, double ground) =>
      surface.openAt(x, y, z, ground);
}
