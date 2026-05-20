using DabelWebApi;
using DabelWebApi.Filters;
using DabelWebApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Filters;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Dodaj HttpClient i kontrolere
builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddScoped<ICeneServis,CeneServis>();
builder.Services.AddScoped<IPartnerServis,PartnerServis>();
builder.Services.AddScoped<PosaljiNarudzbenicu>();


//// Dodavanje Kestrel konfiguracije
//builder.WebHost.ConfigureKestrel(serverOptions =>
//{
//    serverOptions.Listen(IPAddress.Any, 7235);
//});

// JWT autentifikacija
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
        ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
        ValidAudience = builder.Configuration["JwtSettings:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:SecretKey"]))
    };
});

// Swagger konfiguracija
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "My API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement()
    {
        {
            new OpenApiSecurityScheme
            {
                Reference= new OpenApiReference
                {
                    Type= ReferenceType.SecurityScheme,
                    Id= "Bearer"
                },
                Scheme= "oauth2",
                Name= "Bearer",
                In= ParameterLocation.Header
            },
            new List<string>()
        }
    });

    // c.OperationFilter<SwaggerFileOperationFilter>();
    // c.ExampleFilters();
});


builder.Services.AddSwaggerExamples();

builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("SmtpSettings"));
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
builder.Services.AddMemoryCache();

////CORS politika
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevCorsPolicy", builder =>
    {
        builder
            .WithOrigins("http://localhost:3000")
            .WithOrigins("http://localhost:3002")
            .WithOrigins("http://10.0.2.81:3000")
            .WithOrigins("http://10.0.2.81:3002")
            .WithOrigins("http://94.230.179.194:3001")
            .WithOrigins("http://94.230.179.194:3002")
            .WithOrigins("https://prodaja.dabel.rs")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// Development-only middleware
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();

    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API v1");
    });
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseCors("DevCorsPolicy");

// Dodaj autentifikaciju pre autorizacije!
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();


app.Run();
