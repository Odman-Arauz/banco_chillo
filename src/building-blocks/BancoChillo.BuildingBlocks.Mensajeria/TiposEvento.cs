namespace BancoChillo.BuildingBlocks.Mensajeria;

/// <summary>
/// Routing keys de los eventos. Formato: &lt;servicio&gt;.&lt;entidad&gt;.&lt;acción&gt;.
/// Para agregar uno nuevo, propónlo primero en el Issue #45 (es un contrato entre servicios).
/// </summary>
public static class TiposEvento
{
    /// <summary>Exchange tipo topic y durable donde se publican todos los eventos.</summary>
    public const string Exchange = "banco_chillo.eventos";

    // Auth (Odman)
    public const string SesionIniciada = "auth.sesion.iniciada";

    // Cajeros (Jostin, Josué, Mateo)
    public const string CajaAbierta = "cajeros.caja.abierta";
    public const string DepositoRegistrado = "cajeros.deposito.registrado";
    public const string RetiroRegistrado = "cajeros.retiro.registrado";
    public const string CajaCerrada = "cajeros.caja.cerrada";

    // Transacciones (Mathias)
    public const string TransferenciaCompletada = "transacciones.transferencia.completada";
}
