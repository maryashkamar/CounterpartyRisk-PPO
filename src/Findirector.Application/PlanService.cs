using Findirector.Domain;
namespace Findirector.Application;
public interface IPlanRepository
{
    void Save(FinancialPlan plan);
    IReadOnlyList<PlanSummary> List();
    FinancialPlan? Open(Guid id);
}
public sealed class PlanService(IPlanRepository? repository = null)
{
    public ForecastReport Forecast(FinancialPlan plan)
    {
        PlanValidator.Validate(plan);
        try
        {
            var cash = plan.InitialCash; var debt = 0m;
            var reports = new List<MonthReport>();
            foreach(var month in plan.Months.OrderBy(m => m.Number))
            {
                var report = new MonthCalculator().Calculate(month, cash, debt);
                reports.Add(report); cash = report.EndingCash; debt = report.Receivables;
            }
            return new(reports.AsReadOnly(), reports.Sum(r=>r.Profit), cash, debt, reports.Max(r=>r.FundingGap));
        }
        catch (OverflowException) { throw new PlanValidationException("План", "слишком большие значения для расчёта"); }
    }
    public ComparisonReport Compare(FinancialPlan left, FinancialPlan right) => new(Forecast(left), Forecast(right));
    private IPlanRepository Store => repository ?? throw new InvalidOperationException("Хранилище не настроено");
    public void Save(FinancialPlan plan) { PlanValidator.Validate(plan); Store.Save(plan); }
    public IReadOnlyList<PlanSummary> List() => Store.List();
    public FinancialPlan Open(Guid id) => Store.Open(id) ?? throw new KeyNotFoundException("План не найден");
}
public static class Samples
{
    public static FinancialPlan Control(int payment = 50) => new(Guid.NewGuid(), $"CounterpartyRisk: оплата {payment}%", 50000m,
        Enumerable.Range(1,3).Select(n=>new MonthPlan(n,5,30000m,10000m,70000m,payment)).ToArray());
}
