using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    public record McpCagriIstek(string Name, JsonElement Arguments);

    [Authorize]
    [ApiController]
    [Route("mcp")]
    public class McpController : ControllerBase
    {
        private readonly VetKlinikMcpAraclari _araclar;
        private readonly UserManager<ApplicationUser> _userManager;

        public McpController(IClinicService clinicService, UserManager<ApplicationUser> userManager)
        {
            _araclar = new VetKlinikMcpAraclari(clinicService);
            _userManager = userManager;
        }

        // Kullanılabilir MCP araçlarını listeler (yetkilendirme gerekir)
        [HttpGet("tools")]
        public IActionResult AraclariListele()
        {
            return Ok(new { tools = VetKlinikMcpAraclari.AracTanimlariniGetir() });
        }

        // Seçilen MCP aracını yalnızca giriş yapmış kullanıcının kimliğiyle çalıştırır
        [HttpPost("call")]
        public async Task<IActionResult> AracCagir([FromBody] McpCagriIstek istek)
        {
            if (string.IsNullOrWhiteSpace(istek.Name))
                return BadRequest(new { hata = "Araç adı (name) zorunludur." });

            var kullaniciId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(kullaniciId))
                return Unauthorized();

            // Dışarıdan sahipId gönderilse bile güvenlik için oturum açan kullanıcının Id'si kullanılır
            var argumanlar = new Dictionary<string, object?>();
            if (istek.Arguments.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in istek.Arguments.EnumerateObject())
                {
                    if (!string.Equals(prop.Name, "sahipId", StringComparison.OrdinalIgnoreCase))
                    {
                        argumanlar[prop.Name] = prop.Value;
                    }
                }
            }
            argumanlar["sahipId"] = kullaniciId;

            var guvenliJson = JsonSerializer.SerializeToElement(argumanlar);
            var sonuc = await _araclar.AracCalistirAsync(istek.Name, guvenliJson);

            return Ok(new { tool = istek.Name, result = sonuc });
        }
    }
}