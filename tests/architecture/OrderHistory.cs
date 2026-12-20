internal sealed record OrderSnapshot(string OrderId, string Shopper, int Version, string Status, DateTimeOffset OrderedAt);

internal static class OrderHistory
{
    public static async Task Run()
    {
        await using var database = await WorkshopDatabase.Create();
        await using var connection = await database.OpenAsync();
        await Create(connection);
        await Append(connection, New(1, "Submitted"));
        await Append(connection, New(2, "Paid"));
        var highWater = await Watermark(connection);
        await Replay(connection, 0, highWater);
        var history = await Read(connection, "student", "order-history");
        Lab.Check(history is { Version: 2, Status: "Paid" }, "Expected a paid projected order for this shopper.");
        Lab.Check(await Read(connection, "another-shopper", "order-history") is null, "Read model leaked another shopper's order.");
        Console.WriteLine($"Retained events through position {highWater}; projected history rows: 1");
        Console.WriteLine($"Shopper student | order-history | {history!.Status} | version {history.Version}");
        Console.WriteLine("Another shopper: no matching history row");
    }

    public static OrderSnapshot New(int version, string status) => new("order-history", "student", version, status, Lab.Now);

    public static Task<int> Create(NpgsqlConnection connection) => Lab.Execute(connection, """
        CREATE TABLE order_events(position bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
          order_id text NOT NULL, shopper text NOT NULL, version integer NOT NULL, status text NOT NULL,
          ordered_at timestamptz NOT NULL, UNIQUE(order_id, version));
        CREATE TABLE history_live(order_id text PRIMARY KEY, shopper text NOT NULL, version integer NOT NULL,
          status text NOT NULL, ordered_at timestamptz NOT NULL);
        CREATE INDEX history_by_shopper ON history_live(shopper, ordered_at DESC);
        CREATE TABLE history_shadow (LIKE history_live INCLUDING ALL);
        """);

    public static Task<int> Append(NpgsqlConnection connection, OrderSnapshot snapshot) => Lab.Execute(connection, """
        INSERT INTO order_events(order_id, shopper, version, status, ordered_at)
        VALUES (@id, @shopper, @version, @status, @ordered_at);
        """, Parameters(snapshot));

    public static Task<long> Watermark(NpgsqlConnection connection) =>
        Lab.Scalar<long>(connection, "SELECT coalesce(max(position),0) FROM order_events");

    public static async Task Replay(NpgsqlConnection connection, long after, long through, bool shadow = false)
    {
        var snapshots = new List<OrderSnapshot>();
        await using (var command = Lab.Sql(connection, """
            SELECT order_id,shopper,version,status,ordered_at FROM order_events
            WHERE position > @after AND position <= @through ORDER BY position;
            """, ("after", after), ("through", through)))
        await using (var reader = await command.ExecuteReaderAsync())
            while (await reader.ReadAsync()) snapshots.Add(Snapshot(reader));
        foreach (var snapshot in snapshots) await Project(connection, snapshot, shadow);
    }

    public static Task<int> Project(NpgsqlConnection connection, OrderSnapshot snapshot, bool shadow = false)
    {
        var table = Table(shadow);
        return Lab.Execute(connection, $"""
            INSERT INTO {table}(order_id,shopper,version,status,ordered_at)
            VALUES (@id,@shopper,@version,@status,@ordered_at)
            ON CONFLICT (order_id) DO UPDATE SET version=excluded.version,status=excluded.status
            WHERE {table}.version < excluded.version AND {table}.shopper = excluded.shopper;
            """, Parameters(snapshot));
    }

    public static async Task<OrderSnapshot?> Read(NpgsqlConnection connection, string shopper, string id, bool shadow = false)
    {
        await using var query = Lab.Sql(connection, $"""
            SELECT order_id,shopper,version,status,ordered_at FROM {Table(shadow)} WHERE shopper=@shopper AND order_id=@id;
            """, ("shopper", shopper), ("id", id));
        await using var reader = await query.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Snapshot(reader) : null;
    }

    public static Task<bool> Equivalent(NpgsqlConnection connection) => Lab.Scalar<bool>(connection, """
        SELECT NOT EXISTS (
            (SELECT * FROM history_live EXCEPT SELECT * FROM history_shadow)
            UNION ALL
            (SELECT * FROM history_shadow EXCEPT SELECT * FROM history_live)
        );
        """);

    private static string Table(bool shadow) => shadow ? "history_shadow" : "history_live";
    private static OrderSnapshot Snapshot(NpgsqlDataReader reader) => new(reader.GetString(0), reader.GetString(1),
        reader.GetInt32(2), reader.GetString(3), reader.GetFieldValue<DateTimeOffset>(4));
    private static (string, object)[] Parameters(OrderSnapshot snapshot) => [("id", snapshot.OrderId),
        ("shopper", snapshot.Shopper), ("version", snapshot.Version), ("status", snapshot.Status), ("ordered_at", snapshot.OrderedAt)];
}
