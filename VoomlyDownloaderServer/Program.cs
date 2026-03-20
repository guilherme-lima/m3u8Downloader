using System.ComponentModel;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors();
var app = builder.Build();
var logger = app.Logger;

app.UseCors(policy =>
    policy.AllowAnyOrigin()
          .AllowAnyMethod()
          .AllowAnyHeader()
);

app.MapPost("/api/download", async (HttpContext ctx) =>
{
    var data = await ctx.Request.ReadFromJsonAsync<DownloadRequest>();
    if (data == null || string.IsNullOrWhiteSpace(data.Url) || string.IsNullOrWhiteSpace(data.FileName))
        return Results.BadRequest("Parametros invalidos.");

    var ffmpegPath = new[]
    {
        builder.Configuration["FFmpeg:Path"],
        Environment.GetEnvironmentVariable("FFMPEG_PATH"),
        "ffmpeg"
    }
    .First(path => !string.IsNullOrWhiteSpace(path));

    var outputFile = Path.Combine(data.SavePath ?? ".", $"{data.FileName}.mp4");
    var outputDirectory = Path.GetDirectoryName(outputFile);

    if (string.IsNullOrWhiteSpace(outputDirectory))
        return Results.BadRequest("Caminho de saida invalido.");

    Directory.CreateDirectory(outputDirectory);

    var ffmpegArgs = $"-i \"{data.Url}\" -c copy \"{outputFile}\"";
    Console.WriteLine($"Iniciando ffmpeg: {ffmpegArgs}");

    if (string.IsNullOrWhiteSpace(ffmpegPath))
    {
        logger.LogError(
            "FFmpeg nao configurado. Instale o ffmpeg e adicione-o ao PATH, ou configure FFmpeg:Path / FFMPEG_PATH.");

        return Results.Problem(
            title: "FFmpeg nao configurado",
            detail: "Instale o ffmpeg e adicione-o ao PATH, ou configure FFmpeg:Path / FFMPEG_PATH com o caminho completo do executavel.",
            statusCode: StatusCodes.Status500InternalServerError);
    }

    using var process = new Process
    {
        StartInfo = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            Arguments = ffmpegArgs,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        }
    };

    try
    {
        process.Start();
    }
    catch (Win32Exception)
    {
        logger.LogError(
            "FFmpeg nao encontrado. Instale o ffmpeg e adicione-o ao PATH, ou configure FFmpeg:Path / FFMPEG_PATH. Valor atual resolvido: {FfmpegPath}",
            ffmpegPath);

        return Results.Problem(
            title: "FFmpeg nao encontrado",
            detail: "Instale o ffmpeg e adicione-o ao PATH, ou configure FFmpeg:Path / FFMPEG_PATH com o caminho completo do executavel.",
            statusCode: StatusCodes.Status500InternalServerError);
    }

    var stdOutTask = process.StandardOutput.ReadToEndAsync();
    var stdErrTask = process.StandardError.ReadToEndAsync();

    await process.WaitForExitAsync();

    var output = await stdOutTask;
    var error = await stdErrTask;

    if (process.ExitCode != 0)
    {
        return Results.Problem(
            title: "Falha ao executar ffmpeg",
            detail: string.IsNullOrWhiteSpace(error) ? output : error,
            statusCode: StatusCodes.Status500InternalServerError);
    }

    Console.WriteLine($"Download concluido: {outputFile}");
    return Results.Ok(new { status = "ok", outputFile });
});

app.Run("http://localhost:51742");

record DownloadRequest(string Url, string FileName, string? SavePath);
