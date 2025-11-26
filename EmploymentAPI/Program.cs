using EmploymentAPI.Models.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();

// CORS configuration
builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowReactApp", policy =>
  {
    policy
        .AllowAnyOrigin()
        .AllowAnyMethod()
        .AllowAnyHeader();
  });
});

// HTTP Client and custom services
builder.Services.AddHttpClient<CensusApiService>();
builder.Services.AddHttpClient<QuartersDiscoveryService>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<StateService>();
builder.Services.AddScoped<CensusApiService>();
builder.Services.AddScoped<QuartersDiscoveryService>();

// Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
  app.UseSwagger();
  app.UseSwaggerUI();
}
else
{
  app.UseExceptionHandler("/error");
  app.UseHsts();
}

app.UseCors("AllowReactApp");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();