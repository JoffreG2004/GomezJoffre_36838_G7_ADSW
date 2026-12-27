@echo off
rem Cifra las credenciales de esta computadora y borra la copia legible. Ejecutar con el sistema cerrado.
chcp 65001 >nul
cd /d "%~dp0SCA.Presentacion"
dotnet run --no-launch-profile -- proteger
if errorlevel 1 goto fin
rem El programa ya compilado todavia tenia los datos: se borra y se compila sin ellos
rmdir /s /q bin
rmdir /s /q obj
if exist bin echo ATENCION: cierra Visual Studio y el sistema, y ejecuta este archivo otra vez.
if not exist bin dotnet build -v q
:fin
pause
