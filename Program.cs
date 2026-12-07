
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;

Console.Write("Enter API URL: ");
var apiUrl = Console.ReadLine();

if (string.IsNullOrWhiteSpace(apiUrl))
{
    Console.WriteLine("API URL is required.");
    return;
}

Console.Write("Enter your JWT token: ");
var token = Console.ReadLine();

if (string.IsNullOrWhiteSpace(token))
{
    Console.WriteLine("JWT token is required.");
    return;
}

Console.Write("Enter Order ID: ");
var orderIdText = Console.ReadLine();

if (!int.TryParse(orderIdText, out var orderId))
{
    Console.WriteLine("Invalid order ID.");
    return;
}

// 1. Build the SignalR connection
var connection = new HubConnectionBuilder()
    .WithUrl($"{apiUrl.TrimEnd('/')}/hubs/orders", options =>
    {
        options.AccessTokenProvider = () =>
            Task.FromResult<string?>(token);
    })
    .WithAutomaticReconnect()
    .Build();

// 2. Listen for order status updates
connection.On<JsonElement>(
    "OrderStatusChanged",
    update =>
    {
        var receivedOrderId =
            update.GetProperty("orderId").GetInt32();

        var status =
            update.GetProperty("status").GetInt32();

        Console.WriteLine();
        Console.WriteLine("=======================================");
        Console.WriteLine("LIVE ORDER UPDATE RECEIVED!");
        Console.WriteLine($"Order ID: {receivedOrderId}");
        Console.WriteLine($"New Status: {status}");
        Console.WriteLine("=======================================");
    }
);

// 3. Handle reconnection
connection.Reconnected += async connectionId =>
{
    Console.WriteLine("Reconnected to SignalR.");

    await connection.InvokeAsync("Watch", orderId);

    Console.WriteLine($"Watching order {orderId} again.");
};

try
{
    Console.WriteLine("Connecting to Addis Eats...");

    // 4. Start connection
    await connection.StartAsync();

    Console.WriteLine("Connected successfully!");

    // 5. Subscribe to a specific order
    await connection.InvokeAsync("Watch", orderId);

    Console.WriteLine($"Now watching order {orderId}.");
    Console.WriteLine("Waiting for order updates...");
    Console.WriteLine("Press ENTER to stop.");

    Console.ReadLine();

    await connection.StopAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Connection error: {ex.Message}");
}
finally
{
    // 6. Release connection resources
    await connection.DisposeAsync();
}
