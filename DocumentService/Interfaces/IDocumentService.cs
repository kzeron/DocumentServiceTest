using DocumentService.ModelClasses;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.Interfaces
{
    public interface IDocumentService
    {
        Task<List<Document>> GetAllAsync();
        Task<Document?> GetByIdAsync(long id);
        Task<Document> AddAsync(Document document); 
        Task UpdateAsync(Document document);
        Task DeleteAsync(long id);
        Task RecalculateTotalSumAsync(long documentId);  
    }

}
