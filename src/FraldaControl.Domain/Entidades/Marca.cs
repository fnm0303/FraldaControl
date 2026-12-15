using FraldaControl.Domain.Comum;

namespace FraldaControl.Domain.Entidades;

public class Marca : IEntidadeAuditavel
{
    public const int TamanhoMaximoNome = 80;

    // Construtor sem parâmetros usado apenas pela materialização do EF Core.
    protected Marca()
    {
    }

    public Marca(string nome)
        : this()
    {
        Id = Guid.CreateVersion7();
        Renomear(nome);
    }

    public Guid Id { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public bool Ativo { get; private set; } = true;

    public DateTimeOffset CriadoEm { get; private set; }

    public DateTimeOffset AtualizadoEm { get; private set; }

    public void Renomear(string nome)
    {
        var nomeNormalizado = nome?.Trim() ?? string.Empty;

        if (nomeNormalizado.Length == 0)
        {
            throw new DomainException("O nome da marca é obrigatório.");
        }

        if (nomeNormalizado.Length > TamanhoMaximoNome)
        {
            throw new DomainException($"O nome da marca deve ter no máximo {TamanhoMaximoNome} caracteres.");
        }

        Nome = nomeNormalizado;
    }

    public void Desativar()
    {
        Ativo = false;
    }

    public void Reativar()
    {
        Ativo = true;
    }
}