using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;
using MyWebSite.Models;
using System.Data.SqlClient;

namespace MyWebSite.Controllers
{
    [Route("AdminIletisim")]
    [Authorize(Roles = "Admin")]
    public class AdminContact : Controller
    {
        [Route("Liste")]
        [HttpGet]
        public async Task<IActionResult> List()
        {
            try
            {
                List<Contacts> contactList = await SQLCrud.ExecuteModelListAsync("ContactGet", null, delegate (SqlDataReader reader)
                {
                    Contacts model = new Contacts
                    {
                        ID = Convert.ToInt16(reader["ID"]),
                        ContactName = reader["ContactName"].Str(),
                        ContactMail = reader["ContactMail"].Str(),
                        ContactPhone = reader["ContactPhone"].Str(),
                        ContactSubject = reader["ContactSubject"].Str(),
                        ContactMessage = reader["ContactMessage"].Str(),
                        CreateDate = Convert.ToDateTime(reader["CreateDate"]),
                        IPAdress = reader["IPAdress"].Str(),
                        UserGeo = reader["UserGeo"].Str(),
                        UserInfo = reader["UserInfo"].Str()
                    };
                    return model;
                });
                return View(contactList);
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin İletişim Panelde Listeleme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Admin İletişim Hatalı Listeleme İşlemi";
                return View(new List<Contacts>());
            }
        }
        [Route("Sil/{id:int}")]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                List<SqlParameter> parameters = new List<SqlParameter>
                {
                    new SqlParameter("@ID", id)
                };
                await SQLCrud.ExecuteOrThrowAsync("ContactDelete", parameters);
                TempData["Type"] = "success";
                TempData["Message"] = "Admin İletişim Başarılı Silme İşlemi";
            }
            catch (Exception ex)
            {
                await Logging.LogAdd("Admin İletişim Panelde Silme Hatası", ex.Message);
                TempData["Type"] = "error";
                TempData["Message"] = "Admin İletişim Hatalı Silme İşlemi";
            }
            return RedirectToAction("Liste", "AdminIletisim");
        }
    }
}