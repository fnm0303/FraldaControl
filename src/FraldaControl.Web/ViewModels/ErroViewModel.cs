namespace FraldaControl.Web.ViewModels;

public class ErroViewModel
{
    public int Codigo { get; init; }

    public string Titulo { get; init; } = "Erro inesperado";

    public string Mensagem { get; init; } = "Não foi possível concluir a operação. Tente novamente em instantes.";

    public string? CorrelationId { get; set; }

    public static ErroViewModel ParaCodigo(int codigo)
    {
        return codigo switch
        {
            400 => new ErroViewModel
            {
                Codigo = 400,
                Titulo = "Requisição inválida",
                Mensagem = "Os dados enviados não puderam ser processados. Volte e tente novamente."
            },
            401 => new ErroViewModel
            {
                Codigo = 401,
                Titulo = "Autenticação necessária",
                Mensagem = "Entre na aplicação para acessar esta página."
            },
            403 => new ErroViewModel
            {
                Codigo = 403,
                Titulo = "Acesso negado",
                Mensagem = "Sua conta não tem permissão para acessar esta página."
            },
            404 => new ErroViewModel
            {
                Codigo = 404,
                Titulo = "Página não encontrada",
                Mensagem = "O endereço acessado não existe ou foi movido."
            },
            405 => new ErroViewModel
            {
                Codigo = 405,
                Titulo = "Operação não permitida",
                Mensagem = "Esta operação não é permitida neste endereço."
            },
            _ => new ErroViewModel
            {
                Codigo = codigo,
                Titulo = "Erro inesperado",
                Mensagem = "Ocorreu um erro ao processar sua solicitação. Se o problema persistir, informe o código de rastreio ao administrador."
            }
        };
    }
}