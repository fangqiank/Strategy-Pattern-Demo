using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Spectre.Console;
using Spectre.Console.Json;
using StrategyPatternDemo.Extensions;
using StrategyPatternDemo.Models;
using StrategyPatternDemo.Services;
using System.Text.Json;

class Program
{
    static async Task Main(string[] args)
    {
        AnsiConsole.Clear();
        AnsiConsole.Write(
            new FigletText("Strategy Pattern")
                .Centered()
                .Color(Color.Cyan1));

        AnsiConsole.WriteLine();
        AnsiConsole.Write(
            new Rule("[yellow]Shipping Cost Calculation Demo[/]")
                .RuleStyle(Style.Parse("grey"))
                .Centered());
        AnsiConsole.WriteLine();

        var services = new ServiceCollection();
        ConfigureServices(services);
        var serviceProvider = services.BuildServiceProvider();

        await DemonstrateBadDesignAsync(serviceProvider);
        await DemonstrateRefactoredDesignAsync(serviceProvider);

        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule("[dim]Press any key to exit[/]").Centered());
        try { Console.ReadKey(); } catch { /* Input redirected, just exit */ }
    }

    static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(configure =>
        {
            configure.AddConsole();
            configure.SetMinimumLevel(LogLevel.Warning); // Only show warnings and errors in console
        });

        services.AddShippingStrategies();
    }

    static async Task DemonstrateBadDesignAsync(IServiceProvider services)
    {
        AnsiConsole.Write(
            new Panel("[red bold]BAD DESIGN[/]")
                .Header("[white bold]Anti-Pattern: Giant Switch Statement[/]", Justify.Center)
                .Border(BoxBorder.Double)
                .BorderColor(Color.Red1)
                .Padding(1, 1));

        var processor = services.GetRequiredService<OrderProcessor>();

        var orders = new[]
        {
            new Order
            {
                Id = 1,
                Weight = 5,
                DestinationCountry = "US",
                DestinationZipCode = "90210",
                IsExpress = false,
                CustomerName = "John Doe"
            },
            new Order
            {
                Id = 2,
                Weight = 15,
                DestinationCountry = "CA",
                DestinationZipCode = "M5V2T6",
                IsExpress = true,
                CustomerName = "Jane Smith"
            }
        };

        var providers = new[] { "UPS", "FEDEX", "USPS", "DHL" };

        // 使用进度条处理所有订单
        await AnsiConsole.Progress()
            .Columns(new ProgressColumn[]
            {
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
                new ElapsedTimeColumn(),
                new RemainingTimeColumn(),
            })
            .StartAsync(async ctx =>
            {
                var task = ctx.AddTask("[green]Processing Orders[/]", maxValue: orders.Length * providers.Length);

                var results = new List<string>();

                foreach (var order in orders)
                {
                    foreach (var provider in providers)
                    {
                        task.Description($"[cyan]Calling {provider} API for Order #{order.Id}...[/]");

                        try
                        {
                            var cost = await processor.ProcessShippingAsync(order, provider);
                            results.Add($"[green]✔[/] #{order.Id} → {provider}: [yellow]${cost:F2}[/]");
                        }
                        catch (InvalidOperationException ex)
                        {
                            results.Add($"[yellow]⚠[/] #{order.Id} → {provider}: [dim]{ex.Message}[/]");
                        }
                        catch (NotSupportedException ex)
                        {
                            results.Add($"[yellow]⚠[/] #{order.Id} → {provider}: [dim]{ex.Message}[/]");
                        }
                        catch (Exception)
                        {
                            results.Add($"[red]✗[/] #{order.Id} → {provider}: [red]Error[/]");
                        }

                        task.Increment(1);
                    }
                }

                task.Description = "[green]Complete![/]";

                // 显示结果表格
                AnsiConsole.WriteLine();
                var resultsTable = new Table()
                    .BorderColor(Color.Grey)
                    .AddColumns("[grey]Status[/]", "[grey]Order[/]", "[grey]Provider[/]", "[grey]Cost[/]");

                foreach (var result in results)
                {
                    var parts = result.Split(new[] { " → " }, 2, StringSplitOptions.None);
                    if (parts.Length == 2)
                    {
                        var status = parts[0].Contains("✔") ? "[green]✔[/]" :
                                    parts[0].Contains("⚠") ? "[yellow]⚠[/]" : "[red]✗[/]";
                        var rest = parts[1];
                        var restParts = rest.Split(new[] { ": " }, 2, StringSplitOptions.None);
                        if (restParts.Length == 2)
                        {
                            resultsTable.AddRow(status, restParts[0], $"[cyan]{restParts[0].Split(' ')[0]}[/]", restParts[1]);
                        }
                    }
                }
                AnsiConsole.Write(resultsTable);
            });

        // 展示问题
        AnsiConsole.WriteLine();
        var problemsPanel = new Panel(
            Align.Left(
                new Markup(
                    "[red bold]Problems with this design:[/]\n\n" +
                    "[dim]•[/] OrderProcessor class is bloated with all provider logic\n" +
                    "[dim]•[/] Adding new providers requires modifying OrderProcessor\n" +
                    "[dim]•[/] Difficult to test - can't test each provider independently\n" +
                    "[dim]•[/] All dependencies injected into main class, even when unused"))
        )
        {
            Border = BoxBorder.Rounded,
            BorderStyle = new Style(Color.Red),
            Header = new PanelHeader("[white bold]Why This is Bad[/]", Justify.Center),
            Padding = new Padding(1, 1)
        };
        AnsiConsole.Write(problemsPanel);
    }

    static async Task DemonstrateRefactoredDesignAsync(IServiceProvider services)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.Write(
            new Panel("[green bold]GOOD DESIGN[/]")
                .Header("[white bold]Strategy Pattern[/]", Justify.Center)
                .Border(BoxBorder.Double)
                .BorderColor(Color.Green1)
                .Padding(1, 1));

        var processor = services.GetRequiredService<OrderProcessorRefactored>();

        var orders = new[]
        {
            new Order
            {
                Id = 3,
                Weight = 5,
                DestinationCountry = "US",
                DestinationZipCode = "90210",
                IsExpress = false,
                CustomerName = "Alice Johnson"
            },
            new Order
            {
                Id = 4,
                Weight = 25,
                DestinationCountry = "DE",
                DestinationZipCode = "10115",
                IsExpress = true,
                CustomerName = "Bob Wilson"
            },
            new Order
            {
                Id = 5,
                Weight = 30,
                DestinationCountry = "UK",
                DestinationZipCode = "SW1A 1AA",
                IsExpress = false,
                CustomerName = "Charlie Brown"
            }
        };

        // 显示所有可用的提供商
        var allProviders = processor.GetAllProviders().ToList();
        AnsiConsole.Write(
            new Rule($"[cyan]Available Providers[/] [dim]({string.Join("[grey], [/]", allProviders)})[/]")
                .RuleStyle(Style.Parse("cyan")));
        AnsiConsole.WriteLine();

        // 演示1：指定提供商
        AnsiConsole.Write(new Markup("[yellow bold]Demo 1:[/] [white]Specified Provider (DHL)[/]\n"));
        var dhlTable = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Cyan)
            .AddColumn("[grey]Order[/]")
            .AddColumn("[grey]Customer[/]")
            .AddColumn("[grey]Cost[/]")
            .AddColumn("[grey]ETA[/]")
            .AddColumn("[grey]Status[/]");

        foreach (var order in orders)
        {
            try
            {
                var result = await processor.ProcessShippingAsync(order, "DHL");
                dhlTable.AddRow(
                    $"#{result.OrderId}",
                    order.CustomerName,
                    $"[yellow]${result.ShippingCost:F2}[/]",
                    $"[green]{result.EstimatedDelivery:yyyy-MM-dd}[/]",
                    "[green]✔ Ready[/]");
            }
            catch (InvalidOperationException ex)
            {
                dhlTable.AddRow(
                    $"#{order.Id}",
                    order.CustomerName,
                    "[dim]N/A[/]",
                    "[dim]N/A[/]",
                    $"[red]✗ {ex.Message}[/]");
            }
        }
        AnsiConsole.Write(dhlTable);

        // 演示2：自动选择最佳策略
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Markup("[yellow bold]Demo 2:[/] [white]Auto-Select Best Strategy[/]\n"));

        var bestTable = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Green)
            .AddColumn("[grey]Order[/]")
            .AddColumn("[grey]Customer[/]")
            .AddColumn("[grey]Best Provider[/]")
            .AddColumn("[grey]Cost[/]")
            .AddColumn("[grey]Status[/]");

        await AnsiConsole.Progress()
            .Columns(new ProgressColumn[]
            {
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
                new ElapsedTimeColumn(),
                new RemainingTimeColumn(),
            })
            .StartAsync(async ctx =>
            {
                var bestTask = ctx.AddTask("[green]Finding Best Providers[/]", maxValue: orders.Length);

                foreach (var order in orders)
                {
                    bestTask.Description = $"[cyan]Finding best provider for Order #{order.Id}...[/]";

                    try
                    {
                        var result = await processor.ProcessWithBestStrategyAsync(order);
                        bestTable.AddRow(
                            $"#{result.OrderId}",
                            order.CustomerName,
                            $"[cyan bold]{result.Provider}[/]",
                            $"[yellow]${result.ShippingCost:F2}[/]",
                            "[green]✔ Best[/]");
                    }
                    catch (InvalidOperationException)
                    {
                        bestTable.AddRow(
                            $"#{order.Id}",
                            order.CustomerName,
                            "[red]None[/]",
                            "[dim]N/A[/]",
                            $"[red]✗ No providers[/]");
                    }

                    bestTask.Increment(1);
                }

                bestTask.Description = "[green]Complete![/]";
            });

        AnsiConsole.Write(bestTable);

        // 演示3：获取所有可用报价比较
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Markup("[yellow bold]Demo 3:[/] [white]Compare All Quotes[/]\n"));

        var order3 = orders[0];

        // 使用状态指示器获取所有报价
        var quotesForOrder3 = await AnsiConsole.Status()
            .Spinner(Spinner.Known.Dots)
            .StartAsync("[dim]Fetching quotes from all providers...[/]",
                async _ => await processor.GetQuotesAsync(order3));

        AnsiConsole.Write(
            new Panel(
                new Grid()
                    .AddColumn()
                    .AddRow($"[white bold]Order #{order3.Id}[/] - {order3.CustomerName}")
                    .AddRow($"[dim]To: {order3.DestinationCountry} {order3.DestinationZipCode} | Weight: {order3.Weight}kg[/]")
                    .AddRow("")
                    .AddRow("[cyan]Available Providers:[/]")
                    .AddRow(string.Join("[grey], [/]", processor.GetAvailableProviders(order3)))
            )
            {
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Blue),
                Padding = new Padding(1, 1)
            });

        var quoteTable = new Table()
            .Border(TableBorder.Simple)
            .BorderColor(Color.Grey)
            .AddColumn("[grey]Provider[/]")
            .AddColumn("[grey]Cost[/]")
            .AddColumn("[grey]Days[/]")
            .AddColumn("[grey]Rating[/]");

        foreach (var quote in quotesForOrder3)
        {
            var stars = quote.EstimatedDays <= 3 ? "[yellow]★★★[/]" :
                       quote.EstimatedDays <= 5 ? "[yellow]★★[/] [dim]★[/]" :
                       "[dim]★[/] [dim]★[/] [dim]★[/]";
            quoteTable.AddRow(
                $"[cyan]{quote.Provider}[/]",
                $"[yellow]${quote.Cost:F2}[/]",
                $"[white]{quote.EstimatedDays}[/]",
                stars);
        }
        AnsiConsole.Write(quoteTable);

        // 演示4：JSON 格式化输出
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Markup("[yellow bold]Demo 4:[/] [white]JSON Output Format[/]\n"));

        // 创建 JSON 对象
        var jsonOutput = new
        {
            orderId = order3.Id,
            customer = order3.CustomerName,
            destination = new
            {
                country = order3.DestinationCountry,
                zipCode = order3.DestinationZipCode
            },
            weight = order3.Weight,
            isExpress = order3.IsExpress,
            quotes = quotesForOrder3.Select(q => new
            {
                provider = q.Provider,
                cost = q.Cost,
                estimatedDays = q.EstimatedDays,
                rating = q.EstimatedDays <= 3 ? "★★★" :
                         q.EstimatedDays <= 5 ? "★★☆" : "★★★"
            }).OrderBy(q => q.cost)
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var jsonString = JsonSerializer.Serialize(jsonOutput, options);

        var jsonPanel = new Panel(
            new JsonText(jsonString)
        )
        {
            Border = BoxBorder.Double,
            BorderStyle = new Style(Color.Blue),
            Header = new PanelHeader("[white bold]Shipping Quotes JSON[/]", Justify.Center),
            Padding = new Padding(1, 1),
            Expand = true
        };
        AnsiConsole.Write(jsonPanel);

        // 演示5：策略模式的优势
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Markup("[yellow bold]Demo 5:[/] [white]Strategy Pattern Benefits[/]\n"));

        var benefitsPanel = new Panel(
            Align.Left(
                new Markup(
                    "[green]1.[/]\tEach strategy in its own class - Single Responsibility Principle\n" +
                    "[green]2.[/]\tAdd new providers by creating new classes - Open/Closed Principle\n" +
                    "[green]3.[/]\tEach strategy can be tested independently\n" +
                    "[green]4.[/]\tStrategies have their own dependencies - no pollution\n" +
                    "[green]5.[/]\tEasy to add features like auto-select best strategy"))
        )
        {
            Border = BoxBorder.Rounded,
            BorderStyle = new Style(Color.Green),
            Header = new PanelHeader("[white bold]Benefits[/]", Justify.Center),
            Padding = new Padding(1, 1)
        };
        AnsiConsole.Write(benefitsPanel);

        // 演示6：添加新策略的简易性
        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Markup("[yellow bold]Demo 6:[/] [white]Adding New Provider is Easy[/]\n"));

        var codePanel = new Panel(
            new Markup(
                "[cyan]public class[/] [yellow]AmazonShippingStrategy[/] : [cyan]IShippingStrategy[/]\n" +
                "[cyan]{{[/]\n" +
                "    [cyan]public string[/] [blue]ProviderName[/] => [green]\"Amazon\"[/];\n" +
                "    \n" +
                "    [cyan]public decimal[/] [blue]CalculateShippingCost[/][cyan](Order order)[/]\n" +
                "    [cyan]{{[/]\n" +
                "        [cyan]return[/] order.Weight * [magenta]1.2m[/];\n" +
                "    [cyan]}}[/]\n" +
                "[cyan]}}[/]\n" +
                "\n" +
                "[dim]// Register in DI:[/]\n" +
                "[cyan]services[/].[blue]AddScoped[/][cyan]<IShippingStrategy, AmazonShippingStrategy>();[/]\n" +
                "\n" +
                "[green italic]// OrderProcessorRefactored automatically supports it![/]"))
        {
            Border = BoxBorder.Double,
            BorderStyle = new Style(Color.Yellow),
            Header = new PanelHeader("[white bold]Example: Add Amazon Shipping[/]", Justify.Center),
            Padding = new Padding(1, 1)
        };
        AnsiConsole.Write(codePanel);
    }
}
