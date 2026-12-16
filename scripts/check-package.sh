#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
dir="${1:-$root/artifacts}"
python3 - "$root" "$dir" <<'PY'
import sys, pathlib, zipfile, xml.etree.ElementTree as ET
root=pathlib.Path(sys.argv[1]); d=pathlib.Path(sys.argv[2]); errors=[]
expected=['Sunmeat.Scribe','Sunmeat.Scribe.Core','Sunmeat.Scribe.Pdf','Sunmeat.Scribe.Word','Sunmeat.Scribe.Excel','Sunmeat.Scribe.PowerPoint','Sunmeat.Scribe.Html','Sunmeat.Scribe.Markdown','Sunmeat.Scribe.Csv','Sunmeat.Scribe.Charts','Sunmeat.Scribe.Barcodes','Sunmeat.Scribe.Templates']
pkgs=[p for p in d.glob('*.nupkg') if not p.name.endswith('.symbols.nupkg')]
if len(pkgs)!=len(expected): errors.append(f'expected {len(expected)} packages, found {len(pkgs)}')
for pkg in pkgs:
    with zipfile.ZipFile(pkg) as z:
        names=z.namelist(); nus=[n for n in names if n.endswith('.nuspec') and '/' not in n]
        if not nus: errors.append(pkg.name+': no nuspec'); continue
        meta=ET.fromstring(z.read(nus[0]))
        ns={'n':'http://schemas.microsoft.com/packaging/2010/07/nuspec.xsd'}
        md=meta.find('n:metadata',ns)
        if md is None:
            md=meta.find('metadata')
        idv=md.findtext('n:id',namespaces=ns) or md.findtext('id')
        ver=md.findtext('n:version',namespaces=ns) or md.findtext('version')
        if ver!='1.0.0': errors.append(pkg.name+': version '+str(ver))
        if pkg.name!=idv+'.1.0.0.nupkg': errors.append(pkg.name+': filename/id mismatch '+str(idv))
        for tfm in ['net8.0','net9.0','net10.0','net11.0']:
            if not any(n.startswith(f'lib/{tfm}/') and n.endswith('.dll') for n in names): errors.append(pkg.name+f': missing lib/{tfm}')
        for req in ['README.md','README.uk.md','scribe.png']:
            if req not in names: errors.append(pkg.name+': missing '+req)
if len(list(d.glob('*.snupkg')))!=len(expected): errors.append('symbol package count mismatch')
if errors:
    print('\n'.join('PACKAGE CHECK: '+e for e in errors)); sys.exit(1)
print(f'Package checks passed: {len(pkgs)} packages + {len(expected)} symbol packages in {d}')
PY
