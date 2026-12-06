import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:flutter/widgets.dart';

import '../../cooking/domain/cooking.dart';
import '../../fishing/domain/fish_catalog.dart';
import '../../building/presentation/building_icons.dart';
import '../domain/item_catalog.dart';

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
    final rec = ui.PictureRecorder();
    final canvas = Canvas(rec);
    final cells = <String, int>{};
    for (var i = 0; i < ids.length; i++) {
      cells[ids[i]] = i;
      canvas.save();
      canvas.translate((i % 16) * cell, (i ~/ 16) * cell);
      _draw(canvas, ids[i]);
      canvas.restore();
    }
    final rows = (ids.length / 16).ceil();
    final img = await rec
        .endRecording()
        .toImage((16 * cell).toInt(), (rows * cell).toInt());
    return IconAtlas._(img, cells);
  }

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

  static void _draw(Canvas c, String id) {
    if (BuildingIcons.draw(c, id)) return;
    final fishDef = FishCatalog.byItem(id);
    if (fishDef != null) {
      _fish(c, Color(0xFF000000 | fishDef.color));
      return;
    }
    final dish = Dishes.ofItem(id);
    if (dish != null) {
      final col = switch (dish.$1.id) {
        'pescado_asado' => const Color(0xFFC98B4E),
        'brocheta' => const Color(0xFF8E4A32),
        'sopa_pescador' => const Color(0xFFB7C99A),
        'guiso_cazador' => const Color(0xFF9C4F3A),
        'caldo_hueso' => const Color(0xFFE2C98E),
        _ => const Color(0xFFF2CF5A),
      };
      _dish(c, col, fine: dish.$2);
      return;
    }
    switch (id) {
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
        _shape(c, _circle(const Offset(32, 32), 16), const Color(0xFFE0D6C0));
        final tp = TextPainter(
          text: const TextSpan(text: '?', style: TextStyle(color: _ink, fontSize: 26)),
          textDirection: TextDirection.ltr,
        )..layout();
        tp.paint(c, const Offset(25, 17));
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
