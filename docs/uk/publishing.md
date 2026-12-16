# Збірка, встановлення та публікація

Sunmeat.Scribe 1.0.0 створює рівно два релізні файли з одного проєкту пакета:

- `Sunmeat.Scribe.1.0.0.nupkg`
- `Sunmeat.Scribe.1.0.0.snupkg` (символи SourceLink)

Модульні проєкти в `src/` є проектними залежностями часу компіляції. Вони не пакуються й ніколи не створюють окремих пакетів для публікації.

## Попередні вимоги

- .NET SDK 11.0.101 (зафіксовано в `global.json`).
- Runtime .NET 8, 9, 10 і 11 для повного тестового запуску. CI встановлює всі чотири; локально `dotnet --list-runtimes` має їх показувати.
- Доступ до NuGet.org для зовнішніх залежностей.

## Локальна збірка, тестування й пакування

```powershell
dotnet restore Sunmeat.Scribe.sln
dotnet build Sunmeat.Scribe.sln -c Release --no-restore
dotnet test tests/Sunmeat.Scribe.Tests/Sunmeat.Scribe.Tests.csproj -c Release --no-build
dotnet pack src/Sunmeat.Scribe/Sunmeat.Scribe.csproj -c Release --no-build --include-symbols -o artifacts
pwsh scripts/check-readme.ps1
pwsh scripts/check-package.ps1 -ArtifactsDirectory artifacts
pwsh scripts/test-consumer.ps1 -ArtifactsDirectory artifacts
```

Відповідники PowerShell для Linux/macOS (із встановленим `pwsh`): `scripts/check-readme.ps1`, `scripts/check-package.ps1`, `scripts/test-consumer.ps1`; відповідники Bash: `scripts/check-readme.sh`, `scripts/check-package.sh`, `scripts/test-consumer.sh` (Bash 4+ і Python 3 потрібні для перевірки пакета).

`check-package.*` перевіряє єдиний пакет, усі 12 збірок модулів і XML-документацію для кожного з чотирьох TFM, лише зовнішні залежності в nuspec, вбудовані шрифти DejaVu і SourceLink PDB у `.snupkg`. Consumer-тест копіює закомічений проєкт із `consumer/` поза рішенням, створює локальне джерело лише з одним `.nupkg`, додає пакет командою `dotnet add package Sunmeat.Scribe --version 1.0.0 --source <feed>` і запускає тест на .NET 8, 9, 10 та 11.

## Встановлення з локальних артефактів

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0 --source C:\Users\Alex\GitHub\scribe\artifacts
```

або додайте теку `artifacts` як іменоване джерело NuGet:

```shell
dotnet nuget add source C:\Users\Alex\GitHub\scribe\artifacts --name scribe-local
dotnet add package Sunmeat.Scribe --version 1.0.0
```

Після публікації та сама команда працює з NuGet.org:

```shell
dotnet add package Sunmeat.Scribe --version 1.0.0
```

## Публікація через GitHub Actions (лише ручне підтвердження)

`.github/workflows/publish.yml` — єдиний робочий процес публікації. Він не має тригерів push чи розкладу; його можна запустити лише вручну: **Actions → Publish Sunmeat.Scribe 1.0.0 (manual approval required) → Run workflow**. Вхідне значення має бути рівно `1.0.0`.

Перед першим використанням супровідник має:

1. Створити захищене середовище GitHub `nuget` із обов’язковими рев’юерами.
2. Додати ключ API NuGet.org із дозволом публікації як секрет середовища `NUGET_API_KEY` (або налаштувати NuGet.org Trusted Publishing для цього репозиторію/workflow/середовища й адаптувати фінальний крок push).
3. Переконатися, що workflow запускається з `main`, а CI для того самого коміту зелений.

Workflow відновлює залежності, збирає рішення, запускає всі тести, пакує єдиний пакет безпосередньо з `src/Sunmeat.Scribe/Sunmeat.Scribe.csproj`, перевіряє пакет і README, запускає ізольований consumer-тест, а потім надсилає рівно `Sunmeat.Scribe.1.0.0.nupkg` і `Sunmeat.Scribe.1.0.0.snupkg` з `--skip-duplicate`.

**Не запускайте цей workflow без явного дозволу на реліз.** Версії NuGet незмінні після публікації; unlist не видаляє версію. Під час підготовки цього релізу пакет не опубліковано.

## Ручний еквівалент

```powershell
$env:NUGET_API_KEY = '<з вашого сховища секретів, ніколи не комітьте його>'
dotnet nuget push artifacts/Sunmeat.Scribe.1.0.0.nupkg --api-key $env:NUGET_API_KEY --source https://api.nuget.org/v3/index.json --skip-duplicate
dotnet nuget push artifacts/Sunmeat.Scribe.1.0.0.snupkg --api-key $env:NUGET_API_KEY --source https://api.nuget.org/v3/index.json --skip-duplicate
Remove-Item Env:\NUGET_API_KEY
```

Ніколи не публікуйте з незакоміченого або неперевіреного дерева. Запишіть фінальний SHA коміту, запуск CI та хеші пакетів у [RELEASE_READINESS.md](https://github.com/sunmeat/scribe/blob/main/RELEASE_READINESS.md).
