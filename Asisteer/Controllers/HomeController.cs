using System.Diagnostics;
using Asisteer.Models;
using Microsoft.AspNetCore.Mvc;

namespace Asisteer.Controllers;

public class HomeController : AppController
{
    [HttpGet("/")]
    public IActionResult Index() => View();

    [HttpGet("/gizlilik")]
    public IActionResult Privacy() => View();

    [HttpGet("/hata")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
