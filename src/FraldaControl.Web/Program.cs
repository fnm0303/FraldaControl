using FraldaControl.Application.Abstractions;
using FraldaControl.Infrastructure.Health;
using FraldaControl.Infrastructure.Identity;
using FraldaControl.Infrastructure.Persistence;
using FraldaControl.Infrastructure.Persistence.Seed;
using FraldaControl.Web.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var configuracao = builder.Configuration;

var connectionString = configuracao.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Connection string 'Default' não configurada. Em desenvolvimento, defina ConnectionStrings:Default em appsettings.Development.json; em produção, use a configuração do App Service.");

PreparacaoBanco.GarantirDiretorioDoBanco(connectionString);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<FraldaControlDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();
builder.Services.AdicionarIdentityFraldaControl();

builder.Services.AddControllersWithViews(opcoes =>
    opcoes.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddAuthorization(opcoes =>
    opcoes.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

ConfiguracaoIdentity.Configurar(builder.Services, builder.Environment);

builder.Services.AddHealthChecks().AddCheck<VerificacaoBancoDados>("banco");

var app = builder.Build();

await MigracaoBanco.AplicarAsync(app.Services, app.Logger);
await SemeadorInicial.SemearAsync(
    app.Services,
    configuracao,
    app.Services.GetRequiredService<TimeProvider>(),
    app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program
{
}
