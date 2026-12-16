#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
dir="${1:-$root/artifacts}"
python3 - "$root" "$dir" <<'PY'
import sys, pathlib, zipfile, xml.etree.ElementTree as ET

root = pathlib.Path(sys.argv[1])
d = pathlib.Path(sys.argv[2])
errors = []
tfms = ['net8.0', 'net9.0', 'net10.0', 'net11.0']
modules = ['Sunmeat.Scribe', 'Sunmeat.Scribe.Core', 'Sunmeat.Scribe.Pdf', 'Sunmeat.Scribe.Word', 'Sunmeat.Scribe.Excel', 'Sunmeat.Scribe.PowerPoint', 'Sunmeat.Scribe.Html', 'Sunmeat.Scribe.Markdown', 'Sunmeat.Scribe.Csv', 'Sunmeat.Scribe.Charts', 'Sunmeat.Scribe.Barcodes', 'Sunmeat.Scribe.Templates']
external = {'DocumentFormat.OpenXml': '3.5.1', 'Markdig': '1.6.0', 'PDFsharp': '6.2.4', 'SkiaSharp': '3.119.2', 'SkiaSharp.NativeAssets.Linux.NoDependencies': '3.119.2', 'System.Security.Cryptography.Pkcs': '8.0.2', 'ZXing.Net': '0.16.11'}
meta_files = ['README.md', 'README.uk.md', 'CHANGELOG.md', 'LICENSE', 'THIRD-PARTY-NOTICES.md', 'scribe.png', 'licenses/LICENSE_DEJAVU']

def local(tag):
    return tag.rsplit('}', 1)[-1]

def child(node, name):
    if node is None:
        return None
    return next((c for c in list(node) if local(c.tag) == name), None)

def children(node, name):
    if node is None:
        return []
    return [c for c in list(node) if local(c.tag) == name]

def text(node, name):
    c = child(node, name)
    return None if c is None else (c.text or '')

def fail(msg):
    errors.append(msg)

if not d.exists():
    print(f'PACKAGE CHECK: artifacts directory not found: {d}')
    sys.exit(1)
files = sorted(p for p in d.iterdir() if p.is_file())
nupkgs = [p for p in files if p.name.endswith('.nupkg')]
snupkgs = [p for p in files if p.name.endswith('.snupkg')]
if len(nupkgs) != 1:
    fail(f'expected exactly one .nupkg, found {[p.name for p in nupkgs]}')
elif nupkgs[0].name != 'Sunmeat.Scribe.1.0.0.nupkg':
    fail('unexpected nupkg name: ' + nupkgs[0].name)
if len(snupkgs) != 1:
    fail(f'expected exactly one .snupkg, found {[p.name for p in snupkgs]}')
elif snupkgs[0].name != 'Sunmeat.Scribe.1.0.0.snupkg':
    fail('unexpected snupkg name: ' + snupkgs[0].name)
if len(files) != 2:
    fail('unexpected files in artifacts directory: ' + ', '.join(p.name for p in files))

if len(nupkgs) == 1:
    with zipfile.ZipFile(nupkgs[0]) as z:
        names = z.namelist()
        nuspecs = [n for n in names if n.endswith('.nuspec') and '/' not in n]
        if not nuspecs:
            fail('nupkg has no root nuspec')
        else:
            try:
                doc = ET.fromstring(z.read(nuspecs[0]))
            except ET.ParseError as exc:
                fail(f'nuspec is not valid XML: {exc}')
                doc = None
            if doc is not None:
                if local(doc.tag) != 'package':
                    fail('nuspec root is not package')
                md = child(doc, 'metadata')
                if md is None:
                    fail('nuspec has no metadata element')
                else:
                    for key, expected in [('id', 'Sunmeat.Scribe'), ('version', '1.0.0'), ('readme', 'README.md'), ('icon', 'scribe.png')]:
                        actual = text(md, key)
                        if actual != expected:
                            fail(f'{key} is {actual!r}, expected {expected!r}')
                    license_node = child(md, 'license')
                    if license_node is None or license_node.attrib.get('type') != 'expression' or (license_node.text or '') != 'MIT':
                        fail('license is not MIT expression')
                    repo = child(md, 'repository')
                    if repo is None or repo.attrib.get('url') != 'https://github.com/sunmeat/scribe' or not repo.attrib.get('commit'):
                        fail('repository url/commit metadata is missing or incorrect')
                    desc = text(md, 'description')
                    if not desc or len(desc) < 40:
                        fail('package description is missing or too short')
                    deps_node = child(md, 'dependencies')
                    if deps_node is None:
                        fail('nuspec has no dependencies element')
                    else:
                        groups = children(deps_node, 'group')
                        if len(groups) != 4:
                            fail(f'expected 4 dependency groups, found {len(groups)}')
                        seen = []
                        for group in groups:
                            tfm = group.attrib.get('targetFramework')
                            seen.append(tfm)
                            actual = {}
                            for dep in children(group, 'dependency'):
                                did = dep.attrib.get('id')
                                ver = dep.attrib.get('version')
                                if did is None or did.startswith('Sunmeat.'):
                                    fail(f'internal or unnamed dependency in nuspec: {did}')
                                actual[did] = ver
                            if sorted(actual) != sorted(external):
                                fail(f'{tfm} dependency set differs: {sorted(actual)}')
                            for did, expected in external.items():
                                if actual.get(did) != expected:
                                    fail(f'{tfm} dependency {did} version {actual.get(did)} != {expected}')
                        if sorted(seen) != sorted(tfms):
                            fail('dependency target frameworks differ: ' + ', '.join(str(x) for x in seen))
        for name in meta_files:
            if name not in names:
                fail('nupkg missing root file: ' + name)
        lib = sorted(n for n in names if n.startswith('lib/') and n.endswith('.dll'))
        docs = sorted(n for n in names if n.startswith('lib/') and n.endswith('.xml'))
        expected_dll = sorted(f'lib/{t}/{m}.dll' for t in tfms for m in modules)
        expected_docs = sorted(f'lib/{t}/{m}.xml' for t in tfms for m in modules)
        if lib != expected_dll:
            fail('DLL set differs: ' + ', '.join(lib))
        if docs != expected_docs:
            fail('XML documentation set differs')
        if len(lib) + len(docs) != 96:
            fail(f'expected 96 lib entries (48 DLL + 48 XML), found {len(lib) + len(docs)}')
        pdf_names = [n for n in names if n == 'lib/net10.0/Sunmeat.Scribe.Pdf.dll']
        if pdf_names:
            blob = z.read(pdf_names[0])
            for font in ['DejaVuSans.ttf', 'DejaVuSans-Bold.ttf', 'DejaVuSans-Oblique.ttf', 'DejaVuSans-BoldOblique.ttf', 'DejaVuSansMono.ttf', 'DejaVuSerif.ttf', 'DejaVuSerif-Bold.ttf']:
                if f'Sunmeat.Scribe.Pdf.Fonts.{font}'.encode() not in blob:
                    fail('PDF assembly missing embedded font resource: ' + font)

if len(snupkgs) == 1:
    with zipfile.ZipFile(snupkgs[0]) as z:
        names = z.namelist()
        expected_pdbs = sorted(f'lib/{t}/{m}.pdb' for t in tfms for m in modules)
        actual_pdbs = sorted(n for n in names if n.startswith('lib/') and n.endswith('.pdb'))
        if actual_pdbs != expected_pdbs:
            fail(f'symbol package PDB set differs (expected 48 PDBs, found {len(actual_pdbs)})')
        sourcelink = 0
        for name in actual_pdbs:
            if b'raw.githubusercontent.com/sunmeat/scribe' in z.read(name):
                sourcelink += 1
        if sourcelink != len(actual_pdbs):
            fail(f'SourceLink repository URL present in only {sourcelink} of {len(actual_pdbs)} PDBs')

if errors:
    print('\n'.join('PACKAGE CHECK: ' + e for e in errors))
    sys.exit(1)
print('Package checks passed: 1 package + 1 symbol package, 4 TFMs, 12 assemblies and XML docs per TFM, external dependencies only, embedded fonts, SourceLink PDBs.')
PY
