# CSV і TSV

Підтримку CSV/TSV включено до єдиного пакета `Sunmeat.Scribe` (внутрішня збірка модуля `Sunmeat.Scribe.Csv`). Вона реалізує типізований і табличний експорт та потоковий парсер без сторонніх CSV-залежностей.

```csharp
Scribe.Export(users, "users.csv");
Scribe.Export(users, "users.tsv");

Scribe.Csv()
    .Delimiter(';')
    .IncludeHeader()
    .Encoding(Encoding.UTF8)
    .EmitBom(true)
    .Culture("de-DE")
    .ProtectFormulas()
    .Write(users, "users.csv");
```

Параметри: `Delimiter(char)` (типово `,`; TSV-рендерер — `\t`; лапка/перенос рядка заборонені), `IncludeHeader(bool)` типово true, `Encoding(Encoding)` (UTF-8 без BOM; `Encoding.UTF8` використовує свою BOM-семантику; `EmitBom` перевизначає для UTF-8), `Culture(string)` (invariant типово), `ProtectFormulas(bool)` / `SafeSpreadsheetMode()` — додає апостроф на початок рядкових полів, що починаються з `=`, `+`, `-`, `@`, TAB або CR. Числові від’ємні значення не змінюються; вихідні об’єкти не му-туються; це явна текстова зміна.

Поля беруться в лапки за наявності роздільника, лапки, CR/LF або крайніх пробілів; лапки подвоюються; кінці рядків CRLF. Заголовки з `[ScribeColumn]`, `[DisplayName]` або гуманізованої назви властивості; `[ScribeIgnore]`/`[NotMapped]` виключаються з автоматичного виявлення. `Write`/`WriteAsync` потоково пишуть рядок за рядком і атомарно замінюють файл після успіху. `WriteAsync(IAsyncEnumerable<T>, path, ct)` — справжній асинхронний потік; `WriteAsync(IEnumerable<T>, ...)` — синхронне перелічення в скасованій задачі. `ToCsv` повертає рядок; запис у `Stream` підтримується.

Читання: `CsvReader.ReadRows(TextReader|path, delimiter)` — лінива послідовність `IReadOnlyList<string>`; підтримка RFC 4180 (лапки, подвоєні лапки, багаторядкові поля); незакрита лапка → `ScribeValidationException`. `ScribeCsvBuilder.Read<T>(TextReader|path)` конвертує рядки в записи з тим самим зіставленням заголовків і `ImportError`, що й Excel. Типізований імпорт завантажує рядки в пам’ять; сире читання — потокове. Автовизначення діалектів немає: RFC 4180 з налаштовуваним роздільником.

Увага: CSV — це текст; табличний застосунок може інтерпретувати перший символ `=`, `+`, `-`, `@`. Для користувачів електронних таблиць використовуйте `ProtectFormulas()`, пам’ятаючи, що провідний апостроф стає частиною тексту в простих CSV-споживачах.
