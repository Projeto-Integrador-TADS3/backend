namespace Services.Storage;

using System.Security.Cryptography;
using System.Text;
using Configuration;
using Microsoft.Extensions.Options;

/// <summary>
/// Assina as URLs dos arquivos do armazenamento local (HMAC-SHA256 sobre chave + validade), com a mesma
/// ideia das URLs pré-assinadas do S3: quem tem o link vê o arquivo até o prazo, sem enviar token.
/// Usa o segredo do JWT com um prefixo próprio, então uma assinatura de arquivo nunca vale como token.
/// </summary>
public class LocalFileSigner
{
    private const string Purpose = "easy-local-file-v1";
    private readonly byte[] _secret;

    public LocalFileSigner(IOptions<JwtSettings> jwt)
    {
        var secret = jwt.Value.SecretKey;
        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException("JwtSettings:SecretKey é obrigatório para assinar URLs de arquivos.");
        _secret = Encoding.UTF8.GetBytes(secret);
    }

    public string Sign(string key, long expiresAtUnix)
    {
        var mac = HMACSHA256.HashData(_secret, Encoding.UTF8.GetBytes($"{Purpose}|{key}|{expiresAtUnix}"));
        return Convert.ToBase64String(mac).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public bool Verify(string key, long expiresAtUnix, string? signature, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(signature) || expiresAtUnix < now.ToUnixTimeSeconds())
            return false;

        var expected = Encoding.ASCII.GetBytes(Sign(key, expiresAtUnix));
        var provided = Encoding.ASCII.GetBytes(signature);
        return CryptographicOperations.FixedTimeEquals(expected, provided);
    }
}
