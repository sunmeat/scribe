# Ліцензування

Sunmeat.Scribe розповсюджується за MIT License (див. LICENSE). Copyright © 2026 Oleksandr Zahoruiko (sunmeat.dev).

## Залежності часу виконання (перевірено під час підготовки)

| Залежність | Версія | Ліцензія | Примітки |
| --- | --- | --- | --- |
| PDFsharp | 6.2.4 | MIT | **Не** 6.5.x: там `AGPL-3.0-only` і залежність від `empira.License`. |
| System.Security.Cryptography.Pkcs | 8.0.2 | MIT | Пряме виправлене перевизначення транзитивної 8.0.1. |
| DocumentFormat.OpenXml | 3.5.1 | MIT | Word/Excel/PowerPoint. |
| Markdig | 1.6.0 | BSD-2-Clause | Імпорт Markdown. |
| SkiaSharp / SkiaSharp.NativeAssets.Linux.NoDependencies / NativeAssets.Win32 / NativeAssets.macOS | 3.119.2 | MIT | Растеризація PNG і конвертація зображень. Нативні ресурси Linux, Windows і macOS підтягуються NuGet транзитивно; їхні ліцензійні повідомлення містяться в цих пакетах. |
| DocumentFormat.OpenXml.Framework | 3.5.1 | MIT | Транзитивна збірка фреймворку Open XML SDK. |
| ZXing.Net | 0.16.11 | Apache-2.0 | QR/штрихкоди. |
| Шрифти DejaVu | упаковані | Bitstream Vera + Arev (дозвільні) | `assets/fonts/LICENSE_DEJAVU`; у єдиному пакеті `Sunmeat.Scribe` як `licenses/LICENSE_DEJAVU`. |

Лише тестові: PdfPig 0.1.16 (Apache-2.0), xunit 2.9.3 і xunit.runner.visualstudio 3.1.5 (Apache-2.0), Microsoft.NET.Test.Sdk 18.13.0 (MIT), coverlet.collector 6.0.4 (MIT), Microsoft.SourceLink.GitHub 10.0.405 (MIT), BenchmarkDotNet 0.15.8 (MIT, якщо запускаються бенчмарки).

У пакетах 1.0.0 немає залежності від QuestPDF, MigraDoc, iText, ClosedXML, EPPlus, NPOI, ImageSharp, Syncfusion, Aspose, бінарників LibreOffice чи Chromium. Майбутні інтеграції мають заново перевіряти метадані ліцензій конкретних версій. Див. [THIRD-PARTY-NOTICES.md](https://github.com/sunmeat/scribe/blob/main/THIRD-PARTY-NOTICES.md).

MIT дозволяє комерційне й некомерційне використання, модифікацію та розповсюдження за умови збереження повідомлень про авторське право й ліцензію. Ліцензії залежностей лишаються чинними для їхніх компонентів. Вбудована функціональність не потребує платних ліцензійних ключів чи невільних рушіїв.

LibreOffice і Chromium не упаковані й не викликаються у 1.0.0. За їх окремого використання діють їхні власні ліцензії; адаптерів зовнішніх рушіїв не постачається.
