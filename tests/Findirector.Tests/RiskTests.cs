using Xunit;
using Findirector.Domain;
using Findirector.Application;
using Findirector.Infrastructure;
using Microsoft.Data.Sqlite;
namespace Findirector.Tests;
public class RiskFormulaTests
{
 [Theory][InlineData(0,"В срок","Без просрочки")][InlineData(1,"Просрочен","1–30")][InlineData(30,"Просрочен","1–30")][InlineData(31,"Просрочен","31–60")][InlineData(60,"Просрочен","31–60")][InlineData(61,"Просрочен","61–90")][InlineData(90,"Просрочен","61–90")][InlineData(91,"Просрочен","91+")]
 public void Boundaries(int days,string status,string bucket){var date=new DateOnly(2026,11,17);var r=DebtCalculator.Analyze(new(1,"A","",500,date.AddDays(-days)),date);Assert.Equal(days,r.Days);Assert.Equal(status,r.Status);Assert.Equal(bucket,r.Bucket);}
 [Fact] public void PaidDebtNotOverdue(){var d=new DateOnly(2026,11,17);var r=DebtCalculator.Analyze(new(1,"A","",0,d.AddDays(-40)),d);Assert.Equal("Погашен",r.Status);Assert.Equal(0,r.Days);}
 [Fact] public void FutureDebtNotOverdue(){var d=new DateOnly(2026,11,17);Assert.Equal(0,DebtCalculator.Analyze(new(1,"A","",10,d.AddDays(1)),d).Days);}
 [Fact] public void PortfolioTotals(){var d=new DateOnly(2026,11,17);var r=DebtCalculator.Summarize(new[]{new Debtor(1,"A","",1000,d),new Debtor(2,"B","",500,d.AddDays(-31)),new Debtor(3,"C","",0,d.AddDays(-90))},d);Assert.Equal(1500m,r.Total);Assert.Equal(500m,r.Overdue);Assert.Equal(33.33m,r.OverduePercent);}
 [Fact] public void EmptyPortfolio(){var r=DebtCalculator.Summarize(Array.Empty<Debtor>(),new(2026,11,17));Assert.Equal(0m,r.Total);Assert.Equal(0m,r.OverduePercent);}
 [Fact] public void ExactPayment(){Assert.Equal(749.85m,DebtCalculator.Pay(1000,250.15m));Assert.Equal(0m,DebtCalculator.Pay(1000,1000));}
 [Theory][InlineData("0")][InlineData("-1")][InlineData("1000.01")][InlineData("1.001")]
 public void InvalidPayment(string input)=>Assert.Throws<ArgumentException>(()=>DebtCalculator.Pay(1000,decimal.Parse(input,System.Globalization.CultureInfo.InvariantCulture)));
}
public class RiskStorageTests : IDisposable
{
 readonly string folder=Path.Combine(Path.GetTempPath(),"risk-tests-"+Guid.NewGuid());
 string PathDb=>Path.Combine(folder,"risk.db");
 readonly DateOnly date=new(2026,11,17);
 DebtRepository Repository(){var r=new DebtRepository(PathDb);r.Bootstrap("test-only-password");return r;}
 [Fact] public void PaymentPersistsExactly(){var r=Repository();var a=r.FindAccount("admin")!;var id=r.Add(a.Id,"Иван","",1000,date,date);r.Pay(a.Id,id,250.15m,date);var reopened=new DebtRepository(PathDb);Assert.Equal(749.85m,reopened.List().Single().Balance);Assert.Equal(250.15m,reopened.Payments(id).Single().Amount);Assert.Equal(2,reopened.Audit().Count);}
 [Fact] public void OverpaymentRollsBack(){var r=Repository();var a=r.FindAccount("admin")!;var id=r.Add(a.Id,"A","",1000,date,date);Assert.Throws<ArgumentException>(()=>r.Pay(a.Id,id,1000.01m,date));Assert.Equal(1000m,r.List().Single().Balance);Assert.Empty(r.Payments(id));Assert.Single(r.Audit());}
 [Fact] public void AuditFailureRollsBackPayment(){var r=Repository();var a=r.FindAccount("admin")!;var id=r.Add(a.Id,"A","",1000,date,date);using(var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=PathDb}.ToString())){c.Open();using var q=c.CreateCommand();q.CommandText="CREATE TRIGGER stop_audit BEFORE INSERT ON Audit BEGIN SELECT RAISE(ABORT,'test'); END;";q.ExecuteNonQuery();}Assert.Throws<SqliteException>(()=>r.Pay(a.Id,id,250,date));Assert.Equal(1000m,r.List().Single().Balance);Assert.Empty(r.Payments(id));}
 [Fact] public async Task ConcurrentPaymentsCannotOverdraw(){var r=Repository();var a=r.FindAccount("admin")!;var id=r.Add(a.Id,"A","",1000,date,date);var outcomes=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>Task.Run(()=>{try{new DebtRepository(PathDb).Pay(a.Id,id,700,date);return true;}catch(ArgumentException){return false;}})));Assert.Single(outcomes,x=>x);Assert.Equal(300m,r.List().Single().Balance);Assert.Single(r.Payments(id));}
 [Fact] public void ManagerCannotAdminister(){var r=Repository();var a=r.FindAccount("admin")!;r.AddAccount(a.Id,"manager",Passwords.Hash("another-test-password"),"manager");var m=r.FindAccount("manager")!;var s=new DebtService(r);Assert.Throws<UnauthorizedAccessException>(()=>s.Accounts(m.Id));Assert.Throws<UnauthorizedAccessException>(()=>r.AddAccount(m.Id,"x","x","admin"));Assert.Throws<ArgumentException>(()=>r.DisableAccount(a.Id,a.Id));}
 [Fact] public void DisabledAccountCannotWrite(){var r=Repository();var a=r.FindAccount("admin")!;r.AddAccount(a.Id,"manager",Passwords.Hash("another-test-password"),"manager");var m=r.FindAccount("manager")!;r.DisableAccount(a.Id,m.Id);Assert.Throws<UnauthorizedAccessException>(()=>r.Add(m.Id,"x","",10,date,date));}
 [Fact] public void BackupReopens(){var r=Repository();var a=r.FindAccount("admin")!;r.Add(a.Id,"A","",12.34m,date,date);var backup=Path.Combine(folder,"backup.db");File.WriteAllBytes(backup,r.Backup(a.Id));var opened=new DebtRepository(backup);Assert.Equal(12.34m,opened.List().Single().Balance);Assert.NotNull(opened.FindAccount("admin"));}
 [Fact] public void CsvEscapesFormula(){var r=Repository();var a=r.FindAccount("admin")!;r.Add(a.Id,"=1+1","+7999",10,date,date);var csv=new DebtService(r).Csv(a.Id);Assert.Contains("'=1+1",csv);Assert.Contains("'+7999",csv);}
 [Fact] public void ArchivePreservesHistory(){var r=Repository();var a=r.FindAccount("admin")!;var id=r.Add(a.Id,"A","",10,date,date);Assert.Throws<ArgumentException>(()=>r.Archive(a.Id,id));r.Pay(a.Id,id,10,date);r.Archive(a.Id,id);Assert.Empty(r.List());Assert.Single(r.Payments(id));}
 [Fact] public void PasswordHashIsSalted(){var a=Passwords.Hash("example-password");var b=Passwords.Hash("example-password");Assert.NotEqual(a,b);Assert.True(Passwords.Verify("example-password",a));Assert.False(Passwords.Verify("wrong",a));}
 public void Dispose(){SqliteConnection.ClearAllPools();if(Directory.Exists(folder))Directory.Delete(folder,true);}
}
