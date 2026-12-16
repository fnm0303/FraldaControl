namespace FraldaControl.Application.Common;

/// <summary>
/// Códigos estáveis das falhas esperadas. Os controllers usam o código para
/// mapear o erro ao campo do formulário ou a uma mensagem temporária, sem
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

    public const string MarcaNaoEncontrada = "marca_nao_encontrada";

    public const string TamanhoNaoEncontrado = "tamanho_nao_encontrado";

    public const string MarcaInativa = "marca_inativa";

    public const string TamanhoInativo = "tamanho_inativo";
}