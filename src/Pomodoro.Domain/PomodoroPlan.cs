namespace Pomodoro.Domain;

/// <summary>
/// Configuración de una sesión Pomodoro: cuánto dura cada bloque de foco,
/// cuánto cada descanso y cuántos ciclos (foco + descanso) se encadenan.
/// Es un registro inmutable, así que el timer recibe una copia segura.
/// </summary>
public sealed record PomodoroPlan(TimeSpan FocusDuration, TimeSpan BreakDuration, int Cycles)
{
    /// <summary>Plan clásico: 25 minutos de foco, 5 de descanso y 4 ciclos.</summary>
    public static PomodoroPlan Default { get; } = new(
        TimeSpan.FromMinutes(25),
        TimeSpan.FromMinutes(5),
        Cycles: 4);

    /// <summary>
    /// Verifica que el plan sea utilizable. Lo llama el constructor de
    /// <see cref="PomodoroTimer"/>, de modo que un timer nunca arranca con
    /// duraciones nulas o sin ciclos.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Si <see cref="FocusDuration"/> o <see cref="BreakDuration"/> no son
    /// positivas, o si <see cref="Cycles"/> es menor que 1.
    /// </exception>
    public void Validate()
    {
        if (FocusDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(FocusDuration),
                FocusDuration,
                "La duración del foco debe ser mayor que cero.");
        }

        if (BreakDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(BreakDuration),
                BreakDuration,
                "La duración del descanso debe ser mayor que cero.");
        }

        if (Cycles < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Cycles),
                Cycles,
                "La sesión debe tener al menos un ciclo.");
        }
    }
}
