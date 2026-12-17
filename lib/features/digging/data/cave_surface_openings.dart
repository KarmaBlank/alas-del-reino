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

  // Una sola pregunta para descartar un objeto o una tesela entera lejos
  // de bocas y barrancos (Recursos, 6331783).
  @override
  bool anyNear(double x, double y, double z, double reach) =>
      surface.anyNear(x, y, z, reach);

  @override
  bool openAt(double x, double y, double z, double ground) =>
      surface.openAt(x, y, z, ground);
}
