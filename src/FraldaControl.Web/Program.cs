using FraldaControl.Infrastructure.Health;
using FraldaControl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Connection string 'Default' não configurada. Em desenvolvimento, defina ConnectionStrings:Default em appsettings.Development.json; em produção, use a configuração do App Service.");

PreparacaoBanco.GarantirDiretorioDoBanco(connectionString);

builder.Services.AddDbContext<FraldaControlDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddHealthChecks().AddCheck<VerificacaoBancoDados>("banco");
builder.Services.AddControllersWithViews();

var app = builder.Build();

await MigracaoBanco.AplicarAsync(app.Services, app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program
{
}