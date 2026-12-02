using Data;
using Microsoft.EntityFrameworkCore;
using MediatR;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using Configuration;
using Services;
using Utils;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Amazon;
using Amazon.Extensions.NETCore.Setup;
using Amazon.S3;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = Utils.ValidationErrorResponse.Build);

Utils.MoneySerialization.AssertDtosClassified(typeof(Program).Assembly);
builder.Services.AddOptions<Microsoft.AspNetCore.Mvc.JsonOptions>()
    .Configure<IHttpContextAccessor>((options, accessor) =>
        options.JsonSerializerOptions.TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver
        {
            Modifiers = { Utils.MoneySerialization.HideMoneyFor(accessor) }
        });
builder.Services.AddEndpointsApiExplorer();

// Configuração do Swagger/OpenAPI
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Backend TADS3 API",
        Version = "v1",
        Description = "API do Projeto Integrador TADS3",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "TADS3 Team",
            Email = "contato@tads3.com"
        },
        License = new Microsoft.OpenApi.Models.OpenApiLicense
        {
            Name = "MIT",
            Url = new Uri("https://opensource.org/licenses/MIT")
        }
    });

    // Adicionar comentários XML para documentação
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    // Documentação de autenticação JWT no Swagger
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\""
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] { }
        }
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 41)), mySqlOptions =>
    {
        mySqlOptions.EnableRetryOnFailure();
    }));

builder.Services.AddMediatR(typeof(Program).Assembly);

// Armazenamento de arquivos: S3 (padrão, produção) ou disco local (desenvolvimento, sem AWS).
builder.Services.Configure<Configuration.AwsSettings>(builder.Configuration.GetSection("Aws"));
builder.Services.Configure<Configuration.StorageSettings>(builder.Configuration.GetSection("Storage"));

var storageProvider = builder.Configuration["Storage:Provider"] ?? Configuration.StorageSettings.ProviderS3;
if (storageProvider.Equals(Configuration.StorageSettings.ProviderLocal, StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<Services.Storage.LocalFileSigner>();
    builder.Services.AddScoped<Services.Storage.LocalStorageService>();
    builder.Services.AddScoped<Services.Storage.IS3StorageService>(sp => sp.GetRequiredService<Services.Storage.LocalStorageService>());
}
else if (storageProvider.Equals(Configuration.StorageSettings.ProviderS3, StringComparison.OrdinalIgnoreCase))
{
    var awsRegion = builder.Configuration["Aws:Region"] ?? "us-east-1";
    builder.Services.AddDefaultAWSOptions(new AWSOptions
    {
        Region = RegionEndpoint.GetBySystemName(awsRegion)
    });
    builder.Services.AddAWSService<IAmazonS3>();
    builder.Services.AddScoped<Services.Storage.IS3StorageService, Services.Storage.S3StorageService>();
}
else
{
    throw new InvalidOperationException(
        $"Storage:Provider '{storageProvider}' inválido. Use '{Configuration.StorageSettings.ProviderS3}' ou '{Configuration.StorageSettings.ProviderLocal}'.");
}

// Configuração JWT
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
builder.Services.Configure<JwtSettings>(jwtSettings);

var secretKey = jwtSettings.GetValue<string>("SecretKey") 
    ?? throw new InvalidOperationException("JwtSettings:SecretKey is not configured");

var key = Encoding.ASCII.GetBytes(secretKey);

// Adicionar autenticação JWT
builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.GetValue<string>("Issuer"),
            ValidateAudience = true,
            ValidAudience = jwtSettings.GetValue<string>("Audience"),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        // SignalR (WebSocket) não envia header Authorization: o token vem na query string.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken)
                    && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddScoped<ProposalShareLinks>();

// Registrar serviços de autenticação
builder.Services.AddScoped<PasswordHasher>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProposalCodeGenerator>();
builder.Services.AddScoped<ProposalNotifier>();
builder.Services.AddScoped<ProposalEditLocks>();
builder.Services.AddScoped<ProposalService>();
builder.Services.AddScoped<ProposalDocumentSettingsService>();
builder.Services.AddScoped<ProposalDocumentService>();
builder.Services.AddScoped<EquipmentCatalog>();
builder.Services.AddScoped<RoleDashboardService>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<Services.Analytics.AnalyticsCache>();
builder.Services.AddScoped<Services.Analytics.AnalyticsService>();
builder.Services.AddExceptionHandler<Utils.ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        var allowedOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? string.Empty)
            .Split(';', ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins);
        }
        else
        {
            policy.AllowAnyOrigin();
        }

        policy.AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Only attempt relational migrations when running with a relational provider
    var providerName = context.Database.ProviderName ?? string.Empty;
    var isRelationalProvider = providerName.Contains("mysql", StringComparison.OrdinalIgnoreCase)
                            || providerName.Contains("microsoft.entityframeworkcore.sqlserver", StringComparison.OrdinalIgnoreCase)
                            || providerName.Contains("postgresql", StringComparison.OrdinalIgnoreCase)
                            || providerName.Contains("npgsql", StringComparison.OrdinalIgnoreCase)
                            || providerName.Contains("pomelo", StringComparison.OrdinalIgnoreCase);

    if (isRelationalProvider)
    {
        var maxRetries = 10;
        var delay = TimeSpan.FromSeconds(3);
        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await context.Database.MigrateAsync();
                await VersionBackfill.RunAsync(context);
                break;
            }
            catch (Exception ex)
            {
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
                logger.LogWarning(ex, "Attempt {Attempt} - could not apply migrations yet, retrying in {Delay}s", attempt, delay.TotalSeconds);
                if (attempt == maxRetries)
                {
                    logger.LogError(ex, "Could not apply migrations after {MaxRetries} attempts", maxRetries);
                    throw;
                }
                await Task.Delay(delay);
                delay = delay * 2;
            }
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DefaultModelsExpandDepth(2);
        options.DefaultModelExpandDepth(2);
        options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.List);
        options.DisplayRequestDuration();
    });
}
// Para ativar Swagger em produção, descomente as linhas abaixo:
// else
// {
//     app.UseSwagger();
//     app.UseSwaggerUI(options =>
//     {
//         options.SwaggerEndpoint("/swagger/v1/swagger.json", "Backend TADS3 API v1");
//         options.RoutePrefix = "api-docs";
//     });
// }

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseExceptionHandler();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<Hubs.ProposalsHub>(Hubs.ProposalsHub.Route);

app.Run();
