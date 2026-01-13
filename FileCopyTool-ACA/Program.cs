namespace FileCopyTool_ACA;

class Program
{
    private static bool _cancelRequested = false;

    static void Main(string[] args)
    {
        Console.CancelKeyPress += OnCancelKeyPress;

        string? tempFile = null;

        try
        {
            Console.WriteLine("Press Ctrl+C to cancel at any time.");
            Console.WriteLine();

            string sourceFilePath = ReadLineWithCancel("Source file path:");
            Console.WriteLine();

            string destinationFilePath = ReadLineWithCancel("Destination file path:");
            Console.WriteLine();

            tempFile = destinationFilePath + ".tmp";

            CopyFile(sourceFilePath, tempFile);

            // Atomic replace
            File.Move(tempFile, destinationFilePath, overwrite: true);

            Console.WriteLine("Copy completed successfully.");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Operation canceled by user.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
        finally
        {
            if (tempFile != null && File.Exists(tempFile))
            {
                try
                {
                    File.Delete(tempFile);
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
        }
    }

    private static void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
    {
        Console.WriteLine();
        Console.WriteLine("Canceling...");
        _cancelRequested = true;
        e.Cancel = true; // prevent hard termination
    }

    private static string ReadLineWithCancel(string prompt)
    {
        Console.WriteLine(prompt);

        string? input = Console.ReadLine();

        if (_cancelRequested)
            throw new OperationCanceledException();

        if (string.IsNullOrWhiteSpace(input))
            throw new ArgumentException("Input cannot be empty.");

        return input;
    }

    private static void CopyFile(string sourceFilePath, string destinationFilePath)
    {
        using (var sourceStream = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read))
        {
            using (var destinationStream = new FileStream(destinationFilePath, FileMode.Create, FileAccess.Write))
            {
                // 1mb -> 1024 bytes
                const int bufferSize = 1024 * 1024;
                byte[] buffer = new byte[bufferSize];
                long total = sourceStream.Length;
                long copied = 0;

                int bytesRead;
                while ((bytesRead = sourceStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (_cancelRequested)
                    {
                        throw new OperationCanceledException();
                    }

                    destinationStream.Write(buffer, 0, bytesRead);
                    copied += bytesRead;

                    int percent = (int)(copied * 100 / total);
                    Console.WriteLine($"{percent}% copied");
                }
            }
        }
    }
}