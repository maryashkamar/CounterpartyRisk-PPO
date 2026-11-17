# Лабораторная работа 4

## Хранение данных

Проект «Учёт и анализ рисков контрагентов».

Реализация: SqlitePlanRepository создаёт схему, сохраняет родительский план и три месяца транзакционно, выполняет UPSERT по ID. Деньги сохраняются целыми копейками. Тесты PersistenceAndUpdate, InvalidSaveDoesNotChangeData, TransactionRollsBackOnFailure. DebtRepository дополняет приложение реальными долгами, платежами, пользователями и аудитом. Выполнение интеграционных тестов не подтверждено.

# ЛР2/ЛР4. Данные
Исходные параметры сохраняются, отчёты пересчитываются. Уточнение типов записано до SQLite-кода.
| Таблица | Поле | SQL-тип и ограничение |
|---|---|---|
| Plans | Id | TEXT PRIMARY KEY NOT NULL, UUID |
| Plans | Name | TEXT NOT NULL CHECK(length(trim(Name))>0) |
| Plans | InitialCents | INTEGER NOT NULL CHECK(InitialCents>=0) |
| MonthPlans | PlanId | TEXT NOT NULL REFERENCES Plans(Id) ON DELETE CASCADE |
| MonthPlans | Number | INTEGER NOT NULL CHECK(Number BETWEEN 1 AND 3) |
| MonthPlans | Quantity | INTEGER NOT NULL CHECK(Quantity>=0) |
| MonthPlans | PriceCents, VariableCents, FixedCents | INTEGER NOT NULL CHECK(поле>=0) |
| MonthPlans | PaymentPercent | INTEGER NOT NULL CHECK(PaymentPercent BETWEEN 0 AND 100) |
Составной PRIMARY KEY(PlanId,Number) исключает повтор месяца. Ровно три месяца обеспечивает валидация Application и единая транзакция; один CHECK не обеспечивает количество строк в дочерней таблице. Foreign Keys=True включается для каждого соединения.
Save использует UPSERT родителя, замену трёх дочерних строк в одной транзакции; при исключении откат. Никаких string-конкатенаций пользовательских значений в SQL. Деньги переводятся в long копеек точно, A хранится INTEGER. План с ошибкой не записывается.
