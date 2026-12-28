@echo off
rem Opens this folder in Unity directly, without adding it in the Hub first.
setlocal
title KORADA
set "P=%~dp0"
set "P=%P:~0,-1%"
set "V=6000.7.1f1"
set "U="
if exist "%ProgramFiles%\Unity\Hub\Editor\%V%\Editor\Unity.exe" set "U=%ProgramFiles%\Unity\Hub\Editor\%V%\Editor\Unity.exe"
if not defined U for %%D in (C D E F G) do if not defined U for %%K in ("Unity" "Unity\Hub\Editor" "Unity\Editor" "Program Files\Unity\Hub\Editor" "Program Files\Unity" "UnityHub\Editor" "Unity Hub\Editor") do if exist "%%D:\%%~K\%V%\Editor\Unity.exe" set "U=%%D:\%%~K\%V%\Editor\Unity.exe"
if not defined U if exist "%APPDATA%\UnityHub\secondaryInstallPath.json" for /f "usebackq delims=" %%S in ("%APPDATA%\UnityHub\secondaryInstallPath.json") do if exist "%%~S\%V%\Editor\Unity.exe" set "U=%%~S\%V%\Editor\Unity.exe"
if not defined U for /d %%F in ("%ProgramFiles%\Unity\Hub\Editor\6000.*") do if exist "%%~F\Editor\Unity.exe" set "U=%%~F\Editor\Unity.exe"
if not defined U goto none
if not exist "%P%\Assets\Korada" goto inside
echo.
echo   KORADA Unity ile aciliyor. Ilk acilis birkac dakika surebilir.
echo   Unity acilinca ustteki Play dugmesine bas.
echo.
start "" "%U%" -projectPath "%P%"
timeout /t 8 >nul 2>nul
exit /b 0
:none
echo.
echo   Unity %V% bu bilgisayarda bulunamadi.
echo   Unity Hub'i ac, soldaki Installs sayfasinda %V% kurulu mu bak.
echo.
pause
exit /b 1
:inside
echo.
echo   Bu dosyayi zip'in icinden acmissin.
echo   Once zip'e sag tikla, Tumunu ayikla de, sonra cikan klasordeki KORADA-AC dosyasina cift tikla.
echo.
pause
exit /b 1
