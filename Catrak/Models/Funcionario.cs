namespace Catrak.Models
{
    public class Funcionario
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public string Email { get; set; }
        public string Telefone { get; set; }
        public string Endereco { get; set; }
        public string Cargo { get; set; }
        public int Rf { get; set; }

        public ICollection<Acesso> Acessos { get; set; }
    }
}
