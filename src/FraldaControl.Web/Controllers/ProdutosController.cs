using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Application.Servicos;
using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Enums;
using FraldaControl.Web.ViewModels.Produtos;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Authorize]
[Route("produtos")]
public class ProdutosController : Controller
{
    private readonly ServicoProdutos _servicoProdutos;
    private readonly ServicoMarcas _servicoMarcas;
    private readonly ServicoTamanhos _servicoTamanhos;
    private readonly ServicoConsultaEstoque _consultaEstoque;

    public ProdutosController(
        ServicoProdutos servicoProdutos,
        ServicoMarcas servicoMarcas,
        ServicoTamanhos servicoTamanhos,
        ServicoConsultaEstoque consultaEstoque)
    {
        _servicoProdutos = servicoProdutos;
        _servicoMarcas = servicoMarcas;
        _servicoTamanhos = servicoTamanhos;
        _consultaEstoque = consultaEstoque;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        Guid? marcaId,
        Guid? tamanhoId,
        bool? ativo,
        SituacaoEstoque? situacao,
        CancellationToken cancellationToken)
    {
        var filtro = new FiltroProdutos(marcaId, tamanhoId, ativo, situacao);
        var produtos = await _consultaEstoque.ListarProdutosAsync(filtro, cancellationToken);
        var marcas = await _servicoMarcas.ListarAsync(ativo: null, cancellationToken);
        var tamanhos = await _servicoTamanhos.ListarAsync(ativo: null, cancellationToken);

        return View(new ProdutoListaViewModel
        {
            Produtos = produtos,
            Marcas = marcas,
            Tamanhos = tamanhos,
            MarcaId = marcaId,
            TamanhoId = tamanhoId,
            Ativo = ativo,
            Situacao = situacao
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Detalhes(Guid id, CancellationToken cancellationToken)
    {
        var detalhes = await _consultaEstoque.ObterDetalhesAsync(id, cancellationToken);

        if (detalhes is null)
        {
            TempData["Erro"] = "Produto não encontrado.";
            return RedirectToAction(nameof(Index));
        }

        return View(new ProdutoDetalhesViewModel
        {
            Produto = detalhes.Produto,
            Historico = detalhes.Historico
        });
    }

    [HttpGet("novo")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Novo(CancellationToken cancellationToken)
    {
        var modelo = await PrepararFormularioAsync(new ProdutoFormViewModel(), cancellationToken);
        return View("Formulario", modelo);
    }

    [HttpPost("novo")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Criar(ProdutoFormViewModel modelo, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PrepararFormularioAsync(modelo, cancellationToken);
            return View("Formulario", modelo);
        }

        var resultado = await _servicoProdutos.CriarAsync(
            modelo.MarcaId!.Value,
            modelo.TamanhoId!.Value,
            modelo.Descricao,
            modelo.UnidadesPorPacote,
            cancellationToken);

        if (!resultado.Sucesso)
        {
            AdicionarErrosDeValidacao(resultado);
            await PrepararFormularioAsync(modelo, cancellationToken);
            return View("Formulario", modelo);
        }

        TempData["Sucesso"] = "Produto cadastrado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:guid}/editar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Editar(Guid id, CancellationToken cancellationToken)
    {
        var produto = await _servicoProdutos.ObterAsync(id, cancellationToken);

        if (produto is null)
        {
            TempData["Erro"] = "Produto não encontrado.";
            return RedirectToAction(nameof(Index));
        }

        var modelo = await PrepararFormularioAsync(
            new ProdutoFormViewModel
            {
                Id = produto.Id,
                MarcaId = produto.MarcaId,
                TamanhoId = produto.TamanhoId,
                Descricao = produto.Descricao,
                UnidadesPorPacote = produto.UnidadesPorPacote
            },
            cancellationToken);

        return View("Formulario", modelo);
    }

    [HttpPost("{id:guid}/editar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Atualizar(
        Guid id,
        ProdutoFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        modelo.Id = id;

        if (!ModelState.IsValid)
        {
            await PrepararFormularioAsync(modelo, cancellationToken);
            return View("Formulario", modelo);
        }

        var resultado = await _servicoProdutos.AtualizarAsync(
            id,
            modelo.MarcaId!.Value,
            modelo.TamanhoId!.Value,
            modelo.Descricao,
            modelo.UnidadesPorPacote,
            cancellationToken);

        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = "Produto atualizado com sucesso.";
            return RedirectToAction(nameof(Index));
        }

        if (resultado.Codigo == CodigosErro.NaoEncontrado)
        {
            TempData["Erro"] = resultado.Mensagem;
            return RedirectToAction(nameof(Index));
        }

        AdicionarErrosDeValidacao(resultado);
        await PrepararFormularioAsync(modelo, cancellationToken);
        return View("Formulario", modelo);
    }

    [HttpPost("{id:guid}/desativar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servicoProdutos.DesativarAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Produto desativado.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/reativar")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Reativar(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servicoProdutos.ReativarAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Produto reativado.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:guid}/excluir")]
    [Authorize(Roles = Papeis.Admin)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _servicoProdutos.ExcluirAsync(id, cancellationToken);
        DefinirMensagem(resultado, "Produto excluído.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProdutoFormViewModel> PrepararFormularioAsync(
        ProdutoFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        modelo.Marcas = await _servicoMarcas.ListarAsync(ativo: null, cancellationToken);
        modelo.Tamanhos = await _servicoTamanhos.ListarAsync(ativo: null, cancellationToken);
        return modelo;
    }

    private void AdicionarErrosDeValidacao(Result resultado)
    {
        var campo = resultado.Codigo switch
        {
            CodigosErro.MarcaNaoEncontrada or CodigosErro.MarcaInativa =>
                nameof(ProdutoFormViewModel.MarcaId),
            CodigosErro.TamanhoNaoEncontrado or CodigosErro.TamanhoInativo =>
                nameof(ProdutoFormViewModel.TamanhoId),
            CodigosErro.ProdutoDuplicado or CodigosErro.DadosInvalidos =>
                nameof(ProdutoFormViewModel.Descricao),
            _ => string.Empty
        };

        ModelState.AddModelError(campo, resultado.Mensagem);
    }

    private void DefinirMensagem(Result resultado, string mensagemSucesso)
    {
        if (resultado.Sucesso)
        {
            TempData["Sucesso"] = mensagemSucesso;
        }
        else
        {
            TempData["Erro"] = resultado.Mensagem;
        }
    }
}