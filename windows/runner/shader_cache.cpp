#include "shader_cache.h"

#include <windows.h>
#include <d3dcompiler.h>

#include <atomic>
#include <cstdio>
#include <cstring>
#include <mutex>
#include <string>
#include <vector>

namespace {

// Sube si cambia el formato del archivo.
constexpr char kMagic[] = "WLSC1";

using D3DCompileFn = HRESULT(WINAPI*)(LPCVOID, SIZE_T, LPCSTR,
                                      const D3D_SHADER_MACRO*, ID3DInclude*,
                                      LPCSTR, LPCSTR, UINT, UINT, ID3DBlob**,
                                      ID3DBlob**);
using D3DCreateBlobFn = HRESULT(WINAPI*)(SIZE_T, ID3DBlob**);

std::wstring g_dir;
std::wstring g_shipped_dir;
std::wstring g_stats_path;
std::atomic<D3DCompileFn> g_compile{nullptr};
std::atomic<D3DCreateBlobFn> g_create_blob{nullptr};

std::mutex g_stats_mutex;
int g_hits = 0, g_shipped_hits = 0, g_misses = 0, g_unsaved = 0;
double g_compile_ms = 0, g_hit_ms = 0;
LARGE_INTEGER g_freq;

double Ms(const LARGE_INTEGER& a, const LARGE_INTEGER& b) {
  return double(b.QuadPart - a.QuadPart) * 1000.0 / double(g_freq.QuadPart);
}

void WriteStats() {
  if (g_stats_path.empty()) return;
  FILE* f = nullptr;
  if (_wfopen_s(&f, g_stats_path.c_str(), L"w") != 0 || !f) return;
  std::fprintf(f,
               "{\"aciertos\": %d, \"del_instalador\": %d, \"fallos\": %d, "
               "\"sin_guardar\": %d, \"ms_compilando\": %.0f, "
               "\"ms_leyendo\": %.0f}\n",
               g_hits, g_shipped_hits, g_misses, g_unsaved, g_compile_ms,
               g_hit_ms);
  std::fclose(f);
}

void Append(std::string& key, const char* s) {
  if (s) key.append(s);
  key.push_back('\0');
}

std::string BuildKey(LPCVOID src, SIZE_T size, const D3D_SHADER_MACRO* defines,
                     LPCSTR entry, LPCSTR target, UINT flags1, UINT flags2) {
  std::string key(kMagic, sizeof(kMagic));
  Append(key, target);
  Append(key, entry);
  char flags[48];
  std::snprintf(flags, sizeof(flags), "%u/%u", flags1, flags2);
  Append(key, flags);
  for (const D3D_SHADER_MACRO* d = defines; d && d->Name; d++) {
    Append(key, d->Name);
    Append(key, d->Definition);
  }
  key.push_back('\x01');
  key.append(static_cast<const char*>(src), size);
  return key;
}

unsigned long long Hash(const std::string& s, unsigned long long seed) {
  unsigned long long h = 1469598103934665603ULL ^ seed;
  for (unsigned char c : s) {
    h ^= c;
    h *= 1099511628211ULL;
  }
  return h;
}

std::wstring NameFor(const std::string& key) {
  wchar_t name[64];
  swprintf_s(name, L"\\%016llx%016llx.bin", Hash(key, 0),
             Hash(key, 0x9e3779b97f4a7c15ULL));
  return name;
}

bool ReadAll(const std::wstring& path, std::vector<char>& out) {
  HANDLE h = ::CreateFileW(path.c_str(), GENERIC_READ, FILE_SHARE_READ, nullptr,
                           OPEN_EXISTING, FILE_FLAG_SEQUENTIAL_SCAN, nullptr);
  if (h == INVALID_HANDLE_VALUE) return false;
  LARGE_INTEGER size;
  bool ok = ::GetFileSizeEx(h, &size) && size.QuadPart < (64 << 20);
  if (ok) {
    out.resize(size_t(size.QuadPart));
    DWORD read = 0;
    ok = out.empty() ||
         (::ReadFile(h, out.data(), DWORD(out.size()), &read, nullptr) &&
          read == out.size());
  }
  ::CloseHandle(h);
  return ok;
}

// Archivo: [u32 largo de la clave][clave][código compilado].
bool Load(const std::wstring& path, const std::string& key, ID3DBlob** code) {
  std::vector<char> data;
  if (!ReadAll(path, data) || data.size() < 4) return false;
  unsigned int key_len;
  std::memcpy(&key_len, data.data(), 4);
  if (key_len != key.size() || data.size() < 4 + size_t(key_len)) return false;
  if (std::memcmp(data.data() + 4, key.data(), key_len) != 0) return false;
  const size_t code_len = data.size() - 4 - key_len;
  if (code_len == 0) return false;
  ID3DBlob* blob = nullptr;
  if (FAILED(g_create_blob.load()(code_len, &blob)) || !blob) return false;
  std::memcpy(blob->GetBufferPointer(), data.data() + 4 + key_len, code_len);
  *code = blob;
  return true;
}

bool Save(const std::wstring& path, const std::string& key, ID3DBlob* code) {
  wchar_t suffix[32];
  swprintf_s(suffix, L".%lu.tmp", ::GetCurrentThreadId());
  const std::wstring tmp = path + suffix;
  HANDLE h = ::CreateFileW(tmp.c_str(), GENERIC_WRITE, 0, nullptr,
                           CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
  if (h == INVALID_HANDLE_VALUE) return false;
  const unsigned int key_len = unsigned(key.size());
  DWORD w = 0;
  bool ok = ::WriteFile(h, &key_len, 4, &w, nullptr) &&
            ::WriteFile(h, key.data(), key_len, &w, nullptr) &&
            ::WriteFile(h, code->GetBufferPointer(),
                        DWORD(code->GetBufferSize()), &w, nullptr);
  ::CloseHandle(h);
  if (ok) ok = ::MoveFileExW(tmp.c_str(), path.c_str(), MOVEFILE_REPLACE_EXISTING);
  if (!ok) ::DeleteFileW(tmp.c_str());
  return ok;
}

HRESULT WINAPI CachedCompile(LPCVOID src, SIZE_T size, LPCSTR source_name,
                             const D3D_SHADER_MACRO* defines,
                             ID3DInclude* include, LPCSTR entry, LPCSTR target,
                             UINT flags1, UINT flags2, ID3DBlob** code,
                             ID3DBlob** errors) {
  D3DCompileFn real = g_compile.load();
  // Con #include externos el texto no alcanza como clave: sin caché.
  if (include != nullptr || code == nullptr || src == nullptr) {
    return real(src, size, source_name, defines, include, entry, target,
                flags1, flags2, code, errors);
  }
  LARGE_INTEGER t0, t1;
  ::QueryPerformanceCounter(&t0);
  const std::string key =
      BuildKey(src, size, defines, entry, target, flags1, flags2);
  const std::wstring name = NameFor(key);
  const std::wstring path = g_dir + name;
  bool shipped = false;
  if (Load(path, key, code) ||
      (shipped = !g_shipped_dir.empty() &&
                 Load(g_shipped_dir + name, key, code))) {
    if (errors) *errors = nullptr;
    ::QueryPerformanceCounter(&t1);
    std::lock_guard<std::mutex> lock(g_stats_mutex);
    g_hits++;
    if (shipped) g_shipped_hits++;
    g_hit_ms += Ms(t0, t1);
    WriteStats();
    return S_OK;
  }
  const HRESULT hr = real(src, size, source_name, defines, include, entry,
                          target, flags1, flags2, code, errors);
  ::QueryPerformanceCounter(&t1);
  const bool saved = SUCCEEDED(hr) && *code && Save(path, key, *code);
  std::lock_guard<std::mutex> lock(g_stats_mutex);
  g_misses++;
  if (!saved) g_unsaved++;
  g_compile_ms += Ms(t0, t1);
  WriteStats();
  return hr;
}

FARPROC WINAPI HookedGetProcAddress(HMODULE module, LPCSTR name) {
  FARPROC proc = ::GetProcAddress(module, name);
  // Los nombres por ordinal no son punteros (HIWORD = 0).
  if (proc && HIWORD(reinterpret_cast<ULONG_PTR>(name)) != 0 &&
      std::strcmp(name, "D3DCompile") == 0) {
    auto create = reinterpret_cast<D3DCreateBlobFn>(
        ::GetProcAddress(module, "D3DCreateBlob"));
    if (create) {
      g_create_blob = create;
      g_compile = reinterpret_cast<D3DCompileFn>(proc);
      return reinterpret_cast<FARPROC>(&CachedCompile);
    }
  }
  return proc;
}

// Cambia la entrada de `GetProcAddress` en la tabla de importaciones de
// [module].
bool PatchImport(HMODULE module) {
  auto* base = reinterpret_cast<BYTE*>(module);
  auto* dos = reinterpret_cast<IMAGE_DOS_HEADER*>(base);
  if (dos->e_magic != IMAGE_DOS_SIGNATURE) return false;
  auto* nt = reinterpret_cast<IMAGE_NT_HEADERS*>(base + dos->e_lfanew);
  const IMAGE_DATA_DIRECTORY& dir =
      nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT];
  if (dir.VirtualAddress == 0) return false;
  bool patched = false;
  for (auto* imp =
           reinterpret_cast<IMAGE_IMPORT_DESCRIPTOR*>(base + dir.VirtualAddress);
       imp->Name != 0; imp++) {
    if (imp->OriginalFirstThunk == 0) continue;
    auto* names =
        reinterpret_cast<IMAGE_THUNK_DATA*>(base + imp->OriginalFirstThunk);
    auto* iat = reinterpret_cast<IMAGE_THUNK_DATA*>(base + imp->FirstThunk);
    for (; names->u1.AddressOfData != 0; names++, iat++) {
      if (IMAGE_SNAP_BY_ORDINAL(names->u1.Ordinal)) continue;
      auto* by_name = reinterpret_cast<IMAGE_IMPORT_BY_NAME*>(
          base + names->u1.AddressOfData);
      if (std::strcmp(reinterpret_cast<const char*>(by_name->Name),
                      "GetProcAddress") != 0) {
        continue;
      }
      DWORD old;
      if (::VirtualProtect(&iat->u1.Function, sizeof(iat->u1.Function),
                           PAGE_READWRITE, &old)) {
        iat->u1.Function = reinterpret_cast<ULONG_PTR>(&HookedGetProcAddress);
        ::VirtualProtect(&iat->u1.Function, sizeof(iat->u1.Function), old,
                         &old);
        patched = true;
      }
    }
  }
  return patched;
}

}  // namespace

bool ShaderCache::Install(const std::wstring& dir,
                          const std::wstring& shipped_dir,
                          const std::wstring& stats_path) {
  ::QueryPerformanceFrequency(&g_freq);
  // Crea la carpeta (y las de arriba).
  for (size_t i = 3; i <= dir.size(); i++) {
    if (i == dir.size() || dir[i] == L'\\') {
      ::CreateDirectoryW(dir.substr(0, i).c_str(), nullptr);
    }
  }
  g_dir = dir;
  g_shipped_dir = shipped_dir;
  g_stats_path = stats_path;
  HMODULE flutter = ::GetModuleHandleW(L"flutter_windows.dll");
  return flutter != nullptr && PatchImport(flutter);
}
