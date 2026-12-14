namespace Pomodoro.Cli;

/// <summary>Colores de la paleta, independientes del código ANSI concreto.</summary>
internal enum AnsiColor
{
    Green,
    Cyan,
    Yellow,
    Dim,
    Bold
}

/// <summary>
/// Colores ANSI del CLI. La paleta se construye "apagada" cuando la salida está
/// redirigida, cuando el usuario pasa <c>--no-color</c> o cuando existe la
/// variable <c>NO_COLOR</c>; en ese modo todos los métodos devuelven el texto
/// intacto, sin secuencias de escape.
/// </summary>
internal sealed class AnsiPalette
{
    private const string ResetCode = "\u001b[0m";

    private readonly bool _enabled;

    private AnsiPalette(bool enabled) => _enabled = enabled;

    /// <summary>Paleta sin colores: ideal para pipes, archivos y tests.</summary>
    public static AnsiPalette Plain { get; } = new(false);

    /// <summary>Paleta con secuencias ANSI para terminales interactivas.</summary>
    public static AnsiPalette Color { get; } = new(true);

    /// <summary>Verdadero si la paleta emite secuencias de escape.</summary>
    public bool Enabled => _enabled;

    public string Green(string text) => Paint(AnsiColor.Green, text);

    public string Cyan(string text) => Paint(AnsiColor.Cyan, text);

    public string Yellow(string text) => Paint(AnsiColor.Yellow, text);

    public string Dim(string text) => Paint(AnsiColor.Dim, text);

    public string Bold(string text) => Paint(AnsiColor.Bold, text);

    /// <summary>
    /// Aplica un color elegido en tiempo de ejecución (por ejemplo según la
    /// fase o el estado de pausa).
    /// </summary>
    public string Paint(AnsiColor color, string text) =>
        _enabled ? string.Concat(Code(color), text, ResetCode) : text;

    private static string Code(AnsiColor color) => color switch
    {
        AnsiColor.Green => "\u001b[32m",
        AnsiColor.Cyan => "\u001b[36m",
        AnsiColor.Yellow => "\u001b[33m",
        AnsiColor.Dim => "\u001b[2m",
        _ => "\u001b[1m"
    };
}
