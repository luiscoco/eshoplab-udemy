internal static class ExpandContract
{
    public static async Task Run()
    {
        await using var database = await WorkshopDatabase.Create();
        await using var connection = await database.OpenAsync();
        await Lab.Execute(connection, """
            CREATE TABLE products (id text PRIMARY KEY, name text NOT NULL);
            INSERT INTO products VALUES ('canyon-mug','Canyon Mug');
            """);
        var before = await Lab.Scalar<string>(connection, "SELECT name FROM products");

        await Lab.Execute(connection, """
            ALTER TABLE products ADD COLUMN display_name text;
            CREATE FUNCTION populate_display_name() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                NEW.display_name := NEW.name;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER keep_compatibility BEFORE INSERT OR UPDATE OF name ON products
            FOR EACH ROW EXECUTE FUNCTION populate_display_name();
            UPDATE products SET display_name = name WHERE display_name IS NULL;
            ALTER TABLE products ALTER COLUMN display_name SET NOT NULL;
            """);
        var backfilled = await Lab.Scalar<string>(connection, "SELECT display_name FROM products");
        Lab.Check(before == backfilled, "The backfill changed the old name.");
        await Lab.Execute(connection, "UPDATE products SET name='Canyon Mug XL' WHERE id='canyon-mug'");
        var oldReader = await Lab.Scalar<string>(connection, "SELECT name FROM products");
        var newReader = await Lab.Scalar<string>(connection, "SELECT display_name FROM products");
        Lab.Check(oldReader == "Canyon Mug XL" && oldReader == newReader, "Old writes must reach the new reader during overlap.");

        // This deployment stage assumes all old readers and writers have drained.
        await Lab.Execute(connection, """
            BEGIN;
            DROP TRIGGER keep_compatibility ON products;
            DROP FUNCTION populate_display_name();
            ALTER TABLE products DROP COLUMN name;
            COMMIT;
            """);
        var contracted = await Lab.Scalar<string>(connection, "SELECT display_name FROM products");
        Lab.Check(contracted == newReader, "Contract stage lost the current product name.");
        Console.WriteLine($"Before expand and initial backfill: {before}");
        Console.WriteLine($"During overlap after an old-app write: both readers see {newReader}");
        Console.WriteLine($"After contract: display_name = {contracted}");
    }
}
