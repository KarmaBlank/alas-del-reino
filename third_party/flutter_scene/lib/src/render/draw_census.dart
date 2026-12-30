import 'package:flutter_scene/src/node.dart';
import 'package:flutter_scene/src/render/render_scene.dart';

/// Worldloom, tests only: what each branch of the scene costs the CPU to draw,
/// pass by pass. Off unless [on]; the passes then time every draw they encode.
abstract final class DrawCensus {
  static bool on = false;
  static int frames = 0;
  static final Map<String, List<int>> _rows = {};
  static final Stopwatch _watch = Stopwatch()..start();

  static int start() => _watch.elapsedMicroseconds;

  /// Charges the draw begun at [since] to [item], [merged] items in one.
  static void end(int since, String pass, RenderItem item, {int merged = 1}) {
    final row = _rows['$pass;${item.tag ?? '(sin nombre)'}'] ??= [0, 0, 0, 0, 0];
    row[0]++;
    row[1] += merged;
    final copies = item.visibleInstanceIndices?.length ??
        item.instanceTransforms?.length ??
        merged;
    row[2] += copies;
    row[4] += copies * item.geometry.deviceVertexCount;
    row[3] += _watch.elapsedMicroseconds - since;
  }

  /// The branch under the root and the node's own name, digits dropped.
  static String nameOf(Node node) {
    var top = node;
    for (var p = node.parent; p != null && p.parent != null; p = p.parent) {
      top = p;
    }
    final own = node.name.replaceAll(RegExp(r'[0-9]+'), '');
    return identical(top, node) ? top.name : '${top.name}/$own';
  }

  /// `pass;branch;draws;items;instances;us;vertices`, means per frame, dearest first.
  /// Starts over.
  static String take() {
    final n = frames == 0 ? 1 : frames;
    final rows = _rows.entries.toList()
      ..sort((a, b) => b.value[3].compareTo(a.value[3]));
    final out = StringBuffer('pasada;rama;dibujos;mallas;copias;us;vertices\n');
    for (final r in rows) {
      out.writeln([r.key, for (final v in r.value) (v / n).toStringAsFixed(1)]
          .join(';'));
    }
    _rows.clear();
    frames = 0;
    return out.toString();
  }
}
