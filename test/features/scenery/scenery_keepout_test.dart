import 'package:alas_del_reino/features/scenery/domain/scenery_keepout.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  test('la cápsula cubre su segmento y su radio, no más', () {
    final k = SceneryKeepout(Vector3(0, 0, 0), Vector3(10, 0, 0), 2);
    expect(k.covers(Vector3(5, 1.9, 0)), isTrue);
    expect(k.covers(Vector3(-1.5, 0, 0)), isTrue);
    expect(k.covers(Vector3(11.9, 0, 0)), isTrue);
    expect(k.covers(Vector3(5, 2.1, 0)), isFalse);
    expect(k.covers(Vector3(12.1, 0, 0)), isFalse);
    expect(SceneryKeepout.any(const [], Vector3.zero()), isFalse);
  });
}
