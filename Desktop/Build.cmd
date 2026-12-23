@echo off
setlocal
cd /d "%~dp0"
cl /nologo /O2 /MT /LD Native.cpp /link /OUT:DarkNative.dll
if errorlevel 1 goto :error
dotnet publish DarkBlue.csproj -c Release -r win-x64 --self-contained true -o out
if errorlevel 1 goto :error
copy /y "DarkNative.dll" "out\DarkNative.dll" >nul
if errorlevel 1 goto :error
echo Build abgeschlossen: out
exit /b 0
:error
echo Build fehlgeschlagen.
exit /b 1
