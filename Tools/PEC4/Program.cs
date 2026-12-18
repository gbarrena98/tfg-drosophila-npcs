using System;
using NpcLab.Runtime;

internal static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length != 2) { Console.Error.WriteLine("Usage: Study cases.csv new_output_directory"); return 2; }
        try
        {
            Study.Run(args[0], args[1], ".NET " + Environment.Version + ", " + Environment.OSVersion, false);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
