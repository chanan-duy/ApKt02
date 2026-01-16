using System.IO.Pipes;
using System.Text;

namespace Sender;

public static class Logic
{
	public static async Task RunLogic()
	{
		await using var pipeClient = new NamedPipeClientStream(".", "ThisPipe02", PipeDirection.Out);

		Console.WriteLine("Connecting to the pipe...");

		try
		{
			await pipeClient.ConnectAsync();
		}
		catch (Exception e)
		{
			Console.WriteLine("Failed connecting to the pipe:");
			Console.WriteLine(e);
			return;
		}

		Console.WriteLine("Connected.");

		await RunUserLoop(pipeClient);
	}

	private static async Task RunUserLoop(NamedPipeClientStream pipeClient)
	{
		while (await HandleUser(pipeClient))
		{
		}
	}

	private static async Task<bool> HandleUser(NamedPipeClientStream pipeClient)
	{
		Console.WriteLine("""Enter the message, or enter "file::///path/to/fie" to send a file:""");

		var input = Console.ReadLine();
		if (string.IsNullOrEmpty(input))
		{
			Console.WriteLine("Empty input.");
			return true;
		}

		const long maxBufferBytesSize = 1024 * 1024 * 50;
		byte[] buffer;

		if (input.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
		{
			try
			{
				var uri = new Uri(input);
				var localPath = uri.LocalPath;

				Console.WriteLine($"Reading from local file: {localPath}");

				await using var fileStream = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read);

				if (fileStream.Length > maxBufferBytesSize)
				{
					Console.WriteLine($"File is too big, max is: {maxBufferBytesSize} bytes");
					return true;
				}

				await using var memoryStream = new MemoryStream();

				await fileStream.CopyToAsync(memoryStream);

				buffer = memoryStream.ToArray();
			}
			catch (UriFormatException e)
			{
				Console.WriteLine($"Invalid file URI format: {input}");
				Console.WriteLine(e);
				return true;
			}
			catch (Exception e)
			{
				Console.WriteLine($"Failed file reading logic: {input}");
				Console.WriteLine(e);
				return true;
			}
		}
		else
		{
			try
			{
				var len = Encoding.UTF8.GetByteCount(input);
				if (len > maxBufferBytesSize)
				{
					Console.WriteLine($"Input string is too big, max is: {maxBufferBytesSize} bytes");
					return true;
				}

				buffer = Encoding.UTF8.GetBytes(input);
			}
			catch (Exception e)
			{
				Console.WriteLine("Failed Encoding input string:");
				Console.WriteLine(e);
				return true;
			}
		}

		Console.WriteLine("Sending message");

		try
		{
			await pipeClient.WriteAsync(buffer);
		}
		catch (Exception e)
		{
			Console.WriteLine("Failed sending message via pipe client:");
			Console.WriteLine(e);
			return true;
		}


		return true;
	}
}
