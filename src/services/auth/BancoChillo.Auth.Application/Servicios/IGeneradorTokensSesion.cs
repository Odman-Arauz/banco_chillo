namespace BancoChillo.Auth.Application.Servicios;

/// <summary>
/// Emite y valida tokens de desafío MFA (audiencia separada) y refresh tokens opacos con su hash SHA-256.
/// </summary>
public interface IGeneradorTokensSesion
{
    string GenerarTokenDesafioMfa(Guid usuarioId, string identificacion, DateTimeOffset ahora, out DateTimeOffset expiraEn);

    Guid? ValidarTokenDesafioMfa(string tokenDesafio);

    (string TokenPlano, string TokenHash) GenerarRefreshToken();

    string CalcularHashRefreshToken(string tokenPlano);
}
