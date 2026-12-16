namespace BancoChillo.Auth.Application.Servicios;

/// <summary>
/// Cifra y descifra secretos sensibles almacenados en base de datos (ej. semillas TOTP).
/// </summary>
public interface ICifradorSecretos
{
    string Cifrar(string textoPlano);

    string Descifrar(string textoCifrado);
}
