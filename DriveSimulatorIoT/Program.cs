namespace DriveIoT.Simulator
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Connectin to Car Simulator...");

            Car car = new Car();
            car.StartSimulation();
        }
    }
}
