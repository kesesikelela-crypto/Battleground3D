using System;
using System.IO;

try
{
    using var game = new Battleground3D.Game1();
    game.Run();
}
catch (Exception ex)
{
    File.WriteAllText("crash_log.txt", ex.ToString());
    Console.Error.WriteLine(ex.ToString());
    throw;
}