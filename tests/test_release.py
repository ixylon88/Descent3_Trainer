# SPDX-License-Identifier: GPL-3.0-or-later
"""Release safeguards. All network calls use local test doubles."""
import base64
import io
import json
import os
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'build'))
import gallery
import package_editor as editor
import release
import unpack_smoke

SHA = 'ab' * 20
TAG = 'v3.2.1'
ENV = {'GITHUB_REF': 'refs/heads/master', 'GITHUB_EVENT_NAME': 'workflow_dispatch',
       'GITHUB_REPOSITORY': release.REPO, 'GITHUB_SHA': SHA, 'RELEASE_TAG': TAG}
MASTER = {'object': {'sha': SHA}}
DRAFT = {'id': 42, 'tag_name': TAG, 'draft': True, 'target_commitish': SHA, 'html_url': 'https://example.org/draft'}


class Source(unittest.TestCase):
    def test_only_the_dispatched_master_commit_and_two_matching_versions(self):
        with patch.dict(os.environ, ENV), patch.object(release, 'output', return_value=SHA), \
                patch.object(release, 'native_version', return_value=TAG[1:]), \
                patch.object(release, 'wpf_version', return_value=TAG[1:]) as wpf:
            release.check_source(TAG, SHA)
            for key, value in [('GITHUB_REF', 'refs/heads/dev'), ('GITHUB_REF', 'refs/tags/master'),
                               ('GITHUB_EVENT_NAME', 'pull_request'), ('GITHUB_REPOSITORY', 'other/fork')]:
                with self.subTest(key=key), patch.dict(os.environ, {key: value}), self.assertRaises(ValueError):
                    release.check_source(TAG, SHA)
            for tag, sha in [(TAG, 'c' * 40), ('3.2.1', SHA), ('v3.2.2', SHA), ('v3.2.1\n', SHA)]:
                with self.subTest(tag=tag), self.assertRaises(ValueError):
                    release.check_source(tag, sha)
            wpf.return_value = '3.2.0'
            with self.assertRaises(ValueError):
                release.check_source(TAG, SHA)

    def test_changed_master_existing_tag_and_existing_drafts_prevent_writes(self):
        for replies in [
            [{'object': {'sha': 'c' * 40}}],
            [MASTER, [{'ref': 'refs/tags/' + TAG}]],
            [MASTER, [], [{'tag_name': TAG, 'draft': False}]],
            [MASTER, [], [{'tag_name': 'v0.0.1'}] * 100, [DRAFT]],
        ]:
            with patch.object(release, 'github', side_effect=replies) as api, self.assertRaises(ValueError):
                release.create_draft(TAG, SHA, {'SHA256SUMS.txt': b''})
            self.assertTrue(all(len(call.args) == 1 for call in api.call_args_list))

    def test_another_tag_with_the_same_prefix_is_allowed(self):
        with patch.object(release, 'github', side_effect=[MASTER, [{'ref': 'refs/tags/' + TAG + '0'}], []]):
            release.check_available(TAG, SHA)


class Packages(unittest.TestCase):
    def setUp(self):
        root = tempfile.TemporaryDirectory()
        self.addCleanup(root.cleanup)
        self.root = Path(root.name)
        self.stage = self.root / 'out/stage'
        self.hashes = {}
        for function in ('native_version', 'wpf_version'):
            stub = patch.object(release, function, return_value=TAG[1:])
            stub.start()
            self.addCleanup(stub.stop)
        for edition, name in release.NAMES.items():
            folder = self.root / edition
            screens = folder / 'screenshots'
            screens.mkdir(parents=True)
            for key, _ in gallery.VIEWS:
                stem = 'gallery-' + key
                if edition == 'win10':
                    stem = gallery.WPF_DIALOGS.get(key, stem)
                (screens / (stem + '.png')).write_bytes(bytes.fromhex('89504e470d0a1a0a49454e44ae426082'))
            (screens / 'unrelated.png').write_bytes(b'ignored')
            if edition == 'win98':
                program = {'D3EDIT98.EXE': SHA.encode() + f'ProductVersion\0{TAG[1:]}\0'.encode('utf-16le')}
            else:
                program = {'D3SaveEditor.exe': f'ProductVersion\0{TAG[1:]}+{SHA}\0'.encode('utf-16le')}
            data = editor.package(program, SHA)
            self.hashes[edition] = editor.digest(data)
            (folder / (name + '.zip')).write_bytes(data)
            release.stage_files(edition, folder, SHA, self.hashes[edition], self.stage / edition)

    def test_unchanged_archives_standalone_gallery_and_checksums(self):
        assets = release.assets_for(self.stage, TAG, SHA, self.hashes)
        for edition, name in release.NAMES.items():
            self.assertEqual(editor.digest(assets[f'{name}-{TAG}.zip']), self.hashes[edition])
            self.assertEqual(len(list((self.stage / edition / 'screenshots').iterdir())), 14)
        html = assets[f'Descent3-{TAG}-Screenshot-Gallery.html']
        self.assertEqual(html.count(b'data:image/png;base64,'), 28)
        self.assertNotIn(b'http:', html)
        self.assertNotIn(b'https:', html)
        notes = release.notes(TAG, SHA, assets)
        self.assertNotIn('/actions/', notes)
        self.assertIn('/commit/' + SHA, notes)
        self.assertIn('.NET SDK', notes)
        self.assertIn('gcc-mingw-w64-i686-posix=', notes)
        checksums = assets.pop('SHA256SUMS.txt')
        self.assertEqual(checksums.decode('ascii'), editor.manifest(assets))

    def test_stale_commit_version_hash_or_missing_view_blocks_assembly(self):
        for tag, sha, hashes in [(TAG, 'd' * 40, self.hashes), ('v3.2.2', SHA, self.hashes),
                                 (TAG, SHA, {**self.hashes, 'win10': '0' * 64})]:
            with self.assertRaises(ValueError):
                release.assets_for(self.stage, tag, sha, hashes)
        (self.stage / 'win10/screenshots/EditPyro.png').unlink()
        with self.assertRaises(FileNotFoundError):
            release.assets_for(self.stage, TAG, SHA, self.hashes)

    def test_invalid_archive_metadata_even_if_transport_hash_matches(self):
        folder = self.stage / 'win98'
        path = folder / unpack_smoke.ARCHIVE
        with zipfile.ZipFile(path, 'a') as z:
            z.comment = b'changed'
        with self.assertRaisesRegex(ValueError, 'metadata'):
            release.verified_zip(folder, 'win98', TAG[1:], SHA, editor.digest(path.read_bytes()))

    def test_smoke_transfer_requires_exact_files_and_checksum(self):
        archive = (self.stage / 'win98' / unpack_smoke.ARCHIVE).read_bytes()
        stream = io.BytesIO()
        with zipfile.ZipFile(stream, 'w', compression=zipfile.ZIP_DEFLATED) as z:
            z.writestr(unpack_smoke.ARCHIVE, archive)
            for name in ('fixture98', 'fixture98-combined'):
                z.writestr(name, b'synthetic')
        packet = base64.b64encode(stream.getvalue())
        unpack_smoke.unpack(packet, self.hashes['win98'], self.root / 'smoke')
        self.assertEqual(archive, (self.root / 'smoke' / unpack_smoke.ARCHIVE).read_bytes())
        with self.assertRaises(ValueError):
            unpack_smoke.unpack(packet, '0' * 64, self.root / 'bad')
        with zipfile.ZipFile(stream, 'a') as z:
            z.writestr('extra', b'extra')
        with self.assertRaises(ValueError):
            unpack_smoke.unpack(base64.b64encode(stream.getvalue()), self.hashes['win98'], self.root / 'bad')
        self.assertFalse((self.root / 'bad').exists())

    def test_create_one_draft_and_verify_all_assets_by_id(self):
        assets = release.assets_for(self.stage, TAG, SHA, self.hashes)
        replies = [MASTER, [], [], DRAFT]
        replies.extend({'name': name, 'size': len(data), 'digest': 'sha256:' + editor.digest(data),
                        'state': 'uploaded'} for name, data in assets.items())
        with patch.object(release, 'github', side_effect=replies) as api:
            self.assertEqual(release.create_draft(TAG, SHA, assets), DRAFT['html_url'])
        calls = api.call_args_list
        self.assertEqual(len(calls), 8)
        route, draft = calls[3].args
        self.assertEqual(route, 'releases')
        self.assertEqual((draft['tag_name'], draft['target_commitish'], draft['draft']), (TAG, SHA, True))
        for call, (name, data) in zip(calls[4:], assets.items()):
            self.assertEqual(call.args, ('releases/42/assets', data))
            self.assertEqual(call.kwargs, {'asset': name})

    def test_wrong_upload_digest_stops_without_publishing(self):
        assets = {'SHA256SUMS.txt': b'check', 'second.zip': b'never sent'}
        bad_upload = {'name': 'SHA256SUMS.txt', 'state': 'uploaded', 'size': 5, 'digest': 'sha256:wrong'}
        with patch.object(release, 'github', side_effect=[MASTER, [], [], DRAFT, bad_upload]) as api:
            with self.assertRaisesRegex(ValueError, 'Upload verification'):
                release.create_draft(TAG, SHA, assets)
            self.assertEqual(api.call_count, 5)


class Transport(unittest.TestCase):
    def test_github_creation_upload_and_error(self):
        with patch.dict(os.environ, {'GH_TOKEN': 'offline'}), patch('http.client.HTTPSConnection') as connect:
            client = connect.return_value
            response = client.getresponse.return_value
            response.status = 201
            response.read.return_value = b'{"ok":true}'
            self.assertTrue(release.github('releases', {'draft': True})['ok'])
            self.assertEqual(connect.call_args.args[0], 'api.github.com')
            method, path, body, _ = client.request.call_args.args
            self.assertEqual((method, path, json.loads(body)), ('POST', f'/repos/{release.REPO}/releases', {'draft': True}))
            release.github('releases/42/assets', b'bytes', asset='Editor.zip')
            self.assertEqual(connect.call_args.args[0], 'uploads.github.com')
            method, path, body, headers = client.request.call_args.args
            self.assertTrue(path.endswith('/releases/42/assets?name=Editor.zip'))
            self.assertEqual((method, body, headers['Content-Type']), ('POST', b'bytes', 'application/zip'))
            response.status = 403
            with self.assertRaisesRegex(RuntimeError, 'HTTP 403'):
                release.github('releases')


if __name__ == '__main__':
    unittest.main()
