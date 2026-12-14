using System.Diagnostics;
using Pomodoro.Domain;

namespace Pomodoro.Cli;

/// <summary>Cómo terminó la sesión.</summary>
internal enum SessionOutcome
{
    /// <summary>Se completaron todas las sesiones de foco del plan.</summary>
    Completed,

    /// <summary>El usuario cortó con <c>q</c>.</summary>
    Stopped,

    /// <summary>Se interrumpió con Ctrl+C.</summary>
    Cancelled
}

/// <summary>
/// Bucle temporal de la sesión: mide el tiempo con <see cref="Stopwatch"/>,
/// alimenta al <see cref="PomodoroTimer"/> y deja que el render haga su trabajo.
///
/// El CLI no usa un <c>Timer</c> del sistema: el tiempo es siempre el que
/// realmente pasó (reloj de pared), así que una máquina cargada no adelanta ni
/// atrasa los ticks. Mientras está en pausa no se llama a <c>Tick</c>.
/// </summary>
internal static class SessionRunner
{
    /// <summary>
    /// Intervalo de refresco del render. Se recorta cuando a la fase le queda
    /// menos que eso, para que las fases cortas (los tests usan milisegundos)
    /// no se pasen de largo.
    /// </summary>
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Corre la sesión hasta que el plan termina, el usuario corta o se
    /// cancela el token.
    /// </summary>
    public static async Task<SessionOutcome> RunAsync(
        PomodoroTimer timer,
        SessionRenderer renderer,
        IControlSource controls,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var lastSample = TimeSpan.Zero;
        var paused = false;
        var phaseKey = (timer.Phase, timer.Cycle);

        // Los eventos que mueven de fase pueden venir de Tick o de Skip; el
        // aviso de "fase nueva" se emite una sola vez y desde un único lugar.
        void ApplyEvents(IReadOnlyList<TimerEvent> events)
        {
            foreach (var timerEvent in events)
            {
                renderer.EventFired(timerEvent);
            }

            var key = (timer.Phase, timer.Cycle);
            if (timer.IsCompleted || key == phaseKey)
            {
                return;
            }

            phaseKey = key;
            renderer.PhaseStarted(timer.Phase, timer.Cycle, timer.Plan.Cycles, timer.PhaseDuration);
        }

        renderer.PhaseStarted(timer.Phase, timer.Cycle, timer.Plan.Cycles, timer.PhaseDuration);
        renderer.Frame(timer, paused);

        while (!timer.IsCompleted)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return SessionOutcome.Cancelled;
            }

            var quit = false;
            while (controls.TryRead(out var command))
            {
                switch (command)
                {
                    case ControlCommand.Pause:
                        paused = !paused;
                        renderer.Frame(timer, paused);
                        break;

                    case ControlCommand.Skip:
                        ApplyEvents(timer.Skip());
                        lastSample = stopwatch.Elapsed;
                        if (!timer.IsCompleted)
                        {
                            renderer.Frame(timer, paused);
                        }

                        break;

                    default:
                        quit = true;
                        break;
                }

                if (quit || timer.IsCompleted)
                {
                    break;
                }
            }

            if (quit)
            {
                return SessionOutcome.Stopped;
            }

            if (timer.IsCompleted)
            {
                break;
            }

            var wait = FrameInterval;
            if (!paused && timer.Remaining > TimeSpan.Zero && timer.Remaining < wait)
            {
                wait = timer.Remaining;
            }

            try
            {
                await Task.Delay(wait, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return SessionOutcome.Cancelled;
            }

            var now = stopwatch.Elapsed;
            var elapsed = now - lastSample;
            lastSample = now;

            if (!paused && elapsed > TimeSpan.Zero)
            {
                ApplyEvents(timer.Tick(elapsed));
            }

            renderer.Frame(timer, paused);
        }

        return SessionOutcome.Completed;
    }
}
