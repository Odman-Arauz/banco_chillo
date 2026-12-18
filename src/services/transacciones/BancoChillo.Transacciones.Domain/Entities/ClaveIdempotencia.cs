using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Transacciones.Domain.Entities;

public sealed class ClaveIdempotencia
{
    private ClaveIdempotencia()
    {
        Endpoint = string.Empty;
        HashPeticion = string.Empty;
        CuerpoRespuesta = string.Empty;
    }

    public Guid Clave { get; private set; }
    public string Endpoint { get; private set; }
    public string HashPeticion { get; private set; }
    public int CodigoRespuesta { get; private set; }
    public string CuerpoRespuesta { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset ExpiraEn { get; private set; }

    public static ClaveIdempotencia Crear(
        Guid clave,
        string endpoint,
        string hashPeticion,
        int codigoRespuesta,
        string cuerpoRespuesta,
        DateTimeOffset ahora)
    {
        if (clave == Guid.Empty ||
            string.IsNullOrWhiteSpace(endpoint) ||
            hashPeticion.Length != 64 ||
            codigoRespuesta is < 100 or > 599 ||
            string.IsNullOrWhiteSpace(cuerpoRespuesta))
        {
            throw new ExcepcionDominio("Los datos de idempotencia no son válidos.");
        }

        return new ClaveIdempotencia
        {
            Clave = clave,
            Endpoint = endpoint,
            HashPeticion = hashPeticion,
            CodigoRespuesta = codigoRespuesta,
            CuerpoRespuesta = cuerpoRespuesta,
            CreadoEn = ahora,
            ExpiraEn = new DateTimeOffset(9999, 12, 31, 23, 59, 59, TimeSpan.Zero),
        };
    }
}
