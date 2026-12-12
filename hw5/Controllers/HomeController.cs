using Microsoft.AspNetCore.Mvc;
using HW5.Application.Common.Abstractions;

namespace HW5.Controllers;

public sealed class HomeController(IProductRepository products) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await products.GetAllAsync(cancellationToken));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new HW5.Models.ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier
        });
    }
}
