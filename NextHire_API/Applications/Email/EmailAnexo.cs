namespace NextHire_API.Applications.Email
{
    public class EmailAnexo
    {
        public string Nome { get; set; } = null!;

        public byte[] Conteudo { get; set; } = Array.Empty<byte>();

        public string ContentType { get; set; } = "application/octet-stream";
    }
}
