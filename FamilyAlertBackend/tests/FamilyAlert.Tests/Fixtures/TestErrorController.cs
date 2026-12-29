using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyAlert.Tests.Fixtures;

[ApiController]
[AllowAnonymous]
[Route("api/test-errors")]
public sealed class TestErrorController : ControllerBase
{
    public const string SecretMessage = "Détail technique à ne pas divulguer.";

#pragma warning disable CA1822 // Une action de contrôleur ne peut pas être statique.
    [HttpGet]
    public IActionResult Throw() => throw new InvalidOperationException(SecretMessage);
#pragma warning restore CA1822

    [HttpPost]
    public IActionResult Post(TestBody body) => Ok(body);
}

public sealed record TestBody(int ItemCount);
