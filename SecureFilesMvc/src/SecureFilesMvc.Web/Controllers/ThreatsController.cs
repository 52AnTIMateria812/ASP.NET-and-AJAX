using Microsoft.AspNetCore.Mvc;
using SecureFilesMvc.Web.Models.ViewModels;
using SecureFilesMvc.Web.Services;

namespace SecureFilesMvc.Web.Controllers;

public sealed class ThreatsController(IThreatCatalogService catalog) : Controller
{
    [HttpGet]
    public IActionResult Index() => View(new ThreatModelViewModel
    {
        TrustBoundaries = catalog.GetTrustBoundaries(),
        Threats = catalog.GetThreats(),
        Backlog = catalog.GetBacklog()
    });
}
