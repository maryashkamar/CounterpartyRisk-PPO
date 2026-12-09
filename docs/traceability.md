# Матрица требований и состояния

| Требование | Реализация | Проверка | Состояние |
|---|---|---|---|
| ЛР0-Ф1,А1 | MonthReport.ContributionMargin, MonthCalculator, Console | MarginPositive, MarginNegative | Реализовано и проверено |
| ЛР0-Т1,Т2 | Исходные тесты преподавателя | MonthCalculatorTests.cs + original-baseline.trx | 10/10, файл неизменён |
| ЛР0-Д1,Д2 | docs/lab0.md, diagrams/domain.* | Формула и примеры | Подготовлено |
| ЛР1-Д1…Д5,Т1 | requirements.md, use-cases.* | Восемь примеров E1…E8 | Подготовлено |
| ЛР2-А1,А2 | Domain, Application, Infrastructure, Web | ProjectReference | Сборка успешна |
| ЛР2-Д1…Д5,Т1 | design.md, data.md, components/domain/er | Ручной расчёт A=50% | Подготовлено |
| ЛР3-Ф1…Ф3,А1 | PlanService.Forecast/Compare | FinanceTests | Тесты пройдены |
| ЛР3-Т1…Т3 | PaymentScenarios, DifferentMonthsAndCarry, InvalidPlans, ComparisonAndRepeat | dotnet test | Пройдено, см. verification.md |
| ЛР4-Д1,Ф1,Ф2,А1 | SqlitePlanRepository, data.md, er | PersistenceAndUpdate, TransactionRollsBackOnFailure | Тесты пройдены |
| ЛР4-Т1,Т2 | StorageTests | dotnet test | Пройдено, см. verification.md |
| ЛР5-Д1,Ф1…Ф3,А1 | ui.md, Home.razor, PlanService | Сквозной сценарий | Реализовано и проверено |
| ЛР5-Т1,Д2 | verification.md, README, scripts/verify.ps1 | Браузер, рестарт, публикация | Пройдено, см. verification.md |
| П-О1 | net10.0, Blazor, SQLite, xUnit | XML проектов | Стек указан |
| П-О2 | История Git и метки lab0…lab5 | Git | Включено .git, метки lab0…lab5 |
| Предметная область РПЗ | DebtService, DebtRepository, DebtCalculator, Debtors/Admin.razor | RiskTests | Тесты пройдены |

Фактические результаты новой версии и границы ручной проверки приведены в verification.md.
