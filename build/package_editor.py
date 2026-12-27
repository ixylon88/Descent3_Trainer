# SPDX-License-Identifier: GPL-3.0-or-later
"""Build a closed set of editor files in memory, independent of filesystem metadata."""
import hashlib
import io
import re
import subprocess
import xml.etree.ElementTree as ET
import zipfile

REPOSITORY = 'https://github.com/ixylon88/Descent3_Trainer'
HISTORICAL = 'docs/origin/LICENSE-MIT-from-old-Win98-package.txt'
GUI = 'windows10/D3SaveEditor.Gui'
CORE = 'windows10/D3SaveEditor.Core'
WPF_FILES = (
    'D3SaveEditor.exe', 'D3SaveEditor.exe.config', 'D3SaveEditor.Core.dll',
    'de/D3SaveEditor.resources.dll', 'de/D3SaveEditor.Core.resources.dll',
    'LICENSE', 'NOTICE.txt', 'HINWEIS.txt', HISTORICAL,
)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def manifest(files):
    return ''.join(f'{digest(data)}  {name}\n' for name, data in sorted(files.items()))


def crlf(text):
    return text.replace('\r\n', '\n').replace('\n', '\r\n')


def read_files(root, names):
    files = {}
    for name in names:
        data = (root / name).read_bytes()
        if not data:
            raise ValueError(f'Empty build output: {name}')
        files[name] = data
    return files


def native_version(root):
    native = root / 'windows98'
    definitions = (native / 'src/version.h').read_text(encoding='ascii')
    parts = dict(re.findall(r'^#define D3_VERSION_(MAJOR|MINOR|PATCH) (\d+)$', definitions, re.M))
    return '.'.join(parts[key] for key in ('MAJOR', 'MINOR', 'PATCH'))


def wpf_version(root):
    return ET.parse(root / GUI / 'D3SaveEditor.Gui.csproj').findtext('PropertyGroup/Version')


def check_native(exe, version, commit):
    if (commit.encode('ascii') not in exe or
            f'ProductVersion\0{version}\0'.encode('utf-16le') not in exe):
        raise ValueError('Wrong Win98 executable version or source commit')


def check_wpf(exe, version, commit):
    if f'ProductVersion\0{version}+{commit}\0'.encode('utf-16le') not in exe:
        raise ValueError('Wrong WPF executable version or source commit')


def win98(root, commit):
    native = root / 'windows98'
    files = read_files(native, ['D3EDIT98.EXE', 'LICENSE', 'COPYING.RUNTIME'])
    check_native(files['D3EDIT98.EXE'], native_version(root), commit)

    notices = native / 'test-output/notices'
    subprocess.run(['pwsh', '-NoLogo', '-NoProfile', '-NonInteractive', '-File',
                    'build/Write-NoticeText.ps1', '-OutputDirectory', notices], cwd=root, check=True)
    for name in ('NOTICE.txt', 'HINWEIS.txt'):
        files[name] = crlf((notices / name).read_text(encoding='utf-8')).encode('cp1252')
    for name, path in [('README.TXT', native / 'QUICKSTART.TXT'),
                       ('LIESMICH.TXT', native / 'LIESMICH.TXT'), (HISTORICAL, root / HISTORICAL)]:
        files[name] = crlf(path.read_text(encoding='utf-8')).encode('cp1252')
    generated = read_files(native / 'test-output', ['version.o'])
    return files, generated


def win10(root, commit):
    files = read_files(root / GUI / 'bin/Release/net48', WPF_FILES)
    check_wpf(files['D3SaveEditor.exe'], wpf_version(root), commit)
    # MSBuild emits this XML using the host's line endings.
    config = 'D3SaveEditor.exe.config'
    files[config] = crlf(files[config].decode('utf-8')).encode('utf-8')
    files['README.txt'] = crlf(
        'Descent 3 Savegame Editor for Windows 10 and 11\n'
        'Extract the entire ZIP. Keep the de folder for the German translation.\n'
        'Run D3SaveEditor.exe and open a Descent 3 save file.\n'
        f'Manual: {REPOSITORY}/blob/{commit}/windows10/README.md\n').encode('ascii')
    generated = read_files(root / GUI / 'obj/Release/net48', [
        'D3SaveEditor.g.resources', 'D3SaveEditor.Gui.Resources.UiStrings.resources',
        'D3SaveEditor.Gui.Resources.UiStrings.de.resources'])
    generated.update(read_files(root / CORE / 'obj/Release/net48', [
        'D3SaveEditor.Core.Resources.Messages.resources',
        'D3SaveEditor.Core.Resources.Messages.de.resources']))
    return files, generated


def package(files, commit):
    files = dict(files)
    files['SOURCE.txt'] = crlf(
        'Corresponding source (including build scripts):\n'
        f'{REPOSITORY}/archive/{commit}.zip\nCommit: {REPOSITORY}/commit/{commit}\n'
    ).encode('ascii')
    files['SHA256SUMS.txt'] = manifest(files).encode('ascii')
    stream = io.BytesIO()
    with zipfile.ZipFile(stream, 'w') as archive:
        for name, data in sorted(files.items()):
            entry = zipfile.ZipInfo(name, (1980, 1, 1, 0, 0, 0))
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            archive.writestr(entry, data, compress_type=zipfile.ZIP_STORED)
    return stream.getvalue()


def compare(first, second, description):
    differences = []
    for name in sorted(first.keys() | second.keys()):
        if name not in first:
            differences.append(f'Extra: {name}')
        elif name not in second:
            differences.append(f'Missing: {name}')
        elif digest(first[name]) != digest(second[name]):
            differences.append(f'Changed: {name}  {digest(first[name])} != {digest(second[name])}')
    if differences:
        raise ValueError(description + '\n' + '\n'.join(differences))


def contents(data):
    with zipfile.ZipFile(io.BytesIO(data)) as archive:
        if len(archive.namelist()) != len(set(archive.namelist())):
            raise ValueError('Duplicate ZIP entry')
        return {name: archive.read(name) for name in archive.namelist()}


def compare_packages(first, second):
    files = contents(first)
    compare(files, contents(second), 'Package files differ')
    if digest(first) != digest(second):
        raise ValueError(f'ZIP-only difference: {digest(first)} != {digest(second)}')
    return files
