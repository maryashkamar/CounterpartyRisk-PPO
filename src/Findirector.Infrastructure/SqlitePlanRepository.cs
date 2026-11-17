using Findirector.Domain;
using Findirector.Application;
using Microsoft.Data.Sqlite;
namespace Findirector.Infrastructure;
public sealed class SqlitePlanRepository : IPlanRepository
{
    private readonly string connectionString;
    public SqlitePlanRepository(string path)
    {
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource=fullPath, ForeignKeys=true }.ToString();
        using var c = Connect(); using var cmd = c.CreateCommand();
        cmd.CommandText = """
        CREATE TABLE IF NOT EXISTS Plans (
          Id TEXT NOT NULL PRIMARY KEY, Name TEXT NOT NULL CHECK(length(trim(Name))>0),
          InitialCents INTEGER NOT NULL CHECK(InitialCents>=0));
        CREATE TABLE IF NOT EXISTS MonthPlans (
          PlanId TEXT NOT NULL REFERENCES Plans(Id) ON DELETE CASCADE,
          Number INTEGER NOT NULL CHECK(Number BETWEEN 1 AND 3),
          Quantity INTEGER NOT NULL CHECK(Quantity>=0),
          PriceCents INTEGER NOT NULL CHECK(PriceCents>=0),
          VariableCents INTEGER NOT NULL CHECK(VariableCents>=0),
          FixedCents INTEGER NOT NULL CHECK(FixedCents>=0),
          PaymentPercent INTEGER NOT NULL CHECK(PaymentPercent BETWEEN 0 AND 100),
          PRIMARY KEY(PlanId, Number));
        """;
        cmd.ExecuteNonQuery();
    }
    private SqliteConnection Connect() { var c = new SqliteConnection(connectionString); c.Open(); return c; }
    private static long Cents(decimal x) => checked((long)(x*100m));
    public void Save(FinancialPlan p)
    {
        PlanValidator.Validate(p);
        using var c = Connect(); using var transaction = c.BeginTransaction();
        using(var cmd = c.CreateCommand())
        {
            cmd.Transaction = transaction;
            cmd.CommandText = "INSERT INTO Plans VALUES($id,$name,$cash) ON CONFLICT(Id) DO UPDATE SET Name=excluded.Name,InitialCents=excluded.InitialCents;";
            cmd.Parameters.AddWithValue("$id",p.Id.ToString()); cmd.Parameters.AddWithValue("$name",p.Name); cmd.Parameters.AddWithValue("$cash",Cents(p.InitialCash)); cmd.ExecuteNonQuery();
        }
        using(var cmd = c.CreateCommand())
        { cmd.Transaction=transaction; cmd.CommandText="DELETE FROM MonthPlans WHERE PlanId=$id"; cmd.Parameters.AddWithValue("$id",p.Id.ToString()); cmd.ExecuteNonQuery(); }
        foreach(var m in p.Months)
        {
            using var cmd = c.CreateCommand(); cmd.Transaction=transaction;
            cmd.CommandText="INSERT INTO MonthPlans VALUES($id,$n,$q,$p,$v,$f,$a)";
            cmd.Parameters.AddWithValue("$id",p.Id.ToString()); cmd.Parameters.AddWithValue("$n",m.Number);
            cmd.Parameters.AddWithValue("$q",m.Quantity); cmd.Parameters.AddWithValue("$p",Cents(m.Price));
            cmd.Parameters.AddWithValue("$v",Cents(m.VariableCost)); cmd.Parameters.AddWithValue("$f",Cents(m.FixedCost));
            cmd.Parameters.AddWithValue("$a",m.PaymentPercent); cmd.ExecuteNonQuery();
        }
        transaction.Commit();
    }
    public IReadOnlyList<PlanSummary> List()
    {
        using var c=Connect(); using var cmd=c.CreateCommand(); cmd.CommandText="SELECT Id,Name FROM Plans ORDER BY Name,Id";
        using var reader=cmd.ExecuteReader(); var result=new List<PlanSummary>();
        while(reader.Read()) result.Add(new(Guid.Parse(reader.GetString(0)),reader.GetString(1)));
        return result;
    }
    public FinancialPlan? Open(Guid id)
    {
        using var c=Connect(); using var tx=c.BeginTransaction();
        string name; decimal cash;
        using(var cmd=c.CreateCommand())
        {
            cmd.Transaction=tx; cmd.CommandText="SELECT Name,InitialCents FROM Plans WHERE Id=$id"; cmd.Parameters.AddWithValue("$id",id.ToString());
            using var r=cmd.ExecuteReader(); if(!r.Read()) return null; name=r.GetString(0); cash=r.GetInt64(1)/100m;
        }
        var months=new List<MonthPlan>();
        using(var cmd=c.CreateCommand())
        {
            cmd.Transaction=tx; cmd.CommandText="SELECT Number,Quantity,PriceCents,VariableCents,FixedCents,PaymentPercent FROM MonthPlans WHERE PlanId=$id ORDER BY Number"; cmd.Parameters.AddWithValue("$id",id.ToString());
            using var r=cmd.ExecuteReader();
            while(r.Read()) months.Add(new(r.GetInt32(0),r.GetInt32(1),r.GetInt64(2)/100m,r.GetInt64(3)/100m,r.GetInt64(4)/100m,r.GetInt32(5)));
        }
        var plan=new FinancialPlan(id,name,cash,months.AsReadOnly()); PlanValidator.Validate(plan); tx.Commit(); return plan;
    }
}
