#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-or-later
"""Prepare a new GitHub draft from the two verified packages. Never publish or replace."""
import argparse
import http.client
import json
import os
from pathlib import Path
import re
from urllib.parse import urlencode

from gallery import gallery, selected_images
from package_editor import (REPOSITORY, check_native, check_wpf, contents, digest,
                            manifest, native_version, package, wpf_version)
from reproduce import NAMES, ROOT, output

REPO = REPOSITORY.removeprefix('https://github.com/')
TYPES = {'.zip': 'application/zip', '.html': 'text/html', '.txt': 'text/plain'}


def github(path, body=None, *, asset=None):
    """Only GET and POST to the two GitHub endpoints used for a new draft."""
    host = 'uploads.github.com' if asset else 'api.github.com'
    headers = {'Authorization': 'Bearer ' + os.environ['GH_TOKEN'],
               'User-Agent': 'Descent3-Editor-Release', 'Accept': 'application/vnd.github+json'}
    if asset:
        path += '?' + urlencode({'name': asset})
        headers['Content-Type'] = TYPES[Path(asset).suffix]
    elif body is not None:
        headers['Content-Type'] = 'application/json'
        body = json.dumps(body).encode()
    client = http.client.HTTPSConnection(host, timeout=60)
    try:
        method = 'POST' if body is not None else 'GET'
        client.request(method, f'/repos/{REPO}/{path}', body, headers)
        response = client.getresponse()
        data = response.read()
        if response.status not in (200, 201):
            raise RuntimeError(f'{method} {path}: HTTP {response.status} {data[:400]!r}')
        return json.loads(data)
    finally:
        client.close()


def check_source(tag, commit):
    if (os.environ['GITHUB_EVENT_NAME'] != 'workflow_dispatch' or
            os.environ['GITHUB_REF'] != 'refs/heads/master' or os.environ['GITHUB_REPOSITORY'] != REPO):
        raise ValueError(f'Run Release manually on {REPO} master')
    if not re.fullmatch(r'[0-9a-f]{40}', commit) or output(ROOT, 'git', 'rev-parse', 'HEAD') != commit:
        raise ValueError('Checkout differs from the dispatched commit')
    versions = native_version(ROOT), wpf_version(ROOT)
    if not re.fullmatch(r'v(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2}', tag) or versions != (tag[1:], tag[1:]):
        raise ValueError(f'Expected vX.Y.Z matching both editors (Win98 {versions[0]}, WPF {versions[1]})')


def check_available(tag, commit):
    if github('git/ref/heads/master')['object']['sha'] != commit:
        raise ValueError('master has changed. Start a new release run.')
    if any(item['ref'] == f'refs/tags/{tag}' for item in github(f'git/matching-refs/tags/{tag}')):
        raise ValueError(f'Tag {tag} already exists')
    # A draft can reserve the version even before GitHub creates its tag.
    page = 1
    while True:
        releases = github(f'releases?per_page=100&page={page}')
        if any(item['tag_name'] == tag for item in releases):
            raise ValueError(f'A release or draft already exists for {tag}')
        if len(releases) < 100:
            return
        page += 1


def verified_zip(folder, edition, version, commit, expected_hash):
    name = NAMES[edition]
    archive = (folder / (name + '.zip')).read_bytes()
    if digest(archive) != expected_hash:
        raise ValueError(f'{name} differs from the tested ZIP')
    files = contents(archive)
    if edition == 'win98':
        check_native(files['D3EDIT98.EXE'], version, commit)
    else:
        check_wpf(files['D3SaveEditor.exe'], version, commit)
    # Recompute SOURCE.txt, the manifest and the ZIP metadata. Ship the original bytes.
    payload = {k: v for k, v in files.items() if k not in ('SHA256SUMS.txt', 'SOURCE.txt')}
    if package(payload, commit) != archive:
        raise ValueError(f'Invalid source, manifest or ZIP metadata for {name}')
    return archive


def stage_files(edition, folder, commit, expected_hash, destination):
    version = native_version(ROOT) if edition == 'win98' else wpf_version(ROOT)
    data = verified_zip(folder, edition, version, commit, expected_hash)
    images = selected_images(edition, folder / 'screenshots')
    (destination / 'screenshots').mkdir(parents=True)
    (destination / (NAMES[edition] + '.zip')).write_bytes(data)
    for key, image in images.items():
        (destination / 'screenshots' / (key + '.png')).write_bytes(image)
    print(f'Checked {edition} package and {len(images)} gallery images at {commit}')


def assets_for(stage, tag, commit, hashes):
    assets = {}
    for edition, name in NAMES.items():
        assets[f'{name}-{tag}.zip'] = verified_zip(stage / edition, edition, tag[1:], commit, hashes[edition])
    assets[f'Descent3-{tag}-Screenshot-Gallery.html'] = gallery(stage, tag, commit)
    assets['SHA256SUMS.txt'] = manifest(assets).encode('ascii')
    return assets


def notes(tag, commit, assets):
    sdk = json.loads((ROOT / 'build/global.json').read_text(encoding='ascii'))['sdk']['version']
    mingw = (ROOT / 'build/mingw-packages.txt').read_text(encoding='ascii').strip()
    return f"""<!-- Add the changes for {tag} and review the offline gallery before publishing. -->
## Downloads

- **Windows 98** · Native 32-bit editor.
- **Windows 10/11** · WPF editor for .NET Framework 4.8.
- **Screenshot gallery** · Open the HTML file offline to compare both editions with synthetic saves.

Extract the entire ZIP for the target system. Exit the game before editing saves or installing a mod.

## Verification and source

Both packages were rebuilt from [`{commit}`]({REPOSITORY}/commit/{commit}).
[Rebuild instructions]({REPOSITORY}/blob/{commit}/README.md#reproducible-editor-packages)
use the same commit, .NET SDK {sdk}, locked NuGet dependencies and the following Ubuntu 24.04 packages.

```text
{mingw}
```

SHA-256 checksums for the two ZIPs and the gallery are also attached as `SHA256SUMS.txt`.

```text
{assets['SHA256SUMS.txt'].decode('ascii').rstrip()}
```
"""


def create_draft(tag, commit, assets):
    request = {'tag_name': tag, 'target_commitish': commit, 'draft': True,
               'name': f'Descent 3 Savegame Editor {tag}', 'body': notes(tag, commit, assets)}
    # Repeat the check with draft visibility immediately before the first write.
    check_available(tag, commit)
    draft = github('releases', request)
    if not draft['draft'] or draft['tag_name'] != tag or draft['target_commitish'] != commit:
        raise ValueError('Unexpected release response. No files uploaded.')
    print(f"Draft created: {draft['html_url']}. Check all assets before publication.", flush=True)
    for name, data in assets.items():
        result = github(f"releases/{draft['id']}/assets", data, asset=name)
        if (result['name'] != name or result['state'] != 'uploaded' or
                result['size'] != len(data) or result['digest'] != 'sha256:' + digest(data)):
            raise ValueError(f'Upload verification failed for {name}. Leave the draft unpublished.')
        print(f"Verified {name} ({result['digest']})")
    return draft['html_url']


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='command', required=True)
    commands.add_parser('check')
    commands.add_parser('draft')
    stage = commands.add_parser('stage')
    stage.add_argument('edition', choices=NAMES)
    stage.add_argument('folder', type=Path)
    args = parser.parse_args()
    if args.command == 'stage':
        stage_files(args.edition, args.folder, output(ROOT, 'git', 'rev-parse', 'HEAD'),
                    os.environ['ZIP_SHA256'], ROOT / 'out/stage' / args.edition)
        return
    tag, commit = os.environ['RELEASE_TAG'], os.environ['GITHUB_SHA']
    check_source(tag, commit)
    if args.command == 'check':
        check_available(tag, commit)
        print(f'Building {tag} from master at {commit}')
        return
    hashes = {key: os.environ[key.upper() + '_SHA256'] for key in NAMES}
    assets = assets_for(ROOT / 'out/stage', tag, commit, hashes)
    url = create_draft(tag, commit, assets)
    with open(os.environ['GITHUB_STEP_SUMMARY'], 'a', encoding='utf-8') as summary:
        print(f'## [Review draft {tag}]({url})\n\nSource commit `{commit}`\n\n'
              'All four assets passed upload verification. Add the release notes, check the gallery '
              'and confirm the tag target before publishing manually.\n\n'
              '```text\n' + assets['SHA256SUMS.txt'].decode('ascii') + '```', file=summary)


if __name__ == '__main__':
    main()
