import 'package:alas_del_reino/core/ui/hud_icon_sdf.dart';
import 'package:alas_del_reino/core/ui/ui_tokens.dart';
import 'package:flutter_test/flutter_test.dart';

/// Íconos del HUD por SDF (`docs/specs/iconografia.md` §6).
void main() {
  test('las primitivas dan la distancia con signo correcta', () {
    expect(sdCircle(3, 0, 0, 0, 1), closeTo(2, 1e-9));
    expect(sdCircle(0, 0, 0, 0, 1), closeTo(-1, 1e-9));
    // Cápsula pareja: distancia al segmento menos el radio.
    expect(sdTaperedSegment(0, 3, -2, 0, 2, 0, 1, 1), closeTo(2, 1e-9));
    expect(sdTaperedSegment(5, 0, -2, 0, 2, 0, 1, 1), closeTo(2, 1e-9));
    // Elipse: borde exacto en las puntas de los ejes.
    expect(sdEllipse(4, 0, 0, 0, 4, 2, 0), closeTo(0, 1e-9));
    expect(sdEllipse(0, 2, 0, 0, 4, 2, 0), closeTo(0, 1e-9));
    // Corazón: la punta en el origen y adentro arriba.
    expect(sdHeart(0, 0), closeTo(0, 1e-9));
    expect(sdHeart(0, 0.5), lessThan(0));
    // Arco: pasa por sus puntas.
    expect(sdArc(-6, 9.4, -6, 9.4, 0, 3.4, 1.2), closeTo(0, 1e-9));
    expect(opSubtract(-1, -0.5), 0.5);
  });

  test('cada ícono pinta dentro de su caja, ni muy chico ni lleno, y distinto', () {
    const s = 48;
    final masks = <HudIcon, List<bool>>{};
    for (final mono in [false, true]) {
      for (final icon in HudIcon.values) {
        final px = rasterHudIcon(icon, s, mono: mono, ss: 2);
        var on = 0, edge = 0;
        final mask = <bool>[];
        for (var y = 0; y < s; y++) {
          for (var x = 0; x < s; x++) {
            final o = px[(y * s + x) * 4 + 3] > 127;
            mask.add(o);
            if (o) on++;
            // El borde de la caja queda libre: nada se corta.
            if (o && (x == 0 || y == 0 || x == s - 1 || y == s - 1)) edge++;
          }
        }
        expect(edge, 0, reason: '${icon.name} toca el borde');
        expect(on / (s * s), inInclusiveRange(0.25, 0.8), reason: icon.name);
        if (!mono) masks[icon] = mask;
      }
    }
    for (final a in HudIcon.values) {
      for (final b in HudIcon.values) {
        if (a.index >= b.index) continue;
        var diff = 0, union = 0;
        for (var i = 0; i < s * s; i++) {
          if (masks[a]![i] != masks[b]![i]) diff++;
          if (masks[a]![i] || masks[b]![i]) union++;
        }
        expect(diff / union, greaterThan(0.1), reason: '${a.name} y ${b.name}');
      }
    }
  });

  test('contorno, halo y relleno salen del mismo campo', () {
    final heart = hudIconLayers(HudIcon.vida);
    // Muy adentro: relleno; cerca del borde: tinta; afuera cerca: halo.
    expect(hudIconSample(heart, 0, 0), HudIconPalette.vida);
    expect(hudIconSample(heart, 0, -8.6), HudIconPalette.ink);
    expect(hudIconSample(heart, 0, -8.6 - 1.4), HudIconPalette.paper);
    expect(hudIconSample(heart, 0, -12), 0);
  });

  test('el rayo: corte recto arriba y punta aguda abajo (pedido del dueño)', () {
    final v = hudBoltVertices();
    expect(v.length, 7);
    expect(v[0].$2, v[1].$2, reason: 'el corte de arriba es horizontal');
    expect(v[1].$1 - v[0].$1, greaterThan(5));
    // La punta es el vértice más bajo, sin nada a su altura.
    final tip = v[4];
    for (final (i, p) in v.indexed) {
      if (i != 4) expect(p.$2, greaterThan(tip.$2 + 5));
    }
    // Polígono exacto: el borde de arriba está a distancia 0.
    expect(sdPolygon((v[0].$1 + v[1].$1) / 2, v[0].$2, v), closeTo(0, 1e-9));
    expect(sdPolygon((v[0].$1 + v[1].$1) / 2, v[0].$2 + 1, v), closeTo(1, 1e-9));
  });

  test('los tokens de la UI y la paleta de los íconos coinciden', () {
    expect(UiColors.statHp.toARGB32(), HudIconPalette.vida);
    expect(UiColors.statStamina.toARGB32(), HudIconPalette.estamina);
    expect(UiColors.statFood.toARGB32(), HudIconPalette.hambre);
    expect(UiColors.statArmor.toARGB32(), HudIconPalette.armadura);
    expect(UiColors.statTrinket.toARGB32(), HudIconPalette.complemento);
    expect(UiColors.statGem.toARGB32(), HudIconPalette.gema);
    expect(UiColors.statMana.toARGB32(), HudIconPalette.mana);
    expect(UiColors.ink.toARGB32(), HudIconPalette.ink);
    expect(UiColors.paperSolid.toARGB32(), HudIconPalette.paper);
  });
}
