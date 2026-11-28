using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;

namespace MyWebSite.ViewComponents.HomeComponentPartial
{
    // Data comes from HomeDataService (memory-cached, invalidated on admin writes).
    public class WhatsAppSupportComponent : ViewComponent
    {
        private readonly HomeDataService _data;
        public WhatsAppSupportComponent(HomeDataService data) => _data = data;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                return View("Default", (await _data.GetAboutAsync()).AboutPhone);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("WhatsApp Component Telefon Alma Hatası", ex.Message);
                return View("Default", string.Empty);
            }
        }
    }
}
