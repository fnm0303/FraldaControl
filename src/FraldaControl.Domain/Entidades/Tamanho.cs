using FraldaControl.Domain.Comum;

namespace FraldaControl.Domain.Entidades;

public class Tamanho : IEntidadeAuditavel
{
    public const int TamanhoMaximoDescricao = 20;

    public const int OrdemMinima = 1;

    // Construtor sem parâmetros usado apenas pela materialização do EF Core.
    protected Tamanho()
    {
    }

    public Tamanho(string descricao, int ordem)
        : this()
    {
        Id = Guid.CreateVersion7();
        DefinirDescricao(descricao);
        DefinirOrdem(ordem);
    }

    public Guid Id { get; private set; }

    public string Descricao { get; private set; } = string.Empty;

    public int Ordem { get; private set; }

    public bool Ativo { get; private set; } = true;

    public DateTimeOffset CriadoEm { get; private set; }

    public DateTimeOffset AtualizadoEm { get; private set; }

    public void Atualizar(string descricao, int ordem)
    {
        DefinirDescricao(descricao);
        DefinirOrdem(ordem);
    }

    public void Desativar()
    {
        Ativo = false;
    }

    public void Reativar()
    {
        Ativo = true;
    }

    private void DefinirDescricao(string descricao)
    {
        var descricaoNormalizada = descricao?.Trim() ?? string.Empty;

        if (descricaoNormalizada.Length == 0)
        {
            throw new DomainException("A descrição do tamanho é obrigatória.");
        }

        if (descricaoNormalizada.Length > TamanhoMaximoDescricao)
        {
            throw new DomainException($"A descrição do tamanho deve ter no máximo {TamanhoMaximoDescricao} caracteres.");
        }

        Descricao = descricaoNormalizada;
    }

    private void DefinirOrdem(int ordem)
    {
        if (ordem < OrdemMinima)
        {
            throw new DomainException("A ordem do tamanho deve ser maior que zero.");
        }

        Ordem = ordem;
    }
}