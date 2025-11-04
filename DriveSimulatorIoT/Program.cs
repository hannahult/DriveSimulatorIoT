using DotNetEnv;
namespace DriveIoT.Simulator
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Connectin to Car Simulator...");
            
            Env.Load();

            Car car = new Car();
            await car.StartSimulation();

            Console.WriteLine("Simulation ended. Press any key to exit.");
            Console.ReadKey();
        }
    }
}
