using BancoChillo.Auth.Application;
using BancoChillo.Auth.Infrastructure;
using BancoChillo.BuildingBlocks.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AgregarBaseApi("Autenticación y Seguridad");
builder.Services.AgregarAplicacionAuth();
builder.Services.AgregarInfraestructuraAuth(builder.Configuration);

var app = builder.Build();

app.UsarBaseApi();

app.Run();

// Necesario para pruebas de integración con WebApplicationFactory.
public partial class Program;
