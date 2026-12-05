import 'package:material_ui/material_ui.dart';

import '../features/voxels/presentation/voxel_lab_page.dart';
import '../features/world/presentation/world_page.dart';

class AlasDelReinoApp extends StatelessWidget {
  const AlasDelReinoApp({super.key, this.voxelLab = false});

  final bool voxelLab;

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Alas del Reino',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(
        colorSchemeSeed: const Color(0xFF4C8C4A),
        brightness: Brightness.dark,
      ),
      home: Scaffold(body: voxelLab ? const VoxelLabPage() : const WorldPage()),
    );
  }
}
