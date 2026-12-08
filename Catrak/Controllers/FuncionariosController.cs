using Catrak.Data;
using Catrak.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catrak.Controllers
{
    [Authorize(Roles = Perfis.Gestao)]
    public class FuncionariosController : Controller
    {
        private readonly ApplicationDbContext _context;
        public FuncionariosController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index(string busca)
        {
            var query = _context.Funcionarios.AsQueryable();
            if (!string.IsNullOrWhiteSpace(busca))
                query = query.Where(f => f.Nome.Contains(busca) || f.Rf.ToString() == busca);

            return View(await query.OrderBy(f => f.Nome).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var funcionario = await _context.Funcionarios
                .Include(f => f.Acessos.OrderByDescending(x => x.DataHora).Take(30))
                .FirstOrDefaultAsync(m => m.Id == id);

            return funcionario == null ? NotFound() : View(funcionario);
        }


        [Authorize(Roles = Perfis.Direcao)]
        public IActionResult Create() => View();

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> Create([Bind("Nome,Email,Telefone,Endereco,Cargo,Rf")] Funcionario funcionario)
        {
            if (await _context.Funcionarios.AnyAsync(f => f.Rf == funcionario.Rf))
                ModelState.AddModelError(nameof(funcionario.Rf), "Já existe um funcionário com esse RF.");

            if (!ModelState.IsValid) return View(funcionario);

            _context.Add(funcionario);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var funcionario = await _context.Funcionarios.FindAsync(id);
            return funcionario == null ? NotFound() : View(funcionario);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Nome,Email,Telefone,Endereco,Cargo,Rf")] Funcionario funcionario)
        {
            if (id != funcionario.Id) return NotFound();

            if (await _context.Funcionarios.AnyAsync(f => f.Rf == funcionario.Rf && f.Id != funcionario.Id))
                ModelState.AddModelError(nameof(funcionario.Rf), "Já existe outro funcionário com esse RF.");

            if (!ModelState.IsValid) return View(funcionario);

            try
            {
                _context.Update(funcionario);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Funcionarios.AnyAsync(e => e.Id == id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var funcionario = await _context.Funcionarios.FirstOrDefaultAsync(m => m.Id == id);
            return funcionario == null ? NotFound() : View(funcionario);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (await _context.Acessos.AnyAsync(a => a.FuncionarioId == id))
            {
                TempData["Erro"] = "Este funcionário possui histórico de acessos e não pode ser excluído.";
                return RedirectToAction(nameof(Index));
            }

            var funcionario = await _context.Funcionarios.FindAsync(id);
            if (funcionario != null)
            {
                _context.Funcionarios.Remove(funcionario);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}