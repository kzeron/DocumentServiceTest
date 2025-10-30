using DocumentService.ModelClasses;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.Interfaces
{
    public class DocumentServiceScr : IDocumentService
    {
        private readonly DocumentContext _context;

        public DocumentServiceScr(DocumentContext context)
        {
            _context = context;
        }

        public async Task<List<Document>> GetAllAsync()
        {
            return await _context.Documents
                .Include(d => d.Specifications)
                .ToListAsync();
        }

        public async Task<Document?> GetByIdAsync(long id)
        {
            return await _context.Documents
                .Include(d => d.Specifications)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<Document> AddAsync(Document document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            if (await _context.Documents.AnyAsync(d => d.Number == document.Number))
                throw new InvalidOperationException($"Документ с номером {document.Number} уже существует.");

            // UTC для даты
            document.DocumentDate = DateTime.SpecifyKind(document.DocumentDate, DateTimeKind.Utc);

            document.TotalSum = document.Specifications?.Sum(s => s.Amount ?? 0m) ?? 0m;

            _context.Documents.Add(document);
            await _context.SaveChangesAsync();
            return document;
        }

        public async Task UpdateAsync(Document document)
        {
            var existing = await _context.Documents
                .Include(d => d.Specifications)
                .FirstOrDefaultAsync(d => d.Id == document.Id);

            if (existing == null)
                throw new InvalidOperationException("Документ не найден.");

            existing.Number = document.Number;
            existing.DocumentDate = DateTime.SpecifyKind(document.DocumentDate, DateTimeKind.Utc);
            existing.Note = document.Note;
            existing.Content = document.Content;

            existing.TotalSum = existing.Specifications.Sum(s => s.Amount ?? 0m);

            await _context.SaveChangesAsync();
        }

        public async Task RecalculateTotalSumAsync(long documentId)
        {
            var document = await _context.Documents.Include(d => d.Specifications).FirstOrDefaultAsync(d => d.Id == documentId);
            if (document != null)
            {
                document.TotalSum = document.Specifications.Sum(s => s.Amount ?? 0m);
                await _context.SaveChangesAsync();
            }
        }


        public async Task DeleteAsync(long id)
        {
            var document = await _context.Documents.FindAsync(id);
            if (document == null)
                throw new InvalidOperationException("Документ не найден.");

            _context.Documents.Remove(document);
            await _context.SaveChangesAsync();
        }
        
    }
}
