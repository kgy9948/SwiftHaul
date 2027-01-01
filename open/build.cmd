@echo off
rem Build SwiftOpen.exe (x86, static) - needs Visual Studio 2022 Build Tools. Run before packaging, like shellext\MapNowShell.dll.
setlocal
set VS=C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvarsamd64_x86.bat
if not exist "%VS%" set VS=C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvarsamd64_x86.bat
call "%VS%" >nul || exit /b 1
cd /d "%~dp0"
rc /nologo /fo SwiftOpen.res SwiftOpen.rc >build.log 2>&1 || (type build.log & exit /b 1)
cl /nologo /utf-8 /MT /O1 /EHsc /W3 /DUNICODE /D_UNICODE SwiftOpen.cpp SwiftOpen.res /link /SUBSYSTEM:WINDOWS,6.02 /MANIFEST:EMBED /MANIFESTUAC:"level='asInvoker' uiAccess='false'" /OPT:REF /Brepro /OUT:SwiftOpen.exe shell32.lib advapi32.lib user32.lib >>build.log 2>&1
set R=%ERRORLEVEL%
type build.log
del /q *.obj *.res 2>nul
exit /b %R%
