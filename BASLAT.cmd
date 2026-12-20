@echo off
setlocal
cd /d "%~dp0"
where sqllocaldb.exe >nul 2>nul
if errorlevel 1 (
 echo SQL Server Express LocalDB gerekli.
 pause
 exit /b 1
)
set "DOTNET=dotnet"
if exist "%USERPROFILE%\.dotnet\dotnet.exe" set "DOTNET=%USERPROFILE%\.dotnet\dotnet.exe"
if exist "Runtime\dotnet.exe" set "DOTNET=%CD%\Runtime\dotnet.exe"
set "KAYIT=%LOCALAPPDATA%\BelediyeBasvuru21"
if not exist "%KAYIT%" mkdir "%KAYIT%"
if not exist "%KAYIT%\demo.txt" powershell.exe -NoProfile -Command "Set-Content -LiteralPath (Join-Path $env:KAYIT 'demo.txt') -Value ('Bb9!'+[guid]::NewGuid().ToString('N').Substring(0,10)) -Encoding ASCII"
set /p PAROLA=<"%KAYIT%\demo.txt"
if not defined PAROLA exit /b 1
set "ASPNETCORE_ENVIRONMENT=Development"
set "ConnectionStrings__Default=Server=(localdb)\MSSQLLocalDB;Database=BB21AralikFinal;Trusted_Connection=True;TrustServerCertificate=True"
set "SunumVerisi=true"
set "SunumParolasiEsitle=true"
set "Logging__LogLevel__Microsoft.EntityFrameworkCore=Warning"
set "OrnekHesaplar__0__Parola=%PAROLA%"
set "OrnekHesaplar__1__Parola=%PAROLA%"
set "OrnekHesaplar__2__Parola=%PAROLA%"
echo http://127.0.0.1:5212
echo vatandas@ornek.test   personel@ornek.test   yonetici@ornek.test
echo Demo parolasi   %PAROLA%
echo Ornek telefonun sonu 1234. Durdurmak icin Ctrl+C.
echo Tarayicida yukaridaki adresi acin.
if exist "Uygulama\BelediyeBasvuru.Web.dll" (
 cd Uygulama
 "%DOTNET%" BelediyeBasvuru.Web.dll --urls http://127.0.0.1:5212
) else (
 "%DOTNET%" run --project src/BelediyeBasvuru.Web --no-launch-profile -- --urls http://127.0.0.1:5212
)
if errorlevel 1 pause
