using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CharterBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;
        
        public UploadController(IWebHostEnvironment env)
        {
            _env = env;
        }

        private string WebRoot => _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

        private string GetUploadDir()
        {
            var dir = Path.Combine(WebRoot, "uploads", "plovila");
            Directory.CreateDirectory(dir);
            return dir;
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost("vessel-images")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(30_000_000)]
        public async Task<IActionResult> UploadVesselImages([FromForm] List<IFormFile> images)
        {
            if (images == null || images.Count == 0)
            {
                return BadRequest("No images provided.");
            }

            var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            foreach (var image in images)
            {
                var ext = Path.GetExtension(image.FileName).ToLowerInvariant();

                if (!allowedExt.Contains(ext) || image.Length == 0 || image.Length > 5_000_000)
                    return BadRequest("Neispravna slika. Dozvoljeni formati: .jpg, .jpeg, .png, .webp, max 5 MB.");
            }

            var savedImages = new List<string>();
            var savedFiles = new List<string>();

            try
            {
                var uploadDir = GetUploadDir();

                foreach (var image in images)
                {
                    var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
                    var fileName = $"{Guid.NewGuid()}{ext}";
                    var fullPath = Path.Combine(uploadDir, fileName);

                    savedFiles.Add(fullPath);

                    await using (var stream = System.IO.File.Create(fullPath))
                    {
                        await image.CopyToAsync(stream);
                    }

                    savedImages.Add($"/uploads/plovila/{fileName}");
                }
            } 
            catch (Exception)
            {
                foreach (var path in savedFiles)
                {
                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Došlo je do greške prilikom spremanja slika."
                );
            }

            return Ok(savedImages);
        }

    }
}
