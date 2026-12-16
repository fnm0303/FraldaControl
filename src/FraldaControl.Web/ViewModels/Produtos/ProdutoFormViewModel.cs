using System.ComponentModel.DataAnnotations;

using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Entidades;

namespace FraldaControl.Web.ViewModels.Produtos;

public class ProdutoFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Selecione uma marca.")]
    [Display(Name = "Marca")]
    public Guid? MarcaId { get; set; }

    [Required(ErrorMessage = "Selecione um tamanho.")]
    [Display(Name = "Tamanho")]
    public Guid? TamanhoId { get; set; }

    [Required(ErrorMessage = "Informe a descrição do produto.")]
    [StringLength(
        Produto.TamanhoMaximoDescricao,
        ErrorMessage = "A descrição do produto deve ter no máximo 120 caracteres.")]
    [Display(Name = "Descrição")]
    public string Descricao { get; set; } = string.Empty;

    [Range(
        Produto.UnidadesPorPacoteMinimo,
        Produto.UnidadesPorPacoteMaximo,
        ErrorMessage = "As unidades por pacote devem estar entre 1 e 200.")]
    [Display(Name = "Unidades por pacote")]
    public int UnidadesPorPacote { get; set; } = 1;

    public IReadOnlyList<MarcaDto> Marcas { get; set; } = [];

    public IReadOnlyList<TamanhoDto> Tamanhos { get; set; } = [];
}