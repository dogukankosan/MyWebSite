using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;

namespace MyWebSite.ViewComponents.HomeComponentPartial
{
    // Data comes from HomeDataService (memory-cached, invalidated on admin writes).
    public class CertificatesComponent : ViewComponent
    {
        private readonly HomeDataService _data;
        public CertificatesComponent(HomeDataService data) => _data = data;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                return View(await _data.GetActiveCertificatesAsync());
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Anasayfa Sertifika Listeleme Hatası", ex.Message);
                return View(new List<CertificateModel>());
            }
        }
    }
}
