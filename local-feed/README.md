# Local feed

This directory contains dependencies with private fixes applied.

## MonoGame.Framework.DesktopGL

https://github.com/RikkiGibson/MonoGame/commit/c9d36a39d45b0c3bc5b32dbaee31ad2d4129284e

Do not embed MonoGame.bmp so that we can allow the icons indicated by the per-OS icon bundles (`.ico`, `.icns`, ...) to be used automatically instead.

The nupkg can be recreated by cloning the MonoGame repo and running the following:  
`dotnet pack -p:Version=3.8.5-local.1 -c Release MonoGame.Framework.DesktopGL.sln`

See also https://github.com/MonoGame/MonoGame/issues/9601
