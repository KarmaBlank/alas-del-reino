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
            : Stack(
                children: [
                  Positioned.fill(
                    child: ValueListenableBuilder<int?>(
                      valueListenable: Worlds.page,
                      builder: (context, page, _) => page == null
                          ? const ColoredBox(color: Color(0xFF0D1828))
                          : WorldPage(key: ValueKey(page)),
                    ),
                  ),
                  const LoadingScreen(),
                ],
              ),
      ),
    );
  }
}
