using FraldaControl.Domain.Comum;
using FraldaControl.Domain.Enums;

namespace FraldaControl.Domain.Entidades;

public class MovimentacaoEstoque : IEntidadeAuditavel
{
    public const int TamanhoMaximoMotivo = 200;

    // Construtor sem par�metros usado apenas pela materializa��o do EF Core.
    protected MovimentacaoEstoque()
    {
    }

    public MovimentacaoEstoque(
        Guid produtoId,
        TipoMovimentacao tipo,
        EmbalagemMovimentacao embalagem,
        int quantidade,
        int unidadesPorPacote,
        DateTimeOffset dataHora,
        long? valorCentavos,
        string? motivo,
        Guid registradoPorUsuarioId,
        DateTimeOffset agoraUtc)
        : this()
    {
        if (registradoPorUsuarioId == Guid.Empty)
        {
            throw new DomainException("O usu�rio respons�vel pela movimenta��o � obrigat�rio.");
        }

        Id = Guid.CreateVersion7();
        RegistradoPorUsuarioId = registradoPorUsuarioId;
        DefinirDados(
            produtoId,
            tipo,
            embalagem,
            quantidade,
            unidadesPorPacote,
            dataHora,
            valorCentavos,
            motivo,
            agoraUtc,
            recalcularQuantidadeUnidades: true);
    }

    public Guid Id { get; private set; }

    public Guid ProdutoId { get; private set; }

    public TipoMovimentacao Tipo { get; private set; }

    public EmbalagemMovimentacao Embalagem { get; private set; }

    public int Quantidade { get; private set; }

    public int QuantidadeUnidades { get; private set; }

    public DateTimeOffset DataHora { get; private set; }

    public long? ValorCentavos { get; private set; }

    public string? Motivo { get; private set; }

    public Guid RegistradoPorUsuarioId { get; private set; }

    public DateTimeOffset CriadoEm { get; private set; }

    public DateTimeOffset AtualizadoEm { get; private set; }

    public int EfeitoNoSaldo => Tipo == TipoMovimentacao.Entrada ? QuantidadeUnidades : -QuantidadeUnidades;

    public void Atualizar(
        Guid produtoId,
        TipoMovimentacao tipo,
        EmbalagemMovimentacao embalagem,
        int quantidade,
        int unidadesPorPacote,
        DateTimeOffset dataHora,
        long? valorCentavos,
        string? motivo,
        DateTimeOffset agoraUtc)
    {
        // O snapshot de unidades s� � recalculado quando produto, embalagem ou
        // quantidade mudam; corre��es de data, valor ou motivo preservam o hist�rico.
        var recalcularQuantidadeUnidades =
            produtoId != ProdutoId || embalagem != Embalagem || quantidade != Quantidade;

        DefinirDados(
            produtoId,
            tipo,
            embalagem,
            quantidade,
            unidadesPorPacote,
            dataHora,
            valorCentavos,
            motivo,
            agoraUtc,
            recalcularQuantidadeUnidades);
    }

    private void DefinirDados(
        Guid produtoId,
        TipoMovimentacao tipo,
        EmbalagemMovimentacao embalagem,
        int quantidade,
        int unidadesPorPacote,
        DateTimeOffset dataHora,
        long? valorCentavos,
        string? motivo,
        DateTimeOffset agoraUtc,
        bool recalcularQuantidadeUnidades)
    {
        if (produtoId == Guid.Empty)
        {
            throw new DomainException("O produto da movimenta��o � obrigat�rio.");
        }

        if (!Enum.IsDefined(tipo))
        {
            throw new DomainException("O tipo da movimenta��o � inv�lido.");
        }

        if (!Enum.IsDefined(embalagem))
        {
            throw new DomainException("A embalagem da movimenta��o � inv�lida.");
        }

        if (quantidade <= 0)
        {
            throw new DomainException("A quantidade da movimenta��o deve ser maior que zero.");
        }

        if (unidadesPorPacote is < Produto.UnidadesPorPacoteMinimo or > Produto.UnidadesPorPacoteMaximo)
        {
            throw new DomainException(
                $"As unidades por pacote devem estar entre {Produto.UnidadesPorPacoteMinimo} e {Produto.UnidadesPorPacoteMaximo}.");
        }

        var dataHoraUtc = dataHora.ToUniversalTime();
        var agora = agoraUtc.ToUniversalTime();

        if (dataHoraUtc > agora)
        {
            throw new DomainException("A data e hora da movimenta��o n�o pode ser futura.");
        }

        if (valorCentavos is < 0)
        {
            throw new DomainException("O valor da movimenta��o n�o pode ser negativo.");
        }

        var motivoNormalizado = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();

        if (motivoNormalizado?.Length > TamanhoMaximoMotivo)
        {
            throw new DomainException(
                $"O motivo da movimenta��o deve ter no m�ximo {TamanhoMaximoMotivo} caracteres.");
        }

        var quantidadeUnidades = recalcularQuantidadeUnidades
            ? CalcularQuantidadeUnidades(embalagem, quantidade, unidadesPorPacote)
            : QuantidadeUnidades;

        ProdutoId = produtoId;
        Tipo = tipo;
        Embalagem = embalagem;
        Quantidade = quantidade;
        QuantidadeUnidades = quantidadeUnidades;
        DataHora = dataHoraUtc;
        ValorCentavos = valorCentavos;
        Motivo = motivoNormalizado;
    }

    private static int CalcularQuantidadeUnidades(
        EmbalagemMovimentacao embalagem,
        int quantidade,
        int unidadesPorPacote)
    {
        if (embalagem == EmbalagemMovimentacao.Unidade)
        {
            return quantidade;
        }

        try
        {
            return checked(quantidade * unidadesPorPacote);
        }
        catch (OverflowException)
        {
            throw new DomainException("A quantidade informada � muito grande.");
        }
    }
}