using System.Reflection;

namespace Pomodoro.Cli;

/// <summary>
/// Textos de ayuda, uso corto y versión. Se mantienen fuera del flujo para
/// poder testear la salida sin ejecutar el proceso.
///
/// La UI va en inglés (es la lengua de trabajo del CLI); el README queda en
/// español.
/// </summary>
internal static class HelpText
{
    /// <summary>Nombre del ejecutable tal como lo ve el usuario.</summary>
    public const string ProgramName = "pomodoro";

    /// <summary>Recordatorio de una línea que acompaña a los errores de uso.</summary>
    public const string ShortUsage =
        "Usage: pomodoro [options]  ·  run 'pomodoro --help' for details.";

    /// <summary>
    /// Ayuda completa: uso, opciones, controles, códigos de salida y ejemplos.
    /// </summary>
    public const string Usage = """
        pomodoro — a tiny Pomodoro timer that lives in your terminal.

        Usage:
          pomodoro [options]

        Options:
          --focus <duration>   Length of a focus session. Default: 25m.
          --break <duration>   Length of a break. Default: 5m.
          --cycles <n>         How many focus sessions to run. Default: 4.
          --no-color           Disable ANSI colors, even on a terminal.
          --no-input           Disable the keyboard controls.
          -h, --help           Show this help.
          --version            Show the program version.

        Durations:
          A whole number with an optional unit: ms, s, m or h.
          A bare number means minutes, so 25 and 25m are the same.
          50ms, 90s, 25m and 1h are all valid.

        Controls (only when the terminal is interactive):
          space    Pause or resume the current phase.
          s        Skip the current phase.
          q        Quit and print what you completed so far.
          Ctrl+C   Quit right away (exit code 130).

        Exit codes:
          0    The plan finished, or you quit early with q.
          2    Invalid usage: unknown option, bad value or missing value.
          130  Interrupted with Ctrl+C.

        Examples:
          pomodoro
          pomodoro --focus 50m --break 10m --cycles 2
          pomodoro --focus=90s --break=20s --cycles=3 --no-color
          pomodoro --no-input --no-color
        """;

    /// <summary>Línea de versión, tomada del assembly en tiempo de ejecución.</summary>
    public static string VersionLine()
    {
        var informational = typeof(HelpText).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        if (string.IsNullOrWhiteSpace(informational))
        {
            return ProgramName;
        }

        // Las compilaciones con SourceLink añaden "+<commit>"; al usuario no le
        // aporta nada, así que se recorta.
        var separator = informational.IndexOf('+', StringComparison.Ordinal);
        var version = separator > 0 ? informational[..separator] : informational;

        return $"{ProgramName} {version}";
    }
}
