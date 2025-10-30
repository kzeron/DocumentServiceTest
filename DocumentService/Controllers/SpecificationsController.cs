using DocumentService.Interfaces;
using DocumentService.ModelClasses;
using Microsoft.AspNetCore.Mvc;
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace DocumentService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SpecificationsController : ControllerBase
    {
        private readonly ISpecificationService _service;
        private readonly ILogger<SpecificationsController> _logger;

        public SpecificationsController(ISpecificationService service, ILogger<SpecificationsController> logger)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        [HttpGet("documents/{documentId}/specifications")]
        public async Task<IActionResult> GetByDocumentId(long documentId)
        {
            if (documentId <= 0)
                return BadRequest(new { error = "DocumentId должен быть положительным" });

            try
            {
                var specs = await _service.GetByDocumentIdAsync(documentId);
                _logger.LogInformation($"Получено {specs.Count} спецификаций для документа {documentId}");
                return Ok(specs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка получения спецификаций для документа {documentId}");
                return StatusCode(500, new { error = "Внутренняя ошибка сервера", details = ex.Message });
            }
        }

        [HttpGet("documents/{documentId}/specifications/{id}")]
        public async Task<IActionResult> GetById(long documentId, long id)
        {
            if (documentId <= 0 || id <= 0)
                return BadRequest(new { error = "DocumentId и Id должны быть положительными" });

            try
            {
                var spec = await _service.GetByIdAsync(documentId, id);
                if (spec == null)
                {
                    _logger.LogWarning($"Спецификация с Id={id} для документа {documentId} не найдена");
                    return NotFound(new { error = "Спецификация не найдена" });
                }

                return Ok(spec);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка получения спецификации Id={id} для документа {documentId}");
                return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
            }
        }

        // POST: api/specifications/documents/{documentId}/specifications
        [HttpPost("documents/{documentId}/specifications")]
        public async Task<IActionResult> Create(long documentId, [FromBody] CreateSpecificationRequest request)
        {
            _logger.LogInformation($"Получен запрос на создание спецификации для документа {documentId}");

            if (documentId <= 0)
                return BadRequest(new { error = "DocumentId должен быть положительным" });

            if (request == null)
            {
                _logger.LogWarning("Тело запроса пустое (request = null)");
                return BadRequest(new { error = "Тело запроса пустое" });
            }

            if (!ModelState.IsValid)
            {
                _logger.LogWarning($"Невалидная модель: {ModelState}");
                return BadRequest(ModelState);
            }

            try
            {
                var specification = new Specification
                {
                    DocumentId = documentId,  
                    ItemName = request.ItemName,
                    Amount = request.Amount
                };

                var createdSpec = await _service.CreateAsync(specification);

                _logger.LogInformation($"Спецификация создана с Id={createdSpec.Id} для документа {documentId}");

                // Возвращаем созданную спецификацию (без навигационного свойства Document, благодаря IgnoreCycles)
                return CreatedAtAction(nameof(GetById), new { documentId, id = createdSpec.Id }, createdSpec);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning($"Ошибка валидации: {ex.Message}");
                return BadRequest(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning($"Конфликт: {ex.Message}");
                return Conflict(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка создания спецификации");
                return StatusCode(500, new { error = "Внутренняя ошибка сервера", details = ex.Message });
            }
        }

        [HttpPut("documents/{documentId}/specifications/{id}")]
        public async Task<IActionResult> Update(long documentId, long id, [FromBody] UpdateSpecificationRequest request)
        {
            if (documentId <= 0 || id <= 0)
                return BadRequest(new { error = "DocumentId и Id должны быть положительными" });

            if (request == null)
                return BadRequest(new { error = "Тело запроса пустое" });

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var existing = await _service.GetByIdAsync(documentId, id);
                if (existing == null)
                    return NotFound(new { error = "Спецификация не найдена" });

                // Обновляем поля
                existing.ItemName = request.ItemName;
                existing.Amount = request.Amount;

                await _service.UpdateAsync(existing);

                _logger.LogInformation($"Спецификация Id={id} обновлена");
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка обновления спецификации Id={id}");
                return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
            }
        }

        [HttpDelete("documents/{documentId}/specifications/{id}")]
        public async Task<IActionResult> Delete(long documentId, long id)
        {
            if (documentId <= 0 || id <= 0)
                return BadRequest(new { error = "DocumentId и Id должны быть положительными" });

            try
            {
                await _service.DeleteAsync(documentId, id);
                _logger.LogInformation($"Спецификация Id={id} удалена для документа {documentId}");
                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning($"Спецификация не найдена: {ex.Message}");
                return NotFound(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка удаления спецификации Id={id}");
                return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
            }
        }
    }
    public class CreateSpecificationRequest
    {
        [Required(ErrorMessage = "Название позиции обязательно")]
        [MaxLength(255, ErrorMessage = "Название не может превышать 255 символов")]
        public string ItemName { get; set; } = string.Empty;

        [Range(0, double.MaxValue, ErrorMessage = "Сумма должна быть >= 0")]
        public decimal? Amount { get; set; }  // Nullable (если сумма неизвестна)
    }

    public class UpdateSpecificationRequest
    {
        [Required]
        [MaxLength(255)]
        public string ItemName { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal? Amount { get; set; }
    }
}
