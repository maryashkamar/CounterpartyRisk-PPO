using Findirector.Application;
var service=new PlanService();
foreach(var a in new[]{0,50,100})
{
    var plan=Samples.Control(a); var report=service.Forecast(plan);
    Console.WriteLine(plan.Name);
    foreach(var r in report.Months)
        Console.WriteLine($"Месяц {r.Number}: выручка {r.Revenue:N2}; маржинальный доход {r.ContributionMargin:N2}; расходы {r.Expenses:N2}; прибыль {r.Profit:N2}; поступления {r.Receipts:N2}; деньги {r.EndingCash:N2}; долг {r.Receivables:N2} {(r.EndingCash<0 ? "Не хватает денег" : "")}");
    Console.WriteLine($"Прибыль: {report.TotalProfit:N2}; конечные деньги: {report.EndingCash:N2}; долг: {report.Receivables:N2}; финансирование: {report.RequiredFunding:N2}");
}
