# Шаблони й mail merge

Підтримку шаблонів включено до єдиного пакета `Sunmeat.Scribe` (внутрішня збірка модуля `Sunmeat.Scribe.Templates`). Вона рендерить DOCX-шаблони з безпечними заповнювачами й обмеженою пакетною генерацією.

```csharp
Scribe.Template("invoice.docx")
    .Set("CustomerName", customer.Name)
    .Set("InvoiceNumber", invoice.Number)
    .Set("Total", invoice.Total, "N2")
    .Save("invoice-generated.docx");

Scribe.Template("invoice.docx")
    .WithModel(invoice)
    .Save("invoice-generated.docx");
```

| Синтаксис | Значення |
| --- | --- |
| `{{Customer.Name}}` | Шлях скалярної публічної властивості до чотирьох рівнів вкладеності; ключі без урахування регістру. |
| `{{Date:yyyy-MM-dd}}` | Рядок формату .NET для `IFormattable` із культурою шаблону (invariant типово). |
| `{{Total:N2}}`, `{{Amount:C}}` | Числове/валютне форматування через .NET-формат/культуру. |
| `{{Nickname ?? Valued student}}` | Текст за замовчуванням, якщо значення відсутнє, null або порожній рядок. |
| `Format("Total", value => ...)` | Власний форматувальник для ключа. |

Жодної арифметики, викликів методів, рефлексійного виклику, C#, JavaScript чи shell. Regex обмежує шляхи простими ідентифікаторами з крапками. Відсутнє значення типово → `ScribeTemplateException` із шляхом; `.OnMissingValue(Empty | KeepPlaceholder)` змінює політику. Культура користувача не змінюється. Заміна двоетапна через унікальні private-use сентинели, тому дані з `{{Other}}` ніколи не розкриваються як вираз (покрито тестом). Заповнювач може бути розірваний між кількома Word XML runs; `WordDocumentEditor.Replace` працює з логічним текстом абзацу.

`Save(path)`: `.docx` пишеться напряму; `.pdf`/`.html`/`.md` — через свіжий структурний імпорт DOCX і відповідний рендерер; попередження конвертації додаються до `ScribeRenderResult.Warnings`. Частина форматування в непрямому виводі втрачається; зображення під час імпорту DOCX у 1.0.0 пропускаються.

```csharp
await Scribe.Template("certificate.docx")
    .GenerateManyAsync(students, "./certificates");

await Scribe.Template("certificate.docx")
    .GenerateManyAsync(students, options =>
    {
        options.OutputDirectory = "./certificates";
        options.FileName = student => $"certificate-{student.Id}.pdf";
        options.MaxConcurrency = 4;
        options.Progress = progress;
    });
```

`BatchOptions<T>`: `OutputDirectory`, `FileName`, `MaxConcurrency` (1–32), `Progress` (`IProgress<BatchProgress>`). `BatchResult<T>` містить елементи з `Success`, `OutputPath`, `Error`, `Model`, `Index`, лічильники й `Cancelled`. Кожен елемент відкриває свіжий редактор із кешованих байтів шаблону; стан між отримувачами не спільний. Збій одного елемента не зупиняє інші. Скасування зупиняє запуск нових елементів. Імена виходу — лише прості імена файлів із розширенням; `..`, роздільники каталогів, `:`, NUL і rooted-шляхи відхиляються й перевіряються через `Path.GetFullPath`.

Обмеження: лише DOCX; немає умовних секцій, циклів/повторюваних рядків таблиць, заміни зображень-заповнювачів, персистентного кешу між перезапусками (кешуються байти на екземпляр `ScribeTemplate`).
