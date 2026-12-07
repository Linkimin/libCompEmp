namespace CEConsole;

internal static class ConsoleInput
{
    public static string? ReadString(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim();
    }

    public static int ReadInt(string prompt)
    {
        while (true)
        {
            string input = ReadString(prompt) ?? throw new EndOfStreamException();
            if (int.TryParse(input, out int number))
                return number;

            ViewUtils.PrintError("Введите целое число.");
        }
    }

    public static string ReadName(string prompt)
    {
        while (true)
        {
            string name = ReadString(prompt) ?? throw new EndOfStreamException();
            if (name.Length > 0)
                return name;

            ViewUtils.PrintError("Поле не может быть пустым.");
        }
    }

    public static bool Confirm(string prompt = "Подтвердить действие?")
    {
        while (true)
        {
            string answer = ReadString(prompt + " (да/нет): ") ?? throw new EndOfStreamException();
            switch (answer.ToLowerInvariant())
            {
                case "да":
                case "д":
                case "yes":
                case "y":
                    return true;
                case "нет":
                case "н":
                case "no":
                case "n":
                    return false;
                default:
                    ViewUtils.PrintError("Введите «да» или «нет».");
                    break;
            }
        }
    }

    public static void Pause()
    {
        if (!Console.IsInputRedirected)
        {
            Console.WriteLine();
            ReadString("Нажмите Enter для продолжения.");
        }
    }
}
