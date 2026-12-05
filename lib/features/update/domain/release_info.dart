import 'semver.dart';

/// Un archivo adjunto a un release de GitHub.
class ReleaseAsset {
  const ReleaseAsset({required this.name, required this.url, required this.size});

  final String name;

  /// `browser_download_url` (redirige a la CDN de GitHub).
  final Uri url;

  /// Bytes según GitHub; la descarga tiene que medir exactamente esto.
  final int size;

  static ReleaseAsset? tryFromJson(Object? json) {
    if (json is! Map) return null;
    final name = json['name'];
    final url = json['browser_download_url'];
    final size = json['size'];
    if (name is! String || url is! String || size is! int || size < 0) {
      return null;
    }
    final uri = Uri.tryParse(url);
    if (uri == null || !_allowedUrl(uri)) return null;
    return ReleaseAsset(name: name, url: uri, size: size);
  }

  /// Solo `https` (o `http` a la propia máquina, para las pruebas).
  static bool _allowedUrl(Uri u) =>
      u.scheme == 'https' ||
      (u.scheme == 'http' && const {'127.0.0.1', 'localhost'}.contains(u.host));
}

/// Lo que importa de `GET /repos/KarmaBlank/alas-del-reino/releases/latest`
/// (`distribution.md` §4–5). Copiado de Ecos del Tiempo.
class ReleaseInfo {
  const ReleaseInfo({
    required this.tag,
    required this.version,
    required this.notes,
    required this.installer,
    this.checksum,
    this.pageUrl,
  });

  /// Tag tal cual (`v0.2.0`).
  final String tag;
  final SemVer version;

  /// Cuerpo del release (markdown; se muestra como texto).
  final String notes;

  /// El instalador `AlasDelReino-Setup-<versión>.exe`.
  final ReleaseAsset installer;

  /// `<instalador>.sha256`, si el release lo trae.
  final ReleaseAsset? checksum;

  /// Página web del release, para bajarlo a mano.
  final Uri? pageUrl;

  /// Prefijo del instalador que sube `tool/release.ps1` (en minúsculas).
  static const installerPrefix = 'alasdelreino-setup-';

  /// Antes de esta marca van las notas; después, las capturas (en el
  /// juego no se ven imágenes).
  static const screenshotsMarker = '<!-- capturas -->';

  /// `null` si no sirve como actualización: borrador, prerelease, tag que
  /// no es `vX.Y.Z` o sin instalador. Nunca lanza con JSON inesperado.
  static ReleaseInfo? tryFromJson(Object? json) {
    if (json is! Map) return null;
    if (json['draft'] == true || json['prerelease'] == true) return null;
    final tag = json['tag_name'];
    if (tag is! String) return null;
    final version = SemVer.tryParse(tag);
    if (version == null || version.isPrerelease) return null;
    final rawAssets = json['assets'];
    final assets = rawAssets is List
        ? rawAssets
            .map(ReleaseAsset.tryFromJson)
            .whereType<ReleaseAsset>()
            .toList()
        : const <ReleaseAsset>[];
    final installer = pickInstaller(assets, version);
    if (installer == null) return null;
    final body = json['body'];
    final html = json['html_url'];
    return ReleaseInfo(
      tag: tag,
      version: version,
      notes: body is String ? stripScreenshots(body) : '',
      installer: installer,
      checksum: pickChecksum(assets, installer),
      pageUrl: html is String ? Uri.tryParse(html) : null,
    );
  }

  /// El `.exe` del instalador; si hay varios, el que nombra esta versión.
  static ReleaseAsset? pickInstaller(List<ReleaseAsset> assets, SemVer v) {
    final candidates = assets.where((a) {
      final n = a.name.toLowerCase();
      return n.startsWith(installerPrefix) && n.endsWith('.exe') && a.size > 0;
    }).toList();
    if (candidates.isEmpty) return null;
    final exact = candidates
        .where((a) => a.name.toLowerCase() == '$installerPrefix$v.exe');
    return exact.isNotEmpty ? exact.first : candidates.first;
  }

  static ReleaseAsset? pickChecksum(
      List<ReleaseAsset> assets, ReleaseAsset installer) {
    final want = '${installer.name}.sha256'.toLowerCase();
    for (final a in assets) {
      if (a.name.toLowerCase() == want) return a;
    }
    return null;
  }

  static String stripScreenshots(String body) {
    final i = body.indexOf(screenshotsMarker);
    return (i < 0 ? body : body.substring(0, i)).trim();
  }
}
