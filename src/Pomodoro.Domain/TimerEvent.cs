namespace Pomodoro.Domain;

/// <summary>
/// Hito emitido por <see cref="PomodoroTimer"/> al consumir tiempo. Es un
/// registro inmutable: el timer genera uno por cada fase que se completa,
/// en orden cronológico.
/// </summary>
/// <param name="Type">Indica si terminó una fase intermedia o la sesión entera.</param>
/// <param name="CompletedPhase">Fase que acaba de terminar.</param>
/// <param name="NextPhase">
/// Fase que arranca a continuación, o <c>null</c> cuando la sesión terminó y
/// ya no hay fase siguiente.
/// </param>
/// <param name="Cycle">
/// Ciclo de foco al que pertenece el evento. Es el ciclo de la fase
/// completada, no el de la fase que arranca.
/// </param>
public sealed record TimerEvent(
    TimerEventType Type,
    Phase CompletedPhase,
    Phase? NextPhase,
    int Cycle);
