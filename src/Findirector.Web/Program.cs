using Findirector.Application;
using Findirector.Infrastructure;
using Findirector.Web.Components;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text;
var builder=WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{
 o.LoginPath="/login";o.ExpireTimeSpan=TimeSpan.FromHours(4);o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Strict;
 o.Events.OnValidatePrincipal=ctx=>{var repository=ctx.HttpContext.RequestServices.GetRequiredService<IDebtRepository>();if(!long.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier),out var id)||repository.Account(id) is not {Active:true})ctx.RejectPrincipal();return Task.CompletedTask;};
});
builder.Services.AddAuthorization();
var database=builder.Configuration["RiskDatabase"] ?? Path.Combine(builder.Environment.ContentRootPath,"data","risk.db");
var debtRepository=new DebtRepository(database);
if(debtRepository.Accounts().Count==0){var password=Environment.GetEnvironmentVariable("RISK_ADMIN_PASSWORD");if(string.IsNullOrWhiteSpace(password))throw new InvalidOperationException("Первый запуск: задайте RISK_ADMIN_PASSWORD (минимум 10 символов). Логин admin.");debtRepository.Bootstrap(password);}
builder.Services.AddSingleton<IDebtRepository>(debtRepository);
builder.Services.AddScoped<DebtService>();
builder.Services.AddSingleton<IPlanRepository>(_=>new SqlitePlanRepository(database));
builder.Services.AddScoped<PlanService>();
var app=builder.Build();
app.MapStaticAssets();app.UseStaticFiles();app.UseAuthentication();app.UseAuthorization();app.UseAntiforgery();
app.MapGet("/login",(HttpContext context,IAntiforgery anti)=>{
 var token=anti.GetAndStoreTokens(context);var e=HtmlEncoder.Default;
 var error=context.Request.Query.ContainsKey("error")?"<p role='alert'>Неверный логин или пароль</p>":"";
 return Results.Content($"<!doctype html><html lang='ru'><meta charset='utf-8'><meta name='viewport' content='width=device-width'><link rel='stylesheet' href='/app.css'><title>Вход</title><main><h1>Учёт рисков контрагентов</h1><section><h2>Вход</h2>{error}<form method='post' action='/login'><input type='hidden' name='{e.Encode(token.FormFieldName)}' value='{e.Encode(token.RequestToken!)}'><label>Логин<input name='login' required autocomplete='username'></label><label>Пароль<input name='password' type='password' required autocomplete='current-password'></label><p><button>Войти</button></p></form></section></main></html>","text/html",Encoding.UTF8);
});
app.MapPost("/login",async(HttpContext context,IAntiforgery anti,IDebtRepository repository)=>{
 try{await anti.ValidateRequestAsync(context);}catch(AntiforgeryValidationException){return Results.BadRequest("Обновите страницу входа");}
 var form=await context.Request.ReadFormAsync();var account=repository.FindAccount(form["login"].ToString());
 if(account is null||!account.Active||!Passwords.Verify(form["password"].ToString(),account.Hash))return Results.Redirect("/login?error=1");
 var identity=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,account.Id.ToString()),new Claim(ClaimTypes.Name,account.Login),new Claim(ClaimTypes.Role,account.Role)},CookieAuthenticationDefaults.AuthenticationScheme);
 await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(identity));return Results.Redirect("/");
});
app.MapPost("/logout",async(HttpContext context,IAntiforgery anti)=>{try{await anti.ValidateRequestAsync(context);}catch(AntiforgeryValidationException){return Results.BadRequest();}await context.SignOutAsync();return Results.Redirect("/login");}).RequireAuthorization();
app.MapGet("/export.csv",(HttpContext c,DebtService service)=>{var id=long.Parse(c.User.FindFirstValue(ClaimTypes.NameIdentifier)!);return Results.File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(service.Csv(id))).ToArray(),"text/csv; charset=utf-8","debtors.csv");}).RequireAuthorization();
app.MapPost("/backup",async(HttpContext c,IAntiforgery anti,DebtService service)=>{try{await anti.ValidateRequestAsync(c);}catch(AntiforgeryValidationException){return Results.BadRequest();}return Results.File(service.Backup(long.Parse(c.User.FindFirstValue(ClaimTypes.NameIdentifier)!)),"application/vnd.sqlite3","risk-backup.db");}).RequireAuthorization(policy=>policy.RequireRole("admin"));
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
