using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DocumentService.ModelClasses
{
    [Table("Specifications")]
    public class Specification
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public long DocumentId { get; set; }

        [Required]
        [MaxLength(255)]
        public string ItemName { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? Amount { get; set; }  

        public virtual Document Document { get; set; } = null!;
    }
}
