using Microsoft.EntityFrameworkCore;

namespace BookApplication.Models
{
    public class AppDbContext: DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Author> Authors { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<Loan> Loans { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<BookStock> BookStocks  { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
            //Database.EnsureCreated();
        }

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            //mb.Entity<User>(e =>
            //{
            //    e.HasIndex(u => u.Email).IsUnique();
            //    e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
            //});

            //mb.Entity<Category>(e =>
            //{
            //    e.HasIndex(c => c.Name).IsUnique();
            //});

            //mb.Entity<Book>(e =>
            //{
            //    e.HasIndex(b => b.Isbn).IsUnique().HasFilter("[Isbn] IS NOT NULL");

            //    e.ToTable(t => t.HasCheckConstraint(
            //        "CK_Book_AvailableLeTotal",
            //        "[AvailableCopies] <= [TotalCopies]"));

            //    e.HasMany(b => b.Authors)
            //     .WithMany(a => a.Books)
            //     .UsingEntity(j => j.ToTable("BookAuthors"));

            //    e.HasMany(b => b.Categories)
            //     .WithMany(c => c.Books)
            //     .UsingEntity(j => j.ToTable("BookCategories"));
            //});

            //mb.Entity<Loan>(e =>
            //{
            //    e.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);

            //    e.HasOne(l => l.User).WithMany(u => u.Loans)
            //     .HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);

            //    e.HasOne(l => l.Book).WithMany(b => b.Loans)
            //     .HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Restrict);
            //});

            //mb.Entity<Reservation>(e =>
            //{
            //    e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

            //    e.HasOne(r => r.User).WithMany(u => u.Reservations)
            //     .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);

            //    e.HasOne(r => r.Book).WithMany(b => b.Reservations)
            //     .HasForeignKey(r => r.BookId).OnDelete(DeleteBehavior.Restrict);
            //});
            
            mb.Entity<Branch>(e =>
            {
                e.HasIndex(b => b.Code).IsUnique();
            });

            mb.Entity<BookStock>(e =>
            {
                e.HasKey(s => new { s.BookId, s.BranchId });

                e.HasOne(s => s.Book).WithMany(b => b.Stocks)
                 .HasForeignKey(s => s.BookId).OnDelete(DeleteBehavior.Cascade);

                e.HasOne(s => s.Branch).WithMany(b => b.Stocks)
                 .HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);

                e.ToTable(t => t.HasCheckConstraint("CK_BookStock_AvailLeTotal",
                    "[AvailableCopies] <= [TotalCopies]"));
                e.ToTable(t => t.HasCheckConstraint("CK_BookStock_NonNegative",
                    "[AvailableCopies] >= 0 AND [TotalCopies] >= 0"));
            });

            
            mb.Entity<Loan>(e =>
            {
                e.HasOne(l => l.Branch).WithMany()
                .HasForeignKey(l => l.BranchId).OnDelete(DeleteBehavior.Restrict);
            });

            mb.Entity<Reservation>(e =>
            {
                e.HasOne(r => r.Branch).WithMany()
                 .HasForeignKey(r => r.BranchId).OnDelete(DeleteBehavior.Restrict);
            });
        }


    }
}
