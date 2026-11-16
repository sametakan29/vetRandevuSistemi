using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers;

public class HomeController(IClinicService clinicService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var clinics = await clinicService.GetAllAsync(onlyActive: true, ct);
        return View(clinics);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
