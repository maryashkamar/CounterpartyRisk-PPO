using Findirector.Application;
using Findirector.Domain;
using Findirector.Infrastructure;
using Microsoft.Data.Sqlite;
using System.Text.Json;
using Xunit;
namespace Findirector.Tests;
public class FinanceTests
{
    private readonly PlanService service=new();
    [Fact] public void MarginPositive()=>Assert.Equal(100000m,new MonthCalculator().Calculate(new(1,5,30000,10000,70000,50),50000,0).ContributionMargin);
    [Fact] public void MarginNegative()=>Assert.Equal(-25000m,new MonthCalculator().Calculate(new(1,5,10000,15000,0,50),50000,0).ContributionMargin);
    [Theory]
    [InlineData(0,-70000,-40000,-10000,150000,70000,0)]
    [InlineData(50,5000,35000,65000,75000,0,75000)]
    [InlineData(100,80000,110000,140000,0,0,150000)]
    public void PaymentScenarios(int percent,int c1,int c2,int c3,int debt,int funding,int firstReceipts)
    {
        var f=service.Forecast(Samples.Control(percent));
        Assert.Equal(new decimal[]{c1,c2,c3},f.Months.Select(r=>r.EndingCash));
        Assert.Equal(new decimal[]{firstReceipts,150000,150000},f.Months.Select(r=>r.Receipts));
        Assert.All(f.Months,r=>{Assert.Equal(150000m,r.Revenue);Assert.Equal(100000m,r.ContributionMargin);Assert.Equal(50000m,r.VariableExpenses);Assert.Equal(70000m,r.FixedExpenses);Assert.Equal(120000m,r.Expenses);Assert.Equal(30000m,r.Profit);Assert.Equal((decimal)debt,r.Receivables);});
        Assert.Equal(90000m,f.TotalProfit);Assert.Equal((decimal)c3,f.EndingCash);Assert.Equal((decimal)debt,f.Receivables);Assert.Equal((decimal)funding,f.RequiredFunding);
    }
    [Fact] public void NoSales()
    {
        var p=Samples.Control();p=p with{Months=p.Months.Select(m=>m with{Quantity=0}).ToArray()};var f=service.Forecast(p);
        Assert.Equal(new decimal[]{-20000,-90000,-160000},f.Months.Select(r=>r.EndingCash));Assert.Equal(-210000m,f.TotalProfit);Assert.Equal(160000m,f.RequiredFunding);
        Assert.All(f.Months,r=>{Assert.Equal(0m,r.Revenue);Assert.Equal(0m,r.ContributionMargin);Assert.Equal(0m,r.Receipts);Assert.Equal(0m,r.Receivables);Assert.Equal(70000m,r.Expenses);});
    }
    [Fact] public void ZeroCash()
    {
        var p=new FinancialPlan(Guid.NewGuid(),"zero",0,Enumerable.Range(1,3).Select(n=>new MonthPlan(n,0,0,0,0,0)).ToArray());var f=service.Forecast(p);
        Assert.Equal(0m,f.RequiredFunding);Assert.Equal(0m,f.TotalProfit);Assert.All(f.Months,r=>Assert.Equal(0m,r.EndingCash));
    }
    [Fact] public void RoundingPreservesKopeck()
    {
        var r=new MonthCalculator().Calculate(new(1,1,0.01m,0,0,50),0,0);Assert.Equal(0.01m,r.Receipts);Assert.Equal(0m,r.Receivables);Assert.Equal(r.Revenue,r.Receipts+r.Receivables);
    }
    [Fact] public void DifferentMonthsAndCarry()
    {
        var p=new FinancialPlan(Guid.NewGuid(),"varied",100,new[]{new MonthPlan(1,2,100,30,50,50),new MonthPlan(2,1,200,50,60,0),new MonthPlan(3,0,1,1,20,100)});
        var f=service.Forecast(p);Assert.Equal(new decimal[]{90,80,260},f.Months.Select(r=>r.EndingCash));Assert.Equal(new decimal[]{100,100,200},f.Months.Select(r=>r.Receipts));Assert.Equal(new decimal[]{100,200,0},f.Months.Select(r=>r.Receivables));Assert.Equal(160m,f.TotalProfit);
    }
    [Fact] public void ComparisonAndRepeat()
    {
        var l=Samples.Control(0);var r=Samples.Control(50);var before=JsonSerializer.Serialize(new[]{l,r});var a=service.Compare(l,r);
        Assert.Equal(70000m,a.Left.RequiredFunding);Assert.Equal(0m,a.Right.RequiredFunding);
        Assert.Equal(JsonSerializer.Serialize(a),JsonSerializer.Serialize(service.Compare(l,r)));
        Assert.Equal(before,JsonSerializer.Serialize(new[]{l,r}));
    }
    [Theory][InlineData("cash")][InlineData("name")][InlineData("id")][InlineData("missing")][InlineData("duplicate")][InlineData("number")][InlineData("percent")][InlineData("negativePercent")][InlineData("quantity")][InlineData("price")][InlineData("variable")][InlineData("fixed")][InlineData("precision")]
    public void InvalidPlans(string field)
    {
        var p=Samples.Control();var m=p.Months.ToArray();
        p=field switch{"cash"=>p with{InitialCash=-1},"name"=>p with{Name=" "},"id"=>p with{Id=Guid.Empty},"missing"=>p with{Months=m.Take(2).ToArray()},"duplicate"=>p with{Months=new[]{m[0],m[0],m[2]}},_=>p};
        if(new[]{"number","percent","negativePercent","quantity","price","variable","fixed","precision"}.Contains(field))
        {
            m[1]=field switch{"number"=>m[1] with{Number=4},"percent"=>m[1] with{PaymentPercent=101},"negativePercent"=>m[1] with{PaymentPercent=-1},"quantity"=>m[1] with{Quantity=-1},"price"=>m[1] with{Price=-1},"variable"=>m[1] with{VariableCost=-1},"fixed"=>m[1] with{FixedCost=-1},_=>m[1] with{Price=1.001m}};p=p with{Months=m};
        }
        Assert.Throws<PlanValidationException>(()=>service.Forecast(p));
    }
    [Fact] public void NegativeOpeningCashAllowedInMonth()
    {var r=new MonthCalculator().Calculate(new(2,5,30000,10000,70000,0),-70000,150000);Assert.Equal(-40000m,r.EndingCash);}
    [Fact] public void NegativeOpeningDebtRejected()=>Assert.Throws<ArgumentOutOfRangeException>(()=>new MonthCalculator().Calculate(new(1,0,0,0,0,0),0,-1));
    [Fact] public void ReorderedMonthsCalculatedChronologically()
    {var p=Samples.Control();var a=service.Forecast(p);var b=service.Forecast(p with{Months=p.Months.Reverse().ToArray()});Assert.Equal(JsonSerializer.Serialize(a),JsonSerializer.Serialize(b));}
}
public class StorageTests : IDisposable
{
    private readonly string directory=Path.Combine(Path.GetTempPath(),"counterparty-risk-tests-"+Guid.NewGuid());
    private string Db=>Path.Combine(directory,"plans.db");
    private static void EqualPlan(FinancialPlan a,FinancialPlan b)=>Assert.Equal(JsonSerializer.Serialize(a),JsonSerializer.Serialize(b));
    [Fact] public void PersistenceAndUpdate()
    {
        var p=Samples.Control();p=p with{InitialCash=50000.01m,Months=p.Months.Select(m=>m with{Price=30000.01m,VariableCost=10000.01m,FixedCost=70000.01m}).ToArray()};
        var other=Samples.Control(0);var first=new PlanService(new SqlitePlanRepository(Db));first.Save(p);first.Save(other);
        var second=new PlanService(new SqlitePlanRepository(Db));var opened=second.Open(p.Id);EqualPlan(p,opened);
        var f=second.Forecast(opened);Assert.Equal(new decimal[]{4999.98m,34999.97m,64999.96m},f.Months.Select(r=>r.EndingCash));Assert.Equal(89999.97m,f.TotalProfit);
        Assert.Equal(JsonSerializer.Serialize(first.Forecast(p)),JsonSerializer.Serialize(f));
        var updated=p with{Name="Обновлено",InitialCash=12.34m,Months=p.Months.Select(m=>m with{Quantity=7,Price=3.45m,VariableCost=1.23m,FixedCost=4.56m,PaymentPercent=100}).ToArray()};second.Save(updated);
        Assert.Equal(2,second.List().Count);EqualPlan(updated,second.Open(p.Id));EqualPlan(other,second.Open(other.Id));
    }
    [Fact] public void InvalidSaveDoesNotChangeData()
    {
        var repository=new SqlitePlanRepository(Db);var p=Samples.Control();repository.Save(p);
        Assert.Throws<PlanValidationException>(()=>repository.Save(p with{Name=""}));EqualPlan(p,repository.Open(p.Id)!);Assert.Single(repository.List());
    }
    [Fact] public void TransactionRollsBackOnFailure()
    {
        var repo=new SqlitePlanRepository(Db);var p=Samples.Control();repo.Save(p);
        using(var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Db}.ToString()))
        {c.Open();using var cmd=c.CreateCommand();cmd.CommandText="CREATE TRIGGER fail_month BEFORE INSERT ON MonthPlans WHEN NEW.Number=2 BEGIN SELECT RAISE(ABORT,'test rollback'); END;";cmd.ExecuteNonQuery();}
        Assert.Throws<SqliteException>(()=>repo.Save(p with{Name="Must roll back"}));EqualPlan(p,repo.Open(p.Id)!);
    }
    [Fact] public void MissingPlanGivesClearError()
    {var service=new PlanService(new SqlitePlanRepository(Db));Assert.Throws<KeyNotFoundException>(()=>service.Open(Guid.NewGuid()));}
    public void Dispose(){SqliteConnection.ClearAllPools();if(Directory.Exists(directory))Directory.Delete(directory,true);}
}
