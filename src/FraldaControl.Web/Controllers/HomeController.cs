using FraldaControl.Application.Servicos;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ServicoConsultaEstoque _consultaEstoque;

    public HomeController(ServicoConsultaEstoque consultaEstoque)
    {
        _consultaEstoque = consultaEstoque;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var dashboard = await _consultaEstoque.ObterDashboardAsync(cancellationToken);
        return View(dashboard);
    }
}