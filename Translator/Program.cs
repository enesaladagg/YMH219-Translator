namespace Translator;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Form { Text = "Çeviri Stüdyosu", Width = 960, Height = 620 });
    }
}
