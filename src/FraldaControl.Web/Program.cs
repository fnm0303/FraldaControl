using FraldaControl.Application.Abstractions;
using FraldaControl.Infrastructure.CopiasBanco;
using FraldaControl.Infrastructure.Health;
using FraldaControl.Infrastructure.Identity;
using FraldaControl.Infrastructure.Persistence;
using FraldaControl.Infrastructure.Persistence.Seed;
using FraldaControl.Web.Configuracao;
using FraldaControl.Web.Identity;
using FraldaControl.Web.Middleware;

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

builder.Services.AddDbContext<FraldaControlDbContext>(options => options
    .UseSqlite(connectionString)
    .AddInterceptors(new SqliteBusyTimeoutInterceptor()));
builder.Services.AddScoped<IAutenticacaoService, AutenticacaoService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AdicionarIdentityFraldaControl();
builder.Services.AdicionarPersistenciaFraldaControl();
builder.Services.AdicionarBackupFraldaControl();

builder.Services.AddControllersWithViews(opcoes =>
    opcoes.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddAuthorization(opcoes =>
    opcoes.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

ConfiguracaoIdentity.Configurar(builder.Services, builder.Environment);
CulturaConfiguracao.Configurar(builder.Services);
HospedagemConfiguracao.ConfigurarDataProtection(builder.Services, configuracao, builder.Environment);
HospedagemConfiguracao.ConfigurarCabecalhosEncaminhados(builder.Services);

builder.Services.AddHealthChecks().AddCheck<VerificacaoBancoDados>("banco");

var app = builder.Build();

await BackupInicializacao.ExecutarAsync(app.Services, connectionString, app.Logger);
await MigracaoBanco.AplicarAsync(app.Services, app.Logger);
await SemeadorInicial.SemearAsync(
    app.Services,
    configuracao,
    app.Services.GetRequiredService<TimeProvider>(),
    app.Logger);

app.UseMiddleware<CorrelationIdMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseForwardedHeaders();
    app.UseExceptionHandler("/erro");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStatusCodePagesWithReExecute("/erro/{0}");
app.UseRequestLocalization();
app.UseRouting();
app.UseAuthentication();

// A fallback policy autentica até rotas inexistentes, transformando um 404 em
// redirecionamento para o login. Rotas sem endpoint respondem 404 direto, e o
// StatusCodePages exibe a página de erro.
app.Use(async (contexto, proximo) =>
{
    if (contexto.GetEndpoint() is null)
    {
        contexto.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await proximo(contexto);
});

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