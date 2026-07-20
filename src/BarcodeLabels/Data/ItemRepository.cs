using BarcodeLabels.Models;
using Dapper;

namespace BarcodeLabels.Data;

public static class ItemRepository
{
    static string Now => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    public static List<Item> Search(string? term, string sortBy = "Name", bool descending = false)
    {
        using var con = Db.Open();
        string column = sortBy switch
        {
            nameof(Item.Code) => "Code",
            nameof(Item.Name) => "Name",
            nameof(Item.Price) => "Price",
            nameof(Item.LabelCount) => "LabelCount",
            nameof(Item.Notes) => "Notes",
            nameof(Item.UpdatedAt) => "UpdatedAt",
            nameof(Item.LastPrintedAt) => "LastPrintedAt",
            _ => "Name"
        };
        string order = descending ? "DESC" : "ASC";
        if (string.IsNullOrWhiteSpace(term))
            return con.Query<Item>($"SELECT * FROM Items ORDER BY {column} {order}, Id ASC").ToList();
        return con.Query<Item>(
            $"SELECT * FROM Items WHERE Name LIKE @p OR Code LIKE @p ORDER BY {column} {order}, Id ASC",
            new { p = "%" + term.Trim() + "%" }).ToList();
    }

    public static long Count()
    {
        using var con = Db.Open();
        return con.ExecuteScalar<long>("SELECT COUNT(*) FROM Items");
    }

    public static bool CodeExists(string code, long exceptId = 0)
    {
        using var con = Db.Open();
        return con.ExecuteScalar<long>(
            "SELECT COUNT(*) FROM Items WHERE Code = @code AND Id <> @exceptId",
            new { code, exceptId }) > 0;
    }

    public static void Insert(Item i)
    {
        using var con = Db.Open();
        i.UpdatedAt = Now;
        i.Id = con.ExecuteScalar<long>("""
            INSERT INTO Items(Code, Name, Price, LabelCount, Notes, UpdatedAt)
            VALUES(@Code, @Name, @Price, @LabelCount, @Notes, @UpdatedAt);
            SELECT last_insert_rowid();
            """, i);
    }

    public static void Update(Item i)
    {
        using var con = Db.Open();
        i.UpdatedAt = Now;
        con.Execute("""
            UPDATE Items SET Code = @Code, Name = @Name, Price = @Price,
                   LabelCount = @LabelCount, Notes = @Notes, UpdatedAt = @UpdatedAt
            WHERE Id = @Id
            """, i);
    }

    public static void UpdateLabelCount(long id, int count)
    {
        using var con = Db.Open();
        con.Execute("UPDATE Items SET LabelCount = @count, UpdatedAt = @now WHERE Id = @id",
            new { id, count, now = Now });
    }

    /// <summary>يضبط عدد اللواصق لعدة أصناف دفعة واحدة.</summary>
    public static void SetLabelCount(IEnumerable<long> ids, int count)
    {
        using var con = Db.Open();
        con.Execute("UPDATE Items SET LabelCount = @count, UpdatedAt = @now WHERE Id IN @ids",
            new { ids = ids.ToArray(), count, now = Now });
    }

    /// <summary>يسجّل وقت آخر طباعة (لا يُعد تعديلاً على بيانات الصنف فلا يمس UpdatedAt).</summary>
    public static void MarkPrinted(IEnumerable<long> ids)
    {
        using var con = Db.Open();
        con.Execute("UPDATE Items SET LastPrintedAt = @now WHERE Id IN @ids",
            new { ids = ids.ToArray(), now = Now });
    }

    public static void Delete(IEnumerable<long> ids)
    {
        using var con = Db.Open();
        con.Execute("DELETE FROM Items WHERE Id IN @ids", new { ids = ids.ToArray() });
    }
}
