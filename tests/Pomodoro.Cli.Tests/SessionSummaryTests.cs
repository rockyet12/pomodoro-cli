using Pomodoro.Cli;
using Pomodoro.Domain;

namespace Pomodoro.Cli.Tests;

/// <summary>
/// Pruebas del resumen final y del formato de tiempos, sin pasar por la
/// terminal: se construye un <see cref="PomodoroTimer"/> real y se lo lleva
/// hasta el estado deseado con ticks acotados por el tiempo restante.
/// </summary>
public sealed class SessionSummaryTests
{
    [Fact]
    public void SesionCompleta_ResumeCantidadDeSesionesYMinutos()
    {
        var timer = CreateTimer(focusMinutes: 25, breakMinutes: 5, cycles: 2);
        RunToCompletion(timer);

        var summary = SessionText.Summary(SessionOutcome.Completed, timer);

        Assert.Equal("Session complete · 2 focus sessions · 50m focused", summary);
    }

    [Fact]
    public void SesionDeUnaHora_FormateaHorasYMinutos()
    {
        var timer = CreateTimer(focusMinutes: 65, breakMinutes: 5, cycles: 1);
        RunToCompletion(timer);

        var summary = SessionText.Summary(SessionOutcome.Completed, timer);

        Assert.Equal("Session complete · 1 focus session · 1h 05m focused", summary);
    }

    [Fact]
    public void SesionCortada_UsaStoppedEarlyYLoCompletado()
    {
        var timer = CreateTimer(focusMinutes: 25, breakMinutes: 5, cycles: 2);
        AdvanceUntilFocusSessions(timer, 1);

        var summary = SessionText.Summary(SessionOutcome.Stopped, timer);

        Assert.StartsWith("Stopped early", summary, StringComparison.Ordinal);
        Assert.Contains("1 focus session", summary);
        Assert.Contains("25m focused", summary);
    }

    [Theory]
    [InlineData(0, "0m")]
    [InlineData(25, "25m")]
    [InlineData(65, "1h 05m")]
    [InlineData(120, "2h 00m")]
    public void FormatFocused_UsaMinutosOHoras(int minutes, string expected)
    {
        Assert.Equal(expected, SessionText.FormatFocused(TimeSpan.FromMinutes(minutes)));
    }

    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(1500, "25:00")]
    [InlineData(90, "01:30")]
    public void FormatClock_UsaMinutosYSegundos(int seconds, string expected)
    {
        Assert.Equal(expected, SessionText.FormatClock(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void FormatClock_UsaMilisegundosEnDuracionesMuyCortas()
    {
        Assert.Equal("10ms", SessionText.FormatClock(TimeSpan.FromMilliseconds(10)));
    }

    private static PomodoroTimer CreateTimer(int focusMinutes, int breakMinutes, int cycles) =>
        new(new PomodoroPlan(TimeSpan.FromMinutes(focusMinutes), TimeSpan.FromMinutes(breakMinutes), cycles));

    /// <summary>
    /// Avanza el timer con pasos que nunca superan el tiempo restante, para no
    /// depender de cómo reparte el dominio el excedente de un tick grande.
    /// </summary>
    private static void RunToCompletion(PomodoroTimer timer)
    {
        for (var guard = 0; !timer.IsCompleted && guard < 10_000; guard++)
        {
            Step(timer);
        }

        Assert.True(timer.IsCompleted, "El timer debería haber completado el plan.");
    }

    /// <summary>Corre el timer hasta completar la cantidad de sesiones de foco pedida.</summary>
    private static void AdvanceUntilFocusSessions(PomodoroTimer timer, int sessions)
    {
        for (var guard = 0; timer.CompletedFocusSessions < sessions && guard < 10_000; guard++)
        {
            Step(timer);
        }

        Assert.True(
            timer.CompletedFocusSessions >= sessions,
            "El timer debería haber completado al menos una sesión de foco.");
    }

    private static void Step(PomodoroTimer timer)
    {
        var step = TimeSpan.FromSeconds(30);
        var remaining = timer.Remaining;
        timer.Tick(remaining > TimeSpan.Zero && remaining < step ? remaining : step);
    }
}
