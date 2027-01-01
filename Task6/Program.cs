using Task6.Services;
using Task6.Services.Trailers;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddSingleton<LocalizationService>();
builder.Services.AddSingleton<MovieGenerator>();
builder.Services.AddSingleton<MediaCatalog>();
builder.Services.AddSingleton<ScoreComposer>();

var app = builder.Build();
app.Services.GetRequiredService<ScoreComposer>();
app.UseStaticFiles();
app.MapRazorPages();
app.MapControllers();
app.Run();
