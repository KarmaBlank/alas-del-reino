import 'dart:typed_data';
import 'dart:ui' as ui;

import 'package:alas_del_reino/core/ui/hud_icons.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';

/// Íconos del HUD (`docs/specs/iconografia.md` §6).
void main() {
  Future<Uint8List> render(HudIcon icon, int s, {bool mono = false}) async {
    final rec = ui.PictureRecorder();
    // Con margen alrededor: lo que caiga afuera de la caja se cuenta.
    paintHudIcon(Canvas(rec), icon, Rect.fromLTWH(s / 2, s / 2, s.toDouble(), s.toDouble()),
        mono: mono);
    final img = await rec.endRecording().toImage(s * 2, s * 2);
    final data = await img.toByteData(format: ui.ImageByteFormat.rawRgba);
    return data!.buffer.asUint8List();
  }

  testWidgets('cada ícono pinta dentro de su caja, ni muy chico ni lleno, y distinto',
      (tester) async {
    await tester.runAsync(() async {
      const s = 48;
      final masks = <HudIcon, List<bool>>{};
      for (final mono in [false, true]) {
        for (final icon in HudIcon.values) {
          final px = await render(icon, s, mono: mono);
          var inside = 0, outside = 0;
          final mask = <bool>[];
          for (var y = 0; y < 2 * s; y++) {
            for (var x = 0; x < 2 * s; x++) {
              final on = px[(y * 2 * s + x) * 4 + 3] > 127;
              final inBox = x >= s / 2 && x < 1.5 * s && y >= s / 2 && y < 1.5 * s;
              if (on && inBox) inside++;
              if (on && !inBox) outside++;
              if (inBox) mask.add(on);
            }
          }
          expect(outside, 0, reason: '${icon.name} se sale de la caja');
          expect(inside / (s * s), inInclusiveRange(0.25, 0.8), reason: icon.name);
          if (!mono) masks[icon] = mask;
        }
      }
      // Siluetas distintas (R5: la forma sola dice qué es).
      for (final a in HudIcon.values) {
        for (final b in HudIcon.values) {
          if (a.index >= b.index) continue;
          var diff = 0, union = 0;
          for (var i = 0; i < s * s; i++) {
            if (masks[a]![i] != masks[b]![i]) diff++;
            if (masks[a]![i] || masks[b]![i]) union++;
          }
          // Lo que no comparten, sobre lo que cubren entre los dos. El par
          // más cercano es vida y armadura (13 %: muesca del corazón contra
          // hombros rectos del escudo).
          expect(diff / union, greaterThan(0.1), reason: '${a.name} y ${b.name}');
        }
      }
    });
  });
}
