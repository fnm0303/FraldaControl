using FraldaControl.Application.Common;

namespace FraldaControl.Application.Abstractions;

public interface IAutenticacaoService
{
    Task<ResultadoAutenticacao> EntrarAsync(string email, string senha, bool lembrarMe, CancellationToken cancellationToken = default);

    Task<Result> AlterarSenhaAsync(string senhaAtual, string novaSenha, CancellationToken cancellationToken = default);

    Task SairAsync();
}