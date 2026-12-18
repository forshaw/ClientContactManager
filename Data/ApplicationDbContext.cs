using ClientContactManager.Models;
using Microsoft.EntityFrameworkCore;

namespace ClientContactManager.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Client> Clients => Set<Client>();

        public DbSet<Contact> Contacts => Set<Contact>();

        public DbSet<ClientContact> ClientContacts
            => Set<ClientContact>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Client>()
                .HasIndex(c => c.ClientCode)
                .IsUnique();

            modelBuilder.Entity<Client>()
                .HasIndex(c => c.Name);

            modelBuilder.Entity<Contact>()
                .HasIndex(c => new { c.Surname, c.Name });

            modelBuilder.Entity<ClientContact>()
                .HasKey(cc => new
                {
                    cc.ClientId,
                    cc.ContactId
                });

            modelBuilder.Entity<ClientContact>()
                .HasOne(cc => cc.Client)
                .WithMany(c => c.ClientContacts)
                .HasForeignKey(cc => cc.ClientId);

            modelBuilder.Entity<ClientContact>()
                .HasOne(cc => cc.Contact)
                .WithMany(c => c.ClientContacts)
                .HasForeignKey(cc => cc.ContactId);
        }
    }
}