# Copia de flutter_scene 0.24.6 para Worldloom

Origen: https://pub.dev/packages/flutter_scene/versions/0.24.6 (licencia MIT,
ver `LICENSE`). Sin `test`, `example`, `screenshots`, `skills` ni `tool`.
El porqué está en `docs/specs/rendimiento.md` §10. Los cambios en el código
llevan la palabra «Worldloom».

| Cambio | Archivos |
|---|---|
| El recorrido previo solo entra a los nodos que cambiaron o que hacen algo cada cuadro | `node.dart`, `mesh.dart`, `instanced_mesh.dart`, `geometry/geometry.dart`, `components/*`, `decal.dart`, `render/draw_owner.dart`, `render/render_scene.dart` |
| Cambiar entre materiales opacos simples no rehace las sombras guardadas | `scene.dart`, `render/shadow_encoder.dart` |
| Un espejo apagado no desactiva el recorte de sombras | `scene.dart`, `render/render_scene.dart` |
| Los datos del pase se suben una vez en profundidad y sombras | `render/depth_prepass.dart`, `render/shadow_encoder.dart` |
| Las luces de cada celda de la pantalla son un número (un bit por luz), no una lista con clave de texto | `render/punctual_lights.dart` |
| Al moverse algo, el árbol de recorte refresca solo su hoja y las de arriba | `render/bvh.dart`, `render/render_scene.dart`, `components/*mesh_component.dart` |
| Las instancias a la vista se copian por tramos seguidos | `render/instance_packing.dart` |
| `InstanceRange`: no se manda a dibujar la instancia que el material pinta en cero por su distancia | `instanced_mesh.dart`, `render/render_scene.dart`, `components/instanced_mesh_component.dart`, `scene.dart` |
| `Occlusion`: color y profundidad de la pantalla se saltan lo que el juego da por tapado; una respuesta guardada por dibujo o instancia | `render/occlusion.dart`, `render/render_scene.dart`, `render/depth_prepass.dart`, `scene_encoder.dart`, `scene.dart` |
| `SceneDepthReuse`: sin MSAA ni efectos que pidan la profundidad antes, no hay pasada previa; la distancia sale de la profundidad del color (el juego lo enciende fuera de Alta; `ALAS_UNA=0` lo apaga) | `render/depth_prepass.dart`, `render/scene_pass.dart`, `render/viewport_camera.dart`, `light.dart`, `scene.dart`, `shaders/flutter_scene_depth_to_linear.frag` |

`Node.debugFullPrePass = true` vuelve al recorrido entero, para comparar.
`InstanceRange.enabled = false` manda todos los niveles, para comparar.
`Occlusion.enabled = false` dibuja también lo tapado, para comparar.

Al pasar a una versión nueva: la 0.25 trae lo último de la tabla, pero invierte
un eje del mundo.
