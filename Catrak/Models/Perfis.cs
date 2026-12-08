namespace Catrak.Models
{
    public static class Perfis
    {
        public const string Direcao = "Direcao";
        public const string Secretaria = "Secretaria";
        public const string Portaria = "Portaria";

        public const string Gestao = Direcao + "," + Secretaria;
        public const string Todos = Direcao + "," + Secretaria + "," + Portaria;
    }
}