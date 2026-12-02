public static class ModelMain
{
    public static int Main(string[] args)
    {
        try { RawEvidenceModels.Run(args[0]); return 0; }
        catch (System.Exception error) { System.Console.Error.WriteLine(error); return 1; }
    }
}
