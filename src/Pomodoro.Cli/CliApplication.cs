using Pomodoro.Domain;

namespace Pomodoro.Cli;

/// <summary>
/// Códigos de salida del CLI. Son parte del contrato público: los scripts
/// dependen de ellos, así que no deben cambiar sin actualizar la ayuda.
/// </summary>
internal static class ExitCodes
{
    /// <summary>La sesión terminó, o el usuario la cortó con <c>q</c>.</summary>
    public const int Success = 0;

    /// <summary>Error de uso: opción desconocida, valor inválido o valor faltante.</summary>
    public const int Usage = 2;

    /// <summary>Se interrumpió con Ctrl+C.</summary>
    public const int Interrupted = 130;
}

/// <summary>
/// Punto de entrada lógico del CLI.
///
/// Todo el flujo vive en <see cref="RunAsync"/> y recibe los flujos de entrada
/// y salida como parámetros, de modo que las pruebas puedan ejercitarlo sin
/// lanzar un proceso externo.
/// </summary>
public static class CliApplication
{
    /// <summary>
    /// Corre una sesión Pomodoro e informa el resultado.
    ///
    /// Contrato de códigos de salida:
    /// <list type="bullet">
    ///   <item><description>0: la sesión se completó, o el usuario la cortó con <c>q</c>.</description></item>
    ///   <item><description>2: error de uso en los argumentos (opción, valor o plan inválido).</description></item>
    ///   <item><description>130: se interrumpió con Ctrl+C.</description></item>
    /// </list>
    /// </summary>
    /// <param name="args">Argumentos de la línea de comandos, sin el nombre del programa.</param>
    /// <param name="stdout">Salida estándar: barra de progreso o líneas de fase, y resumen.</param>
    /// <param name="stderr">Salida de error: mensajes de uso.</param>
    /// <param name="stdin">Entrada estándar: se usa solo para decidir si hay terminal interactiva.</param>
    /// <param name="cancellationToken">Token externo que corta la sesión (los tests lo usan en lugar de Ctrl+C).</param>
    /// <returns>El código de salida del proceso.</returns>
    public static async Task<int> RunAsync(
        string[] args,
        TextWriter stdout,
        TextWriter stderr,
        TextReader stdin,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);
        ArgumentNullException.ThrowIfNull(stdin);

        var options = CliOptions.Parse(args);

        // La ayuda y la versión ganan a cualquier otra opción: es lo que espera
        // quien escribe `pomodoro --help` con basura alrededor.
        if (options.ShowHelp)
        {
            stdout.WriteLine(HelpText.Usage);
            return ExitCodes.Success;
        }

        if (options.ShowVersion)
        {
            stdout.WriteLine(HelpText.VersionLine());
            return ExitCodes.Success;
        }

        if (options.Error is not null)
        {
            stderr.WriteLine($"Error: {options.Error}");
            stderr.WriteLine(HelpText.ShortUsage);
            return ExitCodes.Usage;
        }

        PomodoroTimer timer;
        try
        {
            var plan = new PomodoroPlan(options.Focus, options.Break, options.Cycles);
            plan.Validate();
            timer = new PomodoroTimer(plan);
        }
        catch (ArgumentException exception)
        {
            // El dominio valida el plan; el CLI solo traduce el rechazo a un
            // error de uso con código 2.
            stderr.WriteLine($"Error: {exception.Message}");
            stderr.WriteLine(HelpText.ShortUsage);
            return ExitCodes.Usage;
        }

        var liveLine = IsInteractiveOutput(stdout);
        var palette = ResolvePalette(options.NoColor, liveLine);

        SessionRenderer renderer = liveLine
            ? new LiveSessionRenderer(stdout, palette)
            : new PlainSessionRenderer(stdout);

        IControlSource controls = CanUseControls(options.NoInput, stdin)
            ? ConsoleControlSource.Instance
            : SilentControlSource.Instance;

        using var interrupt = new CancellationTokenSource();
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, interrupt.Token);

        ConsoleCancelEventHandler handler = (_, eventArgs) =>
        {
            // Se cancela en lugar de dejar morir el proceso: así el bucle deja
            // la línea limpia, imprime el resumen y sale con 130.
            eventArgs.Cancel = true;
            interrupt.Cancel();
        };

        SessionOutcome outcome;

        try
        {
            Console.CancelKeyPress += handler;
            outcome = await SessionRunner.RunAsync(timer, renderer, controls, linked.Token).ConfigureAwait(false);
        }
        finally
        {
            Console.CancelKeyPress -= handler;
        }

        renderer.Complete(SessionText.Summary(outcome, timer, palette));

        return outcome == SessionOutcome.Cancelled
            ? ExitCodes.Interrupted
            : ExitCodes.Success;
    }

    /// <summary>
    /// Decide si la salida admite redibujo con <c>\r</c> y colores: solo con una
    /// terminal real, es decir, sin redirección y con el
    /// <see cref="Console.Out"/> original. Un <see cref="TextWriter"/> distinto
    /// se trata como redirigido (es el caso de los tests).
    /// </summary>
    private static bool IsInteractiveOutput(TextWriter stdout) =>
        !Console.IsOutputRedirected && ReferenceEquals(stdout, Console.Out);

    /// <summary>
    /// Elige la paleta: nunca colores cuando la salida no es interactiva,
    /// cuando el usuario pasa <c>--no-color</c> o cuando existe <c>NO_COLOR</c>.
    /// </summary>
    private static AnsiPalette ResolvePalette(bool noColor, bool liveLine)
    {
        if (!liveLine || noColor)
        {
            return AnsiPalette.Plain;
        }

        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR")))
        {
            return AnsiPalette.Plain;
        }

        return AnsiPalette.Color;
    }

    /// <summary>
    /// Los controles de teclado solo tienen sentido con una terminal
    /// interactiva: si stdin está redirigido (o es un lector inyectado por los
    /// tests) se corren sin controles en vez de quedarse esperando una tecla.
    /// </summary>
    private static bool CanUseControls(bool noInput, TextReader stdin) =>
        !noInput && !Console.IsInputRedirected && ReferenceEquals(stdin, Console.In);
}
