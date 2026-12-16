using FraldaControl.Web.ViewModels;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FraldaControl.Web.Controllers;

[Route("erro")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ErroController : Controller
{
    [AcceptVerbs("GET", "HEAD", "POST")]
    public IActionResult Index()
    {
        var codigoOriginal = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalStatusCode
            ?? StatusCodes.Status500InternalServerError;

        return View("Erro", Criar(codigoOriginal));
    }

    [AcceptVerbs("GET", "HEAD", "POST")]
    [Route("{codigo:int}")]
    public IActionResult PorCodigo(int codigo)
    {
        return View("Erro", Criar(codigo));
    }

    private ErroViewModel Criar(int codigo)
    {
        var modelo = ErroViewModel.ParaCodigo(codigo);
        modelo.CorrelationId = HttpContext.TraceIdentifier;
        return modelo;
    }
}