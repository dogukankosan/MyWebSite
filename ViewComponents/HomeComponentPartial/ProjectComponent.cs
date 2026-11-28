using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;

namespace MyWebSite.ViewComponents.HomeComponentPartial
{
    // Data comes from HomeDataService (memory-cached, invalidated on admin writes).
    public class ProjectComponent : ViewComponent
    {
        private readonly HomeDataService _data;
        public ProjectComponent(HomeDataService data) => _data = data;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                return View(await _data.GetActiveProjectsAsync());
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Anasayfa Projeler Listeleme İşlemi Hatası", ex.Message);
                return View(new List<Projects>());
            }
        }
    }
}
