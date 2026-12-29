using System.Xml.Linq;
using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace FamilyAlert.Api.Controllers;

/// <summary>Plan du site pour les moteurs de recherche, servi à l'adresse /sitemap.xml. Un avis fermé en sort.</summary>
[ApiController]
[Route("api/public/sitemap.xml")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.PublicReading)]
public sealed class SitemapController(IPublicReleaseService releases, IOptions<SiteOptions> site) : ControllerBase
{
    private static readonly XNamespace Format = "http://www.sitemaps.org/schemas/sitemap/0.9";

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var online = await releases.ListOnlineAsync(ct);
        var home = new XElement(Format + "url", new XElement(Format + "loc", $"{site.Value.BaseUrl.TrimEnd('/')}/"));
        var pages = online.Select(r => new XElement(
            Format + "url",
            new XElement(Format + "loc", site.Value.ReleaseUrl(r.Code)),
            new XElement(Format + "lastmod", r.PublishedAt.UtcDateTime)));
        return Content(
            $"<?xml version=\"1.0\" encoding=\"UTF-8\"?>{new XElement(Format + "urlset", home, pages)}", "application/xml; charset=utf-8");
    }
}
