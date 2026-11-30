using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyWebSite.Classes;

namespace MyWebSite.Controllers
{
    // Public-site images, resized and cached in memory; URLs carry ?v=<SiteCache.Version>
    // so the browser can cache them long-term and still pick up admin changes.
    [AllowAnonymous]
    [Route("img")]
    public class ImageController : Controller
    {
        private readonly HomeDataService _data;
        public ImageController(HomeDataService data) => _data = data;

        [HttpGet("about/{id:int:range(1,2)}")]
        public Task<IActionResult> About(int id) => Serve("about", id);

        [HttpGet("project/{id:int}")]
        public Task<IActionResult> Project(int id) => Serve("project", id);

        [HttpGet("project/{id:int}/full")]
        public Task<IActionResult> ProjectFull(int id) => Serve("project-full", id);

        [HttpGet("cert/{id:int}")]
        public Task<IActionResult> Certificate(int id) => Serve("cert", id);

        private async Task<IActionResult> Serve(string kind, int id)
        {
            bool acceptsWebp = Request.Headers.Accept.ToString().Contains("image/webp", StringComparison.OrdinalIgnoreCase);
            HomeDataService.ImageResult? image = await _data.GetImageAsync(kind, id, acceptsWebp);
            if (image == null) return NotFound();
            Response.Headers["Vary"] = "Accept"; // same URL, format depends on the Accept header
            Response.Headers["Cache-Control"] = "public, max-age=2592000, immutable"; // 30 days; URL changes on update
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(image.Data, image.ContentType);
        }
    }
}
