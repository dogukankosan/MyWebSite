using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;

namespace MyWebSite.ViewComponents.HomeComponentPartial
{
    // Data comes from HomeDataService (memory-cached, invalidated on admin writes).
    public class EducationComponent : ViewComponent
    {
        private readonly HomeDataService _data;
        public EducationComponent(HomeDataService data) => _data = data;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                return View(await _data.GetActiveEducationAsync());
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Anasayfada Eğitim Listeleme İşlemi Hatası", ex.Message);
                return View(new List<Education>());
            }
        }
    }
}
