using System.Text;
using CETrackerApi.Api;
using CETrackerApi.Configuration;
using CETrackerApi.Helpers;
using CETrackerApi.Logic;
using CETrackerApi.Middleware;
using CETrackerApi.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";
var builder = WebApplication.CreateBuilder(args);

//builder.Configuration.Sources.Clear();
builder.Configuration.AddEnvironmentVariables();

IHostEnvironment env = builder.Environment;

builder.Configuration
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{env.EnvironmentName}.json", true, true);

JwtConfig jwtConfigOptions = new();
builder.Configuration.GetSection(nameof(JwtConfig)).Bind(jwtConfigOptions);

AppConfig appConfig = new();
builder.Configuration.Bind(appConfig);

// Add services to the container.

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyAllowSpecificOrigins,
                      policy =>
                      {
                          policy.WithOrigins("http://localhost:4200")  // Replace with your frontend URL
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                      });
});

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Debug);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var secret = jwtConfigOptions.Secret;
        var issuer = jwtConfigOptions.ValidIssuer;
        var audience = jwtConfigOptions.ValidAudiences;

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudiences = audience,
            IssuerSigningKey = signingKey
        };
    });

builder.Services.AddAuthorization();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "My API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter '<your-token>'"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new List<string>()
        }
    });
});

builder.Services.AddValidation();
builder.Services.AddHttpClient();

builder.Services.AddSingleton(jwtConfigOptions);
builder.Services.AddSingleton(appConfig);
builder.Services.AddScoped<IDataConnectionFactory, DataConnectionFactory>();
builder.Services.AddScoped<ICeDataProvider, CeDataProvider>();
builder.Services.AddScoped<TokenAccessor>();
builder.Services.AddScoped<TokenAccessorMiddleware>();
builder.Services.AddTransient<IExperienceService, ExperienceService>();
builder.Services.AddTransient<ICeDataService, CeDataService>();
builder.Services.AddTransient<ICategoryService, CategoryService>();
builder.Services.AddTransient<IUserService, UserService>();

#if DEBUG
builder.Services.AddSingleton<
    IAuthorizationMiddlewareResultHandler, LocalAuthMiddleware>();
#endif

var app = builder.Build();

app.UseStaticFiles();

ConfigurationHelper.Initialize(app.Services.GetRequiredService<IConfiguration>());

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();

app.UseCors(MyAllowSpecificOrigins);

app.UseAuthentication();
app.UseAuthorization();

// Exception Handling Middleware
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        // Log the exception if needed
        Console.WriteLine($"Exception caught: {ex.Message}");

        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            message = "An unexpected error occurred"
        });
    }
});

app.UseMiddleware<TokenAccessorMiddleware>();

app.ConfigureExperiences();
app.ConfigureCeData();
app.ConfigureUserData();
app.ConfigureUnits();
app.ConfigureCategories();
app.ConfigureLocations();

app.Run();
