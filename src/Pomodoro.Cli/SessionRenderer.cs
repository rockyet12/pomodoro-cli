using Pomodoro.Domain;

namespace Pomodoro.Cli;

/// <summary>
/// Contrato de salida del CLI. Hay dos implementaciones: una que redibuja una
/// sola línea en terminales interactivas y otra que imprime líneas sueltas
/// cuando la salida está redirigida (pipes, archivos, tests).
/// </summary>
internal abstract class SessionRenderer
{
    protected SessionRenderer(TextWriter stdout) => Stdout = stdout;

    /// <summary>Destino de la salida del programa.</summary>
    protected TextWriter Stdout { get; }

    /// <summary>Se llama al empezar cada fase, con su duración completa.</summary>
    public abstract void PhaseStarted(Phase phase, int cycle, int totalCycles, TimeSpan duration);

    /// <summary>Se llama por cada evento que devuelve <see cref="PomodoroTimer.Tick"/> o <see cref="PomodoroTimer.Skip"/>.</summary>
    public abstract void EventFired(TimerEvent timerEvent);

    /// <summary>Refresco periódico del estado (solo tiene efecto en modo interactivo).</summary>
    public abstract void Frame(PomodoroTimer timer, bool paused);

    /// <summary>Cierra la sesión con el resumen final, dejando la terminal limpia.</summary>
    public abstract void Complete(string summary);
}

/// <summary>
/// Render para salidas redirigidas: sin <c>\r</c> y sin ANSI. Imprime una línea
/// al empezar cada fase, otra al completarla y el resumen final. Es la salida
/// determinista que consumen los tests y los scripts.
/// </summary>
internal sealed class PlainSessionRenderer : SessionRenderer
{
    public PlainSessionRenderer(TextWriter stdout)
        : base(stdout)
    {
    }

    public override void PhaseStarted(Phase phase, int cycle, int totalCycles, TimeSpan duration) =>
        Stdout.WriteLine($"{SessionText.PhaseLabel(phase)} {cycle}/{totalCycles} · {SessionText.FormatClock(duration)}");

    public override void EventFired(TimerEvent timerEvent)
    {
        var message = SessionText.Describe(timerEvent);
        if (message is not null)
        {
            Stdout.WriteLine(message);
        }
    }

    /// <summary>No hace nada: el modo redirigido no redibuja estados intermedios.</summary>
    public override void Frame(PomodoroTimer timer, bool paused)
    {
    }

    public override void Complete(string summary) => Stdout.WriteLine(summary);
}

/// <summary>
/// Render para terminales reales: una sola línea que se reescribe con
/// <c>\r</c>, con fase, ciclo, barra de progreso de 24 caracteres, tiempo
/// restante y leyenda de teclas.
///
/// Al salir deja la línea limpia (espacios + <c>\r</c>) y escribe el resumen,
/// así que el prompt del shell no queda pegado a la barra.
/// </summary>
internal sealed class LiveSessionRenderer : SessionRenderer
{
    /// <summary>Ancho de la barra de progreso en caracteres.</summary>
    public const int BarWidth = 24;

    private const string RunningLegend = "space pause · s skip · q quit";
    private const string PausedLegend = "space resume · s skip · q quit";

    private readonly AnsiPalette _palette;
    private int _lineWidth;

    public LiveSessionRenderer(TextWriter stdout, AnsiPalette palette)
        : base(stdout) => _palette = palette;

    /// <summary>La propia línea de estado ya muestra la fase nueva.</summary>
    public override void PhaseStarted(Phase phase, int cycle, int totalCycles, TimeSpan duration)
    {
    }

    public override void EventFired(TimerEvent timerEvent)
    {
        var message = SessionText.Describe(timerEvent);
        if (message is null)
        {
            return;
        }

        ClearLine();

        var color = timerEvent.CompletedPhase == Phase.Focus ? AnsiColor.Green : AnsiColor.Cyan;
        Stdout.WriteLine(_palette.Paint(color, message));
        Stdout.Flush();
    }

    public override void Frame(PomodoroTimer timer, bool paused)
    {
        var label = $"{SessionText.PhaseLabel(timer.Phase)} {timer.Cycle}/{timer.Plan.Cycles}";
        if (paused)
        {
            label += " · paused";
        }

        var bar = SessionText.BuildBar(timer.Progress, BarWidth);
        var clock = SessionText.FormatClock(timer.Remaining);
        var legend = paused ? PausedLegend : RunningLegend;

        var color = paused
            ? AnsiColor.Yellow
            : timer.Phase == Phase.Focus ? AnsiColor.Green : AnsiColor.Cyan;

        Redraw(
            string.Concat(
                _palette.Paint(color, label),
                "  ",
                _palette.Dim(bar),
                "  ",
                _palette.Bold(clock),
                "  ",
                _palette.Dim(legend)),
            label.Length + bar.Length + clock.Length + legend.Length + 6);
    }

    public override void Complete(string summary)
    {
        ClearLine();
        Stdout.WriteLine(summary);
        Stdout.Flush();
    }

    /// <summary>
    /// Reescribe la línea de estado. El ancho se calcula sobre el texto sin
    /// códigos ANSI (por eso lo recibe el llamador) y se rellena con espacios
    /// cuando la línea nueva es más corta, para no dejar restos.
    /// </summary>
    private void Redraw(string painted, int width)
    {
        var padding = Math.Max(0, _lineWidth - width);

        Stdout.Write('\r');
        Stdout.Write(painted);

        if (padding > 0)
        {
            Stdout.Write(new string(' ', padding));
        }

        _lineWidth = width;
        Stdout.Flush();
    }

    /// <summary>Borra la línea de estado y vuelve al principio de la línea.</summary>
    private void ClearLine()
    {
        if (_lineWidth == 0)
        {
            return;
        }

        Stdout.Write('\r');
        Stdout.Write(new string(' ', _lineWidth));
        Stdout.Write('\r');
        _lineWidth = 0;
    }
}
