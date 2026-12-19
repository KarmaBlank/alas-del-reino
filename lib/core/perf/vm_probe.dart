import 'dart:async';
import 'dart:convert';
import 'dart:developer';
import 'dart:io';
import 'dart:isolate';

/// Solo en build profile (`rendimiento.md` §9.6.1): pregunta al servicio
/// de la VM por cada GC (cuánto tardó, generación nueva o vieja, cuánto
/// queda usado y externo) y, cada [period], qué clases se asignaron
/// más. Escribe `gc_vm.txt` y `asignado.txt` en [dir]. En release no
/// hay servicio y no hace nada.
abstract final class VmProbe {
  static Future<void> start(String dir,
      {Duration period = const Duration(seconds: 30)}) async {
    try {
      var info = await Service.getInfo();
      if (info.serverWebSocketUri == null) {
        info = await Service.controlWebServer(enable: true);
      }
      final uri = info.serverWebSocketUri;
      final iso = Service.getIsolateId(Isolate.current);
      if (uri == null || iso == null) return;
      final ws = await WebSocket.connect(uri.toString());
      final sep = Platform.pathSeparator;
      final gcOut = File('$dir${sep}gc_vm.txt');
      final allocOut = File('$dir${sep}asignado.txt');
      final clock = Stopwatch()..start();
      String t() =>
          't=${(clock.elapsedMilliseconds / 60000).toStringAsFixed(2)}min';
      var id = 0;
      final waiting = <int, Completer<Map<String, Object?>>>{};
      Future<Map<String, Object?>> call(String method,
          [Map<String, Object?> params = const {}]) {
        final n = ++id;
        final c = Completer<Map<String, Object?>>();
        waiting[n] = c;
        ws.add(jsonEncode(
            {'jsonrpc': '2.0', 'id': '$n', 'method': method, 'params': params}));
        return c.future;
      }

      double oldTime = -1, newTime = -1;
      int oldCount = -1;
      ws.listen((raw) {
        final m = jsonDecode(raw as String) as Map<String, Object?>;
        final rid = m['id'];
        if (rid != null) {
          waiting.remove(int.parse('$rid'))
              ?.complete((m['result'] as Map?)?.cast<String, Object?>() ?? {});
          return;
        }
        final p = (m['params'] as Map?)?.cast<String, Object?>();
        final e = (p?['event'] as Map?)?.cast<String, Object?>();
        if (e == null || e['kind'] != 'GC') return;
        final o = (e['old'] as Map).cast<String, Object?>();
        final nw = (e['new'] as Map).cast<String, Object?>();
        final ot = (o['time'] as num).toDouble();
        final nt = (nw['time'] as num).toDouble();
        final oc = (o['collections'] as num).toInt();
        if (oldTime >= 0) {
          final dOld = (ot - oldTime) * 1000, dNew = (nt - newTime) * 1000;
          final major = oc != oldCount;
          if (major || dNew > 20) {
            gcOut.writeAsStringSync(
                '${t()} ${major ? 'VIEJA' : 'nueva'} '
                'vieja=${dOld.toStringAsFixed(0)}ms '
                'nueva=${dNew.toStringAsFixed(0)}ms '
                'usadaVieja=${((o['used'] as num) / 1048576).round()}MB '
                'capVieja=${((o['capacity'] as num) / 1048576).round()}MB '
                'externa=${((o['external'] as num) / 1048576).round()}MB '
                'razon=${e['reason'] ?? '?'}\n',
                mode: FileMode.append);
          }
        }
        oldTime = ot;
        newTime = nt;
        oldCount = oc;
      });
      await call('streamListen', {'streamId': 'GC'});
      await call('getAllocationProfile', {'isolateId': iso, 'reset': true});
      Timer.periodic(period, (_) async {
        final r = await call(
            'getAllocationProfile', {'isolateId': iso, 'reset': true});
        final members = ((r['members'] as List?) ?? const [])
            .cast<Map>()
            .map((m) => m.cast<String, Object?>())
            .toList()
          ..sort((a, b) => ((b['accumulatedSize'] as num?) ?? 0)
              .compareTo((a['accumulatedSize'] as num?) ?? 0));
        final total = members.fold<num>(
            0, (s, m) => s + ((m['accumulatedSize'] as num?) ?? 0));
        allocOut.writeAsStringSync(
            '${t()} total=${(total / 1048576).round()}MB | '
            '${members.take(14).map((m) => '${((m['class'] as Map?)?['name']) ?? '?'}=${(((m['accumulatedSize'] as num?) ?? 0) / 1048576).toStringAsFixed(1)}').join(' ')}\n',
            mode: FileMode.append);
      });
    } catch (e) {
      try {
        File('$dir${Platform.pathSeparator}gc_vm.txt')
            .writeAsStringSync('error: $e\n', mode: FileMode.append);
      } catch (_) {}
    }
  }
}
