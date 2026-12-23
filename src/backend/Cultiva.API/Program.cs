using Cultiva.API.Application.Services;
using Cultiva.API.Application.Services.RedesSociais;
using Cultiva.API.Application.Services.Studio;
using Cultiva.API.Application.Services.Viagens;
using Cultiva.API.Application.Services.Youtube;
using Cultiva.API.Infrastructure.Auth;
using Cultiva.API.Infrastructure.Data.Context;
using Cultiva.API.Infrastructure.ExternalServices.Importacao;
using Cultiva.API.Infrastructure.ExternalServices.OpenAi;
using Cultiva.API.Infrastructure.ExternalServices.Youtube;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi; // Necessário para os tipos OpenApi.Models
using Serilog;
using System.Net;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ─── Logging com Serilog ─────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/cultiva-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// ─── Banco de Dados ──────────────────────────────────────────────────────────
builder.Services.AddDbContext<CultivaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ─── Autenticação JWT ────────────────────────────────────────────────────────
// Lemos a SecretKey agora para falhar logo na inicialização se não estiver configurada,
// em vez de falhar silenciosamente na primeira requisição.
var secretKey = builder.Configuration["Jwt:SecretKey"] ?? throw new InvalidOperationException("Jwt:SecretKey não configurada.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        // ClockSkew zero: o token expira exatamente no horário configurado,
        // sem a tolerância de 5 minutos que o ASP.NET Core aplica por padrão.
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>();
            logger.LogWarning(
                "Falha na validação do JWT: {Erro}", context.Exception.Message);
            return Task.CompletedTask;
        },
        // Além da assinatura e da validade, confere no banco se o usuário continua ativo
        // e se o token é da versão atual. Ao sair (logout), ao ser desativado ou ao mudar
        // de perfil, a versão do usuário aumenta e os tokens antigos são recusados.
        OnTokenValidated = async context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>();
            var db = context.HttpContext.RequestServices
                .GetRequiredService<CultivaDbContext>();

            var principal = context.Principal;
            var idTexto = principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                       ?? principal?.FindFirst("sub")?.Value;
            var versaoTexto = principal?.FindFirst(JwtTokenService.ClaimVersaoToken)?.Value;

            if (!Guid.TryParse(idTexto, out var usuarioId) || !int.TryParse(versaoTexto, out var versao))
            {
                context.Fail("Token sem identificação ou versão.");
                return;
            }

            var usuario = await db.Usuarios
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(u => u.Id == usuarioId)
                .Select(u => new { u.Ativo, u.VersaoToken })
                .FirstOrDefaultAsync();

            if (usuario is null || !usuario.Ativo || usuario.VersaoToken != versao)
            {
                logger.LogInformation("Token recusado (sessão encerrada ou usuário desativado): {UsuarioId}", usuarioId);
                context.Fail("Sessão encerrada.");
            }
        }
    };
});

// ─── Políticas de Autorização ────────────────────────────────────────────────
// Além do [Authorize(Roles = "...")] simples, você pode usar políticas nomeadas
// com [Authorize(Policy = "GestorOuSuperior")] nos controllers.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApenasAdministrador", policy => policy.RequireRole("Administrador"));

    options.AddPolicy("GestorOuSuperior", policy => policy.RequireRole("Administrador", "Gestor"));

    options.AddPolicy("ProdutorOuSuperior", policy => policy.RequireRole("Administrador", "Gestor", "Produtor"));
});

// ─── Serviços da Aplicação ───────────────────────────────────────────────────
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<AutenticacaoService>();
builder.Services.AddScoped<EmpresaService>();
builder.Services.AddScoped<ProjetoService>();
builder.Services.AddScoped<AcessoProjetoService>();
builder.Services.AddScoped<GestaoUsuarioService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<PostagemRedeSocialService>();
builder.Services.AddScoped<ViagemService>();

// ─── IA (OpenAI) da Gestão de Viagens ────────────────────────────────────────
// Chave: dotnet user-secrets set "OpenAI:ApiKey" "sk-..."  (servidor: variável OpenAI__ApiKey)
builder.Services.Configure<OpenAiOptions>(builder.Configuration.GetSection(OpenAiOptions.Secao));
builder.Services.AddHttpClient<OpenAiClient>((sp, http) =>
{
    var opcoes = sp.GetRequiredService<IOptions<OpenAiOptions>>().Value;
    http.BaseAddress = new Uri(opcoes.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(opcoes.TimeoutSegundos);
});
builder.Services.AddHttpClient(LeitorDeLink.NomeHttpClient, http => http.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(LeitorDeLink.CriarHandler);
builder.Services.AddScoped<LeitorDeLink>();
builder.Services.AddScoped<ViagemIaService>();

// ─── YouTube (um canal por projeto, via OAuth do Google) ─────────────────────
// Segredo: dotnet user-secrets set "YouTube:ClientSecret" "..."  (servidor: variável YouTube__ClientSecret)
builder.Services.Configure<YoutubeOptions>(builder.Configuration.GetSection(YoutubeOptions.Secao));
builder.Services.AddHttpClient<YoutubeApiClient>(http => http.Timeout = TimeSpan.FromSeconds(120))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All });
builder.Services.AddHttpClient(YoutubeApiClient.NomeSondaShorts, http =>
    {
        http.Timeout = TimeSpan.FromSeconds(15);
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
    })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<YoutubeProtecao>();
builder.Services.AddScoped<YoutubeService>();

// Canais de terceiros (dados públicos via API key): dotnet user-secrets set "YouTube:ApiKey" "..."
builder.Services.AddHttpClient<YoutubeDadosPublicosClient>(http => http.Timeout = TimeSpan.FromSeconds(60))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All });
builder.Services.AddScoped<YoutubeCanalPublicoService>();

// Studio (workflow de produção de vídeos)
builder.Services.AddScoped<StudioConfiguracaoService>();
builder.Services.AddScoped<StudioModeloService>();
builder.Services.AddScoped<StudioProducaoService>();
builder.Services.AddScoped<StudioTranscricaoService>();
builder.Services.AddScoped<StudioTarefaService>();
builder.Services.AddScoped<StudioIaService>();

// ─── Controllers e OpenAPI ──────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddEndpointsApiExplorer(); // Necessário para o OpenAPI

// Configuração do OpenAPI nativo do .NET
//builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Cultiva API",
        Version = "1.0.6",
        Description = "API para gestão cultural e esportiva",
        Contact = new OpenApiContact
        {
            Name = "jgpimenta@yahoo.com.br",
            Email = "jgpimenta@yahoo.com.br"
        }
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Digite: Bearer {seu_token}"
    });

    // Adiciona a exigência de autenticação para todos os endpoints
    // e substitui a sintaxe antiga comentada abaixo, que não estava funcionando corretamente.
    c.AddSecurityRequirement(document => new() 
    { 
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [] 
    });
    //c.AddSecurityRequirement(new OpenApiSecurityRequirement
    //{
    //    {
    //        new OpenApiSecurityScheme
    //        {
    //            Reference = new OpenApiReference
    //            {
    //                Type = ReferenceType.SecurityScheme,
    //                Id = "Bearer"
    //            }
    //        },
    //        Array.Empty<string>()
    //    }
    //});

});

// ─── CORS ────────────────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        var allowedOrigins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // necessário se usar cookies/auth
    });
});

// ─── Pipeline HTTP ───────────────────────────────────────────────────────────
var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    //app.UseExceptionHandler("/Home/Error");
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            // Define o tipo de conteúdo da resposta como JSON
            context.Response.ContentType = "application/json";

            // Obtém os detalhes da exceção
            var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
            var exception = exceptionHandlerPathFeature?.Error;

            // Determina o código de status e a mensagem a ser retornada
            int statusCode = (int)HttpStatusCode.InternalServerError; // Padrão para 500
            string errorMessage = "Ocorreu um erro inesperado."; // Mensagem genérica padrão

            if (exception != null)
            {
                // Se a exceção for uma UnauthorizedAccessException (ou outra exceção específica que você quer expor)
                if (exception is UnauthorizedAccessException unauthorizedEx)
                {
                    statusCode = (int)HttpStatusCode.Unauthorized; // 401 Unauthorized
                    errorMessage = unauthorizedEx.Message; // Usa a mensagem da exceção ("E-mail não encontrado")
                }
                // Você pode adicionar mais 'else if' para outros tipos de exceção que você quer tratar de forma específica
                // else if (exception is SomeCustomValidationException validationEx)
                // {
                //     statusCode = (int)HttpStatusCode.BadRequest; // 400 Bad Request
                //     errorMessage = validationEx.Message;
                // }
                else
                {
                    // Para outras exceções não tratadas especificamente, ainda usamos a mensagem genérica em produção
                    // ou a mensagem da exceção se estiver em desenvolvimento.
                    if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
                    {
                        errorMessage = exception.Message;
                    }
                }
            }

            context.Response.StatusCode = statusCode;

            // Cria o objeto para a resposta JSON
            var errorResponse = new
            {
                status = statusCode,
                message = errorMessage,
                // Em desenvolvimento, você pode incluir mais detalhes para depuração
                details = app.Environment.IsDevelopment() || app.Environment.IsStaging() ? exception?.ToString() : null // Inclui stack trace completo em dev
            };

            // Escreve a resposta JSON
            await context.Response.WriteAsJsonAsync(errorResponse);
        });
    });
    app.UseHsts();

    // Mapeia o endpoint OpenAPI para gerar o JSON (ex: /openapi/v1.json)
    //app.MapOpenApi();

    app.UseSwagger();
    // Configura a UI do Swagger para consumir o JSON gerado pelo MapOpenApi()
    app.UseSwaggerUI(options =>
    {
        //options.SwaggerEndpoint("/swagger/v1/swagger.json", "Cultiva API 1.0.5");
        //options.RoutePrefix = "swagger";
        // Define o caminho do JSON baseado no ambiente
        string swaggerEndpoint = app.Environment.IsDevelopment()
            ? "/swagger/v1/swagger.json"
            : "/cultiva/api/swagger/v1/swagger.json";
        options.SwaggerEndpoint(swaggerEndpoint, "Cultiva API 1.0.5");
    });
}

app.UseCors("AllowAngular");
app.UseHttpsRedirection();

// ESSA LINHA É CRUCIAL: Habilita o serviço de arquivos estáticos
app.UseStaticFiles();

// A ORDEM ABAIXO É OBRIGATÓRIA.
// UseAuthentication lê o token do header e popula o User (ClaimsPrincipal).
// UseAuthorization usa o User populado para verificar as permissões.
// Se inverter, o [Authorize] não encontra o usuário e rejeita tudo com 401.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// --- BLOCO PARA APLICAR MIGRATIONS AUTOMATICAMENTE NO STARTUP ---
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<CultivaDbContext>();

        // Executa apenas se não estiver em ambiente de Desenvolvimento local
        if (!app.Environment.IsDevelopment())
        {
            context.Database.Migrate(); // Cria o banco e as tabelas se não existirem
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocorreu um erro ao aplicar as migrations no banco.");
    }
}
// -----------------------------------------------------------------

app.Run();