using Findirector.Domain;
namespace Findirector.Application;
public sealed record Account(long Id,string Login,string Hash,string Role,bool Active);
public sealed record AuditItem(long Id,string Login,string Action,string Time);
public interface IDebtRepository
{
 Account? FindAccount(string login);Account? Account(long id);IReadOnlyList<Account> Accounts();
 IReadOnlyList<Debtor> List();IReadOnlyList<DebtPayment> Payments(long id);
 long Add(long actor,string name,string phone,decimal amount,DateOnly today,DateOnly due);
 void Edit(long actor,long id,string name,string phone,DateOnly due);
 void Pay(long actor,long id,decimal amount,DateOnly today);void Archive(long actor,long id);
 void AddAccount(long actor,string login,string hash,string role);void DisableAccount(long actor,long id);
 IReadOnlyList<AuditItem> Audit();byte[] Backup(long actor);
}
public sealed class DebtService(IDebtRepository repo)
{
 public Account Require(long actor,bool admin=false){var a=repo.Account(actor);if(a is null||!a.Active||(admin&&a.Role!="admin"))throw new UnauthorizedAccessException("Нет доступа");return a;}
 public IReadOnlyList<Debtor> List(long actor,string query=""){Require(actor);return repo.List().Where(d=>d.Name.Contains(query,StringComparison.OrdinalIgnoreCase)).ToArray();}
 public Portfolio Analyze(long actor,DateOnly date)=>DebtCalculator.Summarize(List(actor),date);
 public IReadOnlyList<DebtPayment> Payments(long actor,long id){Require(actor);return repo.Payments(id);}
 private static void Name(string s){if(string.IsNullOrWhiteSpace(s)||s.Length>255)throw new ArgumentException("Имя обязательно, не более 255 символов");}
 public void Add(long actor,string name,string phone,decimal amount,DateOnly today,DateOnly due){Require(actor);Name(name);DebtCalculator.Money(amount);if(due<today)throw new ArgumentException("Срок не раньше даты создания");repo.Add(actor,name.Trim(),phone.Trim(),amount,today,due);}
 public void Edit(long actor,long id,string name,string phone,DateOnly due){Require(actor);Name(name);repo.Edit(actor,id,name.Trim(),phone.Trim(),due);}
 public void Pay(long actor,long id,decimal amount,DateOnly date){Require(actor);DebtCalculator.Money(amount);if(amount<=0)throw new ArgumentException("Платёж больше нуля");repo.Pay(actor,id,amount,date);}
 public void Archive(long actor,long id){Require(actor);repo.Archive(actor,id);}
 public IReadOnlyList<Account> Accounts(long actor){Require(actor,true);return repo.Accounts();}
 public void AddAccount(long actor,string login,string hash,string role){Require(actor,true);if(string.IsNullOrWhiteSpace(login)||login.Length>100)throw new ArgumentException("Логин от 1 до 100 символов");if(role is not ("admin" or "manager"))throw new ArgumentException("Недопустимая роль");repo.AddAccount(actor,login.Trim(),hash,role);}
 public void Disable(long actor,long id){Require(actor,true);repo.DisableAccount(actor,id);}
 public IReadOnlyList<AuditItem> Audit(long actor){Require(actor,true);return repo.Audit();}
 public byte[] Backup(long actor){Require(actor,true);return repo.Backup(actor);}
 public string Csv(long actor){static string C(string s){if(s.Length>0&&"=+-@\t\r".Contains(s[0]))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}return "Имя,Телефон,Остаток,Срок\r\n"+string.Join("\r\n",List(actor).Select(d=>string.Join(",",C(d.Name),C(d.Phone),C(d.Balance.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)),C(d.DueDate.ToString("yyyy-MM-dd")))));}
}
