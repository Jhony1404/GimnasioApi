using System.Reflection;
using System.Text;
using System.Text.Json;
using GimnasioApi.Data;
using GimnasioApi.Middleware;
using GimnasioApi.Repositories;
using GimnasioApi.Security;
using GimnasioApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ------------------------------------------------------------------
// 1) Persistencia: EF Core + SQL Server
// ------------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("GimnasioDb")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:GimnasioDb'.");

builder.Services.AddDbContext<GimnasioDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(3)));

// Repositorios
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISocioRepository, SocioRepository>();
builder.Services.AddScoped<IEntrenadorRepository, EntrenadorRepository>();
builder.Services.AddScoped<IMembresiaRepository, MembresiaRepository>();
builder.Services.AddScoped<IAsistenciaRepository, AsistenciaRepository>();
builder.Services.AddScoped<IRutinaRepository, RutinaRepository>();

// Servicios de negocio
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccesoService, AccesoService>();
builder.Services.AddScoped<ISocioService, SocioService>();
builder.Services.AddScoped<IEntrenadorService, EntrenadorService>();
builder.Services.AddScoped<IMembresiaService, MembresiaService>();
builder.Services.AddScoped<IAsistenciaService, AsistenciaService>();
builder.Services.AddScoped<IRutinaService, RutinaService>();
builder.Services.AddScoped<IEjercicioService, EjercicioService>();

// ------------------------------------------------------------------
// 2) Seguridad: JWT (autenticación sin estado) + roles
// ------------------------------------------------------------------
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
          ?? throw new InvalidOperationException("Falta la sección 'Jwt' en appsettings.json.");
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException("Jwt:Key debe tener al menos 32 caracteres (256 bits) para HS256.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // conservar nombres cortos: sub, role, unique_name...
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = CustomClaims.UserName,
            RoleClaimType = CustomClaims.Role
        };

        // Respuestas 401/403 con el mismo formato ProblemDetails que el resto de errores.
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                var detalle = context.AuthenticateFailure is SecurityTokenExpiredException
                    ? "El token ha expirado. Inicie sesión nuevamente."
                    : "Debe enviar un token JWT válido en el encabezado Authorization: Bearer {token}.";
                await EscribirProblemaAsync(context.HttpContext, StatusCodes.Status401Unauthorized, "No autenticado", detalle);
            },
            OnForbidden = async context =>
            {
                await EscribirProblemaAsync(context.HttpContext, StatusCodes.Status403Forbidden, "Acceso denegado",
                    "Su rol no tiene permiso para acceder a este recurso.");
            }
        };
    });

builder.Services.AddAuthorization();

// ------------------------------------------------------------------
// 3) API REST: controladores, validación centralizada, Swagger, CORS
// ------------------------------------------------------------------
builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Errores de validación (DataAnnotations) con formato ProblemDetails uniforme.
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Error de validación",
                Detail = "Uno o más campos no son válidos. Revise 'errors'.",
                Instance = context.HttpContext.Request.Path
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Gimnasio API",
        Version = "v1",
        Description = "API RESTful para gestión de socios, entrenadores, membresías, asistencias y rutinas. " +
                      "Use POST /api/auth/login y luego el botón Authorize con el token."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegue solo el token (sin la palabra Bearer)."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });

    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xml)) c.IncludeXmlComments(xml);
});

builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ------------------------------------------------------------------
// Pipeline HTTP
// ------------------------------------------------------------------
app.UseMiddleware<ExceptionHandlingMiddleware>(); // primero: captura errores de todo lo demás

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.DocumentTitle = "Gimnasio API");
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

if (app.Configuration.GetValue<bool>("Seed:Enabled"))
    await DataSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);

app.Run();

static Task EscribirProblemaAsync(HttpContext http, int status, string title, string detail)
{
    var problem = new ProblemDetails
    {
        Status = status,
        Title = title,
        Detail = detail,
        Instance = http.Request.Path
    };
    problem.Extensions["traceId"] = http.TraceIdentifier;
    http.Response.StatusCode = status;
    return http.Response.WriteAsJsonAsync(problem, (JsonSerializerOptions?)null, "application/problem+json");
}
