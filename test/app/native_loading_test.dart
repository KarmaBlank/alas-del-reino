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
    final done = NativeLoading.ready(calm: 2);
    for (var i = 0; i < 4; i++) {
      await tester.pump();
    }
    await done;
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
}
