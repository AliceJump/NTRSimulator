@echo off
cd /d "%~dp0"
mitmproxy -k --listen-port 10808 --mode local:GF2_Exilium.exe -s "%~dp0proxy.py"
