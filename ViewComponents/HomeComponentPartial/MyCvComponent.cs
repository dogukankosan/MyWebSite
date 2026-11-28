using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;

namespace MyWebSite.ViewComponents.HomeComponentPartial
{
    // Data comes from HomeDataService (memory-cached, invalidated on admin writes).
    public class MyCvComponent : ViewComponent
    {
        private readonly HomeDataService _data;
        public MyCvComponent(HomeDataService data) => _data = data;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                return View("Default", await _data.HasCvAsync() ? "1" : string.Empty);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("CV Component Hatası", ex.Message);
                return View("Default", string.Empty);
            }
        }
    }
}
