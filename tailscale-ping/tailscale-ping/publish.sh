#!/bin/bash
dotnet clean
rm -rf bin
rm -rf obj
dotnet publish -c Release --runtime win-x64 --framework net6.0 --self-contained -p:PublishTrimmed=true -p:PublishSingleFile=true