using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace FraldaControl.Web.Configuracao;

/// <summary>
/// Ajustes de hospedagem: chaves de Data Protection em disco (para não perder
/// sessões a cada deploy) e reconhecimento do proxy da Azure.
/// </summary>
public static class HospedagemConfiguracao
{
    public static void ConfigurarDataProtection(
        IServiceCollection servicos,
        IConfiguration configuracao,
        IWebHostEnvironment ambiente)
    {
        var construtor = servicos
            .AddDataProtection()
            .SetApplicationName("FraldaControl");

        var caminhoConfigurado = configuracao["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(caminhoConfigurado))
        {
            var caminho = Path.IsPathRooted(caminhoConfigurado)
                ? caminhoConfigurado
                : Path.Combine(ambiente.ContentRootPath, caminhoConfigurado);

            Directory.CreateDirectory(caminho);
            construtor.PersistKeysToFileSystem(new DirectoryInfo(caminho));
        }
    }

    public static void ConfigurarCabecalhosEncaminhados(IServiceCollection servicos)
    {
        servicos.Configure<ForwardedHeadersOptions>(opcoes =>
        {
            opcoes.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            opcoes.ForwardLimit = 1;
            opcoes.KnownIPNetworks.Clear();
            opcoes.KnownProxies.Clear();
        });
    }
}