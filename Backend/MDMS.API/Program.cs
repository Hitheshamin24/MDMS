using MDMS.API.Services;
using MDMS.Application;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using MDMS.Infrastructure;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
var builder = WebApplication.CreateBuilder(args);
var jwtSettings = builder.Configuration.GetSection("Jwt");
var signingKey = jwtSettings["SigningKey"] ?? throw new InvalidOperationException("JWT signing key is missing");

var key =new SymmetricSecurityKey(Convert.FromBase64String(signingKey));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters=new TokenValidationParameters
    {
        ValidateIssuerSigningKey=true,
        IssuerSigningKey=key,

        ValidateIssuer=true,
        ValidIssuer=jwtSettings["Issuer"],

        ValidateAudience=true,
        ValidAudience=jwtSettings["Audience"],

        ValidateLifetime=true,
        ClockSkew=TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("EnterpriseAdminOnly", policy =>
        policy.RequireRole(nameof(UserRole.EnterpriseAdmin)));

    options.AddPolicy("AdminAccess", policy =>
        policy.RequireRole(nameof(UserRole.EnterpriseAdmin), nameof(UserRole.ZoneAdmin)));
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Register application and infrastructure services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Register controllers and Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Paste your JWT access token.",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?? [builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:5137"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();
// Seed initial database data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var context = services.GetRequiredService<ApplicationDbContext>();

    // Seed existing Phase 1 data.
    await DatabaseSeeder.SeedAsync(context);

    // Provision existing users into ASP.NET Core Identity.
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    var configuration = services.GetRequiredService<IConfiguration>();

    await IdentityAccountSeeder.SeedAsync(
        context,
        userManager,
        roleManager,
        configuration
    );
}
// Configure HTTP pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("FrontendCors");
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();