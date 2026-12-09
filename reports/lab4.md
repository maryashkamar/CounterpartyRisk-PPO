# Лабораторная работа 4

## Хранение данных

Проект «Учёт и анализ рисков контрагентов».

Я реализовала SQLite-хранилище с транзакциями и точными копейками. Проверка этапа lab4: 42/42.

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


# Архитектура модуля контрагентов
Domain: Debtor, DebtPayment, DebtAnalysis, Portfolio, DebtCalculator. Application: Account, AuditItem, IDebtRepository, DebtService. Infrastructure: DebtRepository, Passwords. UI: Debtors.razor, Admin.razor, серверные маршруты входа/выхода/CSV/бэкапа.
Пароли хешируются PBKDF2 SHA256, 210000 итераций, случайная соль 16 байт, результат 32 байта; сравнение constant-time. Нет паролей по умолчанию. Первое создание admin происходит в транзакции при пустой Accounts.
Права проверяются в Application и повторно внутри транзакций записи репозитория. Cookie проверяет активность пользователя при HTTP-запросах, интерактивные операции повторно вызывают Require. Все сотрудники работают с общим портфелем и общими финансовыми планами.
Схема предметных данных: Accounts(Id,Login UNIQUE,Hash,Role,Active), Debtors(Id,Name,Phone,OriginalCents,Cents,Created,Due,Archived), Payments(Id,DebtorId FK,Cents,Date,Actor FK), Audit(Id,Actor FK,Action,Time). Денежные столбцы INTEGER, даты TEXT ISO 8601. FK включены. Архивирование не удаляет строки и связи.
Платёж: BEGIN → проверка пользователя → условный UPDATE Cents=Cents−amount WHERE Cents>=amount → INSERT Payments → INSERT Audit → COMMIT. Любая ошибка откатывает все действия. Фактическая защита от одновременных платежей проверяется тестом ConcurrentPaymentsCannotOverdraw.
CSV доступен авторизованным пользователям; финансовые и долговые данные не публикуются анонимно. Резервная копия только admin, POST с защитой от CSRF. Восстановление из бэкапа вручную при остановленном сервере.


## Вывод

Я реализовала SQLite-хранилище с транзакциями и точными копейками. Проверка этапа lab4: 42/42.
