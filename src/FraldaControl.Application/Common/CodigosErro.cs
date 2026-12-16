namespace FraldaControl.Application.Common;

/// <summary>
/// C�digos est�veis das falhas esperadas. Os controllers usam o c�digo para
/// mapear o erro ao campo do formul�rio ou a uma mensagem tempor�ria, sem
/// depender do texto exibido (DT-26 e DT-27).
/// </summary>
public static class CodigosErro
{
    public const string DadosInvalidos = "dados_invalidos";

    public const string NaoEncontrado = "nao_encontrado";

    public const string NomeDuplicado = "nome_duplicado";

    public const string DescricaoDuplicada = "descricao_duplicada";

    public const string OrdemDuplicada = "ordem_duplicada";

    public const string ProdutoDuplicado = "produto_duplicado";

    public const string MarcaEmUso = "marca_em_uso";

    public const string TamanhoEmUso = "tamanho_em_uso";

    public const string ProdutoEmUso = "produto_em_uso";

    public const string MarcaNaoEncontrada = "marca_nao_encontrada";

    public const string TamanhoNaoEncontrado = "tamanho_nao_encontrado";

    public const string ProdutoNaoEncontrado = "produto_nao_encontrado";

    public const string MarcaInativa = "marca_inativa";

    public const string TamanhoInativo = "tamanho_inativo";

    public const string ProdutoInativo = "produto_inativo";

    public const string MovimentacaoNaoEncontrada = "movimentacao_nao_encontrada";

    public const string EstoqueInsuficiente = "estoque_insuficiente";

    public const string DataHoraFutura = "data_hora_futura";

    public const string UsuarioNaoIdentificado = "usuario_nao_identificado";

    public const string BancoOcupado = "banco_ocupado";
}