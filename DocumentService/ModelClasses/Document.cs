using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DocumentService.ModelClasses
{
    [Table("Documents")]
    public class Document
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Number { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "timestamp with time zone")]
        public DateTime DocumentDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalSum { get; set; } = 0m;  

        [MaxLength(500)]
        public string? Note { get; set; }

        [MaxLength(1000)]
        public string? Content { get; set; }

        public virtual ICollection<Specification> Specifications { get; set; } = new List<Specification>();
    }

}
