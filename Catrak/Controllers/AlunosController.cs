using Catrak.Data;
using Catrak.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catrak.Controllers
{
    [Authorize(Roles = Perfis.Todos)]
    public class AlunosController : Controller
    {
        private readonly ApplicationDbContext _context;
        public AlunosController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index(string? busca, string? turma)
        {
            var query = _context.Alunos.AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
                query = query.Where(a => a.Nome.Contains(busca) || a.Rm.ToString() == busca);
            if (!string.IsNullOrWhiteSpace(turma))
                query = query.Where(a => a.Turma == turma);

            ViewBag.Busca = busca;
            ViewBag.TurmaSelecionada = turma;
            ViewBag.Turmas = await _context.Alunos.Select(a => a.Turma).Distinct().OrderBy(t => t).ToListAsync();

            return View(await query.OrderBy(a => a.Nome).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var aluno = await _context.Alunos
                .Include(a => a.Acessos.OrderByDescending(x => x.DataHora).Take(30))
                .FirstOrDefaultAsync(m => m.Id == id);

            if (aluno == null) return NotFound();

            ViewBag.TotalAcessos = await _context.Acessos.CountAsync(a => a.AlunoId == id);
            ViewBag.TotalAtrasos = await _context.Acessos.CountAsync(a => a.AlunoId == id && a.Status == StatusAcesso.Atraso);
            ViewBag.TotalRetornosAtrasados = await _context.Acessos.CountAsync(a => a.AlunoId == id && a.Status == StatusAcesso.RetornoAtrasado);

            return View(aluno);
        }


        [Authorize(Roles = Perfis.Gestao)]
        public IActionResult Create() => View(new Aluno());

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Perfis.Gestao)]
        public async Task<IActionResult> Create([Bind("Nome,Email,Telefone,Endereco,Turma,Nivel,Serie,Rm")] Aluno aluno)
        {
            if (await _context.Alunos.AnyAsync(a => a.Rm == aluno.Rm))
                ModelState.AddModelError(nameof(aluno.Rm), "Já existe um aluno com esse RM.");

            if (aluno.Nivel == NivelEnsino.Medio && aluno.Serie > 3)
                ModelState.AddModelError(nameof(aluno.Serie), "O Ensino Médio vai até o 3º ano.");

            if (!ModelState.IsValid) return View(aluno);

            _context.Add(aluno);
            await _context.SaveChangesAsync();
            TempData["Sucesso"] = "Aluno cadastrado.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = Perfis.Gestao)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var aluno = await _context.Alunos.FindAsync(id);
            return aluno == null ? NotFound() : View(aluno);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Perfis.Gestao)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Nome,Email,Telefone,Endereco,Turma,Nivel,Serie,Rm")] Aluno aluno)
        {
            if (id != aluno.Id) return NotFound();

            if (await _context.Alunos.AnyAsync(a => a.Rm == aluno.Rm && a.Id != aluno.Id))
                ModelState.AddModelError(nameof(aluno.Rm), "Já existe outro aluno com esse RM.");

            if (aluno.Nivel == NivelEnsino.Medio && aluno.Serie > 3)
                ModelState.AddModelError(nameof(aluno.Serie), "O Ensino Médio vai até o 3º ano.");

            if (!ModelState.IsValid) return View(aluno);

            try
            {
                _context.Update(aluno);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Alunos.AnyAsync(e => e.Id == id)) return NotFound();
                throw;
            }

            TempData["Sucesso"] = "Aluno atualizado.";
            return RedirectToAction(nameof(Index));
        }


        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var aluno = await _context.Alunos.FirstOrDefaultAsync(m => m.Id == id);
            return aluno == null ? NotFound() : View(aluno);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (await _context.Acessos.AnyAsync(a => a.AlunoId == id))
            {
                TempData["Erro"] = "Este aluno possui histórico de acessos e não pode ser excluído.";
                return RedirectToAction(nameof(Index));
            }

            var aluno = await _context.Alunos.FindAsync(id);
            if (aluno != null)
            {
                _context.Alunos.Remove(aluno);
                await _context.SaveChangesAsync();
                TempData["Sucesso"] = "Aluno excluído.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}