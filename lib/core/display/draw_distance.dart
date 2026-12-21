/// Distancia de dibujado (`rendimiento.md` §9.7, punto 2): una opción de
/// Esc → Gráficos que multiplica los radios de dibujo de cada tipo.
/// Más allá, solo montañas y titanes con niebla.
enum DrawDistance {
  short('Corta', 0.7),
  medium('Media', 1),
  long('Larga', 1.4);

  const DrawDistance(this.label, this.factor);

  final String label;

  /// Por cuánto se multiplican los radios de dibujo.
  final double factor;

  /// La elegida (la carga el mundo al arrancar; Media si no hay).
  static DrawDistance current = DrawDistance.medium;

  /// Atajo: el factor de la elegida.
  static double get scale => current.factor;

  static DrawDistance parse(String? name) => DrawDistance.values
      .firstWhere((d) => d.name == name, orElse: () => DrawDistance.medium);
}
