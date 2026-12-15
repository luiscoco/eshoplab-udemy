using Npgsql;
using RabbitMQ.Client;
using Shop.Messaging;

namespace Shop.Catalog.Inventory;

internal sealed class CatalogStockWorker(CatalogReservations inventory, IConfiguration configuration, ILogger<CatalogStockWorker> log)
    : MessageWorker(configuration, log, Broker.InventoryQueue)
{
    protected override async Task Handle(IChannel channel, ShopEvent message, CancellationToken ct)
    {
        switch (message.Topic)
        {
            case Broker.StockRequestTopic:
                var reserved = await inventory.Reserve(message.OrderId, message.Read<StockRequest>().Lines, ct);
                await Broker.Publish(channel, message.Reply(Broker.StockResultTopic, new StockResult(reserved)), ct);
                break;
            case Broker.StockCompletionTopic:
                var completion = message.Read<StockCompletion>();
                await inventory.Finish(message.OrderId, completion.Lines, completion.Commit, ct);
                break;
        }
    }
}

internal sealed class CatalogReservations(NpgsqlDataSource data)
{
    public async Task Initialize(CancellationToken ct)
    {
        await using var schema = data.CreateCommand(
            "CREATE TABLE IF NOT EXISTS lab_reservations (order_id uuid PRIMARY KEY,state text NOT NULL)");
        await schema.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> Reserve(Guid order, StockLine[] lines, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await using (var row = Command(connection, tx,
            "INSERT INTO lab_reservations VALUES($1,'checking') ON CONFLICT DO NOTHING", order))
        {
            if (await row.ExecuteNonQueryAsync(ct) == 0)
                return await State(connection, tx, order, ct) is "held" or "released" or "committed";
        }
        var available = lines.Length > 0;
        await tx.SaveAsync("before_stock", ct);
        foreach (var line in lines.OrderBy(line => line.ProductId))
        {
            if (line.Quantity <= 0)
            {
                available = false;
                break;
            }
            await using var hold = Command(connection, tx,
                "UPDATE products SET available_quantity=available_quantity-$2 WHERE id=$1 AND available_quantity >= $2 AND is_active",
                line.ProductId, line.Quantity);
            if (await hold.ExecuteNonQueryAsync(ct) == 1) continue;
            available = false;
            break;
        }
        if (!available) await tx.RollbackAsync("before_stock", ct);
        await SetState(connection, tx, order, available ? "held" : "rejected", ct);
        await tx.CommitAsync(ct);
        return available;
    }

    public async Task Finish(Guid order, StockLine[] lines, bool commit, CancellationToken ct)
    {
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        if (await State(connection, tx, order, ct) != "held") return;
        if (!commit)
        {
            foreach (var line in lines.OrderBy(line => line.ProductId))
            {
                await using var release = Command(connection, tx,
                    "UPDATE products SET available_quantity=available_quantity+$2 WHERE id=$1", line.ProductId, line.Quantity);
                await release.ExecuteNonQueryAsync(ct);
            }
        }
        await SetState(connection, tx, order, commit ? "committed" : "released", ct);
        await tx.CommitAsync(ct);
    }

    private static async Task<string?> State(NpgsqlConnection connection, NpgsqlTransaction tx, Guid order, CancellationToken ct)
    {
        await using var select = Command(connection, tx, "SELECT state FROM lab_reservations WHERE order_id=$1 FOR UPDATE", order);
        return await select.ExecuteScalarAsync(ct) as string;
    }

    private static async Task SetState(NpgsqlConnection connection, NpgsqlTransaction tx, Guid order, string state, CancellationToken ct)
    {
        await using var update = Command(connection, tx, "UPDATE lab_reservations SET state=$2 WHERE order_id=$1", order, state);
        await update.ExecuteNonQueryAsync(ct);
    }

    private static NpgsqlCommand Command(NpgsqlConnection connection, NpgsqlTransaction tx, string text, params object[] values)
    {
        var command = new NpgsqlCommand(text, connection, tx);
        foreach (var value in values) command.Parameters.AddWithValue(value);
        return command;
    }
}
