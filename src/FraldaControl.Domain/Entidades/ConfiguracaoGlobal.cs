using FraldaControl.Domain.Comum;

namespace FraldaControl.Domain.Entidades;

public class ConfiguracaoGlobal : IEntidadeAtualizavel
{
    public const int EstoqueMinimoInicial = 20;

    public const int EstoqueIdealInicial = 50;

    // Linha �nica identificada por um Guid fixo conhecido (DT-16).
    public static readonly Guid IdFixo = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public ConfiguracaoGlobal()
    {
        Id = IdFixo;
        DefinirLimites(EstoqueMinimoInicial, EstoqueIdealInicial);
    }

    public Guid Id { get; private set; }

    public int EstoqueMinimoPadrao { get; private set; }

    public int EstoqueIdealPadrao { get; private set; }

    public DateTimeOffset AtualizadoEm { get; private set; }

    public void AtualizarLimites(int estoqueMinimoPadrao, int estoqueIdealPadrao)
    {
        DefinirLimites(estoqueMinimoPadrao, estoqueIdealPadrao);
    }

    private void DefinirLimites(int estoqueMinimoPadrao, int estoqueIdealPadrao)
    {
        if (estoqueMinimoPadrao < 0)
        {
            throw new DomainException("O estoque m�nimo padr�o n�o pode ser negativo.");
        }

        if (estoqueIdealPadrao < estoqueMinimoPadrao)
        {
            throw new DomainException("O estoque ideal padr�o deve ser maior ou igual ao estoque m�nimo padr�o.");
        }

        EstoqueMinimoPadrao = estoqueMinimoPadrao;
        EstoqueIdealPadrao = estoqueIdealPadrao;
    }
}