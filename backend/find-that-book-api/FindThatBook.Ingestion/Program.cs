
using System.Diagnostics;

using Spectre.Console;
using Nest;
using FindThatBook.Domain.Models;

using Serilog;
using System;
using System.IO.Compression;
using System.Text.Json;

using Microsoft.Extensions.Logging;

public class Program
{
    private static readonly SystemMonitor _monitor = new();

    private const string _dumpFilePath = "./.dumps/ol_dump_2025-12-31.txt.gz";

    private static ILogger<Program> _logger = CreateLogger();
    public static async Task Main(string[] args)
    {
        // Start a background task to simulate work and random errors
        //_ = Task.Run(Run);

        _logger.LogInformation("Starting ingestion");

        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
        {
            Exception ex = (Exception)e.ExceptionObject;
            _logger.LogError(ex, "UnhandledException");
            File.WriteAllText("logs/crash.log", ex.ToString()); // Log to file
        };


        var table = new Table();
        table.AddColumn("Status");
        table.AddRow("Starting...");

        await AnsiConsole.Progress().Columns(
        new SpinnerColumn(),
        new TaskDescriptionColumn(),
        new ProgressBarColumn
        {
            CompletedStyle = new Style(Color.Green),
            FinishedStyle = new Style(Color.Lime),
            RemainingStyle = new Style(Color.Grey)
        },
        new PercentageColumn(),
        new ElapsedTimeColumn())
        .Start(async ctx =>
        {
            PrintInternalResourceMonitor();
            var progressTask = ctx.AddTask("collecting Authors and Books for dump file", maxValue: 117);


            var (authors, booksToMap) = await CollectDataFromHugeFile(progressTask);

            var authorsUploadProgressTask = ctx.AddTask("Uploading Authors");

            await IndexAuthorsToElasticSearch(authors, authorsUploadProgressTask);

            var booksUploadProgressTask = ctx.AddTask("Uploading Authors");

            await IndexBooksToElasticSearch(authors, booksToMap, booksUploadProgressTask);

            //Console.WriteLine("Press any key to exit...");
            //Console.ReadLine();

        });
    }

    public static ILogger<Program> CreateLogger()
    {
        Log.Logger = new LoggerConfiguration()
           .MinimumLevel.Information()
           .WriteTo.Console()
           .WriteTo.File("logs/serilog-log.txt", rollingInterval: RollingInterval.Day)
           .CreateLogger();
        ILoggerFactory loggerFactory = new LoggerFactory()
                .AddSerilog(Log.Logger);

        var logger = loggerFactory.CreateLogger<Program>();
        return logger;
    }
    private static async Task Run()
    {
        /*var random = new Random();
        while (true)
        {
            await Task.Delay(random.Next(2000, 5000));
            // Occasionally simulate an exception for the dashboard
            if (random.Next(0, 5) == 0)
            {
                _monitor.LogException(new InvalidOperationException($"Fault at {DateTime.Now.ToLongTimeString()}"));
            }
        }*/
    }
    private static void PrintInternalResourceMonitor()
    {
        var cpu = _monitor.GetCpuUsage();
        var mem = _monitor.GetMemoryUsageGb();
        var exceptions = _monitor.GetExceptions();

        // 1. Resource Table
        var systemTable = new Table().Border(TableBorder.Rounded).Expand();
        systemTable.AddColumn("[yellow]Metric[/]").AddColumn("[yellow]Value[/]");
        systemTable.AddRow("CPU Usage", $"[bold green]{cpu:F1}%[/]");
        systemTable.AddRow("Memory (RAM)", $"[bold blue]{mem} GB[/]");
        AnsiConsole.Write(systemTable);
    }

    static async Task<(Dictionary<string, string> authors, List<TempBook> booktoMap)> CollectDataFromHugeFile(ProgressTask progressTask)
    {



        //var reader = HugeFile.GetReader(_dumpFilePath);
        using var fileStream = File.OpenRead(_dumpFilePath);
        using var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzipStream);
        string? line;
        var linesCount = 0; //116.417.996

        var authors = new Dictionary<string, string>();
        var booksToMap = new List<TempBook>();


        while ((line = reader.ReadLine()) != null)
        {
            linesCount++;
            var parts = line.Split('\t');
            if (parts.Length < 5)
                continue;
            var type = parts[0];
            var key = parts[1];
            var json = parts[4];
            if (type == "/type/author")
            {
                Util.ProcessAuthor(json, authors);
            }
            else if (type == "/type/work")
            {
                booksToMap.Add(new TempBook(key, json));
            }

            if (linesCount % 1_000_000 == 0)
            {
                //AnsiConsole.WriteLine($"Line:{linesCount}/116.417.996");
                progressTask.Increment(1);
                PrintInternalResourceMonitor();
            }
            if (linesCount % 10_000_000 == 0)
            {
                //AnsiConsole.WriteLine($"Line:{linesCount}/116.417.996");
                PrintInternalResourceMonitor();
            }
        }

        progressTask.Increment(progressTask.MaxValue);

        AnsiConsole.WriteLine($"File contains {linesCount}");
        AnsiConsole.WriteLine($"Authors found {authors.Count}");
        AnsiConsole.WriteLine($"Books found {booksToMap.Count}");
        AnsiConsole.Write(new Rule());

        //_logger.LogInformation($"traversing dump file got {progressTask.ElapsedTimeColumn.}")

        return (authors, booksToMap);





    }

    static ElasticClient GetElasticSearchClient()
    {
        var settings = new ConnectionSettings(new Uri("http://localhost:9200"))
       .DefaultIndex("books_authors_autocomplete_0.0.0");

        var client = new ElasticClient(settings);

        return client;
    }

    static async Task IndexAuthorsToElasticSearch(Dictionary<string, string> authors, ProgressTask progressTask)
    {
        var client = GetElasticSearchClient();
        progressTask.MaxValue = authors.Count;
        int count = 0;
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = 10
        };
        await Parallel.ForEachAsync(authors, parallelOptions, async (author, cancellationToken) =>
        {
            var doc = new SearchDocument
            {
                Id = author.Key,
                Text = author.Value,
                Type = "author",
                Popularity = 0
            };

            await TryCatch.ExecuteAsync(async () =>
            {
                await client.IndexDocumentAsync(doc);
                //AnsiConsole.WriteLine($"PUT {author.Key}");
            }, async (ex) =>
            {
                AnsiConsole.WriteException(ex);
                _logger.LogError(ex, "Error adding index to ES");
            });

            // 3. Use Interlocked to safely increment count across multiple threads
            int currentCount = Interlocked.Increment(ref count);
            progressTask.Increment(1);

            if (currentCount % 1_000_000 == 1)
            {
                PrintInternalResourceMonitor();
                AnsiConsole.WriteLine($"Authors Added {currentCount}/{authors.Count}");
            }
        });

        _logger.LogInformation($"Added Authors{count}/{authors.Count}");
    }

    static async Task IndexBooksToElasticSearch(Dictionary<string, string> authors, List<TempBook> booksToMap, ProgressTask progressTask)
    {
        var client = GetElasticSearchClient();
        progressTask.MaxValue = booksToMap.Count;
        int count = 0;
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = 10
        };
        await Parallel.ForEachAsync(booksToMap, parallelOptions, async (rawBook, cancellationToken) =>
        {

            await TryCatch.ExecuteAsync(async () =>
            {
                var book = Util.ExtractWork(rawBook.Key, rawBook.Json, authors);
                if (book == null) {
                    _logger.LogError($"Error Parsing \n\r{rawBook.Key} \n\r{rawBook.Json}");
                     AnsiConsole.WriteLine($"Error Parsing \n\r{rawBook.Key} \n\r{rawBook.Json}");
                    return;
                }

                var doc = new SearchDocument
                {
                    Id = book.Key,
                    Text = book.Title + " " + string.Join(' ', book.Authors),
                    Type = "book",
                    Popularity = 0
                };

                await client.IndexDocumentAsync(doc);
                //AnsiConsole.WriteLine($"PUT {author.Key}");
            }, async (ex) =>
            {
                AnsiConsole.WriteException(ex);
                _logger.LogError(ex, "Error adding index to ES");
            });

            // 3. Use Interlocked to safely increment count across multiple threads
            int currentCount = Interlocked.Increment(ref count);
            progressTask.Increment(1);

            if (currentCount % 1_000_000 == 1)
            {
                PrintInternalResourceMonitor();
                AnsiConsole.WriteLine($"Books Added {currentCount}/{authors.Count}");
            }
        });

        _logger.LogInformation($"Added Books{count}/{booksToMap.Count}");
    }
}