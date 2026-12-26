@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /unsafe /platform:x64 /optimize /target:exe /out:Routes.exe /resource:yolov8n.onnx,model /resource:person.png,person /resource:objects.png,objects Vision.cs Scene.cs Routes.cs


if errorlevel 1 exit /b 1
Routes.exe
