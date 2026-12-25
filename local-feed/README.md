# Local feed

This directory contains dependencies with private fixes applied.

## MonoGame.Framework.DesktopGL

https://github.com/RikkiGibson/MonoGame/commit/c9d36a39d45b0c3bc5b32dbaee31ad2d4129284e

Do not embed MonoGame.bmp so that we can allow the icons indicated by the per-OS icon bundles (`.ico`, `.icns`, ...) to be used automatically instead.

See also https://github.com/MonoGame/MonoGame/issues/9601
