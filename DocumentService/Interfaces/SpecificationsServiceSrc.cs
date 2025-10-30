using DocumentService.ModelClasses;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;  
using System.Threading.Tasks;

namespace DocumentService.Interfaces 
{
    public class SpecificationsServiceSrc : ISpecificationService  
    {
        private readonly DocumentContext _context;

        public SpecificationsServiceSrc(DocumentContext context) 
        {
            _context = context;
        }

        public async Task<List<Specification>> GetByDocumentIdAsync(long documentId)
        {
            return await _context.Specifications
                .Where(s => s.DocumentId == documentId)
                .ToListAsync();
        }

        public async Task<Specification?> GetByIdAsync(long documentId, long id)
        {
            return await _context.Specifications
                .FirstOrDefaultAsync(s => s.DocumentId == documentId && s.Id == id);
        }

        public async Task<Specification> CreateAsync(Specification specification)
        {
            if (specification.DocumentId <= 0)
                throw new ArgumentException("DocumentId должен быть указан.", nameof(specification.DocumentId)); 

            var documentExists = await _context.Documents.AnyAsync(d => d.Id == specification.DocumentId);
            if (!documentExists)
                throw new InvalidOperationException("Документ не найден.");

            _context.Specifications.Add(specification);
            await _context.SaveChangesAsync();  
            await RecalculateDocumentSumAsync(specification.DocumentId);
            return specification;
        }

        public async Task UpdateAsync(Specification specification) 
        {
            if (specification.Id <= 0)
                throw new ArgumentException("Id спецификации должен быть указан.", nameof(specification.Id));

            var existing = await _context.Specifications
                .FirstOrDefaultAsync(s => s.Id == specification.Id);

            if (existing == null)
                throw new InvalidOperationException("Спецификация не найдена.");

            if (existing.DocumentId != specification.DocumentId)
                throw new InvalidOperationException("Нельзя изменить DocumentId (FK).");

            existing.ItemName = specification.ItemName;  
            existing.Amount = specification.Amount;  

            await _context.SaveChangesAsync();
            await RecalculateDocumentSumAsync(specification.DocumentId);
        }

        public async Task DeleteAsync(long documentId, long id) 
        {
            var specification = await _context.Specifications
                .FirstOrDefaultAsync(s => s.DocumentId == documentId && s.Id == id);

            if (specification == null)
                throw new InvalidOperationException("Спецификация не найдена.");

            _context.Specifications.Remove(specification);
            await _context.SaveChangesAsync();
            await RecalculateDocumentSumAsync(documentId);
        }

        public async Task RecalculateDocumentSumAsync(long documentId)  
        {
            var document = await _context.Documents
                .Include(d => d.Specifications)  
                .FirstOrDefaultAsync(d => d.Id == documentId);

            if (document != null)
            {
                document.TotalSum = document.Specifications?.Sum(s => s.Amount) ?? 0; 
                await _context.SaveChangesAsync();
            }
        }
    }
}
