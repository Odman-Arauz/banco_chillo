using BancoChillo.Auditoria.Application;
using BancoChillo.Auditoria.Infrastructure;
using BancoChillo.BuildingBlocks.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AgregarBaseApi("Auditoría Inmutable");
builder.Services.AgregarAplicacionAuditoria();
builder.Services.AgregarInfraestructuraAuditoria(builder.Configuration);

var app = builder.Build();

app.UsarBaseApi();

app.Run();

public partial class Program;
