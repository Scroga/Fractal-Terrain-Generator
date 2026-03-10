namespace TerrainGenerator;

internal class Program
{
  private static void Main (string[] args)
  {
    try
    {
      TerrainProgram program = new();
      program.Run(args);
    }
    catch (Exception ex)
    {
      Console.WriteLine(ex.Message);
    }
  }
}
