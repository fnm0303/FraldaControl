using System.ComponentModel.DataAnnotations;

using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;
using FraldaControl.Domain.Enums;

namespace FraldaControl.Web.ViewModels.Movimentacoes;

public class MovimentacaoFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Selecione um produto.")]
    [Display(Name = "Produto")]
    public Guid? ProdutoId { get; set; }

    [Display(Name = "Tipo")]
    public TipoMovimentacao Tipo { get; set; } = TipoMovimentacao.Entrada;

    [Display(Name = "Embalagem")]
    public EmbalagemMovimentacao Embalagem { get; set; } = EmbalagemMovimentacao.Pacote;

    [Range(1, int.MaxValue, ErrorMessage = "A quantidade deve ser maior que zero.")]
    [Display(Name = "Quantidade")]
    public int Quantidade { get; set; } = 1;

    [Required(ErrorMessage = "Informe a data e hora da movimentação.")]
    [Display(Name = "Data e hora")]
    public string DataHora { get; set; } = string.Empty;

    [Display(Name = "Valor (R$)")]
    public string? ValorReais { get; set; }

    [StringLength(
        MovimentacaoEstoque.TamanhoMaximoMotivo,
        ErrorMessage = "O motivo deve ter no máximo 200 caracteres.")]
    [Display(Name = "Motivo")]
    public string? Motivo { get; set; }

    public IReadOnlyList<ProdutoEstoqueDto> Produtos { get; set; } = [];

    public bool Edicao => Id.HasValue;
}