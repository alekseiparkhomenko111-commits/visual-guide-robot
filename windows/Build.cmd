@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /unsafe /platform:x64 /optimize /target:winexe /out:Guide.exe /resource:yolov8n.onnx,model /resource:person.png,person /resource:objects.png,objects Vision.cs Scene.cs Guide.cs

