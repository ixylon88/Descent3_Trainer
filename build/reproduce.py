#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-or-later
"""Build a committed editor twice. Export only a verified ZIP and its records."""
import argparse
import json
import os
from pathlib import Path
import platform
import shutil
import subprocess
import sys
import tempfile

from package_editor import (REPOSITORY, compare, compare_packages, digest, manifest,
                            package, win10, win98)

ROOT = Path(__file__).resolve().parents[1]
NAMES = {'win98': 'Descent3_Trainer-Win98', 'win10': 'Descent3_Trainer-Win10-Win11'}


def output(root, *args):
    return subprocess.check_output(args, cwd=root, text=True).strip()


def checkout(source, commit, dest):
    # Local transport works with a shallow, detached Actions checkout too.
    # Each build owns its Git metadata, even if the source is on a network share.
    subprocess.run(['git', 'init', '-q', dest], check=True)
    for args in (['config', 'core.autocrlf', 'false'],
                 ['fetch', '-q', '--no-tags', '--depth=1', source, commit],
                 ['remote', 'add', 'origin', REPOSITORY + '.git'],
                 ['checkout', '-q', '--detach', commit]):
        subprocess.run(['git', *args], cwd=dest, check=True)
    if output(dest, 'git', 'rev-parse', 'HEAD') != commit:
        raise ValueError('Wrong checkout revision')


def build_native(root, test):
    compiler = shutil.which('i686-w64-mingw32-gcc-posix')
    if not compiler:
        raise ValueError('Install the packages listed in build/mingw-packages.txt')
    prefix = Path(compiler).resolve().parents[1]
    subprocess.run(['sha256sum', '--check', '--strict', root / 'build/mingw.sha256'],
                   cwd=prefix, check=True)
    env = dict(os.environ, D3_CC=compiler, D3_WINDRES=str(prefix / 'bin/i686-w64-mingw32-windres'))
    subprocess.run(['sh', 'build-windows98.sh'], cwd=root, env=env, check=True)
    if test:
        # Keep the linked GCC runtime members visible in the build log.
        for line in (root / 'windows98/test-output/D3EDIT98.map').read_text(encoding='utf-8').splitlines():
            if line.startswith('Discarded input sections'):
                break
            if 'libgcc.a(' in line:
                print(line)
        subprocess.run(['sh', 'test-windows98.sh'], cwd=root, check=True)
    else:
        subprocess.run([sys.executable, 'tests/pe_audit.py', 'D3EDIT98.EXE'],
                       cwd=root / 'windows98', check=True)
    return (root / 'build/mingw-packages.txt').read_text(encoding='ascii').splitlines()


def build_wpf(root, test):
    # Scope the exact SDK to the disposable build, keeping the solution usable in VS 2022.
    pin = root / 'build/global.json'
    shutil.copyfile(pin, root / 'global.json')
    sdk = output(root, 'dotnet', '--version')
    if sdk != json.loads(pin.read_text(encoding='ascii'))['sdk']['version']:
        raise ValueError(f'Unexpected .NET SDK: {sdk}')
    # Portable PDB checksums differ by host and are embedded in both PE files.
    # Limit this setting to packaging. Ordinary IDE and command builds keep symbols.
    properties = ['-p:RestoreLockedMode=true', '-p:DebugType=none', '-p:DebugSymbols=false']
    options = [*properties, '--disable-build-servers', '-m:1']
    if os.name == 'nt':
        subprocess.run(['cmd.exe', '/d', '/c', 'build-windows10.cmd', *options], cwd=root, check=True)
        if test:
            subprocess.run(['cmd.exe', '/d', '/c', 'test-windows10.cmd', *properties],
                           cwd=root, check=True)
    else:
        # Cross-compilation can verify the package. WPF UI tests require Windows.
        subprocess.run(['dotnet', 'build', 'windows10/D3SaveEditor.Gui', '-c', 'Release',
                        '-p:EnableWindowsTargeting=true', *options], cwd=root, check=True)
        if test:
            subprocess.run(['sh', 'test-windows10.sh'], cwd=root, check=True)
    locks = {f'{project}/packages.lock.json': (root / 'windows10' / project / 'packages.lock.json').read_bytes()
             for project in ('D3SaveEditor.Core', 'D3SaveEditor.Gui', 'tests')}
    return [f'.NET SDK {sdk}', *manifest(locks).splitlines()]


def build(root, target, commit, test):
    if target == 'win98':
        tools = build_native(root, test)
        files, resources = win98(root, commit)
    else:
        tools = build_wpf(root, test)
        files, resources = win10(root, commit)
    return package(files, commit), resources, tools


def reproduce(target, test):
    commit = output(ROOT, 'git', 'rev-parse', '--verify', 'HEAD')
    name = NAMES[target]
    out = ROOT / 'out' / commit
    with tempfile.TemporaryDirectory(prefix='d3-') as tmp:
        first = Path(tmp) / 'a'
        second = Path(tmp) / 'longer path'
        print(f'{name} at {commit} - clean build 1/2', flush=True)
        checkout(ROOT, commit, first)
        archive, generated, tools = build(first, target, commit, test)
        print(f'{name} at {commit} - clean build 2/2', flush=True)
        checkout(ROOT, commit, second)
        other, rebuilt, other_tools = build(second, target, commit, False)
        if tools != other_tools:
            raise ValueError('Toolchain changed between builds')
        compare(generated, rebuilt, 'Generated resources differ')
        files = compare_packages(archive, other)

        # Host diagnostics stay outside the distributable archive.
        checksum = f'{digest(archive)}  {name}.zip\n'
        report = (f'Commit {commit}\nPython {platform.python_version()} on {sys.platform}\n'
                  + '\n'.join(tools) + '\nGenerated resources\n' + manifest(generated)
                  + 'Package files\n' + manifest(files) + 'ZIP\n' + checksum)
        out.mkdir(parents=True, exist_ok=True)
        (out / f'{name}.txt').write_bytes(report.encode('utf-8'))
        (out / f'{name}.zip.sha256').write_bytes(checksum.encode('ascii'))
        if target == 'win98' and test:
            for fixture in ('fixture98', 'fixture98-combined'):
                shutil.copyfile(first / 'windows98/test-output' / fixture, out / fixture)
        (out / f'{name}.zip').write_bytes(archive)
        print(report)
        print(f'REPRODUCIBLE BUILD PASS: resources {len(generated)}, files {len(files)}, '
              f'byte-identical ZIPs\n{out / name}.zip')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('target', choices=NAMES)
    parser.add_argument('--test', action='store_true', help='also run the platform tests in the first checkout')
    args = parser.parse_args()
    reproduce(args.target, args.test)
