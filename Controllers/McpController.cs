using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using VetKlinik.Mcp;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    public record McpCagriIstek(string Name, JsonElement Arguments);

    [ApiController]
    [Route("mcp")]
    public class McpController : ControllerBase
    {
        private readonly VetKlinikMcpAraclari _araclar;

        public McpController(IClinicService clinicService)
        {
            _araclar = new VetKlinikMcpAraclari(clinicService);
        }

        // Kullanılabilir MCP araçlarını listeler
        [HttpGet("tools")]
        public IActionResult AraclariListele()
        {
            return Ok(new { tools = VetKlinikMcpAraclari.AracTanimlariniGetir() });
        }

        // Seçilen MCP aracını çalıştırır
        [HttpPost("call")]
        public async Task<IActionResult> AracCagir([FromBody] McpCagriIstek istek)
        {
            if (string.IsNullOrWhiteSpace(istek.Name))
                return BadRequest(new { hata = "Araç adı (name) zorunludur." });

            var sonuc = await _araclar.AracCalistirAsync(istek.Name, istek.Arguments);
            return Ok(new { tool = istek.Name, result = sonuc });
        }
    }
}