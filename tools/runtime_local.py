"""Arma el paquete del .NET que va junto al juego con los archivos del .NET que
ya está en `../dotnet-10`, para exportar sin bajar nada."""
import json, os, zipfile
root = '../dotnet-10'
shared = f'{root}/shared/Microsoft.NETCore.App'
ver = sorted(os.listdir(shared), key=lambda v: [int(x) for x in v.split('.')])[-1]
src = f'{shared}/{ver}'
name = 'Microsoft.NETCore.App.Runtime.win-x64'
deps = json.load(open(f'{src}/Microsoft.NETCore.App.deps.json'))
target = next(iter(next(iter(v.values())) for k, v in deps['targets'].items() if v))
managed, native = target.get('runtime', {}), dict(target.get('native', {}))
rows = []
os.makedirs('dist/paquetes', exist_ok=True)
with zipfile.ZipFile(f'dist/paquetes/{name}.{ver}.nupkg', 'w', zipfile.ZIP_DEFLATED) as z:
    for f, d in managed.items():
        b = os.path.basename(f)
        if not os.path.exists(f'{src}/{b}'): print('falta', b); continue
        p = f'runtimes/win-x64/lib/net10.0/{b}'
        z.write(f'{src}/{b}', p)
        rows.append(f'  <File Type="Managed" Path="{p}" AssemblyName="{b[:-4]}" AssemblyVersion="{d.get("assemblyVersion","10.0.0.0")}" FileVersion="{d.get("fileVersion","10.0.0.0")}" />')
    fxr = f'{root}/host/fxr/{ver}/hostfxr.dll'
    for f in sorted({os.path.basename(f) for f in native} | {'hostpolicy.dll', 'hostfxr.dll'}):
        s = fxr if f == 'hostfxr.dll' else f'{src}/{f}'
        if not os.path.exists(s): print('falta', f); continue
        p = f'runtimes/win-x64/native/{f}'
        z.write(s, p)
        rows.append(f'  <File Type="Native" Path="{p}" FileVersion="{native.get(f, {}).get("fileVersion", "0.0.0.0")}" />')
    z.write(f'{src}/Microsoft.NETCore.App.deps.json', 'runtimes/win-x64/lib/net10.0/Microsoft.NETCore.App.deps.json')
    z.writestr('data/RuntimeList.xml', '<FileList TargetFrameworkIdentifier=".NETCoreApp" TargetFrameworkVersion="10.0" FrameworkName="Microsoft.NETCore.App" Name=".NET Runtime">\n' + '\n'.join(rows) + '\n</FileList>\n')
    z.writestr(f'{name}.nuspec', f'<?xml version="1.0" encoding="utf-8"?>\n<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata><id>{name}</id><version>{ver}</version><authors>Microsoft</authors><description>.NET junto al juego (armado de la carpeta local).</description><packageTypes><packageType name="DotnetPlatform" /></packageTypes></metadata></package>')
    z.writestr('[Content_Types].xml', '<?xml version="1.0" encoding="utf-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="nuspec" ContentType="application/octet" /><Default Extension="dll" ContentType="application/octet" /><Default Extension="xml" ContentType="application/octet" /><Default Extension="json" ContentType="application/octet" /></Types>')
print(ver, len(managed), 'administradas,', len(rows) - len(managed), 'nativas')
