using AutoMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NexusOS.API.Filters;
using NexusOS.API.Middleware;
using NexusOS.BLL.Services;
using NexusOS.DAL.Models;
using NexusOS.MB;
using NexusOS.Util;
using Serilog;
using Serilog.Events;
using StackExchange.Redis;
using System.Globalization;
using System.Text;
using System.Threading.RateLimiting;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

#region DI & Database

builder.Services.AddScoped<DevUserSeeder>();
builder.Services.AddScoped<ConventionPermissionFilter>();

builder.Services.Scan(scan => scan
    .FromAssemblyOf<CatCountryService>() // Định vị Assembly (file .dll) chứa lớp AccountService (tức là toàn bộ project ZenOS.BLL)
    .AddClasses(classes => classes.Where(type => type.Name.EndsWith("Service")))
    .AsImplementedInterfaces() // Tự động bắt cặp Class đó với Interface tương ứng mà nó kế thừa
    .WithScopedLifetime()); // Đăng ký với vòng đời là Scoped

// Cấu hình kết nối cơ sở dữ liệu thông qua Entity Framework Core
var dbProvider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString(AppConstants.Context);

builder.Services.AddDbContext<NexusOsContext>(options =>
{
    if (dbProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        options.UseNpgsql(connectionString);
    else
        options.UseSqlServer(connectionString);
});

#endregion

#region Base

// Cấu hình các dịch vụ hỗ trợ Cache (Redis)
builder.Services.AddSingleton<CacheHelpers>();

// Cấu hình dịch vụ gửi Email
builder.Services.AddSingleton<MailHelpers>();

// Cung cấp khả năng truy cập thông tin HTTP Context
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

// Cấu hình chính sách CORS: Cho phép các ứng dụng Frontend từ danh sách origins cụ thể
var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var rawOrigins = builder.Configuration["Cors:AllowedOrigins"];
var allowedOrigins = configuredOrigins
    .Concat(string.IsNullOrWhiteSpace(rawOrigins)
        ? []
        : rawOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    .Select(o => o.Trim().TrimEnd('/'))
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

builder.Services.AddCors(p => p.AddPolicy("FrontendCorsPolicy", build =>
{
    build.SetIsOriginAllowed(origin =>
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)) return false;

        if (builder.Environment.IsDevelopment() && uri.Host == "localhost")
            return true;

        var normalizedOrigin = origin.Trim().TrimEnd('/');
        return allowedOrigins.Contains(normalizedOrigin);
    })
    .AllowAnyMethod()
    .AllowAnyHeader()
    .AllowCredentials(); // Nếu có dùng Cookie, Refresh Token hoặc Auth Header gửi kèm
}));

// Tin tưởng header X-Forwarded-For và X-Forwarded-Proto từ reverse proxy (Render, Nginx...)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Cấu hình giới hạn kích thước dữ liệu gửi lên (Body Size) cho Multipart (thường là Upload file)
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 209715200; // 200 MB
});

// Cấu hình giới hạn kích thước nhận dữ liệu ở tầng Web Server (Kestrel)
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 209715200; // 200 MB
});

builder.Services.AddEndpointsApiExplorer();

// Thiết lập hệ thống nạp cấu hình đa tầng cho ứng dụng
builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

// Cấu hình các thiết lập cho hệ thống định danh (Identity)
builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;
    options.Password.RequiredUniqueChars = 5;
});

// Cấu hình Rate Limiting chống tấn công Brute-force / CPU DoS / Spam OTP theo IP
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        var response = APIResults<object>.Failure("Too many requests. Please try again later.");
        await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken);
    };

    options.AddPolicy(AppConstants.AuthPolicy, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            // Phân vùng bộ đếm theo địa chỉ IP của client (mỗi IP có giới hạn riêng biệt).
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10, // Tối đa req được phép thực hiện mỗi IP trong 1 khung thời gian
                Window = TimeSpan.FromMinutes(1), // Khung thời gian cố định hết thời gian sẽ reset lại số lượt về 0
                QueueLimit = 0 // Không cho phép xếp hàng chờ: vượt quá PermitLimit sẽ lập tức trả về 429
            }));

    options.AddPolicy(AppConstants.SendOtpPolicy, httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            // Phân vùng bộ đếm theo địa chỉ IP của client (mỗi IP có giới hạn riêng biệt).
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3, // Tối đa req được phép thực hiện mỗi IP trong 1 khung thời gian
                Window = TimeSpan.FromMinutes(1), // Khung thời gian cố định hết thời gian sẽ reset lại số lượt về 0
                QueueLimit = 0 // Không cho phép xếp hàng chờ: vượt quá PermitLimit sẽ lập tức trả về 429
            }));
});

#endregion

#region JWT Auth + Swagger

// Cấu hình bộ tạo tài liệu Swagger (Swagger Generator)
builder.Services.AddSwaggerGen(options =>
{
    // 1. Định nghĩa thông tin cơ bản của tài liệu API
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "NexusOS Solution API Swagger", Version = "v1" });

    // 2. Cấu hình định nghĩa cơ chế bảo mật (Security Scheme)
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập mã JWT Access Token để xác thực hệ thống.\n\n" +
                      "**Lưu ý:**\n" +
                      "- Chỉ nhập chuỗi Token (Ví dụ: `eyJhbGci...`)\n" +
                      "- **KHÔNG** gõ thêm chữ 'Bearer' ở phía trước (hệ thống tự thêm).\n\n"
    };

    // Đăng ký định nghĩa trên vào Swagger với ID là "Bearer"
    options.AddSecurityDefinition("Bearer", scheme);

    // 3. Thiết lập yêu cầu bảo mật (Security Requirement) cho toàn bộ API
    // Trong Microsoft.OpenApi 3.x, AddSecurityRequirement yêu cầu một Lambda (doc => ...)
    options.AddSecurityRequirement(doc =>
    {
        // Tạo một tham chiếu (Reference) tới định nghĩa "Bearer" đã tạo ở bước 2
        // 'doc' giúp tham chiếu này liên kết đúng với cấu trúc của toàn bộ tài liệu OpenAPI
        var schemeReference = new OpenApiSecuritySchemeReference("Bearer", doc);

        return new OpenApiSecurityRequirement
        {
            {
                schemeReference, // Khóa là đối tượng tham chiếu (Reference)
                new List<string>()
            }
        };
    });

    // 4. Loại bỏ các Navigation Property (toàn hệ thống)
    options.SchemaFilter<IgnoreNavigationFilter>();
});

string issuer = builder.Configuration.GetValue<string>("Tokens:Issuer")
    ?? throw new InvalidOperationException("Tokens:Issuer is missing.");
string signingKey = builder.Configuration.GetValue<string>("Tokens:Key")
    ?? throw new InvalidOperationException("Tokens:Key is missing.");
byte[] signingKeyBytes = System.Text.Encoding.UTF8.GetBytes(signingKey);

// Cấu hình hệ thống xác thực (Authentication)
builder.Services.AddAuthentication(opt =>
{
    opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    opt.DefaultSignInScheme = JwtBearerDefaults.AuthenticationScheme;
    opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
// Cấu hình chi tiết các quy tắc kiểm tra Token
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters()
    {
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = issuer,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ClockSkew = System.TimeSpan.Zero,
        IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes)
    };
});

#endregion

#region Packages

#region AutoMapper

// Cấu hình AutoMapper bằng cách đăng ký trực tiếp lớp MappingProfiles vào hệ thống Dependency Injection.
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<MappingProfiles>());

#endregion

#region Log

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Error()
    // Giảm log từ ASP.NET
    .MinimumLevel.Override("Microsoft", LogEventLevel.Error)
    // Giảm log từ Entity Framework
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Error)
    // Giảm log từ System
    .MinimumLevel.Override("System", LogEventLevel.Error)
    .Enrich.FromLogContext()
    .WriteTo.File(
        "Logs/log-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30)
    .CreateLogger();

builder.Host.UseSerilog();

#endregion

#region Localizer

builder.Services.AddJsonLocalization(options =>
{
    options.ResourcesPath = new[] { AppConstants.Resources };
});

#endregion

#region Redis

builder.Services.AddMemoryCache();

var redisConnectionString = builder.Configuration.GetConnectionString(AppConstants.Redis);
if (!string.IsNullOrWhiteSpace(redisConnectionString))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnectionString;
        options.InstanceName = AppConstants.RedisInstanceName;
    });

    //  Hỗ trợ các thao tác nâng cao như INCR để tăng Cache Version nguyên tử, giúp xử lý Cache Invalidation khi nhiều người cập nhật đồng thời
    builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
    {
        var options = ConfigurationOptions.Parse(redisConnectionString);

        options.AbortOnConnectFail = false;

        return ConnectionMultiplexer.Connect(options);
    });
}
else
{
    // Fallback sang bộ nhớ cục bộ khi triển khai không cấu hình ConnectionStrings:Redis
    builder.Services.AddDistributedMemoryCache();
}

#endregion

#endregion

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

            var errors = context.ModelState
                .Where(e => e.Value!.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e =>
                    {
                        string originalError = e.ErrorMessage;

                        if (originalError.Contains("is required", StringComparison.OrdinalIgnoreCase))
                        {
                            return localizer[Messages.FieldIsRequired, localizer[kvp.Key].Value].Value;
                        }

                        return localizer[originalError].Value;
                    }).ToArray()
                );

            return new BadRequestObjectResult(errors);
        };
    });

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI();

    app.MapOpenApi();

    // Tạo user mặc định cho dev
    using (var scope = app.Services.CreateScope())
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DevUserSeeder>();
        seeder.Seed();
    }
}

var cultures = new[]
{
    new CultureInfo("vi"),
    new CultureInfo("en"),
    new CultureInfo("fr"),
    new CultureInfo("ja"),
    new CultureInfo("zh")
};

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en"),
    SupportedCultures = cultures,
    SupportedUICultures = cultures
});

var mapper = app.Services.GetRequiredService<IMapper>();
DataHelpers.ConfigureMapper(mapper);

app.UseMiddleware<ExceptionMiddleware>(); // ⚠️ Bắt toàn bộ lỗi

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.GetLevel = (httpContext, elapsed, ex) =>
        ex != null || httpContext.Response.StatusCode >= 400
            ? LogEventLevel.Error
            : LogEventLevel.Verbose;
}); // 📝 Chỉ ghi log các HTTP request bị lỗi (StatusCode >= 400 hoặc có Exception)

//app.UseHttpsRedirection(); // 🔐 Chuyển hướng HTTPS

// Cấu hình phục vụ file tĩnh cho thư mục Uploads
var fileStorageSettings = builder.Configuration
    .GetSection(AppConstants.FileStorageSection)
    .Get<FileStorageSettings>() ?? new FileStorageSettings();

var uploadRootPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath,
    string.IsNullOrWhiteSpace(fileStorageSettings.RootFolder) ? AppConstants.DefaultUploadFolder : fileStorageSettings.RootFolder));

if (!Directory.Exists(uploadRootPath))
    Directory.CreateDirectory(uploadRootPath);

var uploadRequestPath = "/" + (string.IsNullOrWhiteSpace(fileStorageSettings.RequestPath)
    ? AppConstants.DefaultUploadRequestPath : fileStorageSettings.RequestPath).Trim('/');
var publicStaticImageExtensions = new HashSet<string>(
    fileStorageSettings.AllowedImageExtensions ?? [], StringComparer.OrdinalIgnoreCase);

// Chặn truy cập static công khai đối với mọi file không phải ảnh
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments(uploadRequestPath, StringComparison.OrdinalIgnoreCase, out var remaining))
    {
        var relativePath = remaining.Value?.Trim('/') ?? string.Empty;
        var extension = Path.GetExtension(relativePath);

        bool isAllowedPublicImage = !string.IsNullOrWhiteSpace(extension) && publicStaticImageExtensions.Contains(extension);

        if (!isAllowedPublicImage)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }

    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadRootPath),
    RequestPath = uploadRequestPath,
    OnPrepareResponse = ctx => { ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"; }
});

app.UseForwardedHeaders(); // 🌐 Đọc IP thực và HTTPS scheme từ reverse proxy

app.UseRouting(); // 🧭 Routing

app.UseCors("FrontendCorsPolicy"); // 🌐 CORS cho phép truy cập từ frontend

app.UseRateLimiter(); // 🛡️ Giới hạn tần suất request

app.UseAuthentication(); // 🔑 Xác thực

app.UseAuthorization(); // 🔐 Phân quyền

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).AllowAnonymous();

app.Run();
