#include <windows.h>
#include <shellapi.h>

#include <string>
#include <vector>

namespace {
std::wstring Quote(const std::wstring& value) {
  return L"\"" + value + L"\"";
}

std::wstring Join(const std::wstring& left, const wchar_t* right) {
  return left + L"\\" + right;
}

bool GetExecutableDirectory(std::wstring& directory) {
  std::vector<wchar_t> buffer(32768);
  const DWORD length = GetModuleFileNameW(nullptr, buffer.data(), static_cast<DWORD>(buffer.size()));
  if (length == 0 || length >= buffer.size()) return false;
  directory.assign(buffer.data(), length);
  const auto separator = directory.find_last_of(L"\\/");
  if (separator == std::wstring::npos) return false;
  directory.resize(separator);
  return true;
}

bool CheckRegistration(const std::wstring& script, const std::wstring& workingDirectory, DWORD& exitCode) {
  std::wstring command = L"powershell.exe -NoProfile -ExecutionPolicy Bypass -File " + Quote(script) + L" -CheckOnly";
  std::vector<wchar_t> mutableCommand(command.begin(), command.end());
  mutableCommand.push_back(L'\0');
  STARTUPINFOW startup{};
  startup.cb = sizeof(startup);
  PROCESS_INFORMATION process{};
  if (!CreateProcessW(nullptr, mutableCommand.data(), nullptr, nullptr, FALSE, CREATE_NO_WINDOW,
                      nullptr, workingDirectory.c_str(), &startup, &process)) {
    return false;
  }
  CloseHandle(process.hThread);
  WaitForSingleObject(process.hProcess, INFINITE);
  const BOOL gotCode = GetExitCodeProcess(process.hProcess, &exitCode);
  CloseHandle(process.hProcess);
  return gotCode == TRUE;
}

void ShowInteractiveSetup(const std::wstring& script, const std::wstring& workingDirectory) {
  const std::wstring parameters = L"-NoProfile -ExecutionPolicy Bypass -File " + Quote(script) + L" -Interactive";
  ShellExecuteW(nullptr, L"open", L"powershell.exe", parameters.c_str(), workingDirectory.c_str(), SW_SHOWNORMAL);
}
}  // namespace

int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR, int) {
  std::wstring root;
  if (!GetExecutableDirectory(root)) {
    MessageBoxW(nullptr, L"起動ファイルの場所を確認できません。", L"てトラリンク", MB_OK | MB_ICONERROR);
    return 1;
  }

  const std::wstring tools = Join(root, L"tools");
  const std::wstring script = Join(tools, L"start-or-install.ps1");
  const std::wstring app = Join(tools, L"bridge_app.exe");
  DWORD result = 0;
  if (!CheckRegistration(script, tools, result)) {
    ShowInteractiveSetup(script, tools);
    return 1;
  }

  if (result == 0) {
    const auto launched = reinterpret_cast<INT_PTR>(ShellExecuteW(nullptr, L"open", app.c_str(), nullptr, tools.c_str(), SW_SHOWNORMAL));
    if (launched <= 32) {
      MessageBoxW(nullptr, L"アプリを起動できません。配布ファイルが揃っているか確認してください。", L"てトラリンク", MB_OK | MB_ICONERROR);
      return 1;
    }
    return 0;
  }

  ShowInteractiveSetup(script, tools);
  return 0;
}
