import 'package:flutter_scene/scene.dart';

/// Cuántos nodos recorre el motor en cada cuadro y cuántos cambiaron de
/// verdad (`rendimiento.md` §10, etapa 0). Se llama en dos cuadros
/// seguidos: el primero anota, el segundo compara.
class NodeCensus {
  final Map<Node, int> _versions = {};
  bool _armed = false;

  /// Por rama: `nodos`, `ocultos` (ellos o un padre), `con-malla`,
  /// `movidos` desde el cuadro anterior. Null en la primera llamada.
  Map<String, Map<String, int>>? step(Scene scene) {
    final out = <String, Map<String, int>>{};
    void walk(Node n, bool shown, Map<String, int> into) {
      final see = shown && n.visible;
      void add(String k) => into[k] = (into[k] ?? 0) + 1;
      // ignore: invalid_use_of_internal_member
      final v = n.worldTransformVersion;
      if (_armed) {
        add('nodos');
        if (!see) add('ocultos');
        if (n.mesh != null || n.getComponent<InstancedMeshComponent>() != null) {
          add('con-malla');
        }
        if (_versions[n] != v) add(see ? 'movidos' : 'movidos-ocultos');
      } else {
        _versions[n] = v;
      }
      for (final c in n.children) {
        walk(c, see, into);
      }
    }

    for (final top in scene.root.children) {
      walk(top, true, out[top.name.isEmpty ? '(sin nombre)' : top.name] ??= {});
    }
    _armed = !_armed;
    if (_armed) return null;
    _versions.clear();
    return out;
  }
}
