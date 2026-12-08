// Models/Acesso.cs
using Catrak.Models;

namespace Catrak.Models
{
    public class Acesso
    {
        public int Id { get; set; }

        public int? AlunoId { get; set; }
        public Aluno? Aluno { get; set; }

        public int? FuncionarioId { get; set; }
        public Funcionario? Funcionario { get; set; }

        public DateTime DataHora { get; set; } = DateTime.Now;
        public string TipoMovimento { get; set; } = TipoMov.Entrada;
        public string Status { get; set; } = StatusAcesso.Normal;
        public string Origem { get; set; } = "Manual";

        public string? RegistradoPorId { get; set; }
        public string? Observacao { get; set; }
    }
}