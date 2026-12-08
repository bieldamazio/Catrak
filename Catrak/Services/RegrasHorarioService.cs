using Catrak.Models;

namespace Catrak.Services
{
    public class RegrasHorarioService
    {
        public static readonly TimeSpan LimiteAtraso = new(7, 5, 0);
        public static readonly TimeSpan SaidaSenai = new(12, 30, 0);
        public static readonly TimeSpan LimiteRetornoSenai = new(13, 30, 0);

        private static readonly DayOfWeek[] TodosOsDias =
            { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        private static readonly Dictionary<int, DayOfWeek[]> DiasNormaisEM = new()
        {
            [1] = TodosOsDias,
            [2] = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday },
            [3] = new[] { DayOfWeek.Monday, DayOfWeek.Thursday, DayOfWeek.Friday },
        };

        private static readonly Dictionary<int, DayOfWeek[]> DiasSenaiEM = new()
        {
            [1] = Array.Empty<DayOfWeek>(),
            [2] = new[] { DayOfWeek.Wednesday, DayOfWeek.Friday },
            [3] = new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday },
        };

        public bool EhDiaSenai(Aluno aluno, DateTime data)
        {
            if (aluno.Nivel != NivelEnsino.Medio) return false;
            return DiasSenaiEM.TryGetValue(aluno.Serie, out var dias) && dias.Contains(data.DayOfWeek);
        }

        public bool EhDiaDeAula(Aluno aluno, DateTime data)
        {
            if (data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) return false;
            if (aluno.Nivel == NivelEnsino.Fundamental) return true;

            return (DiasNormaisEM.TryGetValue(aluno.Serie, out var n) && n.Contains(data.DayOfWeek))
                   || EhDiaSenai(aluno, data);
        }

        public string CalcularStatus(Aluno aluno, string tipo, DateTime dataHora, IEnumerable<Acesso> acessosDoDia)
        {
            var hora = dataHora.TimeOfDay;
            var jaEntrouHoje = acessosDoDia.Any(a => a.TipoMovimento == TipoMov.Entrada);

            if (tipo == TipoMov.Entrada)
            {
                if (!jaEntrouHoje)
                    return hora >= LimiteAtraso ? StatusAcesso.Atraso : StatusAcesso.Normal;

                var saiuAlmoco = acessosDoDia.Any(a => a.TipoMovimento == TipoMov.Saida);
                if (saiuAlmoco && EhDiaSenai(aluno, dataHora) && hora > LimiteRetornoSenai)
                    return StatusAcesso.RetornoAtrasado;
            }
            return StatusAcesso.Normal;
        }
    }
}