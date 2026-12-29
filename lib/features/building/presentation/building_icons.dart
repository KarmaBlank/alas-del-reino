import 'dart:math' as math;
import 'dart:ui' show Picture, PictureRecorder;

import 'package:flutter/widgets.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../raft/domain/sail_shape.dart';
import '../data/piece_meshes.dart';
import '../domain/building_items.dart';
import '../../creatures/domain/gear.dart';
import '../domain/pieces.dart';
import '../domain/plants.dart';
import '../domain/travel.dart';

const _ink = Color(0xFF3D2E1F);
const _wood = Color(0xFFB07A48);
const _woodDark = Color(0xFF7F5432);
const _stone = Color(0xFFA9A49A);
const _straw = Color(0xFFD9B865);
const _leather = Color(0xFF8C5230);
const _gold = Color(0xFFE3B23C);

final Paint _line = Paint()
  ..color = _ink
  ..style = PaintingStyle.stroke
  ..strokeWidth = 2.2
  ..strokeJoin = StrokeJoin.round;

void _poly(Canvas c, List<Offset> pts, Color fill) {
  final p = Path()..addPolygon(pts, true);
  c
    ..drawPath(p, Paint()..color = fill)
    ..drawPath(p, _line);
}

void _rect(Canvas c, double l, double t, double r, double b, Color fill) =>
    _poly(c, [Offset(l, t), Offset(r, t), Offset(r, b), Offset(l, b)], fill);

void _dot(Canvas c, Offset at, double r, Color fill) {
  c
    ..drawCircle(at, r, Paint()..color = fill)
    ..drawCircle(at, r, _line);
}

/// Íconos de los objetos de la fase 9 en el atlas (celda de 64): semillas,
/// cosechas, cristales y equipo del ave (`construccion.md` §8–§10).
abstract final class BuildingIcons {
  /// Dibuja [id] si es de la fase 9; false si no lo conoce.
  static bool draw(Canvas c, String id) {
    final seed = Plants.ofSeed(id);
    if (seed != null) {
      _poly(c, const [Offset(14, 24), Offset(50, 24), Offset(46, 54),
          Offset(18, 54)], const Color(0xFFE6D3B0));
      _dot(c, const Offset(32, 18), 8, Color(0xFF000000 | seed.color));
      return true;
    }
    final crop = Plants.of(id);
    if (crop != null) {
      _poly(c, const [Offset(32, 6), Offset(40, 18), Offset(32, 22),
          Offset(24, 18)], const Color(0xFF6DA34A));
      _dot(c, const Offset(32, 38), 16, Color(0xFF000000 | crop.color));
      return true;
    }
    switch (id) {
      case BuildingItems.cristal:
        _crystal(c, const Color(0xFF9FD8E8));
      case TravelRules.crystal:
        _crystal(c, const Color(0xFFB79CF0));
        _dot(c, const Offset(32, 32), 4, const Color(0xFFFFF6D8));
      case GearItems.silla:
        _saddle(c, const Color(0xFFC6503F), _leather);
      // El resto de las sillas (`fauna_por_planeta.md` §5): la misma
      // silla, en su color.
      case GearItems.sillaCuero:
        _saddle(c, const Color(0xFF8A5A3A), _leather);
      case GearItems.sillaViaje:
        _saddle(c, const Color(0xFF4F7FB8), _leather);
      case GearItems.sillaJuncos:
        _saddle(c, const Color(0xFFC9B26A), const Color(0xFF9C8A4E));
      case GearItems.arnesVuelo:
        _saddle(c, const Color(0xFFEDE4D0), _leather);
        _poly(c, const [Offset(46, 30), Offset(60, 12), Offset(54, 32)],
            const Color(0xFFFFFFFF));
      case GearItems.yugoBronce:
        _saddle(c, const Color(0xFFCD8B3E), const Color(0xFF8C5A26));
      case GearItems.bridasNube:
        _saddle(c, const Color(0xFFE6F2FA), const Color(0xFF9CC3DE));
      case GearItems.aletas:
        _poly(c, const [Offset(8, 46), Offset(30, 14), Offset(30, 50)],
            const Color(0xFF4FB3BF));
        _poly(c, const [Offset(56, 46), Offset(34, 14), Offset(34, 50)],
            const Color(0xFF4FB3BF));
      case GearItems.veloMarea:
        _amulet(c, const Color(0xFF2E8FA8));
      case GearItems.testeraCorteza:
        _amulet(c, const Color(0xFF8C6A45));
      case GearItems.petoEscamas:
        _amulet(c, const Color(0xFF6F9A8A));
      case GearItems.cascabel:
        _amulet(c, _gold);
      case GearItems.cintaRoja:
        _amulet(c, const Color(0xFFD23C3C));
      case GearItems.semillaViva:
        _amulet(c, const Color(0xFF5FBF5A));
      case GearItems.alforjas:
        _rect(c, 8, 22, 28, 50, _leather);
        _rect(c, 36, 22, 56, 50, _leather);
        _rect(c, 8, 16, 56, 22, _woodDark);
      case GearItems.amuletoSaciedad:
        _amulet(c, const Color(0xFFE5596A));
      case GearItems.amuletoAliento:
        _amulet(c, const Color(0xFF73CBEF));
      case GearItems.amuletoPlaneo:
        _amulet(c, const Color(0xFF99E673));
      default:
        return false;
    }
    return true;
  }

  static void _crystal(Canvas c, Color col) => _poly(c, const [
        Offset(32, 6), Offset(48, 26), Offset(32, 58), Offset(16, 26),
      ], col);

  static void _saddle(Canvas c, Color seat, Color flap) {
    _rect(c, 10, 30, 54, 42, seat);
    _poly(c, const [Offset(16, 30), Offset(20, 18), Offset(44, 18),
        Offset(48, 30)], flap);
    _rect(c, 28, 10, 36, 18, _gold);
  }

  static void _amulet(Canvas c, Color col) {
    c.drawLine(const Offset(20, 8), const Offset(32, 30), _line);
    c.drawLine(const Offset(44, 8), const Offset(32, 30), _line);
    _poly(c, const [Offset(32, 26), Offset(44, 40), Offset(32, 56),
        Offset(20, 40)], col);
  }
}

/// El dibujo de una pieza en la barra del modo construcción.
class PieceIconPainter extends CustomPainter {
  const PieceIconPainter(this.id);
  final String id;

  @override
  void paint(Canvas canvas, Size size) {
    canvas.save();
    canvas.scale(size.width / 64, size.height / 64);
    _draw(canvas);
    canvas.restore();
  }

  void _draw(Canvas c) {
    switch (id) {
      case Pieces.suelo:
        _poly(c, const [Offset(4, 40), Offset(32, 26), Offset(60, 40),
            Offset(32, 54)], _wood);
      case Pieces.sueloPiedra:
        _poly(c, const [Offset(4, 40), Offset(32, 26), Offset(60, 40),
            Offset(32, 54)], _stone);
      case Pieces.pared:
        _rect(c, 8, 12, 56, 54, _wood);
        for (final y in [26.0, 40.0]) {
          c.drawLine(Offset(8, y), Offset(56, y), _line);
        }
      case Pieces.paredPiedra:
        _rect(c, 8, 12, 56, 54, _stone);
        c.drawLine(const Offset(8, 33), const Offset(56, 33), _line);
        c.drawLine(const Offset(30, 12), const Offset(30, 33), _line);
        c.drawLine(const Offset(40, 33), const Offset(40, 54), _line);
      case Pieces.ventana:
        _rect(c, 8, 12, 56, 54, _wood);
        _rect(c, 22, 22, 42, 40, const Color(0xFFBFE3F0));
      case Pieces.puerta:
        _rect(c, 8, 12, 56, 54, _wood);
        _rect(c, 22, 22, 42, 54, _woodDark);
        _dot(c, const Offset(37, 39), 2, _gold);
      case Pieces.hastial:
        _poly(c, const [Offset(8, 54), Offset(8, 34), Offset(56, 10),
            Offset(56, 54)], _wood);
        for (final y in [30.0, 42.0]) {
          c.drawLine(Offset(8 + (y < 34 ? 16 : 0), y), Offset(56, y), _line);
        }
      case Pieces.techo:
        _poly(c, const [Offset(4, 46), Offset(32, 12), Offset(60, 46)],
            _straw);
      case Pieces.cerca:
        for (final x in [12.0, 32.0, 52.0]) {
          _rect(c, x - 3, 22, x + 3, 54, _wood);
        }
        _rect(c, 6, 30, 58, 35, _woodDark);
      case Pieces.corral:
        for (final x in [8.0, 20.0, 44.0, 56.0]) {
          _rect(c, x - 2.5, 26, x + 2.5, 54, _wood);
        }
        _rect(c, 6, 32, 24, 36, _woodDark);
        _rect(c, 40, 32, 58, 36, _woodDark);
        _rect(c, 6, 44, 24, 48, _woodDark);
        _rect(c, 40, 44, 58, 48, _woodDark);
        _dot(c, const Offset(32, 44), 6, const Color(0xFFF3EBDD));
      case Pieces.establo:
        _rect(c, 8, 30, 56, 54, _wood);
        _poly(c, const [Offset(4, 32), Offset(32, 10), Offset(60, 32)],
            _straw);
      case Pieces.nido:
        _poly(c, const [Offset(8, 34), Offset(56, 34), Offset(48, 50),
            Offset(16, 50)], _straw);
        _dot(c, const Offset(32, 30), 7, const Color(0xFFF3EBDD));
      case Pieces.mesa:
        _rect(c, 6, 24, 58, 32, _wood);
        _rect(c, 10, 32, 16, 54, _woodDark);
        _rect(c, 48, 32, 54, 54, _woodDark);
        _rect(c, 22, 16, 34, 24, _stone);
      case Pieces.cofre:
        _rect(c, 10, 28, 54, 52, _wood);
        _poly(c, const [Offset(10, 28), Offset(14, 16), Offset(50, 16),
            Offset(54, 28)], _woodDark);
        _rect(c, 29, 26, 35, 34, _gold);
      case Pieces.maceta:
        _poly(c, const [Offset(16, 30), Offset(48, 30), Offset(42, 54),
            Offset(22, 54)], const Color(0xFFC0714A));
        _poly(c, const [Offset(32, 30), Offset(22, 14), Offset(30, 20)],
            const Color(0xFF6DA34A));
        _poly(c, const [Offset(32, 30), Offset(42, 12), Offset(36, 22)],
            const Color(0xFF6DA34A));
      case Pieces.farol:
        _rect(c, 30, 20, 34, 58, _woodDark);
        _poly(c, const [Offset(24, 10), Offset(40, 10), Offset(38, 26),
            Offset(26, 26)], const Color(0xFFFFD27A));
      case Pieces.farolCobre:
        _rect(c, 30, 24, 34, 58, _woodDark);
        _poly(c, const [Offset(24, 12), Offset(40, 12), Offset(40, 28),
            Offset(24, 28)], const Color(0xFFFFD27A));
        _poly(c, const [Offset(22, 12), Offset(32, 4), Offset(42, 12)],
            const Color(0xFFC6743A));
        _rect(c, 22, 28, 42, 31, const Color(0xFFC6743A));
      case Pieces.veletaCobre:
        _rect(c, 30, 22, 34, 58, _woodDark);
        _rect(c, 14, 16, 50, 19, const Color(0xFFC6743A));
        _poly(c, const [Offset(50, 17), Offset(42, 10), Offset(42, 24)],
            const Color(0xFFC6743A));
        _poly(c, const [Offset(16, 17), Offset(8, 8), Offset(8, 26)],
            const Color(0xFF5C9E85));
      // v3 (`construccion_v3.md` §2.1): pilar, zócalo y viga.
      case Pieces.pilarPiedra:
        _rect(c, 24, 8, 40, 58, _stone);
        _rect(c, 21, 6, 43, 12, _stone);
        _rect(c, 24, 26, 40, 30, const Color(0xFF8E8A80));
        _rect(c, 24, 42, 40, 46, const Color(0xFF8E8A80));
      case Pieces.cimientoPiedra:
        _rect(c, 8, 20, 56, 26, const Color(0xFF8E8A80));
        _rect(c, 10, 26, 54, 50, _stone);
        _rect(c, 10, 36, 54, 38, const Color(0xFF8E8A80));
        _rect(c, 6, 50, 58, 56, const Color(0xFF8E8A80));
      case Pieces.zocaloPiedra:
        _rect(c, 6, 22, 30, 38, _stone);
        _rect(c, 30, 22, 58, 38, _stone);
        _rect(c, 6, 38, 22, 54, _stone);
        _rect(c, 22, 38, 44, 54, _stone);
        _rect(c, 44, 38, 58, 54, _stone);
      case Pieces.vigaMadera:
        _poly(c, const [Offset(6, 26), Offset(58, 26), Offset(58, 38),
            Offset(6, 38)], _woodDark);
        _dot(c, const Offset(12, 32), 2.5, _woodDark);
        _dot(c, const Offset(52, 32), 2.5, _woodDark);
      // Etapa 2 de v3: techos de 45°, cumbreras y hastiales de 45°.
      case Pieces.faldon45Tablas || Pieces.faldon45Tejas || Pieces.faldon45Paja:
        _poly(c, const [Offset(8, 56), Offset(56, 8), Offset(56, 20),
            Offset(20, 56)], switch (id) {
          Pieces.faldon45Tejas => const Color(0xFFAD4D33),
          Pieces.faldon45Paja => const Color(0xFFDBB866),
          _ => const Color(0xFFA87547),
        });
      case Pieces.cumbreraTablas ||
            Pieces.cumbreraTejas ||
            Pieces.cumbrera45Tablas ||
            Pieces.cumbrera45Tejas:
        final steep = id == Pieces.cumbrera45Tablas ||
            id == Pieces.cumbrera45Tejas;
        final tip = steep ? 10.0 : 24.0;
        _poly(c, [const Offset(6, 48), Offset(32, tip), const Offset(58, 48),
            const Offset(50, 52), Offset(32, tip + 12), const Offset(14, 52)],
            id == Pieces.cumbreraTejas || id == Pieces.cumbrera45Tejas
                ? const Color(0xFFAD4D33)
                : const Color(0xFFA87547));
      case Pieces.hastialCumbrera45:
        _rect(c, 10, 24, 54, 58, const Color(0xFFA87547));
        _poly(c, const [Offset(10, 24), Offset(54, 24), Offset(32, 6)],
            const Color(0xFFA87547));
      case Pieces.paredDiagonal || Pieces.paredDiagonalPiedra:
        _poly(c, const [Offset(6, 50), Offset(14, 58), Offset(58, 14),
            Offset(50, 6)], id == Pieces.paredDiagonal
            ? const Color(0xFFA87547)
            : _stone);
      case Pieces.hastial45 || Pieces.hastial45Ladrillo:
        final col = id == Pieces.hastial45
            ? const Color(0xFFA87547)
            : const Color(0xFFB85F40);
        _rect(c, 10, 34, 54, 58, col);
        _poly(c, const [Offset(10, 34), Offset(54, 34), Offset(54, 6)], col);
      // Etapa 2b de v3.
      case _ when Pieces.roofCorners.containsKey(id):
        final k = Pieces.roofCorners[id]!;
        final col =
            k.tiles ? const Color(0xFFAD4D33) : const Color(0xFFA87547);
        final top = k.steep ? 8.0 : 18.0;
        if (k.outer) {
          _poly(c, [const Offset(6, 56), Offset(32, top),
              const Offset(58, 56)], col);
          _poly(c, [Offset(32, top), const Offset(58, 56),
              const Offset(46, 56)], const Color(0x33000000));
        } else {
          _poly(c, [Offset(6, top), const Offset(32, 56), Offset(58, top),
              const Offset(58, 56), const Offset(6, 56)], col);
          _poly(c, [Offset(30, top + 6), const Offset(32, 56),
              Offset(34, top + 6)], const Color(0x44000000));
        }
      case Pieces.vigaDiagonal || Pieces.vigaDiagonal45:
        final y = id == Pieces.vigaDiagonal ? 24.0 : 8.0;
        _poly(c, [const Offset(6, 50), Offset(54, y), Offset(58, y + 8),
            const Offset(10, 58)], _woodDark);
      case Pieces.paredTroncos ||
            Pieces.mediaParedTroncos ||
            Pieces.hastialTroncos ||
            Pieces.marcoPuertaTroncos ||
            Pieces.marcoVentanaTroncos:
        final t = id == Pieces.mediaParedTroncos ? 34.0 : 10.0;
        for (var y = t; y < 56; y += 8) {
          _rect(c, 4, y, 60, y + 7, _wood);
          _dot(c, Offset(6, y + 3.5), 3.5, _woodDark);
          _dot(c, Offset(58, y + 3.5), 3.5, _woodDark);
        }
        if (id == Pieces.hastialTroncos) {
          _poly(c, const [Offset(6, 10), Offset(58, 10), Offset(58, 0)],
              _wood);
        }
        _frameIcon(c, id);
      case Pieces.posteTroncos:
        _rect(c, 25, 6, 39, 58, _wood);
        _dot(c, const Offset(32, 8), 7, _woodDark);
      case Pieces.lomaEsquina:
        _poly(c, const [Offset(6, 52), Offset(58, 52), Offset(58, 14)],
            const Color(0xFF8A6A48));
        _poly(c, const [Offset(6, 46), Offset(58, 46), Offset(58, 10)],
            const Color(0xFF6FA347));
      case Pieces.techoPasto:
        _rect(c, 6, 34, 58, 42, _wood);
        _rect(c, 6, 24, 58, 34, const Color(0xFF8A6A48));
        _rect(c, 6, 18, 58, 24, const Color(0xFF6FA347));
      case Pieces.piloteTronco:
        _rect(c, 25, 6, 39, 52, _wood);
        _dot(c, const Offset(32, 8), 7, _woodDark);
        _rect(c, 18, 50, 46, 58, _stone);
      case Pieces.vigaTroncos:
        _rect(c, 4, 26, 60, 38, _wood);
        _dot(c, const Offset(6, 32), 6, _woodDark);
        _dot(c, const Offset(58, 32), 6, _woodDark);
      case Pieces.hastialSillar || Pieces.hastialAdobe:
        final col = id == Pieces.hastialSillar
            ? const Color(0xFFCCC2AB)
            : const Color(0xFFD4AB78);
        _rect(c, 10, 30, 54, 58, col);
        _poly(c, const [Offset(10, 30), Offset(54, 30), Offset(54, 12)], col);
      case Pieces.mediaParedAdobe:
        _rect(c, 6, 34, 58, 58, const Color(0xFFD4AB78));
      case _ when Pieces.frames.containsKey(id):
        final col = switch (Pieces.frames[id]!.wall) {
          Pieces.paredLadrillo => const Color(0xFFB85F40),
          Pieces.paredAdobe => const Color(0xFFD4AB78),
          Pieces.paredSillar => const Color(0xFFCCC2AB),
          _ => _stone,
        };
        _rect(c, 6, 6, 58, 58, col);
        _frameIcon(c, id);
      case Pieces.altar:
        _rect(c, 18, 26, 46, 54, _stone);
        _poly(c, const [Offset(32, 6), Offset(40, 18), Offset(32, 26),
            Offset(24, 18)], const Color(0xFF9FD8E8));
      case Pieces.balsaTroncos ||
            Pieces.mastilVela ||
            Pieces.espadilla ||
            Pieces.caldera ||
            Pieces.corazonTorre ||
            Pieces.rodillo ||
            Pieces.molino ||
            Pieces.ruedaAgua ||
            Pieces.posteHilo ||
            Pieces.posteHierro ||
            Pieces.taladro:
        c.drawPicture(_meshIcons[id] ??= _meshIcon(id));
      default:
        _dot(c, const Offset(32, 32), 14, _stone);
    }
  }

  static final Map<String, Picture> _meshIcons = {};

  /// La malla misma de la pieza en proyección ortográfica, de atrás para
  /// adelante y con luz por cara: el ícono es la pieza, no un dibujo.
  static Picture _meshIcon(String id) {
    final m = PieceMeshes.model(id);
    final tris = <(double, List<vm.Vector3>, int)>[];
    void add(List<vm.Vector3> p, vm.Vector3 n, vm.Vector3 col) {
      final light = 0.62 + 0.38 * n.dot(vm.Vector3(0.3, 0.8, 0.52)).abs();
      int ch(double v) =>
          (math.pow((v * light).clamp(0.0, 1.0), 1 / 2.2) * 255).round();
      final q = [
        for (final v in p)
          vm.Vector3(
            0.866 * v.x - 0.5 * v.z,
            0.9 * v.y - 0.43 * (0.5 * v.x + 0.866 * v.z),
            0.9 * (0.5 * v.x + 0.866 * v.z) + 0.43 * v.y,
          ),
      ];
      tris.add((
        (q[0].z + q[1].z + q[2].z) / 3,
        q,
        0xFF000000 | ch(col.x) << 16 | ch(col.y) << 8 | ch(col.z),
      ));
    }

    for (var t = 0; t < m.indices.length; t += 3) {
      final k = m.indices[t];
      add([for (var j = 0; j < 3; j++) m.position(m.indices[t + j])],
          m.normal(k),
          vm.Vector3(m.colors[k * 4], m.colors[k * 4 + 1], m.colors[k * 4 + 2]));
    }
    // Lo que se mueve: la vela llena y el remo.
    void quad(vm.Vector3 a, vm.Vector3 b, vm.Vector3 c, vm.Vector3 d,
        vm.Vector3 col) {
      final n = (b - a).cross(c - a)..normalize();
      add([a, b, c], n, col);
      add([b, d, c], n, col);
    }

    // Las partes que giran, en su lugar.
    void moving(EnergyPart part, double y, double z) {
      final a = energyPart(part);
      for (var t = 0; t < a.indices.length; t += 3) {
        final k = a.indices[t];
        add([
          for (var j = 0; j < 3; j++)
            a.position(a.indices[t + j]) + vm.Vector3(0, y, z),
        ], a.normal(k),
            vm.Vector3(a.colors[k * 4], a.colors[k * 4 + 1], a.colors[k * 4 + 2]));
      }
    }

    if (id == Pieces.molino) {
      moving(EnergyPart.cap, EnergyMounts.millAxle, 0);
      moving(EnergyPart.sails, EnergyMounts.millAxle, EnergyMounts.millNose);
    }
    if (id == Pieces.ruedaAgua) {
      moving(EnergyPart.wheel, EnergyMounts.wheelAxle, 0);
    }
    if (id == Pieces.taladro) {
      moving(EnergyPart.head, EnergyMounts.drillHead, 0);
      moving(EnergyPart.bit, EnergyMounts.drillHead, 0.6);
    }
    if (id == Pieces.mastilVela) {
      const nx = SailShape.columns, ny = SailShape.rows;
      vm.Vector3 at(int i, int j) =>
          SailShape.point(i / nx * 2 - 1, j / ny, 1, 0.8, 0) / 1.5;
      for (var j = 0; j < ny; j++) {
        for (var i = 0; i < nx; i++) {
          quad(at(i, j), at(i + 1, j), at(i, j + 1), at(i + 1, j + 1),
              vm.Vector3(0.84, 0.75, 0.57) * (i.isEven ? 1.0 : 0.88));
        }
      }
    }
    if (id == Pieces.espadilla) {
      final wood = vm.Vector3(0.36, 0.2, 0.09);
      vm.Vector3 p(double s, double w) => vm.Vector3(w, 0.15 - s * 0.27, s);
      quad(p(-0.4, -0.018), p(-0.4, 0.018), p(0.62, -0.018), p(0.62, 0.018),
          wood);
      quad(p(0.62, -0.04), p(0.62, 0.04), p(0.95, -0.075), p(0.95, 0.075),
          wood * 1.2);
    }
    tris.sort((a, b) => a.$1.compareTo(b.$1));
    var x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
    for (final (_, q, _) in tris) {
      for (final v in q) {
        x0 = math.min(x0, v.x);
        x1 = math.max(x1, v.x);
        y0 = math.min(y0, v.y);
        y1 = math.max(y1, v.y);
      }
    }
    final s = 56 / math.max(x1 - x0, y1 - y0);
    Offset to(vm.Vector3 v) => Offset(
        32 + (v.x - (x0 + x1) / 2) * s, 32 - (v.y - (y0 + y1) / 2) * s);
    final rec = PictureRecorder();
    final c = Canvas(rec);
    for (final (_, q, rgb) in tris) {
      final path = Path()..addPolygon([for (final v in q) to(v)], true);
      c
        ..drawPath(path, Paint()..color = Color(rgb))
        // El borde del mismo color tapa la juntura entre triángulos.
        ..drawPath(
            path,
            Paint()
              ..color = Color(rgb)
              ..style = PaintingStyle.stroke
              ..strokeWidth = 0.5);
    }
    return rec.endRecording();
  }

  /// El hueco de un marco (2b) sobre su pared: puerta o ventana.
  static void _frameIcon(Canvas c, String id) {
    final f = Pieces.frames[id];
    if (f == null) return;
    _rect(c, 20, f.door ? 16 : 18, 44, f.door ? 58 : 42, _woodDark);
    _rect(c, 23, f.door ? 19 : 21, 41, f.door ? 58 : 39,
        f.door ? _wood : const Color(0xFF9FD8E8));
  }

  @override
  bool shouldRepaint(PieceIconPainter old) => old.id != id;
}
