using System.Security.Claims;
using Catrak.Data;
using Catrak.Models;
using Catrak.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Catrak.Controllers
{
    [Authorize(Roles = Perfis.Todos)]
    public class AcessosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RegrasHorarioService _regras;

        public AcessosController(ApplicationDbContext context, RegrasHorarioService regras)
        {
            _context = context;
            _regras = regras;
        }

        public async Task<IActionResult> Index(DateTime? data, string? turma, string? status, string? busca)
        {
            var dia = (data ?? DateTime.Today).Date;

            var query = _context.Acessos
                .Include(a => a.Aluno)
                .Include(a => a.Funcionario)
                .Where(a => a.DataHora >= dia && a.DataHora < dia.AddDays(1));

            if (!string.IsNullOrWhiteSpace(turma))
                query = query.Where(a => a.Aluno != null && a.Aluno.Turma == turma);
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(a => a.Status == status);
            if (!string.IsNullOrWhiteSpace(busca))
                query = query.Where(a => (a.Aluno != null && a.Aluno.Nome.Contains(busca))
                                      || (a.Funcionario != null && a.Funcionario.Nome.Contains(busca)));

            ViewBag.Data = dia;
            ViewBag.Turmas = await _context.Alunos.Select(a => a.Turma).Distinct().OrderBy(t => t).ToListAsync();
            return View(await query.OrderByDescending(a => a.DataHora).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var acesso = await _context.Acessos
                .Include(a => a.Aluno)
                .Include(a => a.Funcionario)
                .FirstOrDefaultAsync(m => m.Id == id);

            return acesso == null ? NotFound() : View(acesso);
        }

        public async Task<IActionResult> Alertas()
        {
            var agora = DateTime.Now;
            var hoje = agora.Date;

            var atrasos = await _context.Acessos
                .Include(a => a.Aluno)
                .Where(a => a.DataHora >= hoje && a.Status == StatusAcesso.Atraso)
                .OrderBy(a => a.DataHora)
                .ToListAsync();

            var pendentesRetorno = new List<Aluno>();
            if (agora.TimeOfDay > RegrasHorarioService.LimiteRetornoSenai)
            {
                var acessosHoje = await _context.Acessos
                    .Include(a => a.Aluno)
                    .Where(a => a.DataHora >= hoje && a.AlunoId != null)
                    .ToListAsync();

                pendentesRetorno = acessosHoje
                    .GroupBy(a => a.AlunoId)
                    .Where(g => g.First().Aluno != null
                             && _regras.EhDiaSenai(g.First().Aluno!, agora)
                             && g.OrderBy(x => x.DataHora).Last().TipoMovimento == TipoMov.Saida)
                    .Select(g => g.First().Aluno!)
                    .ToList();
            }

            ViewBag.PendentesRetorno = pendentesRetorno;
            return View(atrasos);
        }

        public async Task<IActionResult> Create()
        {
            await CarregarListas();
            return View(new Acesso { TipoMovimento = TipoMov.Entrada });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AlunoId,FuncionarioId,TipoMovimento,Observacao")] Acesso acesso)
        {
            if ((acesso.AlunoId == null) == (acesso.FuncionarioId == null))
                ModelState.AddModelError("", "Selecione um aluno ou um funcionário (apenas um).");

            if (acesso.TipoMovimento != TipoMov.Entrada && acesso.TipoMovimento != TipoMov.Saida)
                ModelState.AddModelError(nameof(acesso.TipoMovimento), "Tipo de movimento inválido.");

            if (!ModelState.IsValid)
            {
                await CarregarListas();
                return View(acesso);
            }

            acesso.DataHora = DateTime.Now;
            acesso.Origem = "Manual";
            acesso.RegistradoPorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            acesso.Status = StatusAcesso.Normal;

            if (acesso.AlunoId != null)
            {
                var aluno = await _context.Alunos.FindAsync(acesso.AlunoId);
                if (aluno == null) return NotFound();

                var hoje = acesso.DataHora.Date;
                var acessosDoDia = await _context.Acessos
                    .Where(a => a.AlunoId == aluno.Id && a.DataHora >= hoje)
                    .ToListAsync();

                acesso.Status = _regras.CalcularStatus(aluno, acesso.TipoMovimento, acesso.DataHora, acessosDoDia);

                if (!_regras.EhDiaDeAula(aluno, acesso.DataHora))
                    TempData["Aviso"] = $"{aluno.Nome} não tem aula hoje, confira com a secretaria.";

                if (acesso.Status == StatusAcesso.Atraso)
                    TempData["Alerta"] = $"ATRASO: {aluno.Nome} ({aluno.Turma}) chegou às {acesso.DataHora:HH:mm}.";
                else if (acesso.Status == StatusAcesso.RetornoAtrasado)
                    TempData["Alerta"] = $"RETORNO ATRASADO: {aluno.Nome} ({aluno.Turma}) voltou do Senai às {acesso.DataHora:HH:mm}.";
            }

            _context.Add(acesso);
            await _context.SaveChangesAsync();

            TempData["Sucesso"] = "Acesso registrado.";
            return RedirectToAction(nameof(Create));
        }

        public IActionResult Leitor()
        {
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarQr([FromForm] int rm)
        {
            var agora = DateTime.Now;
            var hoje = agora.Date;

            var aluno = await _context.Alunos.FirstOrDefaultAsync(a => a.Rm == rm);
            var funcionario = aluno == null
                ? await _context.Funcionarios.FirstOrDefaultAsync(f => f.Rf == rm)
                : null;

            if (aluno == null && funcionario == null)
                return Json(new { ok = false, mensagem = $"Código {rm} não encontrado." });

            var acessosDoDia = await _context.Acessos
                .Where(a => a.DataHora >= hoje &&
                            (aluno != null ? a.AlunoId == aluno.Id : a.FuncionarioId == funcionario!.Id))
                .OrderBy(a => a.DataHora)
                .ToListAsync();

            var tipo = acessosDoDia.LastOrDefault()?.TipoMovimento == TipoMov.Entrada
                ? TipoMov.Saida
                : TipoMov.Entrada;

            var acesso = new Acesso
            {
                AlunoId = aluno?.Id,
                FuncionarioId = funcionario?.Id,
                DataHora = agora,
                TipoMovimento = tipo,
                Origem = "QRCode",
                RegistradoPorId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                Status = aluno != null
                    ? _regras.CalcularStatus(aluno, tipo, agora, acessosDoDia)
                    : StatusAcesso.Normal
            };

            _context.Add(acesso);
            await _context.SaveChangesAsync();

            var nome = aluno?.Nome ?? funcionario!.Nome;
            var alerta = acesso.Status == StatusAcesso.Atraso || acesso.Status == StatusAcesso.RetornoAtrasado;
            var semAula = aluno != null && !_regras.EhDiaDeAula(aluno, agora);

            return Json(new
            {
                ok = true,
                alerta = alerta || semAula,
                mensagem = $"{tipo}: {nome} às {agora:HH:mm}"
                         + (acesso.Status == StatusAcesso.Atraso ? " (ATRASO)" : "")
                         + (acesso.Status == StatusAcesso.RetornoAtrasado ? " (RETORNO ATRASADO)" : "")
                         + (semAula ? " — não tem aula hoje, confira com a secretaria" : "")
            });
        }

        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var acesso = await _context.Acessos
                .Include(a => a.Aluno).Include(a => a.Funcionario)
                .FirstOrDefaultAsync(a => a.Id == id);

            return acesso == null ? NotFound() : View(acesso);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> Edit(int id, string status, string? observacao)
        {
            var acesso = await _context.Acessos.FindAsync(id);
            if (acesso == null) return NotFound();

            acesso.Status = status;
            acesso.Observacao = observacao;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var acesso = await _context.Acessos
                .Include(a => a.Aluno).Include(a => a.Funcionario)
                .FirstOrDefaultAsync(m => m.Id == id);

            return acesso == null ? NotFound() : View(acesso);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        [Authorize(Roles = Perfis.Direcao)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var acesso = await _context.Acessos.FindAsync(id);
            if (acesso != null)
            {
                _context.Acessos.Remove(acesso);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task CarregarListas()
        {
            ViewBag.Alunos = new SelectList(await _context.Alunos.OrderBy(a => a.Nome).ToListAsync(), "Id", "Nome");
            ViewBag.Funcionarios = new SelectList(await _context.Funcionarios.OrderBy(f => f.Nome).ToListAsync(), "Id", "Nome");
        }
    }
}