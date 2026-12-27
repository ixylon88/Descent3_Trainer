#!/bin/sh
# SPDX-License-Identifier: GPL-3.0-or-later
# Run on a modern Linux host with the i686 MinGW-w64 cross compiler.
set -eu
cd "$(dirname "$0")"
D3_CC=${D3_CC:-i686-w64-mingw32-gcc}
D3_WINDRES=${D3_WINDRES:-i686-w64-mingw32-windres}
revision=$(git rev-parse --verify HEAD 2>/dev/null) || revision=
mkdir -p test-output
"$D3_WINDRES" --preprocessor "$D3_CC" --preprocessor-arg=-E --preprocessor-arg=-xc \
  --preprocessor-arg=-DRC_INVOKED -O coff src/version.rc test-output/version.o
"$D3_CC" -std=c99 -Os -Wall -Wextra -Wno-misleading-indentation \
  -ffreestanding -fno-builtin -fno-stack-protector -fno-ident \
  -fno-asynchronous-unwind-tables -fno-unwind-tables \
  -march=i386 -mfpmath=387 -mno-sse \
  -DWINVER=0x0400 -D_WIN32_WINNT=0x0400 -D_WIN32_IE=0x0300 "-DD3_COMMIT=$revision" \
  -nostdlib -mwindows -s -Wl,--no-insert-timestamp \
  -Wl,--entry,_WinMainCRTStartup@0,--major-os-version,4,--minor-os-version,0 \
  -Wl,--major-subsystem-version,4,--minor-subsystem-version,0 \
  -Wl,--disable-dynamicbase,--disable-nxcompat,--stack,1048576 \
  -Wl,-Map,test-output/D3EDIT98.map \
  src/win98.c src/manager.c src/d3core.c src/d3integrity.c src/d3files.c src/sha256.c test-output/version.o \
  -lkernel32 -luser32 -lgdi32 -lcomdlg32 -lcomctl32 -lshell32 -lole32 -ladvapi32 -lgcc \
  -o D3EDIT98.EXE
