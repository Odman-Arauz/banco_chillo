using BancoChillo.BuildingBlocks.Infrastructure;
using BancoChillo.Cajeros.Api.ManejoErrores;
using BancoChillo.Cajeros.Application;
using BancoChillo.Cajeros.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddExceptionHandler<ManejadorExcepcionesCajeros>();
builder.AgregarBaseApi("Cajeros y Ventanilla");
builder.Services.AgregarAplicacionCajeros();
builder.Services.AgregarInfraestructuraCajeros(builder.Configuration);

var app = builder.Build();

app.UsarBaseApi();

app.Run();

// Necesario para pruebas de integración con WebApplicationFactory.
public partial class Program;
