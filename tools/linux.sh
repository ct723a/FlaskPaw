#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../checks/portable"
test -s poses.bin
ld -r -b binary -o poses.o poses.bin
objcopy --rename-section .data=.rodata,alloc,load,readonly,data,contents poses.o
if [[ -z "${GTK_FLAGS:-}" ]]; then GTK_FLAGS="$(pkg-config --cflags --libs gtk+-3.0 libwebp)"; fi
# shellcheck disable=SC2086
g++ -std=c++17 -O2 -Wall -Wextra -Wl,-z,noexecstack ../../src/linux/main.cpp poses.o $GTK_FLAGS -o FlaskPaw
printf 'paw2\tprogress\t3\t8\t0.0001234\n' > sample.tsv
FLASKPAW_STATUS="$PWD/sample.tsv" ./FlaskPaw --self-test
