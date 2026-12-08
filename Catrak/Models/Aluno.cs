using System.ComponentModel.DataAnnotations;

namespace Catrak.Models
{
    public enum NivelEnsino
    {
        [Display(Name = "Ensino Fundamental")] Fundamental = 1,
        [Display(Name = "Ensino Médio")] Medio = 2
    }

    public class Aluno
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Nome { get; set; } = string.Empty;

        [EmailAddress]
        public string? Email { get; set; }
        public string? Telefone { get; set; }
        public string? Endereco { get; set; }

        [Required, StringLength(60)]
        public string Turma { get; set; } = string.Empty;

        public NivelEnsino Nivel { get; set; } = NivelEnsino.Medio;

        [Range(1, 9, ErrorMessage = "Série inválida.")]
        public int Serie { get; set; } = 1;

        public int Rm { get; set; }

        public ICollection<Acesso> Acessos { get; set; } = new List<Acesso>();

        public string SerieDescricao =>
            Nivel == NivelEnsino.Fundamental ? $"{Serie}º ano EF" : $"{Serie}º ano EM";
    }
}