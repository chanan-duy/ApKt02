using System.IO.Pipes;
using System.Text;

namespace Server;

public static class Logic
{
	public static async Task RunLogic()
	{
		await using var pipeServer = new NamedPipeServerStream("ThisPipe02", PipeDirection.In);

		Console.WriteLine("Waiting for clients to connect...");

		await pipeServer.WaitForConnectionAsync();

		Console.WriteLine("Client is connected");

		var buffer = new byte[1024 * 10];
		while (true)
		{
			var bytesRead = await pipeServer.ReadAsync(buffer);
			if (bytesRead <= 0)
			{
				continue;
			}

			var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
			Console.WriteLine($"Received: {message}");
		}
	}
}
