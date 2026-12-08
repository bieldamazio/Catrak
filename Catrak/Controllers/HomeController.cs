using System.Diagnostics;
using Catrak.Data;
using Catrak.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catrak.Controllers
{
    [Authorize(Roles = Perfis.Todos)]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var hoje = DateTime.Today;

            var acessos = await _context.Acessos
                .Where(a => a.DataHora >= hoje && a.DataHora < hoje.AddDays(1))
                .ToListAsync();

            var alunos = await _context.Alunos.ToListAsync();

            var estadoAlunos = acessos
                .Where(a => a.AlunoId != null)
                .GroupBy(a => a.AlunoId!.Value)
                .ToDictionary(
                    g => g.Key,
                    g => new
                    {
                        Presente = g.OrderBy(x => x.DataHora).Last().TipoMovimento == TipoMov.Entrada,
                        Atrasou = g.Any(x => x.Status == StatusAcesso.Atraso)
                    });

            var funcionariosPresentes = acessos
                .Where(a => a.FuncionarioId != null)
                .GroupBy(a => a.FuncionarioId)
                .Count(g => g.OrderBy(x => x.DataHora).Last().TipoMovimento == TipoMov.Entrada);

            var vm = new DashboardModel
            {
                TotalAlunosCadastrados = alunos.Count,
                AlunosEntraramHoje = estadoAlunos.Count,
                AlunosPresentes = estadoAlunos.Values.Count(e => e.Presente),
                AlunosAtrasados = estadoAlunos.Values.Count(e => e.Atrasou),
                FuncionariosPresentes = funcionariosPresentes
            };

            vm.RefeicoesEstimadas = vm.AlunosEntraramHoje + vm.FuncionariosPresentes;

            vm.NomesAtrasados = alunos
                .Where(a => estadoAlunos.TryGetValue(a.Id, out var e) && e.Atrasou)
                .OrderBy(a => a.Nome)
                .Select(a => $"{a.Nome} ({a.Turma})")
                .ToList();

            vm.PorTurma = alunos
                .GroupBy(a => a.Turma)
                .OrderBy(g => g.Key)
                .Select(g => new ResumoTurma
                {
                    Turma = g.Key,
                    Total = g.Count(),
                    Presentes = g.Count(a => estadoAlunos.TryGetValue(a.Id, out var e) && e.Presente),
                    Atrasados = g.Count(a => estadoAlunos.TryGetValue(a.Id, out var e) && e.Atrasou)
                })
                .ToList();

            return View(vm);
        }

        public IActionResult Privacy() => View();

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}