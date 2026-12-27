# SPDX-License-Identifier: GPL-3.0-or-later
"""Offline regression tests for both editor packages."""
import hashlib
import io
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'build'))
import package_editor as editor
import reproduce


class Packages(unittest.TestCase):
    commit = '0123456789abcdef' * 2 + '01234567'
    files = {'de/test.resources.dll': b'translation', 'app.exe': b'program'}

    def test_fixed_zip_and_complete_manifest(self):
        data = editor.package(self.files, self.commit)
        reverse = editor.package(dict(reversed(self.files.items())), self.commit)
        self.assertEqual(data, reverse)
        contents = editor.compare_packages(data, reverse)
        self.assertEqual(list(contents), sorted([*self.files, 'SOURCE.txt', 'SHA256SUMS.txt']))
        self.assertIn(self.commit.encode(), contents['SOURCE.txt'])
        checksums = contents.pop('SHA256SUMS.txt')
        expected = ''.join(f'{hashlib.sha256(value).hexdigest()}  {name}\n'
                           for name, value in contents.items())
        self.assertEqual(checksums, expected.encode())
        with zipfile.ZipFile(io.BytesIO(data)) as archive:
            for entry in archive.infolist():
                self.assertEqual(entry.date_time, (1980, 1, 1, 0, 0, 0))
                self.assertEqual(entry.compress_type, zipfile.ZIP_STORED)
                self.assertEqual(entry.create_system, 3)
                self.assertEqual(entry.external_attr, 0o100644 << 16)
                self.assertEqual(entry.extra, b'')

    def test_file_differences(self):
        first = editor.package(self.files, self.commit)
        for expected, changed in (
            ('Changed: app.exe', {**self.files, 'app.exe': b'different'}),
            ('Missing: de/test.resources.dll', {'app.exe': b'program'}),
            ('Extra: local.log', {**self.files, 'local.log': b'private'}),
        ):
            with self.subTest(expected=expected), self.assertRaisesRegex(ValueError, expected):
                editor.compare_packages(first, editor.package(changed, self.commit))

    def test_zip_only_difference(self):
        first = editor.package(self.files, self.commit)
        stream = io.BytesIO(first)
        with zipfile.ZipFile(stream, 'a') as archive:
            archive.comment = b'changed container'
        with self.assertRaisesRegex(ValueError, 'ZIP-only'):
            editor.compare_packages(first, stream.getvalue())

    def test_missing_and_empty_required_outputs(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            with self.assertRaises(FileNotFoundError):
                editor.read_files(root, ['expected'])
            (root / 'expected').touch()
            with self.assertRaisesRegex(ValueError, 'Empty build output'):
                editor.read_files(root, ['expected'])

    def test_two_clean_checkouts_of_a_shallow_detached_commit(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            source = root / 'source'
            subprocess.run(['git', 'init', '-q', source], check=True)
            tracked = source / 'tracked'
            tracked.write_bytes(b'committed\n')
            subprocess.run(['git', 'add', 'tracked'], cwd=source, check=True)
            subprocess.run(['git', '-c', 'user.name=Test', '-c', 'user.email=test@example.invalid',
                            'commit', '-qm', 'fixture'], cwd=source, check=True)
            commit = reproduce.output(source, 'git', 'rev-parse', 'HEAD')
            shallow = root / 'shallow'
            reproduce.checkout(source, commit, shallow)
            (shallow / 'tracked').write_bytes(b'dirty')
            (shallow / 'untracked').touch()
            for dest in (root / 'a', root / 'second copy'):
                reproduce.checkout(shallow, commit, dest)
                self.assertEqual((dest / 'tracked').read_bytes(), b'committed\n')
                self.assertFalse((dest / 'untracked').exists())
                self.assertTrue((dest / '.git').is_dir())
                (dest / 'tracked').unlink()

    def test_mismatch_blocks_export(self):
        archive = editor.package(self.files, self.commit)
        first = (archive, {'version.o': b'original'}, ['tool'])
        for reason, second in (
            ('Toolchain', (archive, first[1], ['updated tool'])),
            ('Changed: version.o', (archive, {'version.o': b'new'}, first[2])),
            ('Missing: app.exe', (editor.package({}, self.commit), first[1], first[2])),
        ):
            with self.subTest(reason=reason), tempfile.TemporaryDirectory() as tmp, \
                    patch.object(reproduce, 'ROOT', Path(tmp)), \
                    patch.object(reproduce, 'output', return_value=self.commit), \
                    patch.object(reproduce, 'checkout'), \
                    patch.object(reproduce, 'build', side_effect=[first, second]):
                with self.assertRaisesRegex(ValueError, reason):
                    reproduce.reproduce('win98', False)
                self.assertFalse((Path(tmp) / 'out').exists())


if __name__ == '__main__':
    unittest.main()
