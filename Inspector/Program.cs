using System;
using System.Reflection;
using System.IO;
using System.Linq;

class Program
{
    static void Main(string[] args)
    {
        string binPath = @"d:\DEV\PLCMotionControl\MotionControl.Desktop\bin\Debug\net8.0-windows";
        try
        {
            // Load ClientsInterfaces first to ensure context
            var asmInterfaces = Assembly.LoadFrom(Path.Combine(binPath, "ClientsInterfaces.dll"));
            
            var asm = Assembly.LoadFrom(Path.Combine(binPath, "MQTTClient.dll"));
            var type = asm.GetType("MQTTClient.MQTTProtocol");
            Console.WriteLine($"Type: {type.FullName}");
            
            var interfaceType = asmInterfaces.GetType("ClientsInterfaces.IClientProtocol");
            Console.WriteLine($"Implements IClientProtocol: {interfaceType.IsAssignableFrom(type)}");

            var method = type.GetMethod("SendSync");
            if (method != null)
            {
                Console.WriteLine($"Method SendSync found: {method}");
            }
            else
            {
                Console.WriteLine("Method SendSync NOT found");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex}");
        }
    }
}
