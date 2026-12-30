# Usa el .NET 10 de la carpeta de al lado, sin tocar el instalado.
# Las herramientas van al lado de este repo.
_wl=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
export DOTNET_ROOT="$(cygpath -m "$_wl/dotnet-10")"
export PATH="$_wl/dotnet-10:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export GD="$(cygpath -m "$_wl")/godot-4.8/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe"
