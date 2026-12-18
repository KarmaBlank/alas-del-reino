import 'dart:convert';
import 'dart:io';

import 'package:alas_del_reino/app/native_loading.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

/// La ventana de carga del runner (`docs/specs/rendimiento.md` §7.0.1).
void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  const channel = MethodChannel('worldloom/carga');
  final calls = <MethodCall>[];

  setUp(() {
    calls.clear();
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(channel, (call) async {
      calls.add(call);
      return null;
    });
  });

  tearDown(() {
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(channel, null);
  });

  testWidgets('manda cada etapa una vez y «listo» una sola vez, al final',
      (tester) async {
    NativeLoading.stage('Levantando montañas…');
    NativeLoading.stage('Levantando montañas…');
    NativeLoading.stage('Sembrando el pasto…');
    // `--tiempos-carga`: las etapas de la carga quedan en un JSON.
    final dir = Directory.systemTemp.createTempSync('carga');
    NativeLoading.timesPath = '${dir.path}/tiempos.json';
    final done = NativeLoading.ready(calm: 2, loadTimes: {'terreno': 7});
    for (var i = 0; i < 4; i++) {
      await tester.pump();
    }
    await tester.runAsync(() => done);
    final times = jsonDecode(
            File('${dir.path}/tiempos.json.etapas.json').readAsStringSync())
        as Map<String, dynamic>;
    expect(times['terreno'], 7);
    expect(times, contains('calma'));
    dir.deleteSync(recursive: true);
    await NativeLoading.ready();
    NativeLoading.stage('Tarde: ya cargó');
    await tester.pump();
    if (!Platform.isWindows) {
      expect(calls, isEmpty);
      return;
    }
    expect(calls.map((c) => '${c.method}:${c.arguments}'), [
      'etapa:Levantando montañas…',
      'etapa:Sembrando el pasto…',
      'listo:null',
    ]);
  });

  testWidgets('el cambio de mundo carga en Flutter y no llama al runner',
      (tester) async {
    // El arranque ya mostró el juego.
    await NativeLoading.ready(calm: 1, maxWait: Duration.zero);
    calls.clear();
    NativeLoading.again('Guardando Mi primer mundo…');
    expect(NativeLoading.inFlutter, isTrue);
    expect(NativeLoading.overlay.value, 'Guardando Mi primer mundo…');
    NativeLoading.stage('Levantando montañas…');
    expect(NativeLoading.overlay.value, 'Levantando montañas…');
    final done = NativeLoading.ready(calm: 2);
    for (var i = 0; i < 4; i++) {
      await tester.pump();
    }
    await tester.runAsync(() => done);
    expect(NativeLoading.overlay.value, isNull);
    expect(NativeLoading.inFlutter, isFalse);
    expect(calls, isEmpty);
  });
}
