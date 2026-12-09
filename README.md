# Учёт и анализ рисков контрагентов

Новая версия проекта по РПЗ М. В. Денисовой для ППО. C#/.NET 10, Blazor Web App, SQLite, xUnit. Комплект ЛР0–ЛР5 реализован и проверен 17.11.2026. Итог: 67 тестов пройдены, включая 10 неизменённых тестов преподавателя. Отдельно проверены этапы Git: lab0 (12 тестов), lab3 (38), lab4 (42). Release-публикация запущена и проверена в браузере. Протокол: docs/verification.md.

## Что внутри
- Реестр контрагентов, редактирование имени/телефона/срока, платежи и архив погашенных долгов.
- Анализ остатка, дней просрочки, интервалов 1–30 / 31–60 / 61–90 / 91+, доли просрочки.
- Вход, роли manager/admin, управление пользователями, аудит, CSV и резервная копия SQLite.
- Обязательный модуль ППО: три месяца финансового плана, сравнение, сохранение и повторное открытие.
- Спецификации, диаграммы, тесты и шесть отдельных отчётов в reports/. Общий удобный для печати отчёт: reports/Labs_0-5.html.

## Запуск на Windows
Установить .NET 10 SDK с https://dotnet.microsoft.com/download/dotnet/10.0 . Нужен именно SDK. Распаковать архив, открыть PowerShell в папке CounterpartyRisk.PPO.

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
dotnet restore CounterpartyRisk.slnx
dotnet build CounterpartyRisk.slnx --no-restore
dotnet test CounterpartyRisk.slnx --no-build
$env:RISK_ADMIN_PASSWORD = Read-Host 'Задайте первый пароль admin от 10 символов' -MaskInput
dotnet run --project src/Findirector.Web --urls http://localhost:5080
```
Read-Host -MaskInput требует PowerShell 7. Альтернатива для Windows PowerShell 5.1: использовать scripts/start.ps1, где пароль вводится через SecureString. Открыть http://localhost:5080/login. Логин admin, пароль введён при первом запуске. Уже существующий пароль переменная среды не изменяет. Нет универсального пароля в исходниках.

## macOS или Linux
```sh
dotnet restore CounterpartyRisk.slnx
dotnet build CounterpartyRisk.slnx --no-restore
dotnet test CounterpartyRisk.slnx --no-build
# Задайте RISK_ADMIN_PASSWORD через переменную среды перед первым запуском.
dotnet run --project src/Findirector.Web --urls http://localhost:5080
```
При запуске через zsh пароль можно ввести без отображения:
```sh
read -s 'RISK_ADMIN_PASSWORD?Пароль admin: '
export RISK_ADMIN_PASSWORD
```

## Консоль и публикация
```sh
dotnet run --project src/Findirector.Console
dotnet publish src/Findirector.Web -c Release -o publish
cd publish
dotnet Findirector.Web.dll --urls http://localhost:5080
```
Для опубликованной версии нужен .NET 10 ASP.NET Core Runtime. База data/risk.db находится в content root приложения. При переходе к запуску из publish перенесите базу в publish/data при остановленном приложении, иначе создастся новая пустая база.

## Маршруты
/login — вход; / — контрагенты; /plans — финансовые планы; /admin — пользователи, аудит и бэкап; /export.csv — CSV.
Система предназначена для локальной учебной демонстрации. Перед публичным развёртыванием нужны HTTPS, лимиты входа, управление ключами Data Protection и эксплуатационное тестирование; здесь публичное развёртывание не выполняется.

## Разделение фактических данных и прогноза
Реестр долгов и финансовый план не смешиваются автоматически. Для контрольного прогноза D0=0, неоплаченные продажи третьего месяца остаются дебиторской задолженностью. Анализ риска показывает просрочку, а не рассчитанную вероятность дефолта.

## Сдача лабораторных
Открыть reports/Labs_0-5.html: общий отчёт с диаграммами и настоящими скриншотами. Также есть lab0.md … lab5.md и отдельные HTML-отчёты. Для защиты: DEFENSE.md. Матрица требований: docs/traceability.md.

В архив включён настоящий репозиторий .git с этапами baseline и lab0…lab5. Команды: `git log --oneline --decorate --all`, `git tag`. Для отдельного этапа используйте `git worktree add ../check-lab0 lab0`, затем запустите тесты в этой папке. В этапах lab0…lab4 решение называется Findirector.slnx, в lab5 — CounterpartyRisk.slnx. История создана при восстановлении проекта, без подмены дат разработки.

Папка ready содержит опубликованную версию для локального запуска через .NET 10 ASP.NET Core Runtime: перейти в ready и выполнить `dotnet Findirector.Web.dll --urls http://localhost:5080`. Первый пароль задаётся переменной RISK_ADMIN_PASSWORD. Для Windows проще запустить scripts/start.ps1 (требуется SDK, выполняет сборку и тесты).

## Резервное копирование
Кнопка администратора создаёт согласованную копию всей SQLite БД. Для восстановления остановить приложение, сохранить текущую БД отдельно и заменить data/risk.db проверенной копией; не заменять БД на работающем сервере. История не удаляется с пользователями: они отключаются. Погашенные контрагенты архивируются.
