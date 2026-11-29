@echo off
rem 默认：直接压缩 VS 已编译好的 Bin\Agent\netX 产物，几秒出 staragent*.zip / *.tar.gz。
rem 重新发布（any + AOT）：pack-agent.bat -Publish [-SkipAny] [-SkipAot] [-SlimAot] [-AotRids win-x64,linux-x64]
where pwsh >nul 2>nul
if errorlevel 1 (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0pack-agent.ps1" %*
) else (
    pwsh -NoProfile -File "%~dp0pack-agent.ps1" %*
)
exit /b %ERRORLEVEL%
