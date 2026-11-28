using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;

namespace MyWebSite.ViewComponents.HomeComponentPartial
{
    // Data comes from HomeDataService (memory-cached, invalidated on admin writes).
    public class JobComponent : ViewComponent
    {
        private readonly HomeDataService _data;
        public JobComponent(HomeDataService data) => _data = data;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                return View(await _data.GetActiveJobsAsync());
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Anasayfa İş Hayatı Listeleme İşlemi Hatası", ex.Message);
                return View(new List<Jobs>());
            }
        }
    }
}
