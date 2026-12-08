using Catrak.Data;
using Catrak.Models;
using Catrak.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Catrak
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<IdentityUser>(options =>
                    options.SignIn.RequireConfirmedAccount = false)
                .AddRoles<IdentityRole>()                       // habilita perfis
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddScoped<RegrasHorarioService>();

            // Exige login em TODO o sistema por padrão
            builder.Services.AddControllersWithViews(options =>
            {
                var policy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
                options.Filters.Add(new AuthorizeFilter(policy));
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();   // faltava: deve vir antes do UseAuthorization
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapRazorPages()
               .WithStaticAssets();

            // Cria os perfis na primeira execução (se ainda não existirem)
            // Cria os perfis e o usuário inicial
            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

                foreach (var role in new[] { Perfis.Direcao, Perfis.Secretaria, Perfis.Portaria })
                {
                    if (!await roleManager.RoleExistsAsync(role))
                        await roleManager.CreateAsync(new IdentityRole(role));
                }

                var contas = new[]
                {
                    (Email: "direcao@catrak.com",    Senha: "Direcao@123",    Perfil: Perfis.Direcao),
                    (Email: "secretaria@catrak.com", Senha: "Secretaria@123", Perfil: Perfis.Secretaria),
                    (Email: "portaria@catrak.com",   Senha: "Portaria@123",   Perfil: Perfis.Portaria),
                };

                foreach (var c in contas)
                {
                    var user = await userManager.FindByEmailAsync(c.Email);
                    if (user == null)
                    {
                        user = new IdentityUser { UserName = c.Email, Email = c.Email, EmailConfirmed = true };
                        var result = await userManager.CreateAsync(user, c.Senha);
                        if (!result.Succeeded) continue;
                    }
                    if (!await userManager.IsInRoleAsync(user, c.Perfil))
                        await userManager.AddToRoleAsync(user, c.Perfil);
                }
            }

            app.Run();
        }
    }
}