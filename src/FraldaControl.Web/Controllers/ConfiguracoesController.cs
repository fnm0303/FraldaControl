using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.Web.ViewModels.Configuracoes;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Authorize(Roles = Papeis.Admin)]
[Route("configuracoes")]
public class ConfiguracoesController : Controller
{
    private readonly ServicoConfiguracoes _servico;
    private readonly IBackupBancoService _backupBanco;
    private readonly ILogger<ConfiguracoesController> _logger;

    public ConfiguracoesController(
        ServicoConfiguracoes servico,
        IBackupBancoService backupBanco,
        ILogger<ConfiguracoesController> logger)
    {
        _servico = servico;
        _backupBanco = backupBanco;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var global = await _servico.ObterGlobalAsync(cancellationToken);
        var produtos = await _servico.ListarProdutosAsync(cancellationToken: cancellationToken);

        return View(new ConfiguracoesViewModel
        {
            EstoqueMinimoPadrao = global.EstoqueMinimoPadrao,
            EstoqueIdealPadrao = global.EstoqueIdealPadrao,
            Produtos = produtos
        });
    }

    [HttpPost("")]
    public async Task<IActionResult> AtualizarGlobal(
        ConfiguracoesViewModel modelo,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _servico.AtualizarGlobalAsync(
                modelo.EstoqueMinimoPadrao,
                modelo.EstoqueIdealPadrao,
                cancellationToken);

            if (resultado.Sucesso)
            {
                TempData["Sucesso"] = "Padrões globais atualizados com sucesso.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, resultado.Mensagem);
        }

        modelo.Produtos = await _servico.ListarProdutosAsync(cancellationToken: cancellationToken);
        return View("Index", modelo);
    }

    [HttpGet("produtos/{id:guid}")]
    public async Task<IActionResult> Produto(Guid id, CancellationToken cancellationToken)
    {
        var configuracao = await _servico.ObterProdutoAsync(id, cancellationToken);

        if (configuracao is null)
        {
            TempData["Erro"] = "Produto não encontrado.";
            return RedirectToAction(nameof(Index));
        }

        var global = await _servico.ObterGlobalAsync(cancellationToken);

        return View(new ConfiguracaoProdutoFormViewModel
        {
            ProdutoId = configuracao.ProdutoId,
            Descricao = configuracao.Descricao,
            MarcaNome = configuracao.MarcaNome,
            TamanhoDescricao = configuracao.TamanhoDescricao,
            Ativo = configuracao.Ativo,
            PossuiConfiguracao = configuracao.PossuiConfiguracao,
            EstoqueMinimoPadrao = global.EstoqueMinimoPadrao,
            EstoqueIdealPadrao = global.EstoqueIdealPadrao,
            EstoqueMinimo = configuracao.EstoqueMinimoEfetivo,
            EstoqueIdeal = configuracao.EstoqueIdealEfetivo
        });
    }

    [HttpPost("produtos/{id:guid}")]
    public async Task<IActionResult> SalvarProduto(
        Guid id,
        ConfiguracaoProdutoFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        var configuracao = await _servico.ObterProdutoAsync(id, cancellationToken);

        if (configuracao is null)
        {
            TempData["Erro"] = "Produto não encontrado.";
            return RedirectToAction(nameof(Index));
        }

        modelo.ProdutoId = id;

        if (ModelState.IsValid)
        {
            var resultado = await _servico.DefinirProdutoAsync(
                id,
                modelo.EstoqueMinimo!.Value,
                modelo.EstoqueIdeal!.Value,
                cancellationToken);

            if (resultado.Sucesso)
            {
                TempData["Sucesso"] = "Configuração do produto salva com sucesso.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, resultado.Mensagem);
        }

        var global = await _servico.ObterGlobalAsync(cancellationToken);
        modelo.Descricao = configuracao.Descricao;
        modelo.MarcaNome = configuracao.MarcaNome;
        modelo.TamanhoDescricao = configuracao.TamanhoDescricao;
        modelo.Ativo = configuracao.Ativo;
        modelo.PossuiConfiguracao = configuracao.PossuiConfiguracao;
        modelo.EstoqueMinimoPadrao = global.EstoqueMinimoPadrao;
        modelo.EstoqueIdealPadrao = global.EstoqueIdealPadrao;
        return View("Produto", modelo);
    }

    [HttpPost("produtos/{id:guid}/remover")]
    public async Task<IActionResult> RemoverProduto(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servico.RemoverProdutoAsync(id, cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Configuração removida. O produto voltou a usar os padrões globais.";
        }
        else
        {
            TempData["Erro"] = resultado.Mensagem;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("backup")]
    public async Task<IActionResult> BaixarBackup(CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await _backupBanco.GerarAsync("manual", cancellationToken);

            if (!resultado.Sucesso || resultado.Valor is null)
            {
                TempData["Erro"] = resultado.Mensagem;
                return RedirectToAction(nameof(Index));
            }

            var backup = resultado.Valor;
            _logger.LogInformation("Backup manual do banco gerado em {NomeArquivo}.", backup.NomeArquivo);

            Response.Headers.CacheControl = "no-store";

            var fluxo = new FileStream(
                backup.CaminhoArquivo,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.DeleteOnClose);

            return File(fluxo, "application/vnd.sqlite3", backup.NomeArquivo);
        }
        catch (Exception excecao) when (excecao is not OperationCanceledException)
        {
            _logger.LogError(excecao, "Falha ao gerar o backup manual do banco.");
            TempData["Erro"] = "Não foi possível gerar o backup do banco de dados.";
            return RedirectToAction(nameof(Index));
        }
    }
}