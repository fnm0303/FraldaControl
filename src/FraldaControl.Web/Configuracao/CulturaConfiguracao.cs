using System.Globalization;

using Microsoft.AspNetCore.Localization;

namespace FraldaControl.Web.Configuracao;

/// <summary>
/// Fixa a cultura da interface em pt-BR. A formatação de datas e moeda usa a
/// cultura; o fuso horário <c>America/Sao_Paulo</c> é aplicado nas conversões de
/// apresentação a partir da Fase 1 (DT-28).
/// </summary>
public static class CulturaConfiguracao
{
    private static readonly CultureInfo CulturaPadrao = CultureInfo.GetCultureInfo("pt-BR");

    public static void Configurar(IServiceCollection servicos)
    {
        CultureInfo.DefaultThreadCurrentCulture = CulturaPadrao;
        CultureInfo.DefaultThreadCurrentUICulture = CulturaPadrao;

        servicos.Configure<RequestLocalizationOptions>(opcoes =>
        {
            opcoes.DefaultRequestCulture = new RequestCulture(CulturaPadrao);
            opcoes.SupportedCultures = [CulturaPadrao];
            opcoes.SupportedUICultures = [CulturaPadrao];
            opcoes.RequestCultureProviders.Clear();
        });
    }
}