using BancoChillo.BuildingBlocks.Infrastructure;
using BancoChillo.Transacciones.Application;
using BancoChillo.Transacciones.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AgregarBaseApi("Transacciones y Transferencias");
builder.Services.AgregarAplicacionTransacciones();
builder.Services.AgregarInfraestructuraTransacciones(builder.Configuration);

var app = builder.Build();

app.UsarBaseApi();

app.Run();

public partial class Program;
