namespace Pomodoro.Cli;

/// <summary>
/// Opciones de línea de comandos ya interpretadas.
///
/// El parseo es manual a propósito: el CLI no arrastra dependencias externas
/// (ni siquiera System.CommandLine). <see cref="Error"/> conserva el mensaje
/// del primer problema encontrado para que la aplicación lo muestre y salga
/// con código 2.
/// </summary>
internal sealed record CliOptions
{
    /// <summary>Duración de una sesión de foco (<c>--focus</c>). Por defecto, 25 minutos.</summary>
    public TimeSpan Focus { get; init; } = TimeSpan.FromMinutes(25);

    /// <summary>Duración de un descanso (<c>--break</c>). Por defecto, 5 minutos.</summary>
    public TimeSpan Break { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>Cantidad de sesiones de foco (<c>--cycles</c>). Por defecto, 4.</summary>
    public int Cycles { get; init; } = 4;

    /// <summary>Desactivar los códigos ANSI (<c>--no-color</c>).</summary>
    public bool NoColor { get; init; }

    /// <summary>Desactivar los controles de teclado (<c>--no-input</c>).</summary>
    public bool NoInput { get; init; }

    /// <summary>Mostrar la ayuda y salir con código 0 (<c>-h</c> / <c>--help</c>).</summary>
    public bool ShowHelp { get; init; }

    /// <summary>Mostrar la versión y salir con código 0 (<c>--version</c>).</summary>
    public bool ShowVersion { get; init; }

    /// <summary>Error de uso detectado durante el parseo, o null si todo está bien.</summary>
    public string? Error { get; init; }

    /// <summary>
    /// Interpreta los argumentos del proceso.
    ///
    /// Gramática soportada: <c>pomodoro [opciones]</c>. Cada opción con valor
    /// acepta las dos formas habituales (<c>--focus 25m</c> y <c>--focus=25m</c>).
    /// Se registra el primer error y se sigue parseando, para que <c>--help</c>
    /// y <c>--version</c> ganen siempre.
    /// </summary>
    public static CliOptions Parse(IReadOnlyList<string> args)
    {
        var focus = TimeSpan.FromMinutes(25);
        var rest = TimeSpan.FromMinutes(5);
        var cycles = 4;
        string? error = null;
        var noColor = false;
        var noInput = false;
        var showHelp = false;
        var showVersion = false;

        for (var index = 0; index < args.Count; index++)
        {
            var argument = args[index] ?? string.Empty;

            switch (argument)
            {
                case "-h" or "--help":
                    showHelp = true;
                    break;

                case "--version":
                    showVersion = true;
                    break;

                case "--no-color":
                    noColor = true;
                    break;

                case "--no-input":
                    noInput = true;
                    break;

                case "--focus" or "--break":
                    var name = argument;
                    if (!TryTakeValue(args, ref index, name, ref error, out var durationText))
                    {
                        break;
                    }

                    if (DurationParser.TryParse(durationText, out var parsed, out var durationError))
                    {
                        if (name == "--focus")
                        {
                            focus = parsed;
                        }
                        else
                        {
                            rest = parsed;
                        }
                    }
                    else
                    {
                        error ??= $"{name}: {durationError}.";
                    }

                    break;

                case "--cycles":
                    if (!TryTakeValue(args, ref index, argument, ref error, out var cyclesText))
                    {
                        break;
                    }

                    if (int.TryParse(cyclesText, out var parsedCycles) && parsedCycles >= 1)
                    {
                        cycles = parsedCycles;
                    }
                    else
                    {
                        error ??= "--cycles: expected a whole number greater than or equal to 1.";
                    }

                    break;

                default:
                    if (TryParseInlineValue(argument, "--focus", ref focus, ref error)
                        || TryParseInlineValue(argument, "--break", ref rest, ref error)
                        || TryParseInlineCycles(argument, ref cycles, ref error))
                    {
                        break;
                    }

                    if (argument.Length > 1 && argument[0] == '-')
                    {
                        error ??= $"Unknown option '{argument}'.";
                    }
                    else
                    {
                        error ??= $"Unexpected argument '{argument}'.";
                    }

                    break;
            }
        }

        return new CliOptions
        {
            Focus = focus,
            Break = rest,
            Cycles = cycles,
            NoColor = noColor,
            NoInput = noInput,
            ShowHelp = showHelp,
            ShowVersion = showVersion,
            Error = error
        };
    }

    /// <summary>
    /// Consume el valor que sigue a una opción. Un valor ausente o que empieza
    /// con guion se trata como error de uso: evita que <c>--focus --cycles 2</c>
    /// se lea como una duración.
    /// </summary>
    private static bool TryTakeValue(
        IReadOnlyList<string> args,
        ref int index,
        string option,
        ref string? error,
        out string value)
    {
        value = string.Empty;

        if (index + 1 >= args.Count)
        {
            error ??= $"{option}: missing value.";
            return false;
        }

        var candidate = args[index + 1] ?? string.Empty;
        if (candidate.Length == 0 || (candidate[0] == '-' && candidate.Length > 1))
        {
            error ??= $"{option}: missing value.";
            return false;
        }

        index++;
        value = candidate;
        return true;
    }

    /// <summary>Interpreta la forma <c>--focus=25m</c> (y su equivalente para el descanso).</summary>
    private static bool TryParseInlineValue(string argument, string option, ref TimeSpan target, ref string? error)
    {
        var prefix = option + "=";
        if (!argument.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var value = argument[prefix.Length..];
        if (DurationParser.TryParse(value, out var parsed, out var durationError))
        {
            target = parsed;
        }
        else
        {
            error ??= $"{option}: {durationError}.";
        }

        return true;
    }

    /// <summary>Interpreta la forma <c>--cycles=4</c>.</summary>
    private static bool TryParseInlineCycles(string argument, ref int cycles, ref string? error)
    {
        const string prefix = "--cycles=";
        if (!argument.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        if (int.TryParse(argument[prefix.Length..], out var parsed) && parsed >= 1)
        {
            cycles = parsed;
        }
        else
        {
            error ??= "--cycles: expected a whole number greater than or equal to 1.";
        }

        return true;
    }
}
