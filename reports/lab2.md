# Лабораторная работа 2

## Проектирование системы

Проект «Учёт и анализ рисков контрагентов».

Я выделила Domain, Application, Infrastructure и Web. Зависимости направлены к предметной модели и контрактам.

# ЛР2. Проектирование
Документ и диаграммы подготовлены до кода.
Domain содержит неизменяемые записи и MonthCalculator, валидацию. Application содержит PlanService, цикл Forecast и интерфейс IPlanRepository. Infrastructure реализует SQLite. Web и Console вызывают Application. Веб-проект ссылается на Infrastructure только для регистрации реализации при запуске.

## Контракты
| Операция | Ввод | Вывод | Ошибки |
|---|---|---|---|
| Forecast | FinancialPlan | ForecastReport | Ошибка поля, переполнение |
| Compare | Два независимых плана | ComparisonReport | Ошибка любого плана |
| Save | Допустимый план | Нет | Валидация; ошибка БД, транзакция откатывается |
| List | Нет | ID,название | Ошибка БД |
| Open | UUID | План | KeyNotFoundException, ошибка БД |
MonthCalculator.Calculate принимает месяц, начальные деньги (включая отрицательные), неотрицательный начальный долг. Прогноз валидирует весь план ДО расчёта, сортирует копию месяцев по номеру, начинает с C0 и D0=0, переносит C и D, не изменяет вход и не прекращается при отрицательном C. Каждый новый вызов стартует заново.

## Ручной расчёт A=50%
| Месяц | Деньги в начале | Долг в начале | Оплата текущая | Поступления | Расходы | Конечные деньги | Конечный долг |
|---|---|---|---|---|---|---|---|
| 1 | 50000 | 0 | 75000 | 75000 | 120000 | 5000 | 75000 |
| 2 | 5000 | 75000 | 75000 | 150000 | 120000 | 35000 | 75000 |
| 3 | 35000 | 75000 | 75000 | 150000 | 120000 | 65000 | 75000 |
Прибыль 90000, дополнительное финансирование 0.

## SRP и DIP
SRP: изменение интерфейса не должно менять финансовые формулы; MonthCalculator отвечает только за финансовый результат месяца, Razor только за взаимодействие и отображение.
DIP: Application зависит от IPlanRepository, а не SQLite. Можно заменить хранение без изменения прогнозирования и бизнес-правил.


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

Я выделила Domain, Application, Infrastructure и Web. Зависимости направлены к предметной модели и контрактам.
