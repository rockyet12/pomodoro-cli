namespace Pomodoro.Cli;

/// <summary>Órdenes que el usuario puede dar mientras corre una sesión.</summary>
internal enum ControlCommand
{
    /// <summary>Alternar pausa (<c>space</c>).</summary>
    Pause,

    /// <summary>Saltar la fase actual (<c>s</c>).</summary>
    Skip,

    /// <summary>Cortar la sesión y mostrar el resumen (<c>q</c>).</summary>
    Quit
}

/// <summary>
/// Fuente de controles de teclado. Se abstrae para poder correr el bucle sin
/// una terminal de verdad (los tests usan <see cref="SilentControlSource"/>).
/// </summary>
internal interface IControlSource
{
    /// <summary>
    /// Devuelve la siguiente orden disponible, si hay alguna. Nunca bloquea:
    /// el bucle de la sesión no puede quedarse esperando una tecla.
    /// </summary>
    bool TryRead(out ControlCommand command);
}

/// <summary>Fuente vacía: no hay controles (<c>--no-input</c> o stdin redirigido).</summary>
internal sealed class SilentControlSource : IControlSource
{
    /// <summary>Instancia compartida: no guarda estado.</summary>
    public static SilentControlSource Instance { get; } = new();

    public bool TryRead(out ControlCommand command)
    {
        command = default;
        return false;
    }
}

/// <summary>
/// Controles reales sobre <see cref="Console"/>. Solo se usa cuando stdin es la
/// terminal (no redirigida) y el usuario no pasó <c>--no-input</c>; en ese caso
/// consultar <see cref="Console.KeyAvailable"/> es seguro y no bloquea.
/// </summary>
internal sealed class ConsoleControlSource : IControlSource
{
    /// <summary>Instancia compartida: no guarda estado.</summary>
    public static ConsoleControlSource Instance { get; } = new();

    public bool TryRead(out ControlCommand command)
    {
        command = default;

        try
        {
            if (!Console.KeyAvailable)
            {
                return false;
            }

            // Se leen todas las teclas pendientes para no acumular un buffer:
            // solo importan space, s y q.
            var key = Console.ReadKey(intercept: true).KeyChar;

            switch (key)
            {
                case ' ':
                    command = ControlCommand.Pause;
                    return true;
                case 's' or 'S':
                    command = ControlCommand.Skip;
                    return true;
                case 'q' or 'Q':
                    command = ControlCommand.Quit;
                    return true;
                default:
                    return false;
            }
        }
        catch (InvalidOperationException)
        {
            // Sin consola interactiva disponible: se sigue sin controles.
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
