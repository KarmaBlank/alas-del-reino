import 'package:alas_del_reino/features/world/domain/frame_cadence.dart';
import 'package:flutter_test/flutter_test.dart';

CadenceFrame _f(int vsync, {int lag = 500, int build = 8000, int raster = 3000}) =>
    (
      vsync: vsync,
      buildStart: vsync + lag,
      buildEnd: vsync + lag + build,
      rasterStart: vsync + lag + build,
      rasterEnd: vsync + lag + build + raster,
    );

void main() {
  test('vsync parejo: todo en 16,7 ms', () {
    final c = FrameCadence([for (var i = 0; i < 100; i++) _f(i * 16667)]);
    expect(c.vsync, hasLength(99));
    expect(FrameCadence.pct(c.vsync, 0.95), closeTo(16.667, 0.01));
    expect(FrameCadence.pct(c.raster, 0.99), closeTo(16.667, 0.01));
    expect(FrameCadence.pct(c.lag, 0.5), closeTo(0.5, 1e-9));
    expect(FrameCadence.histogram(c.vsync)[1], 99);
  });

  test('un build que arranca tarde mueve el fin del raster, no el vsync', () {
    final frames = [
      for (var i = 0; i < 100; i++) _f(i * 16667, lag: i == 50 ? 4000 : 500),
    ];
    final c = FrameCadence(frames);
    expect(FrameCadence.pct(c.vsync, 1), closeTo(16.667, 0.01));
    expect(c.raster.where((v) => v > 20), hasLength(1));
    expect(c.raster.where((v) => v < 14), hasLength(1));
  });

  test('histograma: tramos y sobre 25', () {
    expect(FrameCadence.histogram([10, 16, 17.3, 18, 22, 30, 40]),
        [1, 1, 1, 1, 1, 1, 1]);
    expect(FrameCadence.describe([16.7, 26, 40]), contains('2 sobre 25 ms'));
    expect(FrameCadence([]).toJson()['vsync'], isA<Map<String, Object>>());
  });
}
