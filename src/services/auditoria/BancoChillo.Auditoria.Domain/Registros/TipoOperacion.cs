namespace BancoChillo.Auditoria.Domain.Registros;

/// <summary>
/// Valores permitidos para auditoria_bc.bitacora_operaciones.tipo_operacion según SPEC-0009.
/// </summary>
public static class TipoOperacion
{
    public const string AperturaCaja = "APERTURA_CAJA";
    public const string Deposito = "DEPOSITO";
    public const string Retiro = "RETIRO";
    public const string Transferencia = "TRANSFERENCIA";
    public const string Login = "LOGIN";
    public const string CierreCaja = "CIERRE_CAJA";
    public const string Reverso = "REVERSO";
    public const string SolicitudCredito = "SOLICITUD_CREDITO";
    public const string GestionUsuario = "GESTION_USUARIO";

    public static readonly IReadOnlySet<string> Todos = new HashSet<string>(StringComparer.Ordinal)
    {
        AperturaCaja,
        Deposito,
        Retiro,
        Transferencia,
        Login,
        CierreCaja,
        Reverso,
        SolicitudCredito,
        GestionUsuario,
    };

    public static bool EsValido(string? tipo) =>
        !string.IsNullOrWhiteSpace(tipo) && Todos.Contains(Normalizar(tipo));

    public static string Normalizar(string tipo) => tipo.Trim().ToUpperInvariant();
}
