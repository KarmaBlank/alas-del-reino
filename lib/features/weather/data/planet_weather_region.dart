import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_sampler.dart';
import '../domain/weather_field.dart';

/// El planeta visto por el clima (`clima.md` §2): humedad y temperatura
/// de los ruidos climáticos del generador. El mar abierto es húmedo; los
/// desiertos, secos. Se guarda por zonas de [_grid] u: los ruidos del
/// clima son enormes y así no se recalculan en cada medida.
class PlanetWeatherRegion implements WeatherRegion {
  PlanetWeatherRegion(this.sampler);

  final TerrainSampler sampler;

  static const _grid = 400.0;
  final Map<int, ({double humidity, double temperature})> _cache = {};

  @override
  ({double humidity, double temperature}) climateAt(Vector3 p) {
    final gx = (p.x / _grid).round(), gy = (p.y / _grid).round();
    final gz = (p.z / _grid).round();
    final key = (gx * 73856093) ^ (gy * 19349663) ^ (gz * 83492791);
    final hit = _cache[key];
    if (hit != null) return hit;
    if (_cache.length > 256) _cache.clear();
    final d = Vector3(gx * _grid, gy * _grid, gz * _grid);
    if (d.length2 < 1) d.setValues(0, 1, 0);
    d.normalize();
    final c = sampler.climate(d.x, d.y, d.z);
    // Continentalidad baja: mar abierto (húmedo, de ahí salen las
    // tormentas). En tierra, la humedad del generador (−1..1 → 0..1).
    final sea = _smooth(-0.05, -0.3, c.continentalness);
    final land = ((c.humidity.clamp(-1.0, 1.0) + 1) * 0.5);
    final out = (
      humidity: land + (0.85 - land) * sea,
      temperature: c.temperature.clamp(-1.0, 1.0),
    );
    return _cache[key] = out;
  }

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
