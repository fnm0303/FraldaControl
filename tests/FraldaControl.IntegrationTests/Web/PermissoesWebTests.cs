using System.Net;

using FraldaControl.Domain.Comum;
using FraldaControl.IntegrationTests.Infraestrutura;

namespace FraldaControl.IntegrationTests.Web;

public class PermissoesWebTests
{
    private static readonly string[] RotasPublicas = ["/conta/login", "/health"];

    private static readonly string[] RotasAutenticadas =
    [
        "/",
        "/produtos",
        "/movimentacoes",
        "/movimentacoes/nova",
        "/marcas",
        "/tamanhos",
        "/conta/alterar-senha",
        "/conta/acesso-negado"
    ];

    private static readonly string[] RotasAdministrativasGet =
    [
        "/marcas/novo",
        "/tamanhos/novo",
        "/produtos/novo",
        "/configuracoes",
        "/usuarios",
        "/usuarios/novo"
    ];

    [Fact]
    public async Task RotasPublicasRespondemSemAutenticacaoERestanteRedirecionaParaLogin()
    {
        using var fabrica = new FabricaAplicacao();
        using var cliente = HttpTestes.CriarCliente(fabrica);

        foreach (var url in RotasPublicas)
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        }

        var rotasProtegidas = RotasAutenticadas.Concat(RotasAdministrativasGet).Concat(
        [
            $"/produtos/{Guid.NewGuid()}",
            $"/produtos/{Guid.NewGuid()}/editar",
            $"/marcas/{Guid.NewGuid()}/editar",
            $"/tamanhos/{Guid.NewGuid()}/editar",
            $"/movimentacoes/{Guid.NewGuid()}/editar",
            $"/configuracoes/produtos/{Guid.NewGuid()}",
            $"/usuarios/{Guid.NewGuid()}/redefinir-senha"
        ]);

        foreach (var url in rotasProtegidas)
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/login", HttpTestes.Caminho(resposta));
        }
    }

    [Fact]
    public async Task UsuarioAcessaRotasComunsENaoAcessaNenhumaRotaAdministrativa()
    {
        using var fabrica = new FabricaAplicacao();
        var produtoId = await EstoqueHelper.CriarProdutoAsync(fabrica);
        await HttpTestes.CriarUsuarioAsync(fabrica, "usuario@teste.local", Papeis.Usuario);

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, "usuario@teste.local");

        foreach (var url in RotasAutenticadas)
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        }

        var rotasAdministrativas = RotasAdministrativasGet.Concat(
        [
            $"/produtos/{produtoId}/editar",
            $"/marcas/{Guid.NewGuid()}/editar",
            $"/tamanhos/{Guid.NewGuid()}/editar",
            $"/movimentacoes/{Guid.NewGuid()}/editar",
            $"/configuracoes/produtos/{produtoId}",
            $"/usuarios/{Guid.NewGuid()}/redefinir-senha"
        ]);

        foreach (var url in rotasAdministrativas)
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));
        }

        var token = await HttpTestes.ObterTokenAsync(cliente, "/");
        var guid = Guid.NewGuid();
        var rotasAdministrativasPost = new (string Url, Dictionary<string, string> Campos)[]
        {
            ("/marcas/novo", new Dictionary<string, string> { ["Nome"] = "Pampers" }),
            ($"/marcas/{guid}/editar", new Dictionary<string, string> { ["Nome"] = "Pampers" }),
            ($"/marcas/{guid}/desativar", new Dictionary<string, string>()),
            ($"/marcas/{guid}/reativar", new Dictionary<string, string>()),
            ($"/marcas/{guid}/excluir", new Dictionary<string, string>()),
            ("/tamanhos/novo", new Dictionary<string, string>
            {
                ["Descricao"] = "M",
                ["Ordem"] = "1"
            }),
            ($"/tamanhos/{guid}/editar", new Dictionary<string, string>
            {
                ["Descricao"] = "M",
                ["Ordem"] = "1"
            }),
            ($"/tamanhos/{guid}/desativar", new Dictionary<string, string>()),
            ($"/tamanhos/{guid}/reativar", new Dictionary<string, string>()),
            ($"/tamanhos/{guid}/excluir", new Dictionary<string, string>()),
            ("/produtos/novo", new Dictionary<string, string>
            {
                ["MarcaId"] = guid.ToString(),
                ["TamanhoId"] = guid.ToString(),
                ["Descricao"] = "Premium Care",
                ["UnidadesPorPacote"] = "30"
            }),
            ($"/produtos/{guid}/editar", new Dictionary<string, string>
            {
                ["MarcaId"] = guid.ToString(),
                ["TamanhoId"] = guid.ToString(),
                ["Descricao"] = "Premium Care",
                ["UnidadesPorPacote"] = "30"
            }),
            ($"/produtos/{guid}/desativar", new Dictionary<string, string>()),
            ($"/produtos/{guid}/reativar", new Dictionary<string, string>()),
            ($"/produtos/{guid}/excluir", new Dictionary<string, string>()),
            ($"/movimentacoes/{guid}/editar", new Dictionary<string, string>()),
            ($"/movimentacoes/{guid}/excluir", new Dictionary<string, string>()),
            ("/configuracoes", new Dictionary<string, string>
            {
                ["EstoqueMinimoPadrao"] = "5",
                ["EstoqueIdealPadrao"] = "15"
            }),
            ($"/configuracoes/produtos/{produtoId}", new Dictionary<string, string>
            {
                ["EstoqueMinimo"] = "5",
                ["EstoqueIdeal"] = "15"
            }),
            ($"/configuracoes/produtos/{produtoId}/remover", new Dictionary<string, string>()),
            ("/configuracoes/backup", new Dictionary<string, string>()),
            ("/usuarios/novo", new Dictionary<string, string>
            {
                ["NomeCompleto"] = "Intruso",
                ["Email"] = "intruso@teste.local",
                ["Senha"] = "SenhaForte123",
                ["Papel"] = Papeis.Admin
            }),
            ($"/usuarios/{guid}/redefinir-senha", new Dictionary<string, string>
            {
                ["NovaSenha"] = "NovaSenha456"
            }),
            ($"/usuarios/{guid}/desativar", new Dictionary<string, string>()),
            ($"/usuarios/{guid}/reativar", new Dictionary<string, string>())
        };

        foreach (var (url, campos) in rotasAdministrativasPost)
        {
            using var resposta = await HttpTestes.PostFormularioAsync(cliente, url, token, campos);
            Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
            Assert.Equal("/conta/acesso-negado", HttpTestes.Caminho(resposta));
        }
    }

    [Fact]
    public async Task AdminAcessaTodasAsRotasEVeMenuAdministrativo()
    {
        using var fabrica = new FabricaAplicacao();

        using var cliente = HttpTestes.CriarCliente(fabrica);
        await HttpTestes.EntrarAsync(cliente, FabricaAplicacao.EmailAdmin, FabricaAplicacao.SenhaAdmin);

        foreach (var url in RotasAutenticadas.Concat(RotasAdministrativasGet))
        {
            using var resposta = await cliente.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        }

        using var respostaHome = await cliente.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, respostaHome.StatusCode);
        var htmlHome = await HttpTestes.LerHtmlAsync(respostaHome);
        Assert.Contains("/configuracoes", htmlHome, StringComparison.Ordinal);
        Assert.Contains("/usuarios", htmlHome, StringComparison.Ordinal);
        Assert.Contains("/conta/alterar-senha", htmlHome, StringComparison.Ordinal);
    }
}