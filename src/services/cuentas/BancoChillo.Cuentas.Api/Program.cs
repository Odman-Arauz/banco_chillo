using BancoChillo.BuildingBlocks.Infrastructure;
using BancoChillo.Cuentas.Application;
using BancoChillo.Cuentas.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AgregarBaseApi("Cuentas y Socios");
builder.Services.AgregarAplicacionCuentas();
builder.Services.AgregarInfraestructuraCuentas(builder.Configuration);

var app = builder.Build();

app.UsarBaseApi();

app.Run();

public partial class Program;
