using DocumentService.Interfaces;
using DocumentService.ModelClasses;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DocumentService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentService _service;
        private readonly ILogger<DocumentsController> _logger;

        public DocumentsController(IDocumentService service, ILogger<DocumentsController> logger)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var documents = await _service.GetAllAsync();
                _logger.LogInformation($"Получено {documents.Count} документов");
                return Ok(documents); 
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка документов");
                return StatusCode(500, new { error = "Ошибка получения документов", details = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(long id)
        {
            try
            {
                var document = await _service.GetByIdAsync(id);
                if (document == null)
                {
                    _logger.LogWarning($"Документ с Id={id} не найден");
                    return NotFound(new { error = $"Документ с Id={id} не найден" });  // 404 Not Found
                }

                _logger.LogInformation($"Документ с Id={id} найден: {document.Number}");
                return Ok(document); 
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при получении документа Id={id}");
                return StatusCode(500, new { error = "Ошибка получения документа", details = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Document document)
        {
            _logger.LogInformation($"Получен запрос на создание документа: {document?.Number ?? "null"}");

            if (document == null)
            {
                _logger.LogWarning("Тело запроса пустое (document = null)");
                return BadRequest(new { error = "Тело запроса пустое" });  
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                _logger.LogWarning($"Невалидная модель: {string.Join(", ", errors)}");
                return BadRequest(new { error = "Невалидные данные", details = errors });  
            }

            try
            {
                document.Id = 0;

                if (document.DocumentDate == default)
                    document.DocumentDate = DateTime.UtcNow;

                document.DocumentDate = DateTime.SpecifyKind(document.DocumentDate, DateTimeKind.Utc);

                document.TotalSum = 0m;

                if (document.Specifications == null)
                    document.Specifications = new List<Specification>();

                var created = await _service.AddAsync(document);

                _logger.LogInformation($"Документ создан с Id={created.Id}, Номер={created.Number}");

                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);  
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning($"Конфликт при создании: {ex.Message}");
                return Conflict(new { error = ex.Message });  
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при создании документа");
                return StatusCode(500, new { error = "Ошибка создания документа", details = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(long id, [FromBody] Document document)
        {
            _logger.LogInformation($"Получен запрос на обновление документа Id={id}");

            if (document == null)
            {
                _logger.LogWarning("Тело запроса пустое (document = null)");
                return BadRequest(new { error = "Тело запроса пустое" });
            }

            if (id != document.Id)
            {
                _logger.LogWarning($"Id в URL ({id}) не совпадает с Id в теле ({document.Id})");
                return BadRequest(new { error = $"Id в URL ({id}) не совпадает с Id в теле запроса ({document.Id})" });
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                _logger.LogWarning($"Невалидная модель: {string.Join(", ", errors)}");
                return BadRequest(new { error = "Невалидные данные", details = errors });
            }

            try
            {
                var existing = await _service.GetByIdAsync(id);
                if (existing == null)
                {
                    _logger.LogWarning($"Документ с Id={id} не найден для обновления");
                    return NotFound(new { error = $"Документ с Id={id} не найден" }); 
                }

                document.DocumentDate = DateTime.SpecifyKind(document.DocumentDate, DateTimeKind.Utc);

                await _service.UpdateAsync(document);

                _logger.LogInformation($"Документ с Id={id} успешно обновлён");

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning($"Ошибка при обновлении документа Id={id}: {ex.Message}");
                return NotFound(new { error = ex.Message });  
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при обновлении документа Id={id}");
                return StatusCode(500, new { error = "Ошибка обновления документа", details = ex.Message });
            }
        }

        // ===== DELETE: api/Documents/{id} (удалить документ) =====
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(long id)
        {
            _logger.LogInformation($"Получен запрос на удаление документа Id={id}");

            try
            {
                await _service.DeleteAsync(id);

                _logger.LogInformation($"Документ с Id={id} успешно удалён");

                return NoContent();  
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning($"Документ с Id={id} не найден для удаления: {ex.Message}");
                return NotFound(new { error = ex.Message });  
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при удалении документа Id={id}");
                return StatusCode(500, new { error = "Ошибка удаления документа", details = ex.Message });
            }
        }

        [HttpPut("{id}/recalculate")]
        public async Task<IActionResult> RecalculateTotalSum(long id)
        {
            _logger.LogInformation($"Получен запрос на пересчёт TotalSum для документа Id={id}");

            try
            {
                var document = await _service.GetByIdAsync(id);
                if (document == null)
                {
                    _logger.LogWarning($"Документ с Id={id} не найден для пересчёта");
                    return NotFound(new { error = $"Документ с Id={id} не найден" });
                }

                await _service.RecalculateTotalSumAsync(id);

                _logger.LogInformation($"TotalSum для документа Id={id} пересчитан");

                return NoContent();  // 204 No Content
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при пересчёте TotalSum для документа Id={id}");
                return StatusCode(500, new { error = "Ошибка пересчёта суммы", details = ex.Message });
            }
        }
    }
}
