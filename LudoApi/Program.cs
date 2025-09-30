using System.Reflection;
using LudoApi.Data;
using LudoApi.Handlers;
using LudoApi.Interfaces;
using LudoApi.Models;
using LudoCore.Models.Records;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddSingleton<LudoData>();
builder.Services.AddSingleton<IApiKeyStore<User>, ApiKeyUserStore>();

builder.Services.AddSwaggerGen(opt =>
{
    opt.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Ludo Api",
        Version = "v1",
        Description = "Simple api that exposes endpoints to create, join and play Ludo with 2 - 4 other players over http"
    });
    
    opt.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "API Key needed to access the endpoints. Example: 'x-api-key: your-api-key' You can generate a key by registering yourself as a user via /Users.",
        In = ParameterLocation.Header,
        Name = "x-api-key",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "ApiKeyScheme"
    });
    
    opt.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                },
                In = ParameterLocation.Header
            },
            Array.Empty<string>()
        }
    });
    
    var xmlName = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlName);
    if (File.Exists(xmlPath))
        opt.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

builder.Services
    .AddAuthentication(o =>
    {
    })
    .AddScheme<UserKeyAuthenticationOptions, UserKeyAuthenticationHandler>(
        UserKeyAuthenticationOptions.DefaultScheme,
        options => { options.HeaderName = "x-api-key"; } // change header name if you like
    );

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("RequireApiKey", p =>
    {
        p.AddAuthenticationSchemes(UserKeyAuthenticationOptions.DefaultScheme);
        p.RequireAuthenticatedUser();
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}


app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.UseSwagger();

app.UseSwaggerUI(
    c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Ludo Api v1");
        c.RoutePrefix = "swagger"; 
    });



app.MapControllers();

app.Run();