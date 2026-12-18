namespace BancoChillo.Auditoria.Application.Registros.Comandos;

public static class MapeadorTipoOperacion
{
    public static string? Mapear(string routingKey) => routingKey switch
    {
        "auth.sesion.iniciada" => "LOGIN",
        "cajeros.caja.abierta" => "APERTURA_CAJA",
        "cajeros.caja.cerrada" => "CIERRE_CAJA",
        "cajeros.deposito.registrado" => "DEPOSITO",
        "cajeros.retiro.registrado" => "RETIRO",
        "transacciones.transferencia.completada" => "TRANSFERENCIA",
        _ => null,
    };
}
