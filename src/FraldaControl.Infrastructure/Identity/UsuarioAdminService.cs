using FraldaControl.Application.Abstractions;
using FraldaControl.Application.Common;
using FraldaControl.Application.DTOs;
using FraldaControl.Domain.Comum;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Identity;

public sealed class UsuarioAdminService : IUsuarioAdminService
{
    private const int NomeCompletoMaximo = 120;

    private readonly UserManager<ApplicationUser> _gerenciadorUsuarios;
    private readonly ICurrentUserService _usuarioAtual;
    private readonly TimeProvider _relogio;

    public UsuarioAdminService(
        UserManager<ApplicationUser> gerenciadorUsuarios,
        ICurrentUserService usuarioAtual,
        TimeProvider relogio)
    {
        _gerenciadorUsuarios = gerenciadorUsuarios;
        _usuarioAtual = usuarioAtual;
        _relogio = relogio;
    }

    public async Task<IReadOnlyList<UsuarioAdminDto>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var usuarios = await _gerenciadorUsuarios.Users
            .AsNoTracking()
            .OrderBy(usuario => usuario.NomeCompleto)
            .ThenBy(usuario => usuario.Id)
            .ToListAsync(cancellationToken);

        var resultado = new List<UsuarioAdminDto>(usuarios.Count);

        foreach (var usuario in usuarios)
        {
            var papeis = await _gerenciadorUsuarios.GetRolesAsync(usuario);
            var papel = papeis.Contains(Papeis.Admin) ? Papeis.Admin : Papeis.Usuario;

            resultado.Add(new UsuarioAdminDto(
                usuario.Id,
                usuario.NomeCompleto,
                usuario.Email ?? string.Empty,
                papel,
                usuario.Ativo,
                usuario.CriadoEm));
        }

        return resultado;
    }

    public async Task<Result<Guid>> CriarAsync(
        string nomeCompleto,
        string email,
        string senha,
        string papel,
        CancellationToken cancellationToken = default)
    {
        var papelNormalizado = papel?.Trim() ?? string.Empty;

        if (papelNormalizado != Papeis.Admin && papelNormalizado != Papeis.Usuario)
        {
            return Result.Falha<Guid>(
                CodigosErro.PapelInvalido,
                "Papel inválido. Escolha Admin ou Usuario.");
        }

        var nome = nomeCompleto?.Trim() ?? string.Empty;

        if (nome.Length == 0)
        {
            return Result.Falha<Guid>(CodigosErro.DadosInvalidos, "O nome completo é obrigatório.");
        }

        if (nome.Length > NomeCompletoMaximo)
        {
            return Result.Falha<Guid>(
                CodigosErro.DadosInvalidos,
                $"O nome completo deve ter no máximo {NomeCompletoMaximo} caracteres.");
        }

        var emailNormalizado = email?.Trim() ?? string.Empty;

        if (emailNormalizado.Length == 0)
        {
            return Result.Falha<Guid>(CodigosErro.DadosInvalidos, "O e-mail é obrigatório.");
        }

        if (string.IsNullOrEmpty(senha))
        {
            return Result.Falha<Guid>(CodigosErro.SenhaInvalida, "A senha é obrigatória.");
        }

        var usuario = new ApplicationUser(nome, emailNormalizado, _relogio.GetUtcNow());
        var criacao = await _gerenciadorUsuarios.CreateAsync(usuario, senha);

        if (!criacao.Succeeded)
        {
            return Result.Falha<Guid>(MapearCodigo(criacao), DescreverErros(criacao));
        }

        var atribuicao = await _gerenciadorUsuarios.AddToRoleAsync(usuario, papelNormalizado);

        if (!atribuicao.Succeeded)
        {
            await _gerenciadorUsuarios.DeleteAsync(usuario);
            return Result.Falha<Guid>(MapearCodigo(atribuicao), DescreverErros(atribuicao));
        }

        return Result.Ok(usuario.Id);
    }

    public async Task<Result> DesativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var usuario = await ObterAsync(id);

        if (usuario is null)
        {
            return NaoEncontrado();
        }

        if (usuario.Id == _usuarioAtual.UsuarioId)
        {
            return Result.Falha(
                CodigosErro.OperacaoNaoPermitida,
                "Você não pode desativar sua própria conta.");
        }

        if (!usuario.Ativo)
        {
            return Result.Ok();
        }

        if (await _gerenciadorUsuarios.IsInRoleAsync(usuario, Papeis.Admin))
        {
            var administradores = await _gerenciadorUsuarios.GetUsersInRoleAsync(Papeis.Admin);

            if (administradores.Count(admin => admin.Ativo) <= 1)
            {
                return Result.Falha(
                    CodigosErro.OperacaoNaoPermitida,
                    "Não é possível desativar o último administrador ativo.");
            }
        }

        usuario.Ativo = false;

        var atualizacao = await _gerenciadorUsuarios.UpdateAsync(usuario);
        if (!atualizacao.Succeeded)
        {
            return Result.Falha(MapearCodigo(atualizacao), DescreverErros(atualizacao));
        }

        var atualizacaoStamp = await _gerenciadorUsuarios.UpdateSecurityStampAsync(usuario);
        if (!atualizacaoStamp.Succeeded)
        {
            return Result.Falha(MapearCodigo(atualizacaoStamp), DescreverErros(atualizacaoStamp));
        }

        return Result.Ok();
    }

    public async Task<Result> ReativarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var usuario = await ObterAsync(id);

        if (usuario is null)
        {
            return NaoEncontrado();
        }

        if (usuario.Ativo)
        {
            return Result.Ok();
        }

        usuario.Ativo = true;

        var atualizacao = await _gerenciadorUsuarios.UpdateAsync(usuario);
        if (!atualizacao.Succeeded)
        {
            return Result.Falha(MapearCodigo(atualizacao), DescreverErros(atualizacao));
        }

        var atualizacaoStamp = await _gerenciadorUsuarios.UpdateSecurityStampAsync(usuario);
        if (!atualizacaoStamp.Succeeded)
        {
            return Result.Falha(MapearCodigo(atualizacaoStamp), DescreverErros(atualizacaoStamp));
        }

        return Result.Ok();
    }

    public async Task<Result> RedefinirSenhaAsync(
        Guid id,
        string novaSenha,
        CancellationToken cancellationToken = default)
    {
        var usuario = await ObterAsync(id);

        if (usuario is null)
        {
            return NaoEncontrado();
        }

        if (string.IsNullOrEmpty(novaSenha))
        {
            return Result.Falha(CodigosErro.SenhaInvalida, "A nova senha é obrigatória.");
        }

        var token = await _gerenciadorUsuarios.GeneratePasswordResetTokenAsync(usuario);
        var resultado = await _gerenciadorUsuarios.ResetPasswordAsync(usuario, token, novaSenha);

        if (!resultado.Succeeded)
        {
            return Result.Falha(MapearCodigo(resultado), DescreverErros(resultado));
        }

        return Result.Ok();
    }

    private Task<ApplicationUser?> ObterAsync(Guid id)
    {
        return _gerenciadorUsuarios.FindByIdAsync(id.ToString());
    }

    private static string MapearCodigo(IdentityResult resultado)
    {
        if (resultado.Errors.Any(erro => erro.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return CodigosErro.EmailDuplicado;
        }

        if (resultado.Errors.Any(erro => erro.Code.StartsWith("Password", StringComparison.Ordinal)))
        {
            return CodigosErro.SenhaInvalida;
        }

        return CodigosErro.DadosInvalidos;
    }

    private static string DescreverErros(IdentityResult resultado)
    {
        return string.Join(" ", resultado.Errors.Select(erro => erro.Description));
    }

    private static Result NaoEncontrado()
    {
        return Result.Falha(CodigosErro.UsuarioNaoEncontrado, "Usuário não encontrado.");
    }
}