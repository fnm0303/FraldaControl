using FraldaControl.Domain.Comum;

namespace FraldaControl.Domain.Entidades;

public class Produto : IEntidadeAuditavel
{
    public const int TamanhoMaximoDescricao = 120;

    public const int UnidadesPorPacoteMinimo = 1;

    public const int UnidadesPorPacoteMaximo = 200;

    // Construtor sem parâmetros usado apenas pela materialização do EF Core.
    protected Produto()
    {
    }

    public Produto(Guid marcaId, Guid tamanhoId, string descricao, int unidadesPorPacote)
        : this()
    {
        Id = Guid.CreateVersion7();
        DefinirMarca(marcaId);
        DefinirTamanho(tamanhoId);
        DefinirDescricao(descricao);
        DefinirUnidadesPorPacote(unidadesPorPacote);
    }

    public Guid Id { get; private set; }

    public Guid MarcaId { get; private set; }

    public Guid TamanhoId { get; private set; }

    public string Descricao { get; private set; } = string.Empty;

    public int UnidadesPorPacote { get; private set; }

    public bool Ativo { get; private set; } = true;

    public DateTimeOffset CriadoEm { get; private set; }

    public DateTimeOffset AtualizadoEm { get; private set; }

    public void Atualizar(Guid marcaId, Guid tamanhoId, string descricao, int unidadesPorPacote)
    {
        DefinirMarca(marcaId);
        DefinirTamanho(tamanhoId);
        DefinirDescricao(descricao);
        DefinirUnidadesPorPacote(unidadesPorPacote);
    }

    public void Desativar()
    {
        Ativo = false;
    }

    public void Reativar()
    {
        Ativo = true;
    }

    private void DefinirMarca(Guid marcaId)
    {
        if (marcaId == Guid.Empty)
        {
            throw new DomainException("A marca do produto é obrigatória.");
        }

        MarcaId = marcaId;
    }

    private void DefinirTamanho(Guid tamanhoId)
    {
        if (tamanhoId == Guid.Empty)
        {
            throw new DomainException("O tamanho do produto é obrigatório.");
        }

        TamanhoId = tamanhoId;
    }

    private void DefinirDescricao(string descricao)
    {
        var descricaoNormalizada = descricao?.Trim() ?? string.Empty;

        if (descricaoNormalizada.Length == 0)
        {
            throw new DomainException("A descrição do produto é obrigatória.");
        }

        if (descricaoNormalizada.Length > TamanhoMaximoDescricao)
        {
            throw new DomainException(
                $"A descrição do produto deve ter no máximo {TamanhoMaximoDescricao} caracteres.");
        }

        Descricao = descricaoNormalizada;
    }

    private void DefinirUnidadesPorPacote(int unidadesPorPacote)
    {
        if (unidadesPorPacote is < UnidadesPorPacoteMinimo or > UnidadesPorPacoteMaximo)
        {
            throw new DomainException(
                $"As unidades por pacote devem estar entre {UnidadesPorPacoteMinimo} e {UnidadesPorPacoteMaximo}.");
        }

        UnidadesPorPacote = unidadesPorPacote;
    }
}