using Pomodoro.Domain;

namespace Pomodoro.Cli;

/// <summary>
/// Cadenas y formato compartidos por los dos renders: etiquetas de fase,
/// reloj, barra de progreso, traducción de eventos y resumen final.
///
/// Todo el texto de la UI va en inglés; los valores se formatean siempre igual
/// para que la salida redirigida sea determinista.
/// </summary>
internal static class SessionText
{
    private const char BarFull = '█';
    private const char BarEmpty = '░';

    /// <summary>Etiqueta visible de una fase.</summary>
    public static string PhaseLabel(Phase phase) => phase == Phase.Focus ? "Focus" : "Break";

    /// <summary>
    /// Traduce un evento del dominio al mensaje para el usuario. Un
    /// <see cref="TimerEventType.SessionCompleted"/> devuelve null porque su
    /// información la comunica el resumen final.
    /// </summary>
    public static string? Describe(TimerEvent timerEvent) => timerEvent.Type switch
    {
        TimerEventType.PhaseCompleted when timerEvent.CompletedPhase == Phase.Focus => "Focus session complete",
        TimerEventType.PhaseCompleted => "Break complete",
        _ => null
    };

    /// <summary>
    /// Reloj corto del tiempo restante: <c>mm:ss</c> en el rango normal, con
    /// horas cuando la fase es larga y en milisegundos cuando dura menos de un
    /// segundo (el caso de los tests rápidos).
    /// </summary>
    public static string FormatClock(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            value = TimeSpan.Zero;
        }

        if (value == TimeSpan.Zero)
        {
            return "00:00";
        }

        if (value < TimeSpan.FromSeconds(1))
        {
            return $"{value.TotalMilliseconds:0}ms";
        }

        if (value >= TimeSpan.FromHours(1))
        {
            var hours = (int)value.TotalHours;
            return $"{hours}:{value.Minutes:00}:{value.Seconds:00}";
        }

        var seconds = (int)Math.Round(value.TotalSeconds);
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }

    /// <summary>Barra de progreso de ancho fijo: llena con <c>█</c> y vacía con <c>░</c>.</summary>
    public static string BuildBar(double progress, int width)
    {
        if (width <= 0)
        {
            return string.Empty;
        }

        var clamped = double.IsNaN(progress) ? 0d : Math.Clamp(progress, 0d, 1d);
        var filled = (int)Math.Round(clamped * width);

        return string.Concat(new string(BarFull, filled), new string(BarEmpty, width - filled));
    }

    /// <summary>
    /// Resumen final: <c>Session complete · 2 focus sessions · 50m focused</c>,
    /// o <c>Stopped early · ...</c> si se cortó con <c>q</c> o Ctrl+C.
    /// </summary>
    public static string Summary(SessionOutcome outcome, PomodoroTimer timer, AnsiPalette? palette = null)
    {
        var paint = palette ?? AnsiPalette.Plain;

        var headline = outcome == SessionOutcome.Completed
            ? paint.Green("Session complete")
            : paint.Yellow("Stopped early");

        return $"{headline} · {DescribeSessions(timer.CompletedFocusSessions)} · {FormatFocused(timer.FocusedTime)} focused";
    }

    /// <summary>Cuenta de sesiones de foco completadas, con plural correcto.</summary>
    public static string DescribeSessions(int sessions) =>
        sessions == 1 ? "1 focus session" : $"{sessions} focus sessions";

    /// <summary>
    /// Tiempo de foco acumulado: <c>25m</c>, <c>50m</c>, o <c>1h 05m</c> cuando
    /// pasa de la hora.
    /// </summary>
    public static string FormatFocused(TimeSpan focused)
    {
        var minutes = (int)Math.Round(Math.Max(0d, focused.TotalMinutes));

        if (minutes < 60)
        {
            return $"{minutes}m";
        }

        return $"{minutes / 60}h {minutes % 60:00}m";
    }
}
