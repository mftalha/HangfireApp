using Hangfire;
using Hangfire.Dashboard;
using HangfireBasicAuthenticationFilter;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


#region Hangfire

// Hangfire'ý MSSQL'e baðlýyoruz
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));

#endregion

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

#region Hangfire
// Hangfire Dashboard ekranýný API üzerinde açýyoruz
//app.UseHangfireDashboard("/hangfire");

// Eðer canlý ortamdaysak (Production), paneli dýþ dünyaya tamamen kapatýyoruz
if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    string hangfireUser = builder.Configuration["HangfireSettings:UserName"]!;
    string hangfirePass = builder.Configuration["HangfireSettings:Password"]!;

    app.UseHangfireDashboard("/hangfire", new DashboardOptions
    {
        Authorization = new[] { new HangfireCustomBasicAuthenticationFilter
        {
            User = hangfireUser,
            Pass = hangfirePass
        }}

        // CRITICAL: Bu satýr sayesinde kimse canlýda iþleri silemez veya bozamaz, sadece izler! => dashboard daki sil, tetikle gibi þeyleri kaldýrýyor sadece izleme kalýyor.
        //IsReadOnlyFunc = (DashboardContext context) => true

    });
}



#endregion


app.MapControllers();

app.Run();
