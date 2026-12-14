using Pomodoro.Cli;

// Punto de entrada mínimo: toda la lógica vive en CliApplication.RunAsync para
// poder ejercitarla desde los tests sin lanzar un proceso externo.
return await CliApplication.RunAsync(args, Console.Out, Console.Error, Console.In);
