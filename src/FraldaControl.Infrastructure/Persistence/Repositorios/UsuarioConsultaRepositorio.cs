using FraldaControl.Application.Abstractions.Persistencia;
using FraldaControl.Application.DTOs;

using Microsoft.EntityFrameworkCore;

namespace FraldaControl.Infrastructure.Persistence.Repositorios;

public sealed class UsuarioConsultaRepositorio : IUsuarioConsultaRepositorio
{
    private readonly FraldaControlDbContext _banco;

    public UsuarioConsultaRepositorio(FraldaControlDbContext banco)
    {
        _banco = banco;
    }

    public async Task<IReadOnlyList<UsuarioOpcaoDto>> ListarOpcoesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _banco.Users
            .AsNoTracking()
            .OrderBy(usuario => usuario.NomeCompleto)
            .ThenBy(usuario => usuario.Id)
            .Select(usuario => new UsuarioOpcaoDto(usuario.Id, usuario.NomeCompleto))
            .ToListAsync(cancellationToken);
    }
}