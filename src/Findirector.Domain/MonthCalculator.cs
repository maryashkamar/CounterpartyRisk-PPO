namespace Findirector.Domain;
public sealed class MonthCalculator
{
    public MonthReport Calculate(MonthPlan m, decimal openingCash, decimal openingDebt)
    {
        PlanValidator.Month(m);
        Money.Check(openingCash, nameof(openingCash), allowNegative: true);
        Money.Check(openingDebt, nameof(openingDebt));
        // Промежуточный отрицательный остаток разрешён. Ограничение long относится к сохраняемым входам.
        if (decimal.Round(openingCash, 2) != openingCash) throw new PlanValidationException("Деньги на начало", "точность до копейки");
        if (openingDebt < 0 || decimal.Round(openingDebt, 2) != openingDebt) throw new PlanValidationException("Долг на начало", "неотрицательный, до копейки");
        try
        {
            var revenue = m.Quantity * m.Price;
            var variable = m.Quantity * m.VariableCost;
            var expenses = variable + m.FixedCost;
            var paid = decimal.Round(revenue * m.PaymentPercent / 100m, 2, MidpointRounding.AwayFromZero);
            var debt = revenue - paid;
            var receipts = paid + openingDebt;
            var cash = openingCash + receipts - expenses;
            return new(m.Number, revenue, revenue-variable, variable, m.FixedCost, expenses, revenue-expenses, receipts, cash, debt, Math.Max(0m,-cash));
        }
        catch (OverflowException) { throw new PlanValidationException("План", "слишком большие значения для расчёта"); }
    }
}
