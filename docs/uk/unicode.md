# Unicode, шрифти й локалізація

Scribe зберігає текст у .NET-рядках, а текстовий вивід кодує UTF-8 (без BOM, крім явно запитаного BOM для CSV).

Автотести перевіряють українські `І і Ї ї Є є Ґ ґ`, `Олена Коваленко` та французькі `Élodie façade` у HTML/PDF/Office-тексті. Кирилиця й латиниця коректно рендеряться в PDF на вбудованих DejaVu.

## Шрифти PDF

- Упаковано: DejaVu Sans (regular/bold/italic/bold-italic), DejaVu Sans Mono, DejaVu Serif (regular/bold); PDFsharp вбудовує й підмножує їх.
- Відображення сімейств: невідомі sans → DejaVu Sans; Georgia/Times/Cambria/Garamond → DejaVu Serif; Consolas/Courier/Menlo/Monaco → DejaVu Sans Mono. Arial, Helvetica, Segoe UI, Calibri, Roboto, Noto Sans, Inter — явні sans-аліаси.
- Власні шрифти: `ScribePdfFonts.Register("Noto Sans", regularBytes, boldBytes, italicBytes, boldItalicBytes)` із TrueType/OpenType даними. Перевіряйте ліцензію перед вбудовуванням; Scribe вбудовує надані байти підмножиною. Реєстрація діє для процесу.

**Складна форма тексту не реалізована в PDF**: немає HarfBuzz/Glyph shaping, арабського з’єднання, індійського перевпорядкування чи bidi для змішаних RTL/LTR абзаців. Наявність глифів ≠ правильна форма. CJK-глифи не упаковані; за потреби надайте шрифт із покриттям. Кольорові emoji у PDF не підтримуються. HTML покладається на браузер; Office — на встановлені шрифти.

## Office/HTML

Word/XLSX/PPTX зберігають назви сімейств; вбудовування/підмноження шрифтів Office не реалізовано. Headless Linux/Docker генерація не потребує шрифтів, крім вбудованих у PDF. HTML — CSS-стеки без зовнішнього завантаження.

## Локалізація

- Формулювання сертифікатів/рахунків: `en`, `uk` через `.Language(...)` і `Scribe.Templates.*`.
- `Scribe.Templates.Invoice/Receipt/Certificate/Diploma/Report(language)`; `Scribe.Templates.Languages` → `en`, `uk`.
- Дати/числа — з налаштованої культури (`ScribeRenderOptions.Culture`, `builder.Culture`, `template.Culture`, формати `[ScribeColumn]`).
- Бібліотека не перекладає контент автоматично; будь-яка мова тексту можлива, бо це Unicode. Тести перевіряють наявність англійських/українських формулювань у PDF.
- Нормалізацію Unicode виконує викликач; Scribe не викликає `Normalize()` над текстом. Комбіновані символи обробляються як графемні кластери при розбитті довгих слів у PDF; перенесення CJK наближене (пробіли/графеми), не словникове. Emoji можуть бути відсутні в PDF/Office.
