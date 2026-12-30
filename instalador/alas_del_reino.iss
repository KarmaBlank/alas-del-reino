; Instalador de Worldloom (antes «Alas del Reino»; Inno Setup 6). Ver
; docs/specs/distribution.md (copiado de Ecos del Tiempo).
;
; Lo compila tools/exportar.sh:
;   ISCC.exe /DAppVersion=0.1.0 /DSourceDir=<juego exportado> /DRuntimeDir=<DLLs MSVC>
;            /DOutputDir=<dist> instalador\alas_del_reino.iss
;
; - Instalación por usuario, sin admin: %LOCALAPPDATA%\Programs\Alas del Reino.
; - AppId FIJO: no cambiarlo nunca, es lo que hace que una versión nueva
;   se instale encima de la anterior (actualización en el lugar).
; - Lo guardado (nombre, cámara, notas vistas) vive en %APPDATA%\alas_del_reino
;   (fuera de {app}):
;   ni la actualización ni la desinstalación lo tocan.
; - Parámetro propio /RELAUNCH: en modo silencioso, abre el juego al
;   terminar (lo usa el auto-actualizador).

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef AppVersionNumeric
  #define AppVersionNumeric AppVersion
#endif
#ifndef SourceDir
  #define SourceDir "..\dist\juego"
#endif
#ifndef RuntimeDir
  #define RuntimeDir "..\dist\runtime"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

; El nombre visible cambió a Worldloom (2026-12-05). NO cambian el AppId,
; el .exe ni el nombre del archivo del instalador (AlasDelReino-Setup-*):
; los juegos ya instalados buscan ese archivo para actualizarse. Las
; actualizaciones siguen en la carpeta de siempre (UsePreviousAppDir).
#define AppName "Worldloom"
#define OldAppName "Alas del Reino"
#define AppExe "alas_del_reino.exe"

[Setup]
AppId={{CFECBD86-6190-4D18-9549-493CF4D8712B}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=KarmaBlank
AppPublisherURL=https://github.com/KarmaBlank/alas-del-reino
AppUpdatesURL=https://github.com/KarmaBlank/alas-del-reino/releases
VersionInfoVersion={#AppVersionNumeric}
VersionInfoProductName={#AppName}
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#AppName}
DisableDirPage=yes
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
UsePreviousAppDir=yes
OutputDir={#OutputDir}
OutputBaseFilename=AlasDelReino-Setup-{#AppVersion}
SetupIconFile=icono.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
; Cierra el juego si está abierto (Restart Manager) — también en /VERYSILENT
; con /CLOSEAPPLICATIONS. No lo reabre el RM: lo hace [Run] con /RELAUNCH.
CloseApplications=force
CloseApplicationsFilter=*.exe,*.dll
RestartApplications=no

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; Una actualización reemplaza el bundle entero: sin restos de la versión
; anterior (assets renombrados, plugins que ya no están).
Type: filesandordirs; Name: "{app}\data"
Type: filesandordirs; Name: "{app}\data_Worldloom_windows_x86_64"
; Lo del motor anterior (Flutter, hasta la v0.17.0): sus DLL ya no se usan.
Type: files; Name: "{app}\*.dll"
; Accesos directos con el nombre viejo (si no, quedaban los dos).
Type: files; Name: "{autoprograms}\{#OldAppName}.lnk"
Type: files; Name: "{autodesktop}\{#OldAppName}.lnk"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "*.lib,*.exp,*.pdb,*.ilk"; Flags: ignoreversion recursesubdirs createallsubdirs
; Runtime de MSVC app-local (msvcp140, vcruntime140, vcruntime140_1): el
; .exe y los plugins lo importan y no todas las PCs tienen el redist.
Source: "{#RuntimeDir}\*.dll"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
; Instalación con ventana: casilla "Ejecutar Alas del Reino".
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
; Actualización silenciosa pedida por el juego: lo vuelve a abrir.
Filename: "{app}\{#AppExe}"; Flags: nowait; Check: ShouldRelaunch

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
function HasParam(const Name: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), Name) = 0 then
    begin
      Result := True;
      Exit;
    end;
end;

function ShouldRelaunch(): Boolean;
begin
  Result := WizardSilent() and HasParam('/RELAUNCH');
end;

