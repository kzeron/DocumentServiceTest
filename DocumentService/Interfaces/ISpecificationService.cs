using DocumentService.ModelClasses;  
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DocumentService.Interfaces 
{
    public interface ISpecificationService
    {
        Task<List<Specification>> GetByDocumentIdAsync(long documentId);

        Task<Specification?> GetByIdAsync(long documentId, long id);

        Task<Specification> CreateAsync(Specification specification);

        Task UpdateAsync(Specification specification);

        Task DeleteAsync(long documentId, long id);

        Task RecalculateDocumentSumAsync(long documentId);
    }
}
