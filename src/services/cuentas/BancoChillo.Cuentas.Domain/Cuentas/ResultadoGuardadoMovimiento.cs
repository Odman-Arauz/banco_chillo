namespace BancoChillo.Cuentas.Domain.Cuentas;

public enum ResultadoGuardadoMovimiento
{
    Guardado,
    ConflictoConcurrencia,
    OperacionDuplicada,
}
