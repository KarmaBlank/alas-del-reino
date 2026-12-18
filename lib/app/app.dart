import 'package:material_ui/material_ui.dart';

import '../features/voxels/presentation/voxel_lab_page.dart';
import '../features/world/presentation/world_page.dart';
import '../features/worlds/presentation/worlds.dart';
import 'loading_screen.dart';

class AlasDelReinoApp extends StatelessWidget {
  const AlasDelReinoApp({super.key, this.voxelLab = false});

  final bool voxelLab;

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Worldloom',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(
        colorSchemeSeed: const Color(0xFF4C8C4A),
        brightness: Brightness.dark,
      ),
      home: Scaffold(
        body: voxelLab
            ? const VoxelLabPage()
            // La página del juego se vuelve a montar en cada cambio de
            // mundo, con la carga de Flutter encima (`mundos.md` §8).
            : GameShell(
                page: (page) => WorldPage(key: ValueKey(page)),
              ),
      ),
    );
  }
}

/// La página del juego, que se vuelve a montar en cada cambio de mundo,
/// con la carga de Flutter encima (`mundos.md` §8).
class GameShell extends StatelessWidget {
  const GameShell({super.key, required this.page});

  /// La página de la partida número [page] (`Worlds.page`).
  final Widget Function(int page) page;

  @override
  Widget build(BuildContext context) {
    // `expand`: el único hijo sin posición es la carga, que oculta mide
    // 0×0; con el ajuste suelto el Stack medía eso y el juego no se veía.
    return Stack(
      fit: StackFit.expand,
      children: [
        ValueListenableBuilder<int?>(
          valueListenable: Worlds.page,
          builder: (context, n, _) => n == null
              ? const ColoredBox(color: Color(0xFF0D1828))
              : page(n),
        ),
        const LoadingScreen(),
      ],
    );
  }
}
