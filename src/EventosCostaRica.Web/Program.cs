using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using EventosCostaRica.Application;
using EventosCostaRica.Application.Comun;
using EventosCostaRica.Infrastructure;
using EventosCostaRica.Infrastructure.Semilla;
using EventosCostaRica.Web.Filtros;
using EventosCostaRica.Web.Infraestructura;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AgregarApplication(builder.Configuration["AutoMapper:LicenseKey"], typeof(EventosCostaRica.Infrastructure.DependencyInjection).Assembly);
builder.Services.AgregarInfrastructure(builder.Configuration, builder.Environment);

builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.Filters.Add<FiltroCambioContrasenaObligatorio>();
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Politicas.SoloAdministrador, p => p.RequireAuthenticatedUser().RequireRole(Roles.Administrador))
    .AddPolicy(Politicas.UsuarioAutenticado, p => p.RequireAuthenticatedUser());

// Mostrar tildes y ñ sin convertirlas en entidades HTML.
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));

builder.Services.AddExceptionHandler<ManejadorExcepcionesGlobal>();
builder.Services.AddProblemDetails();

var cultura = new CultureInfo("es-CR");
builder.Services.Configure<RequestLocalizationOptions>(o =>
{
    o.DefaultRequestCulture = new RequestCulture(cultura);
    o.SupportedCultures = [cultura];
    o.SupportedUICultures = [cultura];
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePagesWithReExecute("/error/{0}");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();
app.MapControllerRoute(name: "default", pattern: "{controller=Cartelera}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.InicializarBaseDatosAsync();
await app.RunAsync();

/// <summary>Punto de entrada; parcial para exponerlo a WebApplicationFactory en las pruebas.</summary>
public partial class Program;
