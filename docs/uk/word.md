# Документи Word

Підтримку DOCX включено до єдиного пакета `Sunmeat.Scribe` (внутрішня збірка модуля `Sunmeat.Scribe.Word`). Вона створює й редагує DOCX через Open XML SDK (3.5.1, MIT); Microsoft Word для генерації не потрібен.

```csharp
Scribe.Word()
    .Theme(ScribeTheme.Modern)
    .Title("Employment Agreement")
    .Paragraph(p => p.Bold("Bold ").Italic("italic ").Link("site", "https://example.test/"))
    .Bullets("A", "B")
    .Numbered("One", "Two")
    .Table(rows)
    .Image("logo.png", image => image.Width(120).AltText("Logo"))
    .Footer(f => f.Align(ScribeTextAlignment.Center).PageNumber("Page ").TotalPages(" of "))
    .Metadata(m => m.Title("Agreement").Author("Example Company"))
    .Save("agreement.docx");
```

Пакет містить стилі (Normal, Heading 1–6 з outline-рівнями, Code), визначення нумерації, тіло, властивості секції, частини колонтитулів, зображення, зв’язки й основні метадані. Заголовки отримують закладки для внутрішніх посилань. TOC — справжнє поле Word (`TOC \\o "1-3" \\h \\z \\u`), яке потрібно оновити в Word/LibreOffice. `PAGE`/`NUMPAGES`/`TITLE`/`DATE` — `SimpleField` у колонтитулах. Таблиці: фіксований макет, тематичний заголовок, повторюваний header, `w:cantSplit` для рядків; зображення — DrawingML inline (PNG/JPEG напряму, інші растери → PNG).

## Безпечне редагування шаблонів

```csharp
using var editor = WordDocumentEditor.Open("template.docx");
editor.Replace("{{Name}}", "Олена");
editor.Replace("{{Total}}", total, "N2");
editor.PopulateContentControl("student", "CT-2026-001");
editor.AppendParagraph("Appendix", 2);
editor.AppendTable(table);
editor.SetMetadata(m => m.Title("Certificate").Author("Example"));
editor.SaveAs("result.docx");
```

`Replace` об’єднує логічний текст абзацу з усіх `w:t`, замінює навіть заповнювачі, розірвані між XML-фрагментами, зберігає форматування сусідів і працює в тілі, колонтитулах, із повторними входженнями. `PopulateContentControl` шукає SDT за alias/tag. `AppendParagraph`/`AppendTable` вставляють перед фінальними властивостями секції. `SetMetadata` пише коректний XML core-properties; джерело у `SaveAs` не змінюється. `ToBytes()` клонує відредагований пакет після збереження частини. Пакети з макросами відхиляються; незмінені невідомі частини зберігаються.

## Читання

`WordDocumentReader.Import(path|bytes|stream)` → `WordImportResult(Document, Warnings)`: заголовки, фрагменти з базовими властивостями, гіперпосилання, TOC як `ScribeTableOfContents`, прості таблиці. Зображення, колонтитули й вкладені таблиці пропускаються/повідомляються; це структурний, не повноточний імпорт. `WordTextExtractor.ExtractText` повертає текст абзаців/таблиць/елементів керування вмістом основного документа.

Не входять у 1.0.0: виноски, комментарі, генерація фігур Word, заміна зображень за назвою, повторювані секції шаблонів із циклами, вбудовування шрифтів Office, старий `.doc` і візуальна перевірка в Office. Складні згенеровані документи в тестах проходять `OpenXmlValidator`; дворівневу поведінку полів у самому Word візуально не перевірено.
