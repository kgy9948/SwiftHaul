// SwiftOpen: 폴더를 여는 작은 중간 프로그램. 레지스트리의 '폴더 열기' 는 SwiftHaul 이 아니라 이것을 가리킴 (FolderHandler.cs 가 꺼내 둠).
//   SwiftHaul 이 켜져 있으면 바로 넘기고, 꺼져 있으면 켜고, 없거나 망가졌거나 제때 대답하지 않으면 Windows 탐색기로 엶. 그래서 SwiftHaul 에 무슨 일이 있어도 폴더는 열림.
//   .NET 이나 다른 파일에 기대지 않음 (정적 CRT, x86: 모든 Windows 10 · 11 에서 돎)
//   SwiftOpen.exe "<폴더나 파일>" | --home (Win+E) | --back [-q] (설정을 앞의 것으로 되돌림, SwiftHaul 이 없어도 됨) | --check
//   옆의 SwiftOpen.txt (UTF-8): 1 SwiftHaul.exe 의 자리 · 2~4 는 시험에서만 (파이프 이름 뒤에 붙는 말 · 탐색기 대신 부를 것 · 레지스트리 대신 쓸 파일)
#include <windows.h>
#include <shellapi.h>
#include <shlobj.h>
#include <string>
#include <vector>
#include <functional>
using std::wstring; using std::vector;

static wstring Dir, Exe, Suffix, Explorer, Hive;
static wstring Wide(const std::string& s) { int n = MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), 0, 0); wstring w(n, 0); MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), &w[0], n); return w; }
static std::string Utf8(const wstring& w) { int n = WideCharToMultiByte(CP_UTF8, 0, w.data(), (int)w.size(), 0, 0, 0, 0); std::string s(n, 0); WideCharToMultiByte(CP_UTF8, 0, w.data(), (int)w.size(), &s[0], n, 0, 0); return s; }
static bool Starts(const wstring& s, const wchar_t* p) { size_t n = wcslen(p); return s.size() >= n && _wcsnicmp(s.c_str(), p, n) == 0; }
static bool Has(const wstring& s, const wchar_t* p) { wstring a = s, b = p; CharLowerW(&a[0]); CharLowerW(&b[0]); return a.find(b) != wstring::npos; }

static void Config()
{
    wchar_t b[2048]; DWORD n = GetModuleFileNameW(0, b, 2048); Dir.assign(b, n); Dir.resize(Dir.find_last_of(L'\\') + 1);
    wchar_t w[MAX_PATH]; GetWindowsDirectoryW(w, MAX_PATH); Explorer = wstring(w) + L"\\explorer.exe";
    HANDLE f = CreateFileW((Dir + L"SwiftOpen.txt").c_str(), GENERIC_READ, 7, 0, OPEN_EXISTING, 0, 0); if (f == INVALID_HANDLE_VALUE) return;
    std::string s(16384, 0); DWORD got = 0; ReadFile(f, &s[0], (DWORD)s.size(), &got, 0); CloseHandle(f); s.resize(got); if (s.size() > 2 && (BYTE)s[0] == 0xEF) s.erase(0, 3);
    vector<wstring> l; size_t at = 0; while (at <= s.size()) { size_t e = s.find('\n', at); if (e == std::string::npos) e = s.size(); auto x = s.substr(at, e - at); while (!x.empty() && x.back() == '\r') x.pop_back(); l.push_back(Wide(x)); at = e + 1; }
    if (l.size() > 0) Exe = l[0]; if (l.size() > 1) Suffix = l[1]; if (l.size() > 2 && !l[2].empty()) Explorer = l[2]; if (l.size() > 3) Hive = l[3];
}

static bool Run(const wstring& exe, const wstring& args, PROCESS_INFORMATION* keep = nullptr)
{
    wstring c = L"\"" + exe + L"\" " + args; vector<wchar_t> b(c.begin(), c.end()); b.push_back(0); STARTUPINFOW si = { sizeof si }; PROCESS_INFORMATION pi = {};
    if (!CreateProcessW(exe.c_str(), b.data(), 0, 0, FALSE, 0, 0, 0, &si, &pi)) return false; AllowSetForegroundWindow(pi.dwProcessId); if (keep) *keep = pi; else { CloseHandle(pi.hThread); CloseHandle(pi.hProcess); } return true;
}
/// 그대로 탐색기로. 탐색기에 자리를 직접 주면 '폴더 열기' 등록을 거치지 않으므로 되돌아오지 않음
static int ToExplorer(const wstring& p)
{
    if (p.empty()) return Run(Explorer, L"") ? 0 : 1; DWORD a = Starts(p, L"::") || Starts(p, L"shell:") ? INVALID_FILE_ATTRIBUTES : GetFileAttributesW(p.c_str());
    bool file = a != INVALID_FILE_ATTRIBUTES && !(a & FILE_ATTRIBUTE_DIRECTORY); wstring q = p.back() == L'\\' && p.find(L' ') == wstring::npos ? p : p.back() == L'\\' && p.size() > 3 ? L"\"" + p.substr(0, p.size() - 1) + L"\"" : L"\"" + p + L"\""; return Run(Explorer, (file ? L"/select," : L"") + q) ? 0 : 1;
}

/// SwiftHaul 이 보여 줄 수 있는 자리인가: 진짜로 읽히는 폴더 · 파일만. 로그인이 필요하거나 권한이 없거나 잠긴 · 빈 드라이브 · 없는 자리는 탐색기가 물어보고 알려 주게
struct Look { wstring p; volatile LONG ok; };
static DWORD WINAPI LookAt(void* v)
{
    Look* l = (Look*)v; DWORD a = GetFileAttributesW(l->p.c_str()); if (a == INVALID_FILE_ATTRIBUTES) return 0; if (!(a & FILE_ATTRIBUTE_DIRECTORY)) { InterlockedExchange(&l->ok, 1); return 0; }
    WIN32_FIND_DATAW d; HANDLE h = FindFirstFileW((l->p + (l->p.back() == L'\\' ? L"*" : L"\\*")).c_str(), &d); if (h != INVALID_HANDLE_VALUE) { FindClose(h); InterlockedExchange(&l->ok, 1); } else if (GetLastError() == ERROR_FILE_NOT_FOUND) InterlockedExchange(&l->ok, 1); return 0;
}
static bool Plain(wstring& p)
{
    if (Starts(p, L"\\\\?\\UNC\\")) p = L"\\\\" + p.substr(8); else if (Starts(p, L"\\\\?\\") && p.size() > 6 && p[5] == L':') p = p.substr(4);
    bool drive = p.size() >= 2 && p[1] == L':' && iswalpha(p[0]), net = p.size() > 2 && p[0] == L'\\' && p[1] == L'\\' && p[2] != L'?' && p[2] != L'.'; if (!drive && !net) return false; if (drive && p.size() == 2) p += L'\\';
    Look* l = new Look{ p, 0 }; HANDLE t = CreateThread(0, 0, LookAt, l, 0, 0); WaitForSingleObject(t, net ? 4000 : 2500); return l->ok != 0;   // 늦으면 버리고 감 (프로그램이 곧 끝남)
}

static wstring Json(const wstring& s) { wstring r; for (wchar_t c : s) { if (c == L'"' || c == L'\\') { r += L'\\'; r += c; } else if (c < 32) { wchar_t b[8]; swprintf(b, 8, L"\\u%04x", c); r += b; } else r += c; } return r; }
struct Ask { wstring pipe, line; volatile LONG sent; HANDLE over; };
/// 켜져 있는 SwiftHaul 에게 (Shell.cs 의 작업 통로). sent = 1 이면 받아 줌
static DWORD WINAPI Send(void* v)
{
    Ask* a = (Ask*)v; HANDLE h = INVALID_HANDLE_VALUE;
    for (int i = 0; i < 8; i++) { h = CreateFileW(a->pipe.c_str(), GENERIC_READ | GENERIC_WRITE, 0, 0, OPEN_EXISTING, SECURITY_SQOS_PRESENT | SECURITY_IDENTIFICATION, 0); if (h != INVALID_HANDLE_VALUE || GetLastError() != ERROR_PIPE_BUSY) break; WaitNamedPipeW(a->pipe.c_str(), 100); }
    if (h != INVALID_HANDLE_VALUE) { ULONG pid; if (GetNamedPipeServerProcessId(h, &pid)) AllowSetForegroundWindow(pid); std::string s = Utf8(a->line) + "\n"; DWORD n; char b[16]; if (WriteFile(h, s.data(), (DWORD)s.size(), &n, 0) && ReadFile(h, b, 16, &n, 0) && n > 0 && b[0] == 'o') InterlockedExchange(&a->sent, 1); CloseHandle(h); }
    SetEvent(a->over); return 0;
}

// 세 번 잇달아 대답이 없었으면 10분 동안은 기다리지 않고 바로 탐색기로
struct Fails { DWORD n; ULONGLONG at; };
static wstring FailFile() { return Dir + L"SwiftOpen.fail"; }
static ULONGLONG Now() { FILETIME f; GetSystemTimeAsFileTime(&f); return ((ULONGLONG)f.dwHighDateTime << 32) | f.dwLowDateTime; }
static Fails ReadFails() { Fails x = {}; DWORD n; HANDLE f = CreateFileW(FailFile().c_str(), GENERIC_READ, 7, 0, OPEN_EXISTING, 0, 0); if (f != INVALID_HANDLE_VALUE) { if (!ReadFile(f, &x, sizeof x, &n, 0) || n != sizeof x) x = {}; CloseHandle(f); } return x; }
static void Failed() { Fails x = ReadFails(); x.n++; x.at = Now(); DWORD n; HANDLE f = CreateFileW(FailFile().c_str(), GENERIC_WRITE, 7, 0, CREATE_ALWAYS, 0, 0); if (f != INVALID_HANDLE_VALUE) { WriteFile(f, &x, sizeof x, &n, 0); CloseHandle(f); } }

static int Open(wstring p, bool home)
{
    if (!home && !Plain(p)) return ToExplorer(p); if (Exe.empty() || GetFileAttributesW(Exe.c_str()) == INVALID_FILE_ATTRIBUTES) return ToExplorer(p);
    Fails x = ReadFails(); ULONGLONG ago = Now() - x.at; if (x.n >= 3 && ago < 6000000000ULL) return ToExplorer(p);
    wchar_t id[80]; swprintf(id, 80, L"SwiftOpen.%lu.%llx", GetCurrentProcessId(), Now()); wstring name = id; HANDLE done = CreateEventW(0, TRUE, FALSE, (L"Local\\" + name + L".done").c_str()); DWORD ses = 0; ProcessIdToSessionId(GetCurrentProcessId(), &ses);
    Ask* a = new Ask{ L"\\\\.\\pipe\\MapNow.jobs." + std::to_wstring(ses) + Suffix, L"{\"op\":\"folder\",\"dest\":\"" + Json(p) + L"\",\"ack\":\"" + name + L"\",\"id\":\"" + name + L"\"}", 0, CreateEventW(0, TRUE, FALSE, 0) };
    HANDLE t = CreateThread(0, 0, Send, a, 0, 0); HANDLE two[2] = { done, a->over }; DWORD w = WaitForMultipleObjects(2, two, FALSE, 5000); bool ok = w == WAIT_OBJECT_0;
    if (!ok && w == WAIT_OBJECT_0 + 1)
    {
        if (a->sent) ok = WaitForSingleObject(done, 5000) == WAIT_OBJECT_0;
        else
        {
            PROCESS_INFORMATION pi = {}; wstring q = p; if (!q.empty() && q.back() == L'\\') q += L'\\';   // "C:\" 의 마지막 역빗금이 따옴표를 먹지 않게
            if (Run(Exe, L"--folder " + (home ? L"" : L"\"" + q + L"\" ") + L"--ack " + name, &pi))
            {
                HANDLE h[2] = { done, pi.hProcess }; w = WaitForMultipleObjects(2, h, FALSE, 20000); ok = w == WAIT_OBJECT_0; DWORD c = 1;
                if (w == WAIT_OBJECT_0 + 1 && GetExitCodeProcess(pi.hProcess, &c) && c == 0) ok = WaitForSingleObject(done, 5000) == WAIT_OBJECT_0;   // 켜지던 다른 SwiftHaul 에게 넘기고 끝남
            }
        }
    }
    // 그만 기다림: 자리를 먼저 차지한 쪽만 엶 (SwiftHaul 이 뒤늦게 깨어나 같은 폴더를 또 열지 않게)
    if (!ok) { HANDLE m = CreateMutexW(0, FALSE, (L"Local\\" + name + L".claim").c_str()); if (m && GetLastError() == ERROR_ALREADY_EXISTS) ok = WaitForSingleObject(done, 10000) == WAIT_OBJECT_0; }
    if (ok) { if (x.n) DeleteFileW(FailFile().c_str()); return 0; } Failed(); return ToExplorer(p);
}

// ── 되돌리기: FolderHandler.cs 의 Remove 와 같은 규칙 (시험이 둘의 결과가 같은지 봄) ──
// KEY_WOW64_64KEY: 이 프로그램은 x86 이므로, 없으면 Windows 가 CLSID 를 다른 자리로 보내고 %ProgramFiles% 를 x86 것으로 바꿔 적음
static HKEY Root; static const REGSAM Rd = KEY_READ | KEY_WOW64_64KEY, Wr = KEY_WRITE | KEY_WOW64_64KEY; static const wchar_t* None = L"\x0001없음"; static const wchar_t* Mine = L"Software\\NAMU.LABS\\SwiftHaul\\FolderHandler"; static const wstring Cls = L"Software\\Classes\\";
static bool Get(const wstring& k, const wstring& n, wstring& v) { HKEY h; if (RegOpenKeyExW(Root, k.c_str(), 0, Rd, &h)) return false; DWORD t, c = 0; bool ok = !RegQueryValueExW(h, n.c_str(), 0, &t, 0, &c) && (t == REG_SZ || t == REG_EXPAND_SZ); if (ok) { v.assign(c / 2 + 1, 0); ok = !RegQueryValueExW(h, n.c_str(), 0, &t, (BYTE*)&v[0], &c); v.resize(wcslen(v.c_str())); } RegCloseKey(h); return ok; }
static void Put(const wstring& k, const wstring& n, const wstring& v, DWORD type) { HKEY h; if (RegCreateKeyExW(Root, k.c_str(), 0, 0, 0, Wr, 0, &h, 0)) return; RegSetValueExW(h, n.c_str(), 0, type, (const BYTE*)v.c_str(), (DWORD)(v.size() + 1) * 2); RegCloseKey(h); }
static void Del(const wstring& k, const wstring& n) { HKEY h; if (RegOpenKeyExW(Root, k.c_str(), 0, Wr, &h)) return; RegDeleteValueW(h, n.c_str()); RegCloseKey(h); }
static void Prune(const wstring& k) { HKEY h; if (RegOpenKeyExW(Root, k.c_str(), 0, Rd, &h)) return; DWORD s = 1, v = 1; RegQueryInfoKeyW(h, 0, 0, 0, &s, 0, 0, &v, 0, 0, 0, 0); RegCloseKey(h); if (!s && !v) RegDeleteKeyExW(Root, k.c_str(), KEY_WOW64_64KEY, 0); }
static void Restore(const wstring& k, const wstring& n, std::function<bool(const wstring&)> ours, bool mine = true, bool saved = false)
{
    wstring at = k + L"|" + n, was, now; bool sv = Get(Mine, at, was), on = Get(k, n, now); if (!sv && saved) return; bool go = on ? ours(now) : sv && was != None && mine;
    if (go) { if (!sv || was == None) Del(k, n); else if (!was.empty() && was[0] == 2) Put(k, n, was.substr(1), REG_EXPAND_SZ); else Put(k, n, was, REG_SZ); } if (sv) Del(Mine, at);
}
static int Back(bool quiet)
{
    Root = HKEY_CURRENT_USER; if (!Hive.empty() && RegLoadAppKeyW(Hive.c_str(), &Root, KEY_ALL_ACCESS, 0, 0)) return 5; auto our = [](const wstring& s) { return Has(s, L"SwiftHaul"); };
    for (auto c : { L"Directory", L"Drive" })
    {
        wstring sh = Cls + c + L"\\shell", v = sh + L"\\swifthaul"; Restore(sh, L"", [](const wstring& s) { return s == L"swifthaul"; });
        for (auto x : { L"open", L"explore" }) { wstring k = sh + L"\\" + x + L"\\command", now; bool m = Get(k, L"", now) && our(now); Restore(k, L"DelegateExecute", [](const wstring&) { return false; }, m, true); Restore(k, L"", our, false); }
        Del(v + L"\\command", L""); Del(v, L""); Del(v, L"Icon"); for (auto& k : { v + L"\\command", v, sh + L"\\open\\command", sh + L"\\open", sh + L"\\explore\\command", sh + L"\\explore", sh, Cls + c }) Prune(k);
    }
    wstring id = Cls + L"CLSID\\{52205fd8-5dfb-447d-801a-d0b52f2e83e1}", k = id + L"\\shell\\opennewwindow\\command", now; bool m = Get(k, L"", now) && our(now); Restore(k, L"DelegateExecute", [m](const wstring& s) { return m && s.empty(); }, m, true); Restore(k, L"", our, false);
    for (auto& q : { k, id + L"\\shell\\opennewwindow", id + L"\\shell", id, Cls + L"CLSID", wstring(Mine), wstring(L"Software\\NAMU.LABS\\SwiftHaul"), wstring(L"Software\\NAMU.LABS") }) Prune(q);
    if (Hive.empty()) SHChangeNotify(0x08000000, 0, 0, 0); else RegCloseKey(Root); if (!quiet) MessageBoxW(0, L"폴더 열기와 Win+E 를 앞의 설정으로 되돌렸습니다.\n\nOpening folders and Win+E are back to the earlier setting.", L"SwiftHaul", MB_OK | MB_ICONINFORMATION); return 0;
}

int WINAPI wWinMain(HINSTANCE, HINSTANCE, LPWSTR, int)
{
    Config(); wstring c = GetCommandLineW(); size_t i = 0; if (!c.empty() && c[0] == L'"') { i = c.find(L'"', 1); i = i == wstring::npos ? c.size() : i + 1; } else while (i < c.size() && c[i] != L' ') i++;
    wstring r = c.substr(i); while (!r.empty() && (r[0] == L' ' || r[0] == L'\t')) r.erase(0, 1); while (!r.empty() && r.back() == L' ') r.pop_back();
    if (r == L"--check") return 77; if (Starts(r, L"--back")) return Back(r.find(L"-q") != wstring::npos); if (r.empty() || r == L"--home") return Open(L"", true);
    if (r[0] == L'"') { r.erase(0, 1); size_t e = r.find(L'"'); if (e != wstring::npos) r.resize(e); } return Open(r, false);
}
