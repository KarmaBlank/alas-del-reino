import 'dart:io';

import 'package:flutter_scene/scene.dart';

/// Con `ALAS_RAMAS` y `--medir` (`rendimiento.md` §4.9): cuántas instancias
/// rehace el motor en cada cuadro, por capa. Cuando cambia una instancia, el
/// motor rehace los datos de toda su malla. Deja una fila por cuadro en
/// `perf_cuadros.csv` para cruzarlo con lo que tardó.
class InstanceChurn {
  final Map<InstancedMesh, ({String layer, int revision})> _seen = {};
  final Set<String> _layers = {};
  final List<(double, double, double, double, Map<String, int>)> _rows = [];
  int _frame = 0;

  /// Las mallas que cambiaron desde el cuadro anterior: instancias por capa.
  Map<String, int> scan(Scene scene) {
    if (_frame++ % 30 == 0) {
      void walk(Node n, String layer, int depth) {
        final m = n.getComponent<InstancedMeshComponent>()?.instancedMesh;
        if (m != null && !_seen.containsKey(m)) {
          // ignore: invalid_use_of_internal_member
          _seen[m] = (layer: layer, revision: m.revision);
          _layers.add(layer);
        }
        for (final c in n.children) {
          walk(c, depth == 0 ? '$layer/${c.name}' : layer, depth + 1);
        }
      }

      for (final top in scene.root.children) {
        if (top.name == 'criatura') continue;
        walk(top, top.name, top.name == 'scenery' ? 0 : 1);
      }
    }
    final out = <String, int>{};
    for (final e in _seen.entries) {
      // ignore: invalid_use_of_internal_member
      final r = e.key.revision;
      if (r == e.value.revision) continue;
      _seen[e.key] = (layer: e.value.layer, revision: r);
      out[e.value.layer] = (out[e.value.layer] ?? 0) + e.key.instanceCount;
    }
    return out;
  }

  void row(double frame, double tick, double render, double passes,
          Map<String, int> churn) =>
      _rows.add((frame, tick, render, passes, churn));

  void write() {
    final names = _layers.toList()..sort();
    final out = StringBuffer('cuadro;tick;render;pases;${names.join(';')}\n');
    for (final (f, t, r, p, c) in _rows) {
      out.writeln([f, t, r, p, for (final n in names) c[n] ?? 0].join(';'));
    }
    File('perf_cuadros.csv').writeAsStringSync('$out');
  }
}
