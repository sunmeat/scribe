#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"
python3 - <<'PY'
import pathlib, re, sys
root = pathlib.Path.cwd()
errors = []
required = {
 'README.md': ['## Install','## Quick start','## Supported formats','## Document generation','## PDF','## Word','## Excel','## PowerPoint','## HTML','## Markdown','## CSV and TSV','## Templates','## Certificates','## Invoices','## Reports','## Charts','## Themes','## Unicode and fonts','## Document conversion','## Document processing','## Available packages','## ASP.NET Core integration','## Security','## Licensing','## Performance and limitations','## Document gallery','## Architecture and contributions','## Sunmeat ecosystem','## ❤️ Support the project'],
 'README.uk.md': ['## Встановлення','## Швидкий старт','## Підтримувані формати','## Генерація документів','## PDF','## Word','## Excel','## PowerPoint','## HTML','## Markdown','## CSV і TSV','## Шаблони','## Сертифікати','## Рахунки','## Звіти','## Діаграми','## Теми','## Unicode і шрифти','## Конвертація документів','## Обробка документів','## Доступні пакети','## Інтеграція з ASP.NET Core','## Безпека','## Ліцензування','## Продуктивність і обмеження','## Галерея документів','## Архітектура й участь у проєкті','## Екосистема Sunmeat','## ❤️ Підтримайте проєкт'],
}
support = ['https://sunmeat.dev/support','https://www.patreon.com/sunmeat','https://send.monobank.ua/2YRyvEGWAn']
repo = 'https://github.com/sunmeat/scribe/blob/main/'
raw = 'https://raw.githubusercontent.com/sunmeat/scribe/main/'
for name, sections in required.items():
    p = root / name
    if not p.exists():
        errors.append('missing ' + name); continue
    text = p.read_text(encoding='utf-8')
    prose_lines=[]; in_fence=False; fences=0
    for line in text.splitlines():
        if line.lstrip().startswith('```'):
            in_fence = not in_fence; fences += 1; continue
        if not in_fence: prose_lines.append(line)
    if in_fence: errors.append(name + ' unclosed fence')
    prose='\n'.join(prose_lines)
    for s in sections:
        if s not in prose: errors.append(f'{name}: missing {s}')
    for s in support:
        if s not in text: errors.append(f'{name}: missing support link {s}')
    if re.search(r'<(div|span|table|details|summary|p|br|h[1-6]|center|img|a)\b', prose):
        errors.append(name + ': raw HTML outside code blocks')
    first = '\n'.join([l for l in text.splitlines() if l.strip()][:3])
    if raw + 'docs/scribe.png' not in first: errors.append(name + ': logo before H1')
    if not any(l.startswith('# ') for l in text.splitlines()): errors.append(name + ': missing H1')
    other = repo + ('README.uk.md' if name == 'README.md' else 'README.md')
    if other not in text: errors.append(name + ': missing language switcher')
    for target in re.findall(r'\]\(([^)]+)\)', prose):
        target = target.strip('<>')
        if target.startswith('#') or target.startswith('mailto:'): continue
        if not target.startswith(('http://','https://')):
            errors.append(f'{name}: relative link {target}'); continue
        if target.startswith(repo):
            rel=target[len(repo):].split('#')[0]
            if rel and not (root / rel).exists(): errors.append(f'{name}: missing link target {rel}')
        elif target.startswith(raw):
            rel=target[len(raw):].split('#')[0]
            if rel and not (root / rel).exists(): errors.append(f'{name}: missing raw link target {rel}')
if errors:
    print('\n'.join('README CHECK: '+e for e in errors)); sys.exit(1)
print('README checks passed for README.md and README.uk.md')
PY
