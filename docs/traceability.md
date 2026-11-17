# Матрица требований и состояния

| Требование | Реализация | Проверка | Состояние |
|---|---|---|---|
| ЛР0-Ф1,А1 | MonthReport.ContributionMargin, MonthCalculator, Console | MarginPositive, MarginNegative | Код подготовлен |
| ЛР0-Т1,Т2 | Исходные тесты преподавателя | Требуется исходный архив | Не подтверждено |
| ЛР0-Д1,Д2 | docs/lab0.md, diagrams/domain.* | Формула и примеры | Подготовлено |
| ЛР1-Д1…Д5,Т1 | requirements.md, use-cases.* | Восемь примеров E1…E8 | Подготовлено |
| ЛР2-А1,А2 | Domain, Application, Infrastructure, Web | ProjectReference | Структура проверена, сборка не запускалась |
| ЛР2-Д1…Д5,Т1 | design.md, data.md, components/domain/er | Ручной расчёт A=50% | Подготовлено |
| ЛР3-Ф1…Ф3,А1 | PlanService.Forecast/Compare | FinanceTests | Код и тесты подготовлены |
| ЛР3-Т1…Т3 | PaymentScenarios, DifferentMonthsAndCarry, InvalidPlans, ComparisonAndRepeat | dotnet test | Не запускалось |
| ЛР4-Д1,Ф1,Ф2,А1 | SqlitePlanRepository, data.md, er | PersistenceAndUpdate, TransactionRollsBackOnFailure | Код и тесты подготовлены |
| ЛР4-Т1,Т2 | StorageTests | dotnet test | Не запускалось |
| ЛР5-Д1,Ф1…Ф3,А1 | ui.md, Home.razor, PlanService | Сквозной сценарий | Код подготовлен |
| ЛР5-Т1,Д2 | verification.md, README, scripts/verify.ps1 | Браузер, рестарт, публикация | Не запускалось |
| П-О1 | net10.0, Blazor, SQLite, xUnit | XML проектов | Стек указан |
| П-О2 | История Git и метки lab0…lab5 | Git | Не создано |
| Предметная область РПЗ | DebtService, DebtRepository, DebtCalculator, Debtors/Admin.razor | RiskTests | Код и тесты подготовлены |

Подготовленные тесты не объявляются пройденными. Факт успешного ручного тестирования прежней версии в РПЗ не распространяется на новый C#-проект.
