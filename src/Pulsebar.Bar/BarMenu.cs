namespace Pulsebar.Bar;

internal static class BarMenu
{
    public static IReadOnlyList<BarCommand> GetCommands(BarMode mode)
    {
        return mode switch
        {
            BarMode.Moving => [BarCommand.Fix, BarCommand.Exit],
            BarMode.Hidden => [BarCommand.Show, BarCommand.Configure, BarCommand.Exit],
            _ => [BarCommand.Move, BarCommand.Hide, BarCommand.Configure, BarCommand.Exit],
        };
    }

    public static string GetText(BarCommand command)
    {
        return command switch
        {
            BarCommand.Move => "Mover",
            BarCommand.Fix => "Fijar",
            BarCommand.Hide => "Ocultar",
            BarCommand.Show => "Mostrar",
            BarCommand.Configure => "Configuración",
            BarCommand.Exit => "Salir",
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };
    }
}
