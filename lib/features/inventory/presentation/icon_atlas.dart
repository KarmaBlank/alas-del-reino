import 'dart:async';
import 'dart:math' as math;
import 'dart:typed_data';
import 'dart:ui' as ui;

import 'package:flutter/widgets.dart';

import '../../belts/domain/belt_rules.dart';
import '../../cooking/domain/cooking.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../building/domain/build_materials.dart';
import '../../building/presentation/building_icons.dart';
import '../../combat/domain/combat_items.dart';
import '../../combat/domain/spells.dart';
import '../../digging/domain/dig_materials.dart';
import '../../farm/domain/farm_items.dart';
import '../../liquid/domain/liquid_items.dart';
import '../../stations/domain/metal_items.dart';
import '../../map/domain/map_items.dart';
import '../../resources/domain/planted_trees.dart';
import '../../energy/domain/energy_items.dart';
import '../domain/item_catalog.dart';
import '../../../core/workers/worker_pool.dart';
import '../domain/item_icon_sdf.dart';

/// Íconos de los objetos (`recursos.md` §8.4): se dibujan **una vez** al
/// iniciar, de forma procedural (trazo de tinta + acuarela plana), en un
/// atlas `ui.Image`. Ninguna imagen se carga de disco.
class IconAtlas {
  IconAtlas._(this.image, this._cells);

  static const cell = 64.0;

  final ui.Image image;
  final Map<String, int> _cells;

  static IconAtlas? _instance;
  static Future<IconAtlas>? _loading;

  /// El atlas (se arma la primera vez).
  static Future<IconAtlas> load() =>
      _loading ??= _build().then((a) => _instance = a);

  static IconAtlas? get ready => _instance;

  Rect rectOf(String id) {
    final i = _cells[id] ?? _cells['?']!;
    const cols = 16;
    return Rect.fromLTWH((i % cols) * cell, (i ~/ cols) * cell, cell, cell);
  }

  static Future<IconAtlas> _build() async {
    final ids = [...Items.all.map((d) => d.id), '?'];
    // Los de fórmula (`iconografia.md` §3.4), en otro hilo.
    final raster = await WorkerPool.heavy.run(ItemIconSdf.rasterAll, 64);
    final byFormula = {
      for (final e in raster.entries) e.key: await _decode(e.value),
    };
    final rec = ui.PictureRecorder();
    final canvas = Canvas(rec);
    final cells = <String, int>{};
    for (var i = 0; i < ids.length; i++) {
      cells[ids[i]] = i;
      canvas.save();
      canvas.translate((i % 16) * cell, (i ~/ 16) * cell);
      if (byFormula[ids[i]] case final img?) {
        canvas.drawImage(img, Offset.zero, Paint());
      } else {
        _draw(canvas, ids[i]);
      }
      canvas.restore();
    }
    final rows = (ids.length / 16).ceil();
    final img = await rec
        .endRecording()
        .toImage((16 * cell).toInt(), (rows * cell).toInt());
    for (final i in byFormula.values) {
      i.dispose();
    }
    return IconAtlas._(img, cells);
  }

  static Future<ui.Image> _decode(Uint8List rgba) {
    final done = Completer<ui.Image>();
    ui.decodeImageFromPixels(
        rgba, 64, 64, ui.PixelFormat.rgba8888, done.complete);
    return done.future;
  }

  /// Los objetos que salieron sin dibujo propio (con su inicial): un test
  /// pide que no quede ninguno.
  @visibleForTesting
  static final withoutIcon = <String>{};

  // ── Dibujos ────────────────────────────────────────────────────────

  static const _ink = Color(0xFF3D2E1F);

  static Paint _fill(Color c) => Paint()..color = c;
  static final Paint _stroke = Paint()
    ..color = _ink
    ..style = PaintingStyle.stroke
    ..strokeWidth = 2.6
    ..strokeJoin = StrokeJoin.round
    ..strokeCap = StrokeCap.round;

  /// Un trazo levemente irregular (tinta a mano).
  static Path _wobbly(List<Offset> pts, {bool close = true}) {
    final p = Path()..moveTo(pts[0].dx, pts[0].dy);
    for (var i = 1; i <= pts.length - (close ? 0 : 1); i++) {
      final a = pts[i - 1], b = pts[i % pts.length];
      final mid = Offset((a.dx + b.dx) / 2 + math.sin(i * 1.7) * 1.2,
          (a.dy + b.dy) / 2 + math.cos(i * 2.3) * 1.2);
      p.quadraticBezierTo(mid.dx, mid.dy, b.dx, b.dy);
    }
    if (close) p.close();
    return p;
  }

  static const _copper = Color(0xFFC27A48), _copperDark = Color(0xFF8E5530);

  static void _shape(Canvas c, List<Offset> pts, Color fill, {Color? shade}) {
    final path = _wobbly(pts);
    c.drawPath(path, _fill(fill));
    if (shade != null) {
      c.save();
      c.clipPath(path);
      c.drawRect(const Rect.fromLTWH(0, 38, 64, 30), _fill(shade));
      c.restore();
    }
    c.drawPath(path, _stroke);
  }

  static List<Offset> _circle(Offset c, double r, [int n = 10, double j = 0]) => [
        for (var k = 0; k < n; k++)
          c +
              Offset(math.cos(k * 2 * math.pi / n), math.sin(k * 2 * math.pi / n)) *
                  (r + (k.isEven ? j : -j)),
      ];

  static void _stick(Canvas c, Offset a, Offset b, double w, Color col) {
    final d = b - a;
    final n = Offset(-d.dy, d.dx) / d.distance * w;
    _shape(c, [a + n, b + n, b - n, a - n], col);
  }

  /// Un pez de perfil del color [col] (fase 8).
  static void _fish(Canvas c, Color col) {
    _shape(c, [const Offset(8, 32), const Offset(22, 20), const Offset(42, 22),
        const Offset(50, 32), const Offset(42, 42), const Offset(22, 44)],
        col, shade: Color.lerp(col, const Color(0xFF000000), 0.25));
    _shape(c, [const Offset(48, 32), const Offset(60, 20), const Offset(60, 44)],
        col);
    c.drawCircle(const Offset(17, 30), 2.6, _fill(_ink));
  }

  /// Un plato hondo con [food] encima (fase 8); fino con borde dorado.
  static void _dish(Canvas c, Color food, {bool fine = false}) {
    _shape(c, _circle(const Offset(32, 30), 13, 9, 2), food);
    _shape(c, [const Offset(6, 34), const Offset(58, 34), const Offset(48, 52),
        const Offset(16, 52)], const Color(0xFFE6D3B0),
        shade: const Color(0xFFC9B48E));
    if (fine) {
      c.drawLine(const Offset(10, 36), const Offset(54, 36),
          Paint()..color = const Color(0xFFE3B23C)..strokeWidth = 3);
    }
  }

  /// Un pergamino enrollado con el sello del color de su hechizo (§17.5).
  static void _scroll(Canvas c, Color seal) {
    _shape(c, [const Offset(14, 14), const Offset(48, 14), const Offset(48, 52),
        const Offset(14, 52)], const Color(0xFFEEDDB4),
        shade: const Color(0xFFD9C394));
    _shape(c, [const Offset(10, 8), const Offset(52, 8), const Offset(52, 18),
        const Offset(10, 18)], const Color(0xFFD9C394));
    _shape(c, [const Offset(10, 48), const Offset(52, 48), const Offset(52, 58),
        const Offset(10, 58)], const Color(0xFFD9C394));
    for (final y in const [26.0, 32.0]) {
      c.drawLine(Offset(20, y), Offset(42, y),
          Paint()..color = const Color(0x803D2E1F)..strokeWidth = 1.6);
    }
    _shape(c, _circle(const Offset(40, 42), 7, 9, 1), seal);
  }

  /// El color de cada hechizo en su sello (igual que en la mano, §17.6).
  static Color _spellInk(SpellDef s) => switch (s.id) {
    Spells.fuego => const Color(0xFFE8551E),
    Spells.hielo => const Color(0xFF8FD3F5),
    Spells.rayo => const Color(0xFFB58CF0),
    Spells.tierra => const Color(0xFF9A6A3C),
    Spells.agua => const Color(0xFF2E7FD9),
    Spells.curar || Spells.sanar => const Color(0xFF5CCB6A),
    Spells.aura || Spells.barrera => const Color(0xFFE9D27A),
    Spells.vigor => const Color(0xFFF08A3C),
    _ => const Color(0xFFA9C8F0),
  };

  static const _woodCol = Color(0xFFB08454);
  static const _metal = Color(0xFF9AA2AE), _metalDark = Color(0xFF6E7684);

  /// Herramientas, armas y lo de la granja y el agua (antes salían «?»).
  /// Semillas de árbol (`recursos.md` §5.16): bellota con capuchón, piña
  /// de escamas, sámara con dos alas, amento lanudo, nuez redonda.
  static bool _treeSeed(Canvas c, String id) {
    final kind = TreeSeeds.speciesOf(id);
    if (kind == null) return false;
    const brown = Color(0xFF8C5A2C), dark = Color(0xFF5E3A1C);
    switch (kind) {
      case 1: // bellota
        _shape(c, _circle(const Offset(32, 38), 13, 12), brown, shade: dark);
        _shape(c, [
          const Offset(16, 30), const Offset(20, 20), const Offset(32, 16),
          const Offset(44, 20), const Offset(48, 30),
        ], const Color(0xFF6B5330), shade: const Color(0xFF4A391F));
        _shape(c, [const Offset(30, 16), const Offset(31, 8),
            const Offset(34, 8), const Offset(34, 16)], dark);
      case 2: // piña
        for (var row = 0; row < 5; row++) {
          final y = 14.0 + row * 9;
          final w = 7.0 + (row < 3 ? row * 3 : (4 - row) * 3 + 3);
          for (final x in [32 - w * 0.6, 32 + w * 0.6]) {
            _shape(c, _circle(Offset(x, y), 6, 6), const Color(0xFF7E5228),
                shade: const Color(0xFF55361A));
          }
        }
      case 3: // sámara
        _shape(c, [const Offset(8, 22), const Offset(30, 30),
            const Offset(30, 38), const Offset(10, 40)], const Color(0xFFD8C08A),
            shade: const Color(0xFFB59D68));
        _shape(c, [const Offset(56, 22), const Offset(34, 30),
            const Offset(34, 38), const Offset(54, 40)], const Color(0xFFD8C08A),
            shade: const Color(0xFFB59D68));
        _shape(c, _circle(const Offset(32, 34), 6, 8), brown, shade: dark);
      case 4: // amento
        _shape(c, [const Offset(26, 10), const Offset(38, 10),
            const Offset(40, 52), const Offset(32, 58), const Offset(24, 52)],
            const Color(0xFFE6E0B8), shade: const Color(0xFFBDB68A));
        _shape(c, [const Offset(30, 4), const Offset(34, 4),
            const Offset(34, 11), const Offset(30, 11)], dark);
      default: // nuez
        _shape(c, _circle(const Offset(32, 34), 16, 12, 1), const Color(0xFFA06A34),
            shade: dark);
        _shape(c, [const Offset(31, 18), const Offset(33, 18),
            const Offset(33, 50), const Offset(31, 50)], dark);
    }
    return true;
  }

  static bool _drawTool(Canvas c, String id) {
    switch (id) {
      // La olla de piedra (`pesca_y_cocina.md` §6.4).
      case Items.olla:
        _stick(c, const Offset(14, 20), const Offset(50, 20), 2.5,
            const Color(0xFF55504A));
        _shape(c, [const Offset(10, 24), const Offset(54, 24),
            const Offset(48, 52), const Offset(16, 52)],
            const Color(0xFF8A847C), shade: const Color(0xFF625D56));
        _shape(c, [const Offset(12, 24), const Offset(52, 24),
            const Offset(50, 29), const Offset(14, 29)],
            const Color(0xFF3E3A35));
      // El metal y la tela (`estaciones.md` §2).
      case MetalItems.menaCobre || MetalItems.menaHierro:
        final fleck = id == MetalItems.menaCobre
            ? const Color(0xFFD9823E)
            : const Color(0xFFA34A32);
        _shape(c, _circle(const Offset(32, 36), 20, 9, 3),
            const Color(0xFF8E8A84), shade: const Color(0xFF6A6660));
        for (final o in const [Offset(24, 30), Offset(38, 28), Offset(30, 44),
            Offset(42, 42)]) {
          _shape(c, _circle(o, 4.5, 6, 1), fleck);
        }
      case MetalItems.lingoteCobre || MetalItems.lingoteHierro:
        final copper = id == MetalItems.lingoteCobre;
        final top = copper ? const Color(0xFFE39A5A) : const Color(0xFFB4BCC8);
        final side = copper ? const Color(0xFFB36A34) : const Color(0xFF7E8794);
        _shape(c, [const Offset(8, 40), const Offset(56, 40), const Offset(50, 52),
            const Offset(14, 52)], side);
        _shape(c, [const Offset(14, 24), const Offset(50, 24), const Offset(56, 40),
            const Offset(8, 40)], top, shade: side);
        _stick(c, const Offset(18, 29), const Offset(40, 29), 2,
            const Color(0x80FFFFFF));
      case MetalItems.tela:
        _shape(c, [const Offset(8, 22), const Offset(52, 16), const Offset(58, 44),
            const Offset(14, 50)], const Color(0xFF5279A0),
            shade: const Color(0xFF3A5A7C));
        for (var k = 0; k < 3; k++) {
          _stick(c, Offset(11 + k * 1.0, 30 + k * 7.0),
              Offset(54 + k * 1.0, 24 + k * 7.0), 1.6, const Color(0xFFE6DCC8));
        }
      case MetalItems.hachaHierro:
        _stick(c, const Offset(16, 56), const Offset(42, 10), 3.5, _woodCol);
        _shape(c, [const Offset(30, 10), const Offset(54, 6), const Offset(58, 32),
            const Offset(36, 24)], const Color(0xFFA8B2C0),
            shade: const Color(0xFF6E7888));
        _stick(c, const Offset(55, 8), const Offset(58, 30), 2,
            const Color(0xFFEAF0F6));
      case MetalItems.picoHierro:
        _stick(c, const Offset(18, 58), const Offset(36, 14), 3.5, _woodCol);
        _shape(c, [const Offset(8, 22), const Offset(34, 6), const Offset(60, 22),
            const Offset(36, 15)], const Color(0xFFA8B2C0),
            shade: const Color(0xFF6E7888));
        _stick(c, const Offset(9, 21), const Offset(16, 15), 2,
            const Color(0xFFEAF0F6));
      case DigItems.pico:
        _stick(c, const Offset(18, 58), const Offset(36, 14), 3.5, _woodCol);
        _shape(c, [const Offset(10, 20), const Offset(34, 8), const Offset(58, 22),
            const Offset(36, 16)], _metal, shade: _metalDark);
      case BuildMaterials.martillo:
        _stick(c, const Offset(20, 58), const Offset(34, 20), 3.5, _woodCol);
        _shape(c, [const Offset(18, 10), const Offset(50, 18), const Offset(46, 32),
            const Offset(14, 24)], const Color(0xFF8C8478),
            shade: const Color(0xFF6A635A));
      case FarmItems.azada:
        _stick(c, const Offset(14, 58), const Offset(44, 12), 3.2, _woodCol);
        _shape(c, [const Offset(40, 8), const Offset(56, 12), const Offset(54, 30),
            const Offset(46, 24)], _metal, shade: _metalDark);
      case FarmItems.regadera:
        _shape(c, [const Offset(14, 26), const Offset(42, 26), const Offset(42, 54),
            const Offset(14, 54)], const Color(0xFF7BAE9A),
            shade: const Color(0xFF5A8C78));
        _stick(c, const Offset(42, 46), const Offset(58, 24), 2.6,
            const Color(0xFF7BAE9A));
        _shape(c, _circle(const Offset(28, 18), 9, 8), const Color(0x00000000));
      // Tiers de la fase A (`progresion_y_automatizacion.md` §2.1): la
      // misma forma, con el color del material.
      case MetalItems.hachaRoca:
        _stick(c, const Offset(16, 56), const Offset(42, 10), 3.5, _woodCol);
        _shape(c, [const Offset(30, 10), const Offset(54, 8), const Offset(56, 30),
            const Offset(36, 24)], const Color(0xFF8C8478),
            shade: const Color(0xFF6A635A));
      case MetalItems.hachaCobre:
        _stick(c, const Offset(16, 56), const Offset(42, 10), 3.5, _woodCol);
        _shape(c, [const Offset(30, 10), const Offset(54, 6), const Offset(58, 32),
            const Offset(36, 24)], _copper, shade: _copperDark);
      case MetalItems.picoCobre:
        _stick(c, const Offset(18, 58), const Offset(36, 14), 3.5, _woodCol);
        _shape(c, [const Offset(8, 22), const Offset(34, 6), const Offset(60, 22),
            const Offset(36, 15)], _copper, shade: _copperDark);
      case MetalItems.azadaCobre || MetalItems.azadaHierro:
        _stick(c, const Offset(14, 58), const Offset(44, 12), 3.2, _woodCol);
        _shape(c, [const Offset(40, 8), const Offset(56, 12), const Offset(54, 30),
            const Offset(46, 24)],
            id == MetalItems.azadaCobre ? _copper : const Color(0xFFA8B2C0),
            shade: id == MetalItems.azadaCobre
                ? _copperDark
                : const Color(0xFF6E7888));
      case MetalItems.regaderaCobre || MetalItems.regaderaHierro:
        final col = id == MetalItems.regaderaCobre
            ? _copper
            : const Color(0xFFA8B2C0);
        final dark = id == MetalItems.regaderaCobre
            ? _copperDark
            : const Color(0xFF6E7888);
        _shape(c, [const Offset(14, 26), const Offset(42, 26), const Offset(42, 54),
            const Offset(14, 54)], col, shade: dark);
        _stick(c, const Offset(42, 46), const Offset(58, 24), 2.6, col);
      case MetalItems.carbonMineral:
        _shape(c, [const Offset(10, 44), const Offset(18, 18), const Offset(42, 12),
            const Offset(54, 34), const Offset(40, 54)],
            const Color(0xFF1E1F24), shade: const Color(0xFF101114));
        c.drawLine(const Offset(22, 22), const Offset(38, 18),
            Paint()..color = const Color(0xFF7A8090)..strokeWidth = 2);
      case CombatItems.espada:
        _shape(c, [const Offset(44, 6), const Offset(52, 12), const Offset(26, 40),
            const Offset(20, 34)], _metal, shade: _metalDark);
        _stick(c, const Offset(14, 32), const Offset(30, 48), 2.6,
            const Color(0xFF8A6A3A));
        _stick(c, const Offset(22, 42), const Offset(10, 56), 3, _woodCol);
      case CombatItems.espadaEscudo:
        // Escudo redondo detrás y la espada corta cruzada delante.
        _shape(c, _circle(const Offset(24, 34), 17, 12, 1),
            const Color(0xFF8E5B34), shade: const Color(0xFF6E4426));
        _shape(c, _circle(const Offset(24, 34), 5, 8), _metal);
        _shape(c, [const Offset(50, 6), const Offset(56, 12), const Offset(36, 34),
            const Offset(30, 28)], _metal, shade: _metalDark);
        _stick(c, const Offset(26, 26), const Offset(38, 38), 2.4,
            const Color(0xFF8A6A3A));
        _stick(c, const Offset(32, 34), const Offset(24, 44), 2.6, _woodCol);
      case CombatItems.mandoble:
        // Hoja larga y ancha en diagonal, guarda amplia.
        _shape(c, [const Offset(50, 2), const Offset(60, 10), const Offset(26, 44),
            const Offset(18, 36)], _metal, shade: _metalDark);
        _stick(c, const Offset(10, 34), const Offset(30, 54), 3,
            const Color(0xFF8A6A3A));
        _stick(c, const Offset(20, 44), const Offset(6, 60), 3.2, _woodCol);
      case CombatItems.baston:
        // Vara larga con una gema azul en el gancho de arriba.
        _stick(c, const Offset(14, 60), const Offset(40, 16), 2.8, _woodCol);
        _shape(c, [const Offset(36, 18), const Offset(36, 8), const Offset(48, 4),
            const Offset(54, 12), const Offset(48, 20)], _woodCol);
        _shape(c, _circle(const Offset(45, 13), 5.5, 8),
            const Color(0xFF5FB3F0), shade: const Color(0xFF3A86C8));
      case CombatItems.varita:
        // Varita corta con estrella brillante en la punta.
        _stick(c, const Offset(14, 52), const Offset(40, 26), 2.2,
            const Color(0xFF6B4A2E));
        _shape(c, [
          for (var k = 0; k < 10; k++)
            const Offset(46, 18) +
                Offset(math.cos(k * math.pi / 5 - math.pi / 2),
                        math.sin(k * math.pi / 5 - math.pi / 2)) *
                    (k.isEven ? 12.0 : 5.0),
        ], const Color(0xFFF2D25C));
      case CombatItems.lanza:
        _stick(c, const Offset(10, 58), const Offset(46, 16), 2.4, _woodCol);
        _shape(c, [const Offset(44, 12), const Offset(58, 4), const Offset(52, 20)],
            const Color(0xFF545B66));
      case CombatItems.maza:
        _stick(c, const Offset(16, 58), const Offset(36, 28), 3.2, _woodCol);
        _shape(c, _circle(const Offset(40, 22), 12, 8, 2), const Color(0xFF9C978C),
            shade: const Color(0xFF7A766C));
      case CombatItems.arco:
      case CombatItems.arcoCobre:
      case CombatItems.arcoHierro:
        final tier = id == CombatItems.arcoHierro
            ? 3
            : id == CombatItems.arcoCobre
                ? 2
                : 0;
        _shape(c, [const Offset(16, 6), const Offset(40, 18), const Offset(44, 32),
            const Offset(40, 46), const Offset(16, 58), const Offset(34, 40),
            const Offset(36, 32), const Offset(34, 24)],
            tier >= 3 ? const Color(0xFF5A3A22) : _woodCol);
        c.drawLine(const Offset(16, 6), const Offset(16, 58),
            Paint()..color = const Color(0xFFEDE6D2)..strokeWidth = 1.6);
        // El tier se ve (§5.0.2): bandas del metal en el agarre y los
        // brazos.
        if (tier > 0) {
          final band = Paint()
            ..color = tier >= 3 ? const Color(0xFFB4BAC4) : const Color(0xFFD27A3C)
            ..strokeWidth = 4;
          c.drawLine(const Offset(34, 30), const Offset(44, 34), band);
          c.drawLine(const Offset(27, 13), const Offset(33, 19), band);
          c.drawLine(const Offset(27, 51), const Offset(33, 45), band);
        }
      case CombatItems.flecha:
        _stick(c, const Offset(12, 52), const Offset(48, 16), 1.8, _woodCol);
        _shape(c, [const Offset(46, 10), const Offset(56, 8), const Offset(54, 18)],
            const Color(0xFF545B66));
        _shape(c, [const Offset(12, 52), const Offset(8, 44), const Offset(18, 48)],
            const Color(0xFFE6E0D0));
      case FarmItems.dardo:
        _stick(c, const Offset(16, 48), const Offset(46, 18), 1.6, _woodCol);
        _shape(c, [const Offset(44, 14), const Offset(54, 10), const Offset(50, 20)],
            const Color(0xFF7A5FB0));
      case FarmItems.jaula:
        _shape(c, [const Offset(12, 20), const Offset(52, 20), const Offset(52, 54),
            const Offset(12, 54)], const Color(0xFFD9C49A),
            shade: const Color(0xFFBFA878));
        for (var k = 0; k < 4; k++) {
          final x = 18.0 + k * 9.5;
          c.drawLine(Offset(x, 22), Offset(x, 52),
              Paint()..color = const Color(0xFF8A6A3A)..strokeWidth = 2);
        }
      case LiquidItems.balde:
      case LiquidItems.baldeAgua:
        // Visto un poco desde arriba (`water.md` §12.4): vacío, la boca
        // oscura; lleno, la boca azul con gotas que saltan. Así se lee en
        // la barra si va lleno.
        c.drawArc(const Rect.fromLTRB(14, 4, 50, 44), math.pi, math.pi, false,
            Paint()
              ..color = _ink
              ..style = PaintingStyle.stroke
              ..strokeWidth = 2.5);
        _shape(c, [const Offset(13, 26), const Offset(51, 26), const Offset(45, 58),
            const Offset(19, 58)], _woodCol, shade: const Color(0xFF8A6A3A));
        for (final y in const [36.0, 50.0]) {
          c.drawLine(Offset(15 + (y - 26) * 0.19, y), Offset(49 - (y - 26) * 0.19, y),
              Paint()..color = const Color(0xFF6B4A2A)..strokeWidth = 2.5);
        }
        final full = id == LiquidItems.baldeAgua;
        final mouth = [
          for (final o in _circle(Offset.zero, 1, 14))
            Offset(32 + o.dx * 19, 26 + o.dy * 6),
        ];
        _shape(c, mouth, full ? const Color(0xFF5DB2EE) : const Color(0xFF5A3D22));
        if (full) {
          c.drawLine(const Offset(22, 26), const Offset(30, 24),
              Paint()..color = const Color(0xFFD8F0FF)..strokeWidth = 2);
          for (final (o, r) in const [(Offset(44, 14), 3.5), (Offset(52, 20), 2.5)]) {
            _shape(c, _circle(o, r, 8), const Color(0xFF5DB2EE));
          }
        }
      default:
        final spell = Spells.ofScroll(id);
        if (spell != null) {
          _scroll(c, _spellInk(spell));
          return true;
        }
        if (id.startsWith('semilla_')) {
          for (final o in const [Offset(24, 30), Offset(38, 26), Offset(32, 42),
              Offset(44, 40)]) {
            _shape(c, _circle(o, 5, 6), const Color(0xFFC9A66B),
                shade: const Color(0xFFA6844E));
          }
          return true;
        }
        return false;
    }
    return true;
  }

  static void _draw(Canvas c, String id) {
    if (BuildingIcons.draw(c, id)) return;
    if (_treeSeed(c, id)) return;
    if (_drawTool(c, id)) return;
    final fishDef = FishCatalog.byItem(id);
    if (fishDef != null) {
      _fish(c, Color(0xFF000000 | fishDef.color));
      return;
    }
    final dish = Dishes.ofItem(id);
    if (dish != null) {
      var col = Color(dish.$1.color);
      if (dish.$2 == DishGrade.burnt) {
        col = Color.lerp(col, const Color(0xFF2A1E16), 0.6)!;
      }
      _dish(c, col, fine: dish.$2 == DishGrade.fine);
      return;
    }
    switch (id) {
      case MapItems.catalejo:
        // El catalejo (`mapa_y_marcas.md` §6): tubo de cuero en diagonal,
        // aros de latón y el vidrio celeste en la punta.
        _stick(c, const Offset(12, 52), const Offset(36, 28), 7,
            const Color(0xFF7A4E2E));
        _stick(c, const Offset(34, 30), const Offset(52, 12), 5,
            const Color(0xFFC9A04A));
        for (final p in const [Offset(14, 50), Offset(34, 30)]) {
          _shape(c, _circle(p, 7.5, 8), const Color(0xFFD9B25A),
              shade: const Color(0xFFA9823A));
        }
        _shape(c, _circle(const Offset(52, 12), 5, 8),
            const Color(0xFFA9DDF0));
      case Items.cana:
        _stick(c, const Offset(10, 56), const Offset(54, 8), 2.6, const Color(0xFF8A5A32));
        c.drawLine(const Offset(54, 8), const Offset(56, 46),
            Paint()..color = _ink..strokeWidth = 1.2);
        _shape(c, _circle(const Offset(56, 48), 4, 6), const Color(0xFFD8403A));
      case Items.trampa:
        _shape(c, [const Offset(8, 46), const Offset(56, 46), const Offset(56, 54), const Offset(8, 54)],
            const Color(0xFF9A6A3E));
        _stick(c, const Offset(32, 46), const Offset(30, 24), 2, const Color(0xFF8A5A32));
        _shape(c, [const Offset(8, 22), const Offset(56, 14), const Offset(58, 22), const Offset(10, 30)],
            const Color(0xFFA8A398), shade: const Color(0xFF85807A));
      case Items.carne:
        _shape(c, _circle(const Offset(30, 34), 17, 9, 2), const Color(0xFFC8505A),
            shade: const Color(0xFFA63C48));
        _stick(c, const Offset(44, 22), const Offset(56, 10), 3, const Color(0xFFF2EADB));
      case Items.cuero:
        _shape(c, [const Offset(12, 14), const Offset(30, 18), const Offset(52, 12),
            const Offset(50, 36), const Offset(54, 54), const Offset(30, 48),
            const Offset(10, 54), const Offset(14, 34)], const Color(0xFFB07A48),
            shade: const Color(0xFF8E5F36));
      case Items.hueso:
        _stick(c, const Offset(16, 48), const Offset(48, 16), 4, const Color(0xFFF2EADB));
        for (final o in const [Offset(13, 46), Offset(18, 52), Offset(46, 12), Offset(51, 18)]) {
          _shape(c, _circle(o, 5, 7), const Color(0xFFF2EADB));
        }
      case Items.pluma:
        _shape(c, [const Offset(14, 54), const Offset(24, 24), const Offset(46, 8),
            const Offset(40, 34)], const Color(0xFFB4552F), shade: const Color(0xFF2F6B55));
        c.drawLine(const Offset(14, 54), const Offset(44, 12), _stroke);
      case Items.concha:
        _shape(c, [const Offset(32, 12), const Offset(54, 40), const Offset(32, 52),
            const Offset(10, 40)], const Color(0xFFF0C8B0), shade: const Color(0xFFD9A58C));
        for (final x in const [24.0, 32.0, 40.0]) {
          c.drawLine(const Offset(32, 14), Offset(x, 50), _stroke..strokeWidth = 1.4);
        }
        _stroke.strokeWidth = 2.6;
      case Items.huevo:
        _shape(c, [const Offset(32, 10), const Offset(46, 26), const Offset(44, 48),
            const Offset(32, 54), const Offset(20, 48), const Offset(18, 26)],
            const Color(0xFFF0E6CF), shade: const Color(0xFFD9CBAC));
        c.drawCircle(const Offset(28, 30), 2, _fill(const Color(0xFFA08A68)));
        c.drawCircle(const Offset(36, 40), 2, _fill(const Color(0xFFA08A68)));
      case Items.madera:
        _shape(c, [const Offset(10, 26), const Offset(46, 18), const Offset(50, 40), const Offset(14, 48)],
            const Color(0xFF9A6A3E), shade: const Color(0xFF7A5030));
        _shape(c, _circle(const Offset(48, 29), 11), const Color(0xFFE2C08C));
        c.drawCircle(const Offset(48, 29), 5, _stroke);
      case Items.palo:
        _stick(c, const Offset(10, 52), const Offset(54, 12), 3.5, const Color(0xFF8A5A32));
        _stick(c, const Offset(34, 30), const Offset(46, 34), 2, const Color(0xFF8A5A32));
      case Items.hoja:
        _shape(c, [const Offset(12, 52), const Offset(20, 22), const Offset(50, 10), const Offset(44, 40)],
            const Color(0xFF6FA34A), shade: const Color(0xFF55843A));
        c.drawLine(const Offset(14, 50), const Offset(46, 16), _stroke);
      case Items.fibra:
        for (var k = 0; k < 5; k++) {
          final x = 18.0 + k * 7;
          _shape(c, [Offset(x, 56), Offset(x + 3, 56), Offset(x + 8 - k * 3, 10)],
              const Color(0xFFC7B46A));
        }
        _stick(c, const Offset(14, 40), const Offset(52, 40), 2.5, const Color(0xFF8C6E3A));
      case Items.piedra:
        _shape(c, _circle(const Offset(32, 36), 19, 9, 2), const Color(0xFFA8A398),
            shade: const Color(0xFF85807A));
      case Items.pedernal:
        _shape(c, [const Offset(14, 44), const Offset(26, 14), const Offset(50, 22), const Offset(46, 50)],
            const Color(0xFF4C5462), shade: const Color(0xFF343A44));
        c.drawLine(const Offset(28, 20), const Offset(36, 30),
            Paint()..color = const Color(0xFFDDE6F2)..strokeWidth = 2.4);
      case Items.broteLuz:
        _stick(c, const Offset(32, 58), const Offset(32, 30), 3, const Color(0xFF4E7A3C));
        c.drawCircle(const Offset(32, 24), 14, _fill(const Color(0x5578E6D2)));
        _shape(c, _circle(const Offset(32, 24), 9, 7), const Color(0xFF9FF0DE),
            shade: const Color(0xFF6CCDB8));
      case Items.carbon:
        _shape(c, [const Offset(12, 42), const Offset(22, 20), const Offset(40, 18), const Offset(44, 40), const Offset(30, 50)],
            const Color(0xFF2E2A28), shade: const Color(0xFF1C1918));
        _shape(c, [const Offset(36, 48), const Offset(44, 30), const Offset(56, 36), const Offset(52, 52)],
            const Color(0xFF3A3532), shade: const Color(0xFF23201E));
        c.drawLine(const Offset(24, 24), const Offset(34, 22),
            Paint()..color = const Color(0xFF6E6660)..strokeWidth = 2);
      case Items.resina:
        _shape(c, [const Offset(32, 8), const Offset(48, 38), const Offset(32, 56), const Offset(16, 38)],
            const Color(0xFFE79A2A), shade: const Color(0xFFC4741A));
        c.drawCircle(const Offset(27, 34), 3, _fill(const Color(0xFFFFE2A6)));
      case Items.cuerda:
        for (var k = 0; k < 3; k++) {
          final p = Path()..addOval(Rect.fromCenter(center: Offset(32, 24.0 + k * 9), width: 38, height: 14));
          c.drawPath(p, Paint()..color = const Color(0xFFCDB57E)..style = PaintingStyle.stroke..strokeWidth = 6);
          c.drawPath(p, Paint()..color = _ink..style = PaintingStyle.stroke..strokeWidth = 2);
        }
      case EnergyItems.hilo:
        // Una madeja: la curva de un nudo de toro (11 vueltas en 2 giros).
        final skein = Path();
        for (var k = 0; k <= 220; k++) {
          final t = k / 220 * 4 * math.pi, r = 17 + 5 * math.cos(5.5 * t);
          final x = 32 + r * math.cos(t), y = 32 + r * 0.82 * math.sin(t);
          k == 0 ? skein.moveTo(x, y) : skein.lineTo(x, y);
        }
        Paint line(Color col, double w) => Paint()
          ..color = col
          ..style = PaintingStyle.stroke
          ..strokeJoin = StrokeJoin.round
          ..strokeWidth = w;
        c.drawPath(skein, line(_ink, 6.4));
        c.drawPath(skein, line(const Color(0xFFF0B03A), 3.6));
        c.drawPath(skein, line(const Color(0xFFFFEDB0), 1.2));
      case BeltItems.cinta:
        // Un rollo de banda: la espiral de Arquímedes r = 5 + 1,5·θ.
        final roll = Path();
        for (var k = 0; k <= 160; k++) {
          final t = k / 160 * 5 * math.pi, r = 5 + 1.2 * t;
          final x = 30 + r * math.cos(t), y = 32 + r * math.sin(t);
          k == 0 ? roll.moveTo(x, y) : roll.lineTo(x, y);
        }
        // La punta suelta sale por la tangente.
        roll.moveTo(30, 32 + 5 + 1.2 * 4.5 * math.pi);
        roll.lineTo(58, 32 + 5 + 1.2 * 4.5 * math.pi);
        Paint band(Color col, double w) => Paint()
          ..color = col
          ..style = PaintingStyle.stroke
          ..strokeJoin = StrokeJoin.round
          ..strokeWidth = w;
        c.drawPath(roll, band(_ink, 6.6));
        c.drawPath(roll, band(const Color(0xFFB8463A), 4.2));
        c.drawPath(roll, band(const Color(0xFFF0B03A), 1.1));
      case Items.baya:
        for (final o in const [Offset(24, 38), Offset(40, 40), Offset(32, 26)]) {
          _shape(c, _circle(o, 10, 8), const Color(0xFFC0304A), shade: const Color(0xFF962238));
          c.drawCircle(o + const Offset(-3, -3), 2.2, _fill(const Color(0xFFFFC2CC)));
        }
        _stick(c, const Offset(32, 16), const Offset(36, 6), 1.6, const Color(0xFF55843A));
      case Items.hacha:
        _stick(c, const Offset(16, 56), const Offset(42, 10), 3.5, const Color(0xFFB08454));
        _shape(c, [const Offset(30, 10), const Offset(54, 8), const Offset(56, 30), const Offset(36, 24)],
            const Color(0xFF6E7684), shade: const Color(0xFF545B66));
        _stick(c, const Offset(34, 16), const Offset(42, 22), 2, const Color(0xFFCDB57E));
      case Items.antorcha:
        _stick(c, const Offset(24, 58), const Offset(36, 24), 3.5, const Color(0xFF8A5A32));
        _shape(c, [const Offset(36, 4), const Offset(48, 20), const Offset(38, 30), const Offset(28, 22)],
            const Color(0xFFFFB347));
        _shape(c, [const Offset(37, 12), const Offset(43, 21), const Offset(37, 26), const Offset(32, 21)],
            const Color(0xFFFFE9A6));
      case Items.fogata:
        for (var k = 0; k < 7; k++) {
          final a = math.pi * (0.1 + k * 0.13);
          _shape(c, _circle(Offset(32 + math.cos(a) * 22, 50 - math.sin(a) * 4), 6, 7),
              const Color(0xFF9C978C));
        }
        _shape(c, [const Offset(32, 8), const Offset(46, 36), const Offset(32, 48), const Offset(18, 36)],
            const Color(0xFFFF8C3A));
        _shape(c, [const Offset(32, 22), const Offset(39, 36), const Offset(32, 44), const Offset(25, 36)],
            const Color(0xFFFFE08A));
      case Items.lecho:
        _shape(c, [const Offset(6, 34), const Offset(58, 34), const Offset(58, 48), const Offset(6, 48)],
            const Color(0xFF8A5A32));
        _shape(c, [const Offset(8, 26), const Offset(56, 24), const Offset(56, 36), const Offset(8, 36)],
            const Color(0xFF7DAE55), shade: const Color(0xFF5E8E40));
        _shape(c, _circle(const Offset(16, 26), 7, 8), const Color(0xFF9CCB6E));
      default:
        // Sin dibujo propio: una mancha del color de su nombre con su
        // inicial (nunca «?», que parece un error).
        if (id != '?') withoutIcon.add(id);
        final name = Items.of(id).name;
        final hue = (name.codeUnits.fold<int>(0, (a, b) => a * 31 + b) % 360)
            .toDouble();
        _shape(c, _circle(const Offset(32, 32), 18, 10, 1.5),
            HSLColor.fromAHSL(1, hue, 0.35, 0.72).toColor(),
            shade: HSLColor.fromAHSL(1, hue, 0.35, 0.58).toColor());
        final initial = name.isEmpty ? '·' : name.characters.first.toUpperCase();
        final tp = TextPainter(
          text: TextSpan(
              text: initial,
              style: const TextStyle(
                  color: _ink, fontSize: 24, fontWeight: FontWeight.w700)),
          textDirection: TextDirection.ltr,
        )..layout();
        tp.paint(c, Offset(32 - tp.width / 2, 32 - tp.height / 2));
    }
  }
}

/// Dibuja un ícono del atlas (sin reconstruir nada: un `drawImageRect`).
class ItemIcon extends StatelessWidget {
  const ItemIcon(this.id, {super.key, this.size = 40});
  final String id;
  final double size;

  @override
  Widget build(BuildContext context) {
    final atlas = IconAtlas.ready;
    if (atlas == null) return SizedBox.square(dimension: size);
    return CustomPaint(
      size: Size.square(size),
      painter: _IconPainter(atlas, id),
    );
  }
}

class _IconPainter extends CustomPainter {
  _IconPainter(this.atlas, this.id);
  final IconAtlas atlas;
  final String id;

  @override
  void paint(Canvas canvas, Size size) {
    canvas.drawImageRect(atlas.image, atlas.rectOf(id), Offset.zero & size,
        Paint()..filterQuality = FilterQuality.medium);
  }

  @override
  bool shouldRepaint(_IconPainter old) => old.id != id || old.atlas != atlas;
}
