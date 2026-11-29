using CentroSenderos_2026_BD;
using CentroSenderos_2026_Repositorio.Repositorios;
using CentroSenderos_2026_Server.Components;
using CentroSenderos_2026_Server.Components.Account;
using CentroSenderos_2026_Servicio;
using CentroSenderos_2026_Servicio.ServiciosHttp;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using CentroSenderos_2026_Server.Seguridad;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using CentroSenderos_2026_Shared.DTO;

var builder = WebApplication.CreateBuilder(args);

// Configuración de HttpClient para el cliente Blazor
var apiBaseUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("ApiBaseUrl no está configurado.");

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped(sp =>
{
    var destino = new Uri(apiBaseUrl);
    var handler = new SesionApiHandler(
        sp.GetRequiredService<AuthenticationStateProvider>(),
        sp.GetRequiredService<IHttpContextAccessor>(),
        sp.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>(),
        destino);
    return new HttpClient(handler, disposeHandler: true) { BaseAddress = destino };
});

// Servicios generales
builder.Services.AddScoped<IHttpServicio, HttpServicio>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CentroSenderos-2026 API",
        Version = "v1",
        Description = "API de gestión",
    });
});

// Configuración de SignalR para permitir subida de archivos (evita que se corte la conexión)
builder.Services.Configure<Microsoft.AspNetCore.SignalR.HubOptions>(options =>
{
    options.MaximumReceiveMessageSize = 30 * 1024 * 1024; // 30 MB
});

// Configuración de base de datos
var strConn = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("La cadena de conexión no existe.");

builder.Services.AddHostedService<CentroSenderos_2026_Server.Turnos.CierreAutomaticoTurnos>();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(strConn));

// Repositorios
builder.Services.AddScoped<IProfesionalRepositorio, ProfesionalRepositorio>();
builder.Services.AddScoped<IPacienteRepositorio, PacienteRepositorio>();
builder.Services.AddScoped<ITipoObraSocialRepositorio, TipoObraSocialRepositorio>();
builder.Services.AddScoped<ITipoTurnoRepositorio, TipoTurnoRepositorio>();
builder.Services.AddScoped<ITipoPrestacionRepositorio, TipoPrestacionRepositorio>();
builder.Services.AddScoped<ITipoDiagnosticoRepositorio, TipoDiagnosticoRepositorio>();
builder.Services.AddScoped<ISocioRepositorio, SocioRepositorio>();
builder.Services.AddScoped<ITipoPlanillaRepositorio, TipoPlanillaRepositorio>();
builder.Services.AddScoped<ITipoAreaRepositorio, TipoAreaRepositorio>();
builder.Services.AddScoped<ITurnoRepositorio, TurnoRepositorio>();
builder.Services.AddScoped<ITipoConsultorioRepositorio, TipoConsultorioRepositorio>();
builder.Services.AddScoped<ITipoDocumentoRepositorio, TipoDocumentoRepositorio>();
builder.Services.AddScoped<ITipoGastoRepositorio, TipoGastoRepositorio>();
builder.Services.AddScoped<IGastoRepositorio, GastoRepositorio>();
builder.Services.AddScoped<IDocumentoRepositorio, DocumentoRepositorio>();
builder.Services.AddScoped<IReintegroSocioRepositorio,ReintegroSocioRepositorio>();
builder.Services.AddScoped<ILiquidacionRepositorio, LiquidacionRepositorio>();
builder.Services.AddScoped<IPlanillaRepositorio, PlanillaRepositorio>();

// Razor Components + Auth
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

// Configuración de Identity
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = IdentityConstants.ApplicationScheme;
    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
})
.AddIdentityCookies();

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<MiUsuario>(options =>
{
    options.Password.RequiredLength = RequisitosContrasena.Minimo;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireDigit = true;
    options.Password.RequireNonAlphanumeric = true;
    options.SignIn.RequireConfirmedAccount = false;
    options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders()
.AddErrorDescriber<ErroresIdentityEnEspanol>();

// Identity revalida la cuenta y reconstruye los roles en la siguiente solicitud.
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(options =>
{
    var validarIdentity = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        await validarIdentity(context);
        if (context.Principal?.Identity?.IsAuthenticated == true
            && !context.Principal.IsInRole("Socio") && !context.Principal.IsInRole("admin")
            && !context.Principal.IsInRole("Calendario") && !context.Principal.IsInRole("equipo")
            && !context.Principal.IsInRole("profesional"))
        {
            context.RejectPrincipal();
            context.ShouldRenew = false;
        }
    };
});

// Políticas de autorización
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("EsSocio", policy => policy.RequireRole("Socio"));
    options.AddPolicy("GestionaRolesPrivilegiados", policy => policy.RequireRole("Socio", "admin"));
    options.AddPolicy("EsAdmin", policy => policy.RequireRole("Socio", "admin", "Calendario"));
    options.AddPolicy("EsEquipo", policy => policy.RequireRole("Socio", "admin", "Calendario", "equipo"));
    options.AddPolicy("EsProfesional", policy => policy.RequireRole("Socio", "admin", "Calendario", "equipo", "profesional"));
});

builder.Services.AddSingleton<IEmailSender<MiUsuario>, IdentityNoOpEmailSender>();

var app = builder.Build();

// Pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseWebAssemblyDebugging();
    app.UseMigrationsEndPoint();
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "CentroSenderos-2026 API v1");
        c.RoutePrefix = "swagger";
    });
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// Conservar los estados HTTP de las API protegidas (401/403/404).
// Reejecutar un POST/PUT/DELETE en una página Razor puede convertirlos en 400/405.
//app.UseWhen(context =>
//    !context.Request.Path.StartsWithSegments("/api/paciente", StringComparison.OrdinalIgnoreCase)
//    && !context.Request.Path.StartsWithSegments("/api/profesional", StringComparison.OrdinalIgnoreCase),
//    paginas => paginas.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));

app.UseWhen(context =>
    !context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase),
    paginas => paginas.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(CentroSenderos_2026_Server.Client._Imports).Assembly);

// Controllers (incluye SeguridadController)
app.MapControllers();
app.MapAdditionalIdentityEndpoints();

app.Run();
