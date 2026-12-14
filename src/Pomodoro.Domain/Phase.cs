namespace Pomodoro.Domain;

/// <summary>
/// Fase del ciclo Pomodoro: el bloque de trabajo (<see cref="Focus"/>) o el
/// descanso corto que lo sigue (<see cref="Break"/>).
/// </summary>
public enum Phase
{
    /// <summary>Bloque de concentración; es la fase con la que arranca el timer.</summary>
    Focus,

    /// <summary>Descanso que se disfruta entre dos bloques de concentración.</summary>
    Break
}

/// <summary>
/// Tipo de hito que reporta el timer al consumir tiempo.
/// </summary>
public enum TimerEventType
{
    /// <summary>Terminó una fase y todavía queda sesión por delante.</summary>
    PhaseCompleted,

    /// <summary>Terminó el último bloque de concentración: la sesión está completa.</summary>
    SessionCompleted
}
