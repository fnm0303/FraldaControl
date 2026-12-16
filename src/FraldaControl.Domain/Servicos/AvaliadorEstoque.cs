using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Enums;

namespace FraldaControl.Domain.Servicos;

public static class AvaliadorEstoque
{
    public static SituacaoEstoque ObterSituacao(int saldo, int estoqueMinimo, int estoqueIdeal)
    {
        if (estoqueMinimo < 0)
        {
            throw new DomainException("O estoque m�nimo n�o pode ser negativo.");
        }

        if (estoqueIdeal < estoqueMinimo)
        {
            throw new DomainException("O estoque ideal deve ser maior ou igual ao estoque m�nimo.");
        }

        if (saldo <= estoqueMinimo)
        {
            return SituacaoEstoque.Critico;
        }

        if (saldo < estoqueIdeal)
        {
            return SituacaoEstoque.Atencao;
        }

        return SituacaoEstoque.Ok;
    }
}