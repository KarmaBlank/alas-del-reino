// Worldloom.
import 'package:vector_math/vector_math.dart';

/// Tells which boxes something opaque hides from the camera, so the color and
/// depth passes of screen views skip them. Shadows and reflections ignore it:
/// what the camera cannot see can still cast or reflect.
///
/// Answers hold for every eye [accepts] takes, so an item asks once per
/// [version] and keeps the answer, instead of once per frame and pass.
abstract class Occlusion {
  /// The one in use, or null.
  static Occlusion? active;

  /// Off draws everything, to compare.
  static bool enabled = true;

  /// [active] if it can answer for a view from [eye], or null.
  static Occlusion? forEye(Vector3 eye, {required bool primaryView}) {
    final o = active;
    return primaryView && enabled && o != null && o.accepts(eye) ? o : null;
  }

  /// Changes whenever an answer could.
  int get version;

  bool accepts(Vector3 eye);

  /// Whether the world box is hidden, whole, from every accepted eye.
  bool hides(double x0, double y0, double z0, double x1, double y1, double z1);

  /// Whether [count] more boxes may be asked about in this frame; [granted]
  /// keeps the last reply. What is not asked about keeps its answer while
  /// [stillHolds], and is drawn otherwise.
  bool spend(int count);
  bool get granted;

  /// Whether answers from [version] are still true for the current eye.
  bool stillHolds(int version);
}
