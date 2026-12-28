import 'dart:math' as math;
import 'dart:typed_data';

import '../../../core/ui/hud_icon_sdf.dart';

/// Íconos de equipo por fórmulas (`docs/specs/iconografia.md` §3.4): el
/// mismo sistema de campos de distancia que los del HUD, sin halo porque
/// van sobre papel. Dart puro.
abstract final class ItemIconSdf {
  static const ids = [
    'peto_corteza',
    'cota_cuero',
    'cota_escamas',
    'manto_plumas',
    'colmillo',
    'pluma_ligera',
    'brote',
    'lazo',
    'ojo_halcon',
    'escama',
    // Materiales sueltos, bloques y bolsas.
    'tierra', 'arena', 'nieve', 'barro', 'arcilla', 'grava',
    'cemento', 'harina',
    'sillar', 'ladrillo', 'adobe', 'teja', 'vidrio',
    // Del corral.
    'lana', 'leche', 'trufa', 'lazo_ganado',
    'animal_gallina', 'animal_oveja', 'animal_cabra', 'animal_cerdo',
    'animal_uro', 'animal_ciervo',
    // Riendas (`progreso_doma.md` §3).
    'riendas_fibra', 'riendas_cobre', 'riendas_hierro',
  ];

  /// Todos rasterizados a [size] px (para correr en otro isolate).
  static Map<String, Uint8List> rasterAll(int size) => {
    for (final id in ids) id: rasterIconLayers(layers(id), size, halo: 0),
  };

  // --- Formas compartidas ---------------------------------------------

  /// Caja centrada en (cx, cy) de medios lados (a, b).
  static double box(
    double x,
    double y,
    double cx,
    double cy,
    double a,
    double b,
  ) {
    final dx = (x - cx).abs() - a, dy = (y - cy).abs() - b;
    final ox = math.max(dx, 0.0), oy = math.max(dy, 0.0);
    return math.sqrt(ox * ox + oy * oy) + math.min(math.max(dx, dy), 0.0);
  }

  /// Hoja (vesica) de la punta A a la B con media anchura [w]: la
  /// intersección de dos círculos iguales que pasan por A y B.
  static double leaf(
    double x,
    double y,
    double ax,
    double ay,
    double bx,
    double by,
    double w,
  ) {
    final dx = bx - ax, dy = by - ay, l = math.sqrt(dx * dx + dy * dy);
    final ux = dx / l, uy = dy / l, mx = (ax + bx) / 2, my = (ay + by) / 2;
    final h = l / 2, r = (h * h + w * w) / (2 * w), o = r - w;
    final along = (x - mx) * ux + (y - my) * uy;
    final side = (x - mx) * -uy + (y - my) * ux;
    return opIntersect(
      sdCircle(side, along, o, 0, r),
      sdCircle(side, along, -o, 0, r),
    );
  }

  /// Un trazo de A a B: distancia al segmento, afinado [thin].
  static double line(
    double x,
    double y,
    double ax,
    double ay,
    double bx,
    double by, [
    double thin = 0.35,
  ]) => sdTaperedSegment(x, y, ax, ay, bx, by, 0, 0) + thin;

  /// El chaleco de las armaduras: caja redondeada menos el escote (un
  /// círculo) y menos las sisas (dos círculos simétricos).
  static double vest(double x, double y) => opSubtract(
    opSubtract(
      opRound(box(x, y, 0, -0.6, 6.9, 8.0), 1.6),
      sdCircle(x, y, 0, 10.4, 4.0),
    ),
    sdCircle(x.abs(), y, 11.4, 2.6, 4.6),
  );

  /// [d] recortado a [margin] adentro de [shape].
  static double _in(double d, double shape, [double margin = 1.0]) =>
      math.max(d, shape + margin);

  /// Un montón: tres círculos sobre un piso recto en y = −7,2.
  static double _heap(double x, double y) => opIntersect(
    [
      sdCircle(x, y, -4.6, -5.4, 5.2),
      sdCircle(x, y, 4.8, -5.8, 4.8),
      sdCircle(x, y, 0.2, -2.2, 6.6),
    ].reduce(math.min),
    -7.2 - y,
  );

  static List<HudIconLayer> _pile(int color) => [
    HudIconLayer(_heap, color, glint: true),
    // Tres granos.
    HudIconLayer(
      (x, y) => [
        sdCircle(x, y, -3.4, -3.8, 0),
        sdCircle(x, y, 1.6, -0.6, 0),
        sdCircle(x, y, 4.4, -4.6, 0),
      ].reduce(math.min),
      HudIconPalette.ink,
    ),
  ];

  /// Una bolsa: caja redondeada, cuello atado y boca; [mark] adentro.
  static List<HudIconLayer> _sack(int color, Sdf mark, int markColor) => [
    HudIconLayer(
      (x, y) => opUnion(
        opRound(box(x, y, 0, -3.2, 5.4, 4.2), 2.4),
        sdPolygon(x, y, const [(-3.6, 9), (3.6, 9), (1.8, 3), (-1.8, 3)]),
      ),
      color,
      glint: true,
    ),
    HudIconLayer((x, y) => line(x, y, -2.8, 4.6, 2.8, 4.6, 0), HudIconPalette.ink),
    HudIconLayer(mark, markColor),
  ];

  /// Bloques en perspectiva plana: cada uno (cx, cy, medio ancho, alto).
  static List<HudIconLayer> _blocks(
    int color,
    List<(double, double, double, double)> at,
  ) => [
    for (final (cx, cy, a, b) in at)
      HudIconLayer(
        (x, y) => opRound(box(x, y, cx, cy, a - 0.6, b - 0.6), 0.6),
        color,
        glint: true,
      ),
  ];

  /// Una cabeza de frente: [horns] y orejas detrás, la cara (elipse de
  /// semiejes [fw] × [fh]), ojos y hocico. Todo simétrico en |x|.
  static List<HudIconLayer> _head({
    required int coat,
    required int muzzle,
    double fw = 5.2,
    double fh = 6.8,
    double earX = 9.2,
    double earY = 3.6,
    Sdf? horns,
    int hornColor = 0xFFEADFC4,
    Sdf? wool,
    double muzzleY = -4.6,
    double mw = 3.4,
  }) => [
    if (horns != null) HudIconLayer(horns, hornColor),
    HudIconLayer((x, y) => leaf(x.abs(), y, 2.6, 2.4, earX, earY, 1.8), coat),
    HudIconLayer((x, y) => sdEllipse(x, y, 0, -1.6, fw, fh, 0), coat),
    if (wool != null) HudIconLayer(wool, 0xFFF5EFE0),
    HudIconLayer((x, y) => sdEllipse(x, y, 0, muzzleY, mw, 2.7, 0), muzzle),
    // Ojos y ollares: puntos de tinta.
    HudIconLayer(
      (x, y) => math.min(
        sdCircle(x.abs(), y, 2.7, 0.4, 0),
        sdCircle(x.abs(), y, 1.2, muzzleY, 0) + 0.3,
      ),
      HudIconPalette.ink,
    ),
  ];

  /// Las capas de [id], de abajo arriba (§3.4).
  static List<HudIconLayer> layers(String id) {
    const ink = HudIconPalette.ink, gold = 0xFFE0A63A;
    switch (id) {
      case 'peto_corteza':
        // Vetas verticales de la corteza, de largos distintos.
        return [
          const HudIconLayer(vest, 0xFFA0704A, fillRight: 0xFF85593A),
          HudIconLayer(
            (x, y) => _in(
              [
                line(x, y, -4.6, -8, -4.6, -2),
                line(x, y, -1.6, -4.5, -1.6, 3.5),
                line(x, y, 1.8, -8, 1.8, -0.5),
                line(x, y, 4.8, -6, 4.8, -2.5),
              ].reduce(math.min),
              vest(x, y),
            ),
            ink,
          ),
        ];
      case 'cota_cuero':
        // Costura al medio con tres cruces, y cinturón con hebilla.
        return [
          const HudIconLayer(vest, 0xFFC98F55, fillRight: 0xFFB07A45),
          HudIconLayer(
            (x, y) => _in(
              [
                for (final cy in const [4.0, 1.2, -1.6])
                  line(x.abs(), y, 0, cy, 1.9, cy + 1.2),
              ].reduce(math.min),
              vest(x, y),
              0.4,
            ),
            ink,
          ),
          HudIconLayer(
            (x, y) => _in(box(x, y, 0, -5.8, 12, 1.5), vest(x, y), 0),
            0xFF7A4E2C,
          ),
          HudIconLayer((x, y) => box(x, y, 0, -5.8, 1.6, 1.9), gold),
        ];
      case 'cota_escamas':
        // Tres filas de arcos que se comban hacia abajo, corridas media
        // escama una de otra (paso 4,6).
        return [
          const HudIconLayer(vest, 0xFF6FA39B, fillRight: 0xFF568880),
          HudIconLayer((x, y) {
            var d = double.infinity;
            for (var row = 0; row < 4; row++) {
              final top = 4.6 - row * 3.6, off = row.isEven ? 0.0 : 2.3;
              for (var i = -2; i <= 2; i++) {
                final c = i * 4.6 + off;
                d = math.min(
                  d,
                  sdArc(x, y, c - 2.3, top, c + 2.3, top, 2.2) + 0.35,
                );
              }
            }
            return _in(d, vest(x, y), 0.6);
          }, ink),
        ];
      case 'manto_plumas':
        // Capa: trapecio de hombros angostos y tres puntas de pluma
        // abajo (hojas), con broche.
        double cape(double x, double y) => opUnion(
          opRound(
            sdPolygon(x, y, const [
              (-2.6, 8.4),
              (2.6, 8.4),
              (7.8, -4.4),
              (-7.8, -4.4),
            ]),
            0.8,
          ),
          [
            for (final c in const [-5.8, 0.0, 5.8])
              leaf(x, y, c, 2, c, -10, 3.2),
          ].reduce(math.min),
        );
        return [
          HudIconLayer(cape, 0xFF7C93C4, fillRight: 0xFF657BAB),
          HudIconLayer(
            (x, y) => _in(
              [
                line(x, y, -1.2, 5.5, -5.8, -8),
                line(x, y, 0, 4.5, 0, -8),
                line(x, y, 1.2, 5.5, 5.8, -8),
              ].reduce(math.min),
              cape(x, y),
              0.6,
            ),
            ink,
          ),
          HudIconLayer((x, y) => sdCircle(x, y, 0, 6.6, 1.9), gold),
        ];
      case 'colmillo':
        // Medialuna: círculo menos otro corrido, cortada arriba; y el
        // cordón que lo cuelga.
        return [
          HudIconLayer(
            (x, y) => sdArc(-(x - 5.6).abs(), y, -4.6, 10, 0, 5.4, 1.4),
            ink,
          ),
          HudIconLayer(
            (x, y) => opRound(
              opIntersect(
                opSubtract(
                  sdCircle(x, y, -0.8, 3.2, 8.4),
                  sdCircle(x, y, -3.6, 6.6, 8.0),
                ),
                y - 3.2,
              ),
              0.5,
            ),
            0xFFF3E9CF,
          ),
          HudIconLayer(
            (x, y) => opRound(box(x, y, 5.6, 4.2, 2.3, 1.0), 0.6),
            gold,
          ),
        ];
      case 'pluma_ligera':
        // Hoja a 45° con el raquis y dos cortes en la barba.
        double vane(double x, double y) => opSubtract(
          leaf(x, y, -5, -5.6, 9, 9.4, 4.6),
          opUnion(
            sdTaperedSegment(x, y, 6.6, -1.2, 2.6, 1.4, 0.9, 0.1),
            sdTaperedSegment(x, y, -5.4, 4.4, -1.6, 1.8, 0.9, 0.1),
          ),
        );
        return [
          HudIconLayer((x, y) => line(x, y, -9, -9.6, 5.6, 5.8, 0), ink),
          HudIconLayer(vane, 0xFFDCE8F2),
          HudIconLayer((x, y) => line(x, y, -9, -9.6, 5.6, 5.8), ink),
        ];
      case 'brote':
        // Tallo y dos hojas que salen del mismo punto, sobre una semilla.
        return [
          HudIconLayer((x, y) => line(x, y, 0, -7, 0, 0.5, 0), ink),
          HudIconLayer(
            (x, y) => sdEllipse(x, y, 0, -7.4, 4.2, 2.6, 0),
            0xFFA06A34,
          ),
          HudIconLayer(
            (x, y) => leaf(x, y, 0, -0.5, -9, 6.2, 3.1),
            0xFF7BC25A,
            glint: true,
          ),
          HudIconLayer(
            (x, y) => leaf(x, y, 0, -0.5, 8, 9.2, 3.3),
            0xFF5FA648,
            glint: true,
          ),
        ];
      case 'lazo' || 'lazo_ganado':
        final knot = id == 'lazo' ? 0xFFB5563C : 0xFF4F7FA8;
        // Aro de cuerda (anillo), la punta que cuelga y el nudo.
        return [
          HudIconLayer(
            (x, y) => sdTaperedSegment(x, y, 2.4, -3.6, 7.6, -8.6, 1.5, 1.5),
            0xFFC9A15E,
          ),
          HudIconLayer(
            (x, y) => sdEllipse(x, y, -1.4, 2.2, 7.0, 5.8, 0.5).abs() - 1.5,
            0xFFDDB873,
          ),
          HudIconLayer((x, y) => sdCircle(x, y, 2.4, -3.4, 2.6), knot),
        ];
      case 'riendas_fibra' || 'riendas_cobre' || 'riendas_hierro':
        final (strap, ring) = switch (id) {
          'riendas_fibra' => (0xFFC9B26A, 0xFF9C8A4E),
          'riendas_cobre' => (0xFF7A4E2E, 0xFFD08A4A),
          _ => (0xFF4A3A30, 0xFFAEB8C2),
        };
        // Las dos correas (media elipse abierta abajo), el bocado y las
        // argollas en las puntas.
        double loop(double x, double y) => math.max(
          sdEllipse(x, y, 0, 0.6, 6.4, 7.6, 0).abs() - 1.15,
          -(y + 4.6),
        );
        return [
          HudIconLayer(loop, strap),
          HudIconLayer(
            (x, y) => sdTaperedSegment(x, y, -4.6, -5.4, 4.6, -5.4, 1.0, 1.0),
            ring,
          ),
          HudIconLayer(
            (x, y) => math.min(
              sdCircle(x, y, -5.8, -5.4, 2.3).abs() - 0.95,
              sdCircle(x, y, 5.8, -5.4, 2.3).abs() - 0.95,
            ),
            ring,
          ),
        ];
      case 'ojo_halcon':
        // Hoja horizontal, iris y pupila; la ceja del halcón encima.
        return [
          HudIconLayer(
            (x, y) => leaf(x, y, -10, -1.4, 10, -1.4, 5.8),
            0xFFF3E9CF,
          ),
          HudIconLayer((x, y) => sdCircle(x, y, 0, -1.4, 4.0), gold),
          HudIconLayer((x, y) => sdCircle(x, y, 0, -1.4, 1.2), ink),
          HudIconLayer(
            (x, y) => sdTaperedSegment(x, y, -9.4, 5.2, 7.4, 8.2, 0.4, 1.5),
            0xFF8B5E3C,
          ),
        ];
      case 'escama':
        // Gota al revés (la del maná con la punta abajo) y dos anillos
        // de crecimiento: arcos de la misma comba.
        final drop = hudDropShape(cy: -2.2, r: 7.2, tipY: 9.4);
        double scale(double x, double y) => opRound(
          opUnion(
            sdCircle(x, -y, 0, drop.cy, drop.r),
            sdPolygon(x, -y, drop.wedge),
          ),
          0.6,
        );
        return [
          HudIconLayer(scale, 0xFF7FB8AE, fillRight: 0xFF66A096),
          HudIconLayer(
            (x, y) => _in(
              math.min(
                sdArc(x, y, 5.2, 2.6, -5.2, 2.6, 3.2) + 0.35,
                sdArc(x, y, 4.0, -1.6, -4.0, -1.6, 2.4) + 0.35,
              ),
              scale(x, y),
            ),
            ink,
          ),
        ];
      case 'tierra':
        return _pile(0xFF8A6242);
      case 'arena':
        return _pile(0xFFE6CB8B);
      case 'nieve':
        return _pile(0xFFEFF6FB);
      case 'barro':
        return _pile(0xFF5E4636);
      case 'arcilla':
        return _pile(0xFFC77B58);
      case 'grava':
        // Piedras sueltas: cinco círculos apilados.
        return [
          for (final (cx, cy, r, c) in const [
            (-6.0, -5.4, 3.4, 0xFF9A958C),
            (0.4, -5.8, 3.2, 0xFFB4AEA3),
            (6.4, -5.2, 3.5, 0xFF87827A),
            (-2.8, -0.4, 3.3, 0xFFB4AEA3),
            (3.4, -0.2, 3.5, 0xFF9A958C),
            (0.2, 5.0, 3.0, 0xFFC4BEB3),
          ])
            HudIconLayer((x, y) => sdCircle(x, y, cx, cy, r), c),
        ];
      case 'cemento':
        return _sack(
          0xFFB9B4AA,
          (x, y) => box(x, y, 0, -3.4, 2.6, 1.8),
          0xFF7E7A73,
        );
      case 'harina':
        // Una espiga: tres hojas.
        return _sack(
          0xFFEFE3C6,
          (x, y) => opUnion(
            leaf(x, y, 0, -6.6, 0, 0.4, 1.4),
            leaf(x.abs(), y, 0, -6, 3.4, -1.6, 1.2),
          ),
          gold,
        );
      case 'sillar':
        return _blocks(0xFFA9A49A, const [(0, -0.4, 8.6, 6.2)])
          ..add(
            HudIconLayer(
              (x, y) => math.min(
                line(x, y, -4.6, 1.6, -1.4, 1.6),
                line(x, y, 2, -3.4, 5, -3.4),
              ),
              ink,
            ),
          );
      case 'ladrillo':
        // Dos abajo y uno arriba, a soga.
        return _blocks(0xFFC4603F, const [
          (-4.7, -4.4, 4.6, 3.3),
          (4.7, -4.4, 4.6, 3.3),
          (0, 2.6, 4.6, 3.3),
        ]);
      case 'adobe':
        // Un bloque con briznas de paja.
        return _blocks(0xFFC79A66, const [(0, -0.4, 8.6, 5.4)])
          ..add(
            HudIconLayer(
              (x, y) => [
                line(x, y, -5.4, 1.4, -2.6, 2.4),
                line(x, y, -1.4, -2.4, 1.6, -1.4),
                line(x, y, 3, 1.8, 5.6, 0.6),
              ].reduce(math.min),
              ink,
            ),
          );
      case 'teja':
        // Medio caño: anillo cortado por y > −4.
        return [
          HudIconLayer(
            (x, y) => opIntersect(
              opSubtract(
                sdCircle(x, y, 0, -4, 9),
                sdCircle(x, y, 0, -4, 5),
              ),
              -4.6 - y,
            ),
            0xFFC96F47,
            glint: true,
          ),
        ];
      case 'vidrio':
        double pane(double x, double y) =>
            opRound(box(x, y, 0, 0, 6.6, 7.6), 0.8);
        return [
          HudIconLayer(pane, 0xFFBFE3EA),
          HudIconLayer(
            (x, y) => math.max(
              math.min(
                line(x, y, -4, -1.4, 1.4, 5, 0.5),
                line(x, y, -2.4, -4.8, 4, 2.6, 0.5),
              ),
              pane(x, y) + 1.2,
            ),
            HudIconPalette.paper,
          ),
        ];
      case 'lana':
        // Copo: seis círculos en ronda y uno al medio.
        return [
          HudIconLayer((x, y) {
            var d = sdCircle(x, y, 0, 0, 5.4);
            for (var i = 0; i < 6; i++) {
              final a = i * math.pi / 3;
              d = math.min(
                d,
                sdCircle(x, y, 5.2 * math.cos(a), 4.6 * math.sin(a), 3.6),
              );
            }
            return d;
          }, 0xFFF5EFE0),
          HudIconLayer(
            (x, y) => math.min(
              sdArc(x, y, -3.6, 1.4, 0.4, 1.4, 1.6) + 0.35,
              sdArc(x, y, 0.2, -2.2, 4.2, -2.2, 1.6) + 0.35,
            ),
            ink,
          ),
        ];
      case 'leche':
        // Botella: cuerpo, cuello y tapa.
        return [
          HudIconLayer(
            (x, y) => opUnion(
              opRound(box(x, y, 0, -3.6, 3.6, 4.2), 1.6),
              box(x, y, 0, 4, 2.2, 3.6),
            ),
            0xFFFBF8F0,
          ),
          HudIconLayer(
            (x, y) => opRound(box(x, y, 0, 8.2, 2.4, 0.7), 0.4),
            0xFF5C8FBF,
          ),
        ];
      case 'trufa':
        // Bola con verrugas, de la tierra.
        return [
          HudIconLayer(
            (x, y) => [
              sdCircle(x, y, 0, -0.6, 7.0),
              sdCircle(x, y, -4.8, 3.2, 2.8),
              sdCircle(x, y, 4.4, 3.6, 2.6),
              sdCircle(x, y, 5.6, -3.4, 2.6),
            ].reduce(math.min),
            0xFF6B4A3A,
            glint: true,
          ),
          HudIconLayer(
            (x, y) => [
              sdCircle(x, y, -2.4, -1.4, 0),
              sdCircle(x, y, 1.6, 0.8, 0),
              sdCircle(x, y, 1.4, -4.2, 0),
            ].reduce(math.min),
            ink,
          ),
        ];
      case 'animal_gallina':
        // De perfil: cresta, cabeza, pico y barbilla.
        return [
          HudIconLayer(
            (x, y) => [
              sdCircle(x, y, -3.4, 6.6, 2.0),
              sdCircle(x, y, 0, 7.8, 2.2),
              sdCircle(x, y, 3, 6.4, 1.8),
            ].reduce(math.min),
            0xFFD9473F,
          ),
          HudIconLayer(
            (x, y) => sdPolygon(x, y, const [(4, 3), (10, 0.4), (4, -1.6)]),
            gold,
          ),
          HudIconLayer(
            (x, y) => sdEllipse(x, y, 4.6, -4.4, 1.7, 2.4, 0),
            0xFFD9473F,
          ),
          HudIconLayer(
            (x, y) => opUnion(
              sdCircle(x, y, 0, 1.4, 5.4),
              opIntersect(
                sdEllipse(x, y, -2.4, -7, 6.6, 7.6, 0),
                -9 - y,
              ),
            ),
            0xFFF5EFE0,
          ),
          HudIconLayer((x, y) => sdCircle(x, y, 1.8, 2.2, 0), ink),
        ];
      case 'animal_oveja':
        return _head(
          coat: 0xFF6B5B50,
          muzzle: 0xFF86756A,
          fw: 4.6,
          fh: 6.6,
          earX: 9.6,
          earY: 0.4,
          // Copete de lana: tres círculos.
          wool: (x, y) => math.min(
            sdCircle(x, y, 0, 6.0, 3.4),
            sdCircle(x.abs(), y, 3.8, 4.4, 2.8),
          ),
        );
      case 'animal_cabra':
        return _head(
          coat: 0xFFE9DEC8,
          muzzle: 0xFFCDB99A,
          fw: 4.4,
          earX: 9.4,
          earY: -0.4,
          // Cuernos hacia atrás: casi verticales.
          horns: (x, y) =>
              sdTaperedSegment(x.abs(), y, 1.8, 3.6, 4.2, 9.4, 1.5, 0.4),
          hornColor: 0xFF9C8A70,
        );
      case 'animal_cerdo':
        return _head(
          coat: 0xFFEFA9A0,
          muzzle: 0xFFD98379,
          fw: 7.2,
          earX: 7.4,
          earY: 8.6,
          muzzleY: -3.4,
          mw: 3.8,
        );
      case 'animal_uro':
        return _head(
          coat: 0xFF7A5238,
          muzzle: 0xFFD8C3A5,
          fw: 5.8,
          earX: 9.4,
          earY: 0.2,
          // Cuernos anchos: salen de costado y suben.
          horns: (x, y) => math.min(
            sdTaperedSegment(x.abs(), y, 2.4, 4.2, 7.8, 5.4, 1.7, 1.3),
            sdTaperedSegment(x.abs(), y, 7.8, 5.4, 9.2, 9.6, 1.3, 0.3),
          ),
        );
      case 'animal_ciervo':
        return _head(
          coat: 0xFFB9814F,
          muzzle: 0xFFE8D3B0,
          fw: 4.4,
          earX: 9.0,
          earY: 1.6,
          // Asta: un tronco y dos puntas.
          horns: (x, y) => [
            sdTaperedSegment(x.abs(), y, 1.6, 3.6, 5.2, 9.8, 0.7, 0.3),
            sdTaperedSegment(x.abs(), y, 3.2, 6.4, 8.8, 8.0, 0.5, 0.2),
          ].reduce(math.min),
          hornColor: 0xFF8A6A48,
        );
      default:
        throw ArgumentError.value(id, 'id', 'sin fórmula');
    }
  }
}
