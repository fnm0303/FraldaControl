using System.Globalization;

using FraldaControl.Domain.Enums;

namespace FraldaControl.Web.Apresentacao;

/// <summary>
/// Formatação e conversão de estoque para a interface. O banco guarda datas em
/// UTC; a apresentação e os formulários usam o fuso fixo America/Sao_Paulo
/// (DT-28). Valores monetários são persistidos em centavos.
/// </summary>
public static class ApresentacaoEstoque
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    private static readonly string[] FormatosDataHora =
    [
        "yyyy-MM-ddTHH:mm",
        "yyyy-MM-ddTHH:mm:ss",
        "dd/MM/yyyy HH:mm",
        "dd/MM/yyyy HH:mm:ss"
    ];

    private static readonly TimeZoneInfo Fuso = ObterFuso();

    public static DateTimeOffset ParaUtc(DateTime dataHoraLocal)
    {
        var semFuso = DateTime.SpecifyKind(dataHoraLocal, DateTimeKind.Unspecified);

        // Horários inexistentes ocorrem em transições de horário de verão. Como
        // o Brasil não adota mais o horário de verão, o ajuste é apenas defensivo.
        if (Fuso.IsInvalidTime(semFuso))
        {
            semFuso = semFuso.AddHours(1);
        }

        var utc = TimeZoneInfo.ConvertTimeToUtc(semFuso, Fuso);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }

    public static DateTimeOffset ParaUtc(DateOnly dataLocal)
    {
        return ParaUtc(dataLocal.ToDateTime(TimeOnly.MinValue));
    }

    public static DateTime ParaLocal(DateTimeOffset dataHoraUtc)
    {
        return TimeZoneInfo.ConvertTime(dataHoraUtc, Fuso).DateTime;
    }

    public static string FormatarDataHora(DateTimeOffset dataHoraUtc)
    {
        return ParaLocal(dataHoraUtc).ToString("dd/MM/yyyy HH:mm", Cultura);
    }

    public static string FormatarDataHoraInput(DateTimeOffset dataHoraUtc)
    {
        return ParaLocal(dataHoraUtc).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
    }

    public static string FormatarMoeda(long? valorCentavos)
    {
        if (valorCentavos is null)
        {
            return "—";
        }

        var valor = valorCentavos.Value / 100m;
        return "R$ " + valor.ToString("N2", Cultura);
    }

    public static string FormatarValorInput(long? valorCentavos)
    {
        if (valorCentavos is null)
        {
            return string.Empty;
        }

        var valor = valorCentavos.Value / 100m;
        return valor.ToString("0.00", Cultura);
    }

    public static string FormatarQuantidade(
        EmbalagemMovimentacao embalagem,
        int quantidade,
        int quantidadeUnidades)
    {
        if (embalagem == EmbalagemMovimentacao.Unidade)
        {
            return quantidade == 1 ? "1 unidade" : $"{quantidade} unidades";
        }

        var rotulo = quantidade == 1 ? "pacote" : "pacotes";
        return $"{quantidade} {rotulo} ({quantidadeUnidades} un.)";
    }

    public static string FormatarSaldo(int saldoUnidades, int unidadesPorPacote)
    {
        if (unidadesPorPacote <= 1)
        {
            return saldoUnidades == 1 ? "1 unidade" : $"{saldoUnidades} unidades";
        }

        var pacotes = saldoUnidades / unidadesPorPacote;
        var avulsas = saldoUnidades % unidadesPorPacote;

        if (pacotes == 0)
        {
            return avulsas == 1 ? "1 unidade avulsa" : $"{avulsas} unidades avulsas";
        }

        if (avulsas == 0)
        {
            return pacotes == 1 ? "1 pacote fechado" : $"{pacotes} pacotes fechados";
        }

        var rotuloAvulsas = avulsas == 1 ? "unidade avulsa" : "unidades avulsas";
        var rotuloPacotes = pacotes == 1 ? "pacote fechado" : "pacotes fechados";
        return $"{pacotes} {rotuloPacotes} + {avulsas} {rotuloAvulsas}";
    }

    public static string DescricaoSituacao(SituacaoEstoque? situacao)
    {
        return situacao switch
        {
            SituacaoEstoque.Ok => "OK",
            SituacaoEstoque.Atencao => "Atenção",
            SituacaoEstoque.Critico => "Crítico",
            _ => "Inativo"
        };
    }

    public static string ClasseBadgeSituacao(SituacaoEstoque? situacao)
    {
        return situacao switch
        {
            SituacaoEstoque.Ok => "text-bg-success",
            SituacaoEstoque.Atencao => "text-bg-warning",
            SituacaoEstoque.Critico => "text-bg-danger",
            _ => "text-bg-secondary"
        };
    }

    public static string DescricaoTipo(TipoMovimentacao tipo)
    {
        return tipo == TipoMovimentacao.Entrada ? "Entrada" : "Saída";
    }

    public static string ClasseBadgeTipo(TipoMovimentacao tipo)
    {
        return tipo == TipoMovimentacao.Entrada ? "text-bg-success" : "text-bg-danger";
    }

    public static string DescricaoEmbalagem(EmbalagemMovimentacao embalagem)
    {
        return embalagem == EmbalagemMovimentacao.Pacote ? "Pacote" : "Unidade";
    }

    public static DateOnly? TentarConverterData(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        if (DateOnly.TryParse(valor, Cultura, DateTimeStyles.None, out var data))
        {
            return data;
        }

        return DateOnly.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.None, out data)
            ? data
            : null;
    }

    public static bool TentarConverterDataHora(
        string? valor,
        out DateTimeOffset dataHoraUtc,
        out string? erro)
    {
        dataHoraUtc = default;
        erro = null;

        if (string.IsNullOrWhiteSpace(valor))
        {
            erro = "Informe a data e hora da movimentação.";
            return false;
        }

        if (!DateTime.TryParseExact(
                valor.Trim(),
                FormatosDataHora,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var dataHoraLocal)
            && !DateTime.TryParse(valor, Cultura, DateTimeStyles.None, out dataHoraLocal))
        {
            erro = "Informe uma data e hora válidas.";
            return false;
        }

        dataHoraUtc = ParaUtc(dataHoraLocal);
        return true;
    }

    public static bool TentarConverterValorReais(
        string? valor,
        out decimal? valorReais,
        out string? erro)
    {
        valorReais = null;
        erro = null;

        if (string.IsNullOrWhiteSpace(valor))
        {
            return true;
        }

        var texto = valor.Trim();

        if (texto.StartsWith("R$", StringComparison.OrdinalIgnoreCase))
        {
            texto = texto[2..].Trim();
        }

        if (texto.Contains(','))
        {
            texto = texto.Replace(".", string.Empty, StringComparison.Ordinal)
                .Replace(',', '.');
        }

        if (!decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var numero))
        {
            erro = "Informe um valor válido, como 59,90.";
            return false;
        }

        if (numero < 0)
        {
            erro = "O valor da movimentação não pode ser negativo.";
            return false;
        }

        valorReais = numero;
        return true;
    }

    private static TimeZoneInfo ObterFuso()
    {
        foreach (var identificador in new[] { "America/Sao_Paulo", "E. South America Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(identificador);
            }
            catch (TimeZoneNotFoundException)
            {
                // Tenta o próximo identificador.
            }
            catch (InvalidTimeZoneException)
            {
                // Tenta o próximo identificador.
            }
        }

        throw new InvalidOperationException(
            "O fuso horário America/Sao_Paulo não está disponível neste ambiente.");
    }
}