@echo off

nasm -f win64 ol/Runtime/windows_runtime.asm -o ol/Runtime/runtime.obj
nasm -f win64 ol/Runtime/windows_lib_runtime.asm -o ol/Runtime/lib_runtime.obj
