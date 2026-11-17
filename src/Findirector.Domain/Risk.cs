namespace Findirector.Domain;
public sealed record Debtor(long Id,string Name,string Phone,decimal Balance,DateOnly DueDate);
public sealed record DebtPayment(long Id,long DebtorId,decimal Amount,DateOnly Date);
public sealed record DebtAnalysis(Debtor Debtor,int Days,string Status,string Bucket);
public sealed record Portfolio(IReadOnlyList<DebtAnalysis> Rows,decimal Total,decimal Overdue,decimal OverduePercent);
public static class DebtCalculator
{
    public static void Money(decimal x){if(x<0 || x>9999999999.99m || decimal.Round(x,2)!=x)throw new ArgumentException("Сумма: от 0 до 9 999 999 999,99, точность до копейки");}
    public static decimal Pay(decimal balance,decimal amount){Money(balance);Money(amount);if(amount<=0 || amount>balance)throw new ArgumentException("Платёж должен быть больше нуля и не больше остатка");return balance-amount;}
    public static DebtAnalysis Analyze(Debtor d,DateOnly date)
    {
        Money(d.Balance);var days=d.Balance==0?0:Math.Max(0,date.DayNumber-d.DueDate.DayNumber);
        return new(d,days,d.Balance==0?"Погашен":days>0?"Просрочен":"В срок",days==0?"Без просрочки":days<=30?"1–30":days<=60?"31–60":days<=90?"61–90":"91+");
    }
    public static Portfolio Summarize(IEnumerable<Debtor> debtors,DateOnly date)
    {
        var rows=debtors.Select(d=>Analyze(d,date)).ToArray();var total=rows.Sum(x=>x.Debtor.Balance);var overdue=rows.Where(x=>x.Days>0).Sum(x=>x.Debtor.Balance);
        return new(rows,total,overdue,total==0?0:decimal.Round(overdue/total*100,2,MidpointRounding.AwayFromZero));
    }
}
