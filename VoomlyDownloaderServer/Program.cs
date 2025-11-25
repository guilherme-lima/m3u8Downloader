using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors();
var app = builder.Build();

// Permitir que a extensão (no Edge) acesse localmente
app.UseCors(policy =>
    policy.AllowAnyOrigin()
          .AllowAnyMethod()
          .AllowAnyHeader()
);

app.MapPost("/api/download", async (HttpContext ctx) =>
{
    var data = await ctx.Request.ReadFromJsonAsync<DownloadRequest>();
    if (data == null || string.IsNullOrEmpty(data.Url) || string.IsNullOrEmpty(data.FileName))
        return Results.BadRequest("Parâmetros inválidos.");

    string outputFile = Path.Combine(data.SavePath ?? ".", $"{data.FileName}.mp4");

    // Cria diretório, se não existir
    Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);

    // Monta o comando do ffmpeg
    var ffmpegArgs = $"-i \"{data.Url}\" -c copy \"{outputFile}\"";

    Console.WriteLine($"Iniciando ffmpeg: {ffmpegArgs}");

    var process = new Process
    {
        StartInfo = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = ffmpegArgs,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        }
    };

    process.Start();

    string output = await process.StandardError.ReadToEndAsync();
    process.WaitForExit();

    Console.WriteLine($"Download concluído: {outputFile}");

    return Results.Ok(new { status = "ok", outputFile });
});

app.Run("http://localhost:51742");

record DownloadRequest(string Url, string FileName, string? SavePath);