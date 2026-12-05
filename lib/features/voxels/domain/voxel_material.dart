/// Materiales de los voxels (`docs/specs/micro_voxels.md` §4).
///
/// Cada voxel guarda un byte con su material; el agua va aparte (cuánta
/// agua hay en una celda de aire).
abstract final class VoxelMaterial {
  static const air = 0;
  static const stone = 1;
  static const dirt = 2;
  static const grass = 3;
  static const sand = 4;
  static const wood = 5;
  static const leaves = 6;

  /// Briznas de pasto: un cubito suelto sobre el pasto. Se ve, pero no
  /// estorba (no es sólido para la física) y se cae si le quitan el piso.
  static const tallGrass = 7;
  static const gravel = 8;
  static const flower = 9;

  static const count = 10;

  /// Lo que se dibuja como cubo (todo menos el aire).
  static bool visible(int m) => m != air;

  /// Lo que tapa el paso del agua, la arena y el viajero.
  static bool solid(int m) => m != air && m != tallGrass && m != flower;

  /// Lo que cae si no tiene apoyo: arena y grava se deslizan en talud,
  /// la tierra cae derecho.
  static bool loose(int m) => m == sand || m == gravel;
  static bool falls(int m) => m == dirt || m == grass;

  /// Color lineal (r, g, b) de cada material, pintado como la referencia
  /// del dueño: pasto lima, tierra cálida, piedra gris azulada.
  static const palette = <List<double>>[
    [0, 0, 0], // aire
    [0.2, 0.22, 0.25], // piedra
    [0.22, 0.12, 0.06], // tierra
    [0.2, 0.45, 0.05], // pasto
    [0.62, 0.52, 0.3], // arena
    [0.2, 0.11, 0.05], // madera
    [0.1, 0.3, 0.04], // hojas
    [0.32, 0.6, 0.08], // briznas
    [0.3, 0.29, 0.27], // grava
    [0.8, 0.75, 0.3], // flor
  ];
}
