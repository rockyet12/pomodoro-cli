// El contrato público exige que la propiedad se llame igual que el enum
// (Phase). Dentro de la clase, el nombre simple "Phase" resuelve a la
// propiedad, así que usamos este alias para referirnos al tipo sin ambigüedad.
using PhaseKind = Pomodoro.Domain.Phase;

namespace Pomodoro.Domain;

/// <summary>
/// Motor del Pomodoro: una máquina de estados pura, sin relojes ni hilos.
/// El tiempo entra únicamente por <see cref="Tick"/> (tiempo transcurrido) o
/// por <see cref="Skip"/> (adelantar la fase actual), de modo que el
/// comportamiento es determinista y fácil de testear.
///
/// El timer arranca siempre en la fase de foco del ciclo 1 y avanza en este
/// orden: foco 1, descanso 1, foco 2, descanso 2, ... foco N. El último foco
/// no tiene descanso posterior: completa la sesión.
/// </summary>
public sealed class PomodoroTimer
{
    /// <summary>Plan que gobierna la sesión.</summary>
    public PomodoroPlan Plan { get; }

    /// <summary>Fase que está corriendo ahora mismo.</summary>
    public PhaseKind Phase { get; private set; }

    /// <summary>Ciclo de foco actual, con base 1.</summary>
    public int Cycle { get; private set; }

    /// <summary>Tiempo que le falta a la fase actual para completarse.</summary>
    public TimeSpan Remaining { get; private set; }

    /// <summary>Duración total de la fase actual.</summary>
    public TimeSpan PhaseDuration { get; private set; }

    /// <summary>Indica si el último foco ya terminó y no queda nada por correr.</summary>
    public bool IsCompleted { get; private set; }

    /// <summary>Cantidad de bloques de foco terminados (o salteados).</summary>
    public int CompletedFocusSessions { get; private set; }

    /// <summary>Tiempo de foco acumulado por las sesiones ya completadas.</summary>
    public TimeSpan FocusedTime => Plan.FocusDuration * CompletedFocusSessions;

    /// <summary>
    /// Avance de la fase actual: 0.0 al empezarla y 1.0 justo al completarla.
    /// Al arrancar la fase siguiente vuelve a 0.0.
    /// </summary>
    public double Progress => Math.Clamp(1.0 - (Remaining / PhaseDuration), 0.0, 1.0);

    /// <summary>
    /// Crea el timer validando el plan. Arranca en foco, ciclo 1 y con la fase
    /// de foco entera por delante.
    /// </summary>
    /// <param name="plan">Plan de la sesión; se valida antes de usarlo.</param>
    /// <exception cref="ArgumentNullException">Si <paramref name="plan"/> es <c>null</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si el plan no es válido.</exception>
    public PomodoroTimer(PomodoroPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        plan.Validate();

        Plan = plan;
        Phase = PhaseKind.Focus;
        Cycle = 1;
        PhaseDuration = plan.FocusDuration;
        Remaining = plan.FocusDuration;
    }

    /// <summary>
    /// Consume <paramref name="elapsed"/> tiempo con acarreo: si el tiempo
    /// supera la fase actual, la completa y sigue consumiendo el excedente en
    /// las fases siguientes, emitiendo un evento por cada una en orden.
    ///
    /// Si el excedente llega más allá del último foco, la sesión se cierra en
    /// ese punto y el tiempo sobrante se descarta (no queda descanso que correr).
    /// </summary>
    /// <param name="elapsed">Tiempo transcurrido; no puede ser negativo.</param>
    /// <returns>Eventos de las fases completadas, de más antigua a más reciente.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Si <paramref name="elapsed"/> es negativo.
    /// </exception>
    public IReadOnlyList<TimerEvent> Tick(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(elapsed),
                elapsed,
                "El tiempo transcurrido no puede ser negativo.");
        }

        if (elapsed == TimeSpan.Zero || IsCompleted)
        {
            return [];
        }

        var events = new List<TimerEvent>();
        var pending = elapsed;

        // El bucle se detiene al agotar el tiempo o al cerrar la sesión.
        while (pending > TimeSpan.Zero && !IsCompleted)
        {
            if (pending < Remaining)
            {
                Remaining -= pending;
                pending = TimeSpan.Zero;
                continue;
            }

            // Se consume lo que quedaba de la fase y se completa.
            pending -= Remaining;
            Remaining = TimeSpan.Zero;
            CompleteCurrentPhase(events);
        }

        return events;
    }

    /// <summary>
    /// Adelanta la fase actual como si su tiempo restante hubiera transcurrido
    /// por completo, sin acarrear excedente. Un foco salteado cuenta como
    /// sesión completada, igual que si hubiera terminado solo.
    /// </summary>
    /// <returns>Eventos generados; lista vacía si la sesión ya había terminado.</returns>
    public IReadOnlyList<TimerEvent> Skip()
    {
        if (IsCompleted)
        {
            return [];
        }

        // Mientras la sesión está viva, Remaining siempre es mayor que cero,
        // así que esto completa exactamente una fase.
        return Tick(Remaining);
    }

    /// <summary>
    /// Completa la fase en curso y, si corresponde, arranca la siguiente.
    /// El excedente de tiempo lo maneja <see cref="Tick"/>.
    /// </summary>
    private void CompleteCurrentPhase(List<TimerEvent> events)
    {
        if (Phase == PhaseKind.Focus)
        {
            CompletedFocusSessions++;

            if (Cycle == Plan.Cycles)
            {
                // Último foco: no hay descanso posterior, la sesión termina acá.
                events.Add(new TimerEvent(
                    TimerEventType.SessionCompleted,
                    PhaseKind.Focus,
                    NextPhase: null,
                    Cycle));

                IsCompleted = true;
                Phase = PhaseKind.Focus;
                PhaseDuration = Plan.FocusDuration;
                Remaining = TimeSpan.Zero;
                return;
            }

            events.Add(new TimerEvent(
                TimerEventType.PhaseCompleted,
                PhaseKind.Focus,
                PhaseKind.Break,
                Cycle));

            StartPhase(PhaseKind.Break, Plan.BreakDuration);
            return;
        }

        events.Add(new TimerEvent(
            TimerEventType.PhaseCompleted,
            PhaseKind.Break,
            PhaseKind.Focus,
            Cycle));

        Cycle++;
        StartPhase(PhaseKind.Focus, Plan.FocusDuration);
    }

    /// <summary>Deja corriendo una fase nueva, con su tiempo completo por delante.</summary>
    private void StartPhase(PhaseKind phase, TimeSpan duration)
    {
        Phase = phase;
        PhaseDuration = duration;
        Remaining = duration;
    }
}
