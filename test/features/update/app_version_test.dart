import 'dart:io';

import 'package:alas_del_reino/app/app_version.dart';
import 'package:alas_del_reino/features/update/domain/semver.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('app_version.dart coincide con la línea version: del pubspec', () {
    final pubspec = File('pubspec.yaml').readAsStringSync();
    final m = RegExp(r'^version:\s*([^\s+]+)', multiLine: true).firstMatch(pubspec);
    expect(m, isNotNull);
    expect(appVersion, m!.group(1),
        reason: 'Corre tool/release.ps1 (o actualiza lib/app/app_version.dart)');
    expect(SemVer.tryParse(appVersion), isNotNull);
  });
}
