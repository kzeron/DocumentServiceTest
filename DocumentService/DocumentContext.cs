using Microsoft.EntityFrameworkCore;
using DocumentService.ModelClasses;
using System;

namespace DocumentService
{
    public class DocumentContext : DbContext
    {
        public DbSet<Document> Documents { get; set; }
        public DbSet<Specification> Specifications { get; set; }
        public DbSet<ErrorLog> ErrorLogs { get; set; }

        public DocumentContext(DbContextOptions<DocumentContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Document>()
                .HasIndex(d => d.Number)
                .IsUnique();

            modelBuilder.Entity<Specification>()
                .HasOne(s => s.Document)
                .WithMany(d => d.Specifications)
                .HasForeignKey(s => s.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        }

    }
}
