using AinAlfahd.BL;
using AinAlfahd.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Text;
using Universal_server.Data;
using Universal_server.Models;
using Universal_server.Services;
using Microsoft.OpenApi.Models;
using Universal_server.BL;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Universal_server.firebase_options;

var tempPath = Path.Combine(
    AppContext.BaseDirectory,
    "App_Data",
    "Temp"
);

Directory.CreateDirectory(tempPath);

Environment.SetEnvironmentVariable("ASPNETCORE_TEMP", tempPath);

// Verify that the application can write to the temp folder
var testFile = Path.Combine(tempPath, "write_test.tmp");

File.WriteAllText(testFile, "test");
File.Delete(testFile);

Console.WriteLine($"ASP.NET TEMP PATH: {tempPath}");

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile(
        $"appsettings.{builder.Environment.EnvironmentName}.json",
        optional: true,
        reloadOnChange: true
    );


builder.Services.AddDbContext<UniversalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<MasterDBContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("CustomerSearchDb")));

// Identity
builder.Services.AddIdentity<IdentityUserData, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 1;
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<UniversalDbContext>()
    .AddDefaultTokenProviders();


// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddScoped<GenerateToken>();
builder.Services.AddScoped<GenerateRandomPassword>();


builder.Services.AddMemoryCache();

builder.Services.Configure<ZmcOptions>(
    builder.Configuration.GetSection("Zmc"));

builder.Services.AddSingleton<ZmcService>();


// firebase init
var firebaseCredentialsPath = builder.Configuration["Firebase:CredentialsPath"];
if (string.IsNullOrWhiteSpace(firebaseCredentialsPath))
    throw new InvalidOperationException("Missing required configuration value 'Firebase:CredentialsPath' in appsettings.json.");

FirebaseApp.Create(new AppOptions()
{
    Credential = GoogleCredential.FromFile(
        Path.Combine(Directory.GetCurrentDirectory(), firebaseCredentialsPath))
});

builder.Services.AddScoped<IFirebaseNotificationService, FirebaseNotificationService>();

// end firebase init


// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddScoped<ICustomer, CutomerRepo>();
builder.Services.AddScoped<ICustomerServices, CustomerServices>();
builder.Services.AddScoped<IIOrders, IOrders>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy =>
        {
            policy.AllowAnyOrigin().AllowAnyHeader()
                .AllowAnyMethod();
        });
});


builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "My API",
        Version = "v1"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Bearer {token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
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
            Array.Empty<string>()
        }
    });
});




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
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"])
        )
    };
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 100 * 1024 * 1024;
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 100 * 1024 * 1024;
});

var app = builder.Build();



// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}


app.UseSwagger();
app.UseSwaggerUI();


app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
