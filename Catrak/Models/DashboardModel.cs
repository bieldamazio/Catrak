namespace Catrak.Models
{
    public class DashboardModel
    {
        public int AlunosPresentes { get; set; }
        public int AlunosEntraramHoje { get; set; }
        public int AlunosAtrasados { get; set; }
        public int FuncionariosPresentes { get; set; }
        public int TotalAlunosCadastrados { get; set; }
        public int RefeicoesEstimadas { get; set; }
        public int Ausentes => TotalAlunosCadastrados - AlunosEntraramHoje;

        public List<ResumoTurma> PorTurma { get; set; } = new();
        public List<string> NomesAtrasados { get; set; } = new();
        public DateTime AtualizadoEm { get; set; } = DateTime.Now;
    }

    public class ResumoTurma
    {
        public string Turma { get; set; } = string.Empty;
        public int Total { get; set; }
        public int Presentes { get; set; }
        public int Atrasados { get; set; }
    }
}