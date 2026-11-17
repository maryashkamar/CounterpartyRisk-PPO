namespace Findirector.Domain;
public sealed record MonthPlan(int Number, int Quantity, decimal Price, decimal VariableCost, decimal FixedCost, int PaymentPercent)
{
    public MonthPlan(int quantity, decimal price, decimal unitCost, decimal fixedCosts, int paidNowPercent)
        : this(1, quantity, price, unitCost, fixedCosts, paidNowPercent)
    {
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (paidNowPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(paidNowPercent));
        Money.Check(price, nameof(price)); Money.Check(unitCost, nameof(unitCost)); Money.Check(fixedCosts, nameof(fixedCosts));
    }
    public decimal UnitCost => VariableCost;
    public decimal FixedCosts => FixedCost;
    public int PaidNowPercent => PaymentPercent;
}
public sealed record FinancialPlan(Guid Id, string Name, decimal InitialCash, IReadOnlyList<MonthPlan> Months);
public sealed record MonthReport(int Number, decimal Revenue, decimal ContributionMargin, decimal VariableExpenses, decimal FixedExpenses, decimal Expenses, decimal Profit, decimal Receipts, decimal EndingCash, decimal Receivables, decimal FundingGap)
{
    public decimal VariableCosts => VariableExpenses;
    public decimal FixedCosts => FixedExpenses;
    public decimal CashReceipts => Receipts;
    public decimal ClosingCash => EndingCash;
    public decimal ClosingReceivables => Receivables;
}
public sealed record ForecastReport(IReadOnlyList<MonthReport> Months, decimal TotalProfit, decimal EndingCash, decimal Receivables, decimal RequiredFunding);
public sealed record ComparisonReport(ForecastReport Left, ForecastReport Right);
public sealed record PlanSummary(Guid Id, string Name);
public sealed class PlanValidationException(string field, string reason) : ArgumentException($"{field}: {reason}") { }
public static class PlanValidator
{
    public const decimal MaxMoney = 92233720368547758.07m;
    public static void Money(decimal value, string field, bool negativeAllowed = false)
    {
        if ((!negativeAllowed && value < 0) || value > MaxMoney || value < -MaxMoney)
            throw new PlanValidationException(field, negativeAllowed ? "значение вне диапазона хранения" : "нужно неотрицательное число в диапазоне хранения");
        if (decimal.Round(value, 2) != value) throw new PlanValidationException(field, "не более двух знаков после запятой");
    }
    public static void Month(MonthPlan m)
    {
        if (m.Number < 1 || m.Number > 3) throw new PlanValidationException("Номер месяца", "от 1 до 3");
        if (m.Quantity < 0) throw new PlanValidationException($"Месяц {m.Number}. Количество", "целое число не меньше нуля");
        if (m.PaymentPercent < 0 || m.PaymentPercent > 100) throw new PlanValidationException($"Месяц {m.Number}. Оплата", "от 0 до 100");
        Money(m.Price, $"Месяц {m.Number}. Цена");
        Money(m.VariableCost, $"Месяц {m.Number}. Переменные затраты");
        Money(m.FixedCost, $"Месяц {m.Number}. Постоянные расходы");
    }
    public static void Validate(FinancialPlan p)
    {
        if (p.Id == Guid.Empty) throw new PlanValidationException("Идентификатор", "не должен быть пустым");
        if (string.IsNullOrWhiteSpace(p.Name)) throw new PlanValidationException("Название", "обязательно");
        Money(p.InitialCash, "Начальные деньги");
        if (p.Months is null || p.Months.Count != 3 || p.Months.Any(m => m is null) || !p.Months.Select(m => m.Number).Order().SequenceEqual(new[] {1,2,3}))
            throw new PlanValidationException("Месяцы", "нужны ровно месяцы 1, 2 и 3 без повторов");
        foreach (var m in p.Months) Month(m);
    }
}
