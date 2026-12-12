using CharterBackend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OpremaController: ControllerBase
    {
        private readonly AppDbContext ctx;

        public OpremaController(AppDbContext ctx)
        {
            this.ctx = ctx;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllEquipment()
        {
            var equipment = await ctx.Oprema.Select(o => new
            {
                idopreme = o.Idopreme,
                nazivOpreme = o.Nazivopreme,
                cijenaNajma = o.Cijenanajma
            }).ToListAsync();

            return Ok(equipment);
        }
    }
}
