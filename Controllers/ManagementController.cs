using Microsoft.AspNetCore.Mvc;
namespace CinemaApi.Controllers;
public class ManagementController : Controller
{
    public IActionResult Index() => View();
}
