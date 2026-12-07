using System.Text;

namespace CEConsole;

internal class Program
{
    static void Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;
        var app = new Menu();
        try
        {
            app.Run();
        }
        catch (EndOfStreamException)
        {
            Console.WriteLine("Ввод завершён.");
        }
    }
}
