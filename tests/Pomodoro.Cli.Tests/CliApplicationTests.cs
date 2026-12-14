namespace Pomodoro.Cli.Tests;

/// <summary>
/// Pruebas de extremo a extremo del CLI sin lanzar procesos: se invoca
/// <see cref="CliApplication.RunAsync"/> con escritores y lectores en memoria.
///
/// Como la salida es un <see cref="StringWriter"/>, el CLI siempre toma el
/// camino "redirigido": sin ANSI, sin <c>\r</c> y con una línea por fase. Eso
/// hace la salida determinista.
/// </summary>
public sealed class CliApplicationTests
{
    /// <summary>Argumentos de una sesión corta y no interactiva, la base de los tests e2e.</summary>
    private static readonly string[] FastSession =
    [
        "--focus", "10ms",
        "--break", "10ms",
        "--cycles", "2",
        "--no-color",
        "--no-input"
    ];

    [Fact]
    public async Task Ayuda_SaleConCeroYDocumentaLasOpciones()
    {
        var result = await RunAsync(["--help"]);

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Stderr);
        Assert.Contains("Usage:", result.Stdout);
        Assert.Contains("--focus", result.Stdout);
        Assert.Contains("--break", result.Stdout);
        Assert.Contains("--cycles", result.Stdout);
        Assert.Contains("--no-input", result.Stdout);
        Assert.Contains("Exit codes:", result.Stdout);
    }

    [Fact]
    public async Task Version_SaleConCeroYMuestraElNombreDelPrograma()
    {
        var result = await RunAsync(["--version"]);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("pomodoro", result.Stdout);
        Assert.DoesNotContain("+", result.Stdout);
    }

    [Fact]
    public async Task DuracionInvalida_EsUnErrorDeUso()
    {
        var result = await RunAsync(["--focus", "abc"]);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Error", result.Stderr);
        Assert.Contains("--focus", result.Stderr);
        Assert.Empty(result.Stdout);
    }

    [Fact]
    public async Task CyclesCero_EsUnErrorDeUso()
    {
        var result = await RunAsync(["--cycles", "0"]);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("--cycles", result.Stderr);
    }

    [Fact]
    public async Task OpcionDesconocida_EsUnErrorDeUso()
    {
        var result = await RunAsync(["--inventada"]);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Unknown option", result.Stderr);
        Assert.Contains("--inventada", result.Stderr);
    }

    [Fact]
    public async Task ValorFaltante_EsUnErrorDeUso()
    {
        var result = await RunAsync(["--focus"]);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("--focus", result.Stderr);
        Assert.Contains("missing value", result.Stderr);
    }

    [Fact]
    public async Task SesionRapidaNoInteractiva_CompletaElPlan()
    {
        var result = await RunAsync(FastSession);

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Stderr);
        Assert.Contains("Focus", result.Stdout);
        Assert.Contains("Break", result.Stdout);
        Assert.Contains("Focus session complete", result.Stdout);
        Assert.Contains("Break complete", result.Stdout);
        Assert.Contains("Session complete", result.Stdout);
        Assert.Contains("2 focus sessions", result.Stdout);
        Assert.Contains("focused", result.Stdout);
    }

    [Fact]
    public async Task UnSoloCiclo_NoImprimeUnDescansoFinal()
    {
        var result = await RunAsync(["--focus", "10ms", "--break", "10ms", "--cycles", "1", "--no-input"]);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Focus 1/1", result.Stdout);
        Assert.Contains("Session complete", result.Stdout);
        Assert.Contains("1 focus session", result.Stdout);
        Assert.DoesNotContain("Break", result.Stdout);
    }

    [Fact]
    public async Task SinColor_NoEmiteSecuenciasAnsi()
    {
        var result = await RunAsync(FastSession);

        Assert.Equal(0, result.ExitCode);
        Assert.DoesNotContain("\u001b[", result.Stdout);
        Assert.DoesNotContain("\r", result.Stdout);
    }

    [Fact]
    public async Task Cancelacion_DejaElCodigoDeInterrupcion()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = await RunAsync(
            ["--focus", "30m", "--no-color", "--no-input"],
            cancellationToken: cancellation.Token);

        Assert.Equal(130, result.ExitCode);
        Assert.Contains("Stopped early", result.Stdout);
    }

    [Fact]
    public void FormaConSignoIgual_SeInterpretaIgualQueConEspacio()
    {
        var options = CliOptions.Parse(["--focus=90s", "--break=20s", "--cycles=3"]);

        Assert.Null(options.Error);
        Assert.Equal(TimeSpan.FromSeconds(90), options.Focus);
        Assert.Equal(TimeSpan.FromSeconds(20), options.Break);
        Assert.Equal(3, options.Cycles);
    }

    [Fact]
    public async Task LaAyudaGanaAUnErrorDeUso()
    {
        var result = await RunAsync(["--inventada", "--help"]);

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Stderr);
        Assert.Contains("Usage:", result.Stdout);
    }

    /// <summary>
    /// Ejecuta el CLI capturando salida, error y entrada. Por defecto el stdin
    /// es un lector vacío, así que nunca se activan los controles de teclado.
    /// </summary>
    private static async Task<CliResult> RunAsync(
        string[] args,
        string? stdin = null,
        CancellationToken cancellationToken = default)
    {
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        using var input = new StringReader(stdin ?? string.Empty);

        var exitCode = await CliApplication.RunAsync(args, stdout, stderr, input, cancellationToken);

        return new CliResult(exitCode, stdout.ToString(), stderr.ToString());
    }

    /// <summary>Resultado capturado de una ejecución del CLI.</summary>
    private sealed record CliResult(int ExitCode, string Stdout, string Stderr);
}
