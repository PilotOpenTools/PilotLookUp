# Разработка

## Требования

- Windows: проект собирается под `net48` с WPF (`UseWPF`).
- .NET SDK 10.0.x: такая версия стоит в [CI](../.github/workflows/ci.yml) и в [release.yml](../.github/workflows/release.yml). Язык C# 10 (`LangVersion`).
- NuGet-пакеты подтягиваются при сборке: `Ascon.Pilot.SDK` и `Ascon.Pilot.Bim.SDK` 26.15.0 по умолчанию, `SimpleInjector`, `Svg`, `Microsoft.Xaml.Behaviors.Wpf`, `System.Composition`, `Microsoft.CSharp`.
- Для отладки: установленный клиент Pilot-BIM или Pilot-ICE Enterprise.

## Структура

| Путь | Что там |
|---|---|
| `PilotLookUp.sln` | Решение: `src/PilotLookUp.csproj` и `tests/PilotLookUp.Update.Tests` |
| `src/PilotLookUp.csproj` | Библиотека `PilotLookUp.ext2.dll` (`AssemblyName`), версия в `AssemblyVersion` |
| `src/App.cs` | Точка входа расширения: MEF-экспорт `IMenu<...>` и `IToolbar<...>` для контекстов Pilot |
| `src/Model` | `ServiceContainer` (SimpleInjector), сервисы (`Services`) и фабрики (`Factories`) |
| `src/Interfaces` | Интерфейсы сервисов и фабрик |
| `src/Core`, `src/Objects` | Загрузка и просмотр объектов Pilot (`ObjReflection`, `PilotObjectHelper`, помощники по типам в `Objects/TypeHelpers`) |
| `src/View`, `src/ViewModel` | WPF-окна и страницы (XAML) и их модели представления |
| `src/Update/Core` | Обновление из релизов GitHub без зависимостей от Pilot и WPF: версии, GitHub, архив, замена файлов, решение «можно ли обновлять» ([updating.md](updating.md)) |
| `src/Update` | Часть обновления, зависящая от клиента: чтение и запись объекта модуля через SDK (`PilotServerModules`), запуск (`UpdateManager`) |
| `src/Resources` | Стили и иконки (подключены как `Resource`) |
| `tests/PilotLookUp.Update.Tests` | Тесты обновления (xunit, net10.0): идут без Pilot, в CI и на любой ОС |
| `tests/PilotLookUp.Tests` | Тесты, которые выполняются внутри клиента Pilot (см. ниже) |

## Сборка

```
dotnet build src/PilotLookUp.csproj -c Release
```

Для клиента с другой версией SDK укажите версию обоих пакетов при сборке, например для Pilot 26.13:

```powershell
dotnet build src/PilotLookUp.csproj -c Release -p:PilotSdkVersion=26.13.0
```

Результат: `bin/Release/net48/PilotLookUp.ext2.dll` с зависимостями и архив `bin/Release/PilotLookUp.zip` (создает таргет `CreateZip`, подробнее в [releasing.md](releasing.md)). Сборка выдает предупреждения об устаревших API SDK (`ISignature`, `IAttribute.Configuration`, `TaskFields`), ошибок нет.

Сборка Release на каждый push в `master` и на каждый pull request проверяется в CI (`.github/workflows/ci.yml`). В CI запускаются тесты обновления; тестам `tests/PilotLookUp.Tests` нужен живой клиент Pilot, они в CI не идут.

## Отладка в Pilot-BIM и Pilot-ICE

Сборка Debug (`dotnet build src/PilotLookUp.csproj` или Visual Studio) кладет результат в `bin/Debug/net48`, а таргет `CopyToDebugDirectory` после сборки копирует все файлы из выходной папки в папки расширений клиентов (папки создаются, если их нет):

- `%USERPROFILE%\AppData\Local\ASCON\Pilot-BIM\Development\PilotLookUp`
- `%USERPROFILE%\AppData\Local\ASCON\Pilot-ICE Enterprise\Development\PilotLookUp`

Это папки `Development` из [инструкции по установке](../README.md#установка). Копирование выполняется в обе папки независимо от того, какой клиент установлен.

В конфигурации Debug в csproj задан `StartProgram` - `C:\Program Files\ASCON\Pilot-BIM\Ascon.Pilot.PilotBIM.exe`: запуск отладки из Visual Studio стартует Pilot-BIM.

## Тесты

### Тесты обновления

```
dotnet test tests/PilotLookUp.Update.Tests
```

Проект на net10.0 подключает исходники `src/Update/Core` ссылками, поэтому проверяется тот же код, что входит в модуль (net48). Он не требует Pilot и работает в Windows и Linux: GitHub, сервер Pilot и папка подменены поддельными. Сборки модуля для проверки архивов создаются на лету. Если задать `PILOTLOOKUP_RELEASE_ZIP` (путь к `PilotLookUp.zip`) и, по желанию, `PILOTLOOKUP_RELEASE_VERSION`, дополнительно проверяется настоящий архив релиза: так это делают CI и `release.yml`.

В `src/Update/Core` нельзя использовать то, чего нет в net48 (records, `init`, новые API BCL): код собирается и там, и там.

### Снимки окон

```
dotnet build tests/PilotLookUp.UiPreview -c Release
tests\PilotLookUp.UiPreview\bin\Release\net48\PilotLookUp.UiPreview.exe shots light
tests\PilotLookUp.UiPreview\bin\Release\net48\PilotLookUp.UiPreview.exe shots dark
```

Только Windows. Программа открывает окна настроек (вкладки «Общие» и «Обновления» в разных состояниях), окно прав пользователя и для сравнения основное окно с поддельными службами и снимает их в PNG в папку `shots`. Цвета берутся из `ColorScheme.Initialize` из `Ascon.Pilot.Theme`: акцент Pilot-ICE и светлая (Jedi) или тёмная (Sith) тема, как их задаёт клиент; цвета приблизительные, в клиенте их задаёт сама тема. В CI это шаг «Снимки окон»: снимки печатаются в журнал (base64) между строками `##PNG-BEGIN` и `##PNG-END`, а заодно шаг проверяет, что окна открываются без клиента. Новое окно PilotLookUp делайте на `Ascon.Pilot.Theme.Controls.DialogWindow` со словарём `Resources\StyleDictionary.xaml`, как основное, и добавляйте его в `Scenarios.cs`.

### Тесты внутри клиента

Проект `tests/PilotLookUp.Tests` использует `[PilotFact]` и `ITestContext` из `PilotTestHost.Sdk`: тесты выполняются внутри живого клиента Pilot и обращаются к реальному `IObjectsRepository`. Поэтому:

- в `PilotLookUp.sln` этот проект тестов не входит, а `dotnet build` для него требует внешнего репозитория `PilotTestHost`: `ProjectReference` указывает на `..\..\..\..\PilotTestHost\src\PilotTestHost.Sdk\PilotTestHost.Sdk.csproj`, путь считается от папки проекта тестов (четыре уровня вверх, затем `PilotTestHost\src\...`), то есть `PilotTestHost` должен лежать вне этого репозитория;
- сборка Debug тестов копирует `PilotLookUp.Tests.dll` и `PilotLookUp.ext2.dll` в `%USERPROFILE%\AppData\Local\ASCON\Pilot-BIM\Development\PilotTestHost\Tests` и в такую же папку Pilot-ICE Enterprise;
- запуск тестов выполняется средствами PilotTestHost в клиенте, в CI они не гоняются.

Работа обновления в самом клиенте (запись в объект модуля на сервере, замена файлов в `Development`) этими тестами не покрыта: что проверено руками и что ещё нет, написано в разделе «Проверка на живом клиенте» в [updating.md](updating.md).
