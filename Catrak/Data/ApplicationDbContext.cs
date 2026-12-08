using Catrak.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Catrak.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Aluno> Alunos { get; set; }
        public DbSet<Funcionario> Funcionarios { get; set; }
        public DbSet<Acesso> Acessos { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); 

            builder.Entity<Aluno>().HasIndex(a => a.Rm).IsUnique();
            builder.Entity<Funcionario>().HasIndex(f => f.Rf).IsUnique();

            builder.Entity<Acesso>()
                .HasOne(a => a.Aluno)
                .WithMany(a => a.Acessos)
                .HasForeignKey(a => a.AlunoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Acesso>()
                .HasOne(a => a.Funcionario)
                .WithMany(f => f.Acessos)
                .HasForeignKey(a => a.FuncionarioId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}