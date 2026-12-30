# Spec: Instalador, actualizaciones y notas del parche

Estado: **Aprobado** (2026-12-04), con las cuatro propuestas de §9:
**un solo repo público con el código y los releases,
`KarmaBlank/alas-del-reino`** (el dueño lo eligió en vez del repo solo de
releases), primera versión 0.1.0, notas que se abren solas una vez al estrenar
versión, y commit de todo lo actual (menos `density_field.dart`).

Pedido del dueño: «que sea como Ecos del Tiempo: un instalador, que se
pueda actualizar y lanzar notas del parche». Se copia lo que ya funciona
en Ecos (`echos-release/docs/specs/distribution.md`), adaptado.

Código: `installer/alas_del_reino.iss`, `tool/release.ps1`,
`src/Features/Update/{domain,data,presentation}`, `docs/release_notes/`.

## 1. Objetivo

Un amigo baja **un solo archivo** (`AlasDelReino-Setup-X.Y.Z.exe`), lo
abre y queda instalado, con acceso en el menú Inicio. Después, cuando
sale una versión nueva, el juego lo avisa al abrir y se actualiza con un
botón: se cierra, instala y se vuelve a abrir solo. Cada versión trae
sus **notas del parche** (qué cambió), que se ven al actualizar y desde
la pantalla de inicio.

## 2. Instalador (Inno Setup 6, como Ecos)

- Ya está instalado en esta PC:
  `%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`.
- **Por usuario, sin pedir permisos de administrador**
  (`PrivilegesRequired=lowest`). Se instala en
  `%LOCALAPPDATA%\Programs\Alas del Reino`, sin preguntar la carpeta.
- Acceso directo en el menú Inicio y, opcional (casilla), en el
  escritorio. Se desinstala desde «Aplicaciones instaladas».
- `AppId`: un GUID propio, **fijo para siempre**. Es lo que hace que una
  versión nueva se instale encima de la vieja.
- Trae las DLL de Visual C++ (`msvcp140`, `vcruntime140`,
  `vcruntime140_1`): así no falla en una PC que no las tenga. Windows 10
  o más nuevo. Textos en español.
- Cierra el juego si está abierto (`CloseApplications=force`) y borra la
  carpeta `data` vieja antes de copiar.
- `/RELAUNCH` (propio, como en Ecos): en modo silencioso, vuelve a abrir
  el juego al terminar.
- Los datos guardados (`%APPDATA%\alas_del_reino`: nombre, cámara, notas
  vistas) no se tocan al actualizar ni al desinstalar.
- Sin firma digital (como Ecos): la **primera** instalación muestra
  «Windows protegió su PC» → «Más información → Ejecutar de todas
  formas». Las actualizaciones no lo muestran, porque el juego baja el
  archivo él mismo.

## 3. Versión

- La fuente es `pubspec.yaml` (`version: X.Y.Z+N`). Se empieza en
  **0.1.0** (la primera que reciben los amigos).
- `tool/release.ps1` la escribe y genera `src/App/AppVersion.cs`
  (`const appVersion = 'X.Y.Z';`). Una prueba revisa que coincidan.
- La versión se ve abajo a la derecha de la pantalla de inicio.
- El coop ya rechaza versiones distintas de protocolo; el mensaje dirá
  además «Actualiza el juego» con la versión de cada uno.

## 4. Dónde se publica: GitHub Releases

- Como Ecos: el juego lee
  `https://api.github.com/repos/<repo>/releases/latest` sin token (60
  consultas por hora por IP, de sobra).
- Cada release lleva `AlasDelReino-Setup-X.Y.Z.exe`, su `.sha256` y
  capturas. El cuerpo del release son las notas del parche.
- Repo: **`KarmaBlank/alas-del-reino`**, público, con el código (menos
  `density_field.dart`) y los releases. La clave web de Firebase que va
  en el código no es secreta (lo mismo pasa en Ecos, también público).

## 5. Actualizar desde el juego

- En la pantalla de inicio, solo en el build de release (en desarrollo,
  un botón «Buscar actualización»).
- Si la versión publicada es mayor (SemVer; las `-pre` se ignoran):
  aparece un aviso **«Hay una versión nueva: X.Y.Z»** con sus notas del
  parche y el botón **Actualizar**.
- Actualizar:
  1. baja el instalador a `%TEMP%\AlasDelReino-update\` (con barra de
     progreso), revisa el tamaño exacto y el **SHA-256** (un release sin
     `.sha256` se rechaza);
  2. si estás en una sala, avisa a los demás y sale de ella;
  3. lanza el instalador en silencio con `/RELAUNCH` y cierra el juego.
- Sin internet, o si GitHub no responde: una línea gris con
  «Reintentar». **Nunca bloquea el juego**: siempre se puede jugar con
  la versión instalada.

- 2026-12-05 (pedido del dueño): el panel de ajustes (mouse suelto)
  tiene **Buscar actualización** (o **Actualizar** si hay una) y **Salir
  del juego**, que sale de la sala del coop antes de cerrar. Usa el
  mismo buscador que la esquina del inicio (no busca dos veces).

## 6. Notas del parche

- Se escriben en `docs/release_notes/vX.Y.Z.md`, en español y para
  jugadores (no para programadores): `# Alas del Reino vX.Y.Z` y una
  lista corta de cambios. Yo las redacto con cada versión y el dueño las
  revisa antes de publicar.
- Van **dentro del juego** (como recurso), así se leen sin internet, y
  además como texto del release en GitHub.
- Se ven en tres lugares:
  1. en el aviso de actualización (las de la versión nueva);
  2. en la pantalla de inicio, botón **Notas del parche**, con todas las
     versiones, la más nueva arriba, y una marca **NUEVO** si hay notas
     que no has visto;
  3. **al abrir por primera vez una versión nueva**, se muestran solas
     una vez (propuesta, §9.3).

## 7. Publicar una versión

En Godot: `bash tools/exportar.sh X.Y.Z` escribe la versión, exporta el juego
en release, le suma las DLL de WebRTC y de Visual C++, arma el instalador y su
`.sha256` en `dist/`. No publica nada. Las pruebas se corren antes y el release
se crea con `gh release create`.

Con Flutter era `tool/release.ps1` (`-Version`, `-NotesFile`, `-DryRun`,
`-SkipChecks`):

1. Revisa que el árbol esté limpio (**salvo**
   `src/Features/Planet/Domain/density_field.dart`, que nunca se sube) y
   que no exista la etiqueta.
2. Escribe la versión, corre `flutter analyze` y `flutter test`.
3. `flutter build windows --release`.
4. Copia las DLL de Visual C++ y arma el instalador con ISCC.
5. Calcula el SHA-256.
6. Hace commit `chore(release): vX.Y.Z`, etiqueta y crea el release con
   `gh release create` (instalador, `.sha256`, capturas y notas).

Con `-DryRun` arma el instalador en `dist\` sin publicar nada (para
probarlo antes).

## 8. Antes de la primera versión

- Lo temporal de pruebas no debe molestar a los jugadores: el registro
  `perf_log.txt` (escribe en la carpeta del juego cuando baja de 30 FPS)
  solo se escribe con `--registro` (o en el vuelo de prueba). Las teclas de prueba (B otra ave, G pasto,
  L voxels, T hora) se quedan por ahora, salvo que el dueño diga otra
  cosa.
- El build de release usa el Firestore de Ecos para las salas (ya
  probado, `coop.md` §12).

## 9. Preguntas para el dueño

1. **Dónde se publican las versiones**. El repo tiene que ser público
   para que el juego lea los releases sin token:
   - **(recomendado)** un repo público nuevo **solo para releases**,
     `KarmaBlank/alas-del-reino-releases`: guarda los instaladores y las
     notas, no el código. El código sigue solo en tu PC (o en un repo
     privado aparte, si quieres respaldo).
   - el repo de Ecos (`KarmaBlank/echos-del-tiempo`), con etiquetas
     `alas-vX.Y.Z`, como ya se hace con Travesía. No hay que crear nada,
     pero mezcla los dos juegos.
   - un repo público con todo el código de Alas.
   Crear el repo y publicar son acciones en tu cuenta de GitHub: lo hago
   con `gh` solo cuando me digas.
2. **Primera versión**: ¿**0.1.0** y con qué incluido? Propongo publicar
   lo de hoy (coop, aves, viajero) como 0.1.0.
3. **Notas al abrir una versión nueva**: ¿se muestran solas una vez
   (propuesta) o solo con la marca NUEVO, como en Ecos?
4. **Commit**: para publicar, el código tiene que estar commiteado (hoy
   hay ~80 archivos sin commit). ¿Hago un commit con todo lo actual
   (menos `density_field.dart`) antes de la primera versión?

## 10. Implementado

- **Versión**: `pubspec.yaml` y `src/App/AppVersion.cs`
  (`AppVersionTest.cs` revisa que coincidan). El coop manda la versión
  del juego en el saludo: si no coincide, «Tu juego es la vX y el del
  anfitrión la vY. Actualiza el juego…».
- **Actualizador** (`src/Features/Update/`), copiado de Ecos:
  - `domain/`: `SemVer`, `Sha256`, `ReleaseInfo` (rechaza borradores,
    prereleases, tags que no son `vX.Y.Z`, releases sin instalador y URL
    que no son `https`), notas del parche (lista y markdown simple).
  - `data/UpdateService.cs`: consulta, descarga a
    `%TEMP%\AlasDelReino-update\` (archivo `.part`, tamaño exacto y
    SHA-256 obligatorios), lanza el instalador con
    `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RELAUNCH`
    y cierra el juego. Antes sale de la sala del coop.
  - `data/PatchNotesStore.cs`: la última versión de notas vista, en
    `%APPDATA%\alas_del_reino\notas.json`.
  - `presentation/UpdateCorner.cs`: abajo a la derecha de la pantalla
    de inicio: versión, «Buscar actualización» (desarrollo) o búsqueda
    sola (release), aviso «Hay una versión nueva» con sus notas y
    «Actualizar» (barra de progreso; «Reintentar» si falla), y el botón
    «Notas del parche» con la marca NUEVO. Las notas se abren solas la
    primera vez que se abre una versión nueva.
- **Instalador**: `installer/alas_del_reino.iss`, AppId fijo
  `{CFECBD86-6190-4D18-9549-493CF4D8712B}` (no cambiarlo nunca).
- **Publicar**: `tool/release.ps1 -Version X.Y.Z [-DryRun]`; las notas
  salen de `docs/release_notes/vX.Y.Z.md` y las capturas de
  `docs/release_shots/vX.Y.Z/*.png`.
