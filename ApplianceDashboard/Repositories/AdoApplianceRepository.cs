using System.Data;
using Microsoft.Data.SqlClient;
using ApplianceDashboard.Models;

namespace ApplianceDashboard.Repositories;

/// <summary>
/// ADO.NET implementation — uses SqlConnection / SqlCommand / SqlDataReader
/// to execute parameterised queries against MS SQL Server.
/// </summary>
public sealed class AdoApplianceRepository(string connectionString) : IApplianceRepository
{
    // ── helpers ──────────────────────────────────────────────────────────────

    private SqlConnection Open() => new SqlConnection(connectionString).Also(c => c.Open());

    private static Appliance Map(SqlDataReader r) => new()
    {
        Id         = r.GetInt32("Id"),
        Name       = r.GetString("Name"),
        Room       = r.GetString("Room"),
        IsOn       = r.GetBoolean("IsOn"),
        PowerWatts = r.GetInt32("PowerWatts")
    };

    private const string SelectSql =
        """
        SELECT a.Id, a.Name, r.Name AS Room, a.IsOn, a.PowerWatts
        FROM   Appliances a
        INNER JOIN Rooms r ON a.RoomId = r.Id
        """;

    // ── IApplianceRepository ─────────────────────────────────────────────────

    public IEnumerable<Appliance> GetAll()
    {
        using var con = Open();
        using var cmd = new SqlCommand(SelectSql, con);
        using var rdr = cmd.ExecuteReader();
        var list = new List<Appliance>();
        while (rdr.Read()) list.Add(Map(rdr));
        return list;
    }

    public Appliance? GetById(int id)
    {
        using var con = Open();
        using var cmd = new SqlCommand($"{SelectSql} WHERE a.Id = @Id", con);
        cmd.Parameters.AddWithValue("@Id", id);
        using var rdr = cmd.ExecuteReader();
        return rdr.Read() ? Map(rdr) : null;
    }

    public int Add(Appliance a)
    {
        using var con = Open();
        const string sql =
            """
            DECLARE @RoomId INT = (SELECT Id FROM Rooms WHERE Name = @Room);
            IF @RoomId IS NULL BEGIN INSERT INTO Rooms(Name) VALUES(@Room); SET @RoomId = SCOPE_IDENTITY(); END
            INSERT INTO Appliances (Name, RoomId, IsOn, PowerWatts) VALUES (@Name, @RoomId, @IsOn, @PowerWatts);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """;
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Name",       a.Name);
        cmd.Parameters.AddWithValue("@Room",       a.Room);
        cmd.Parameters.AddWithValue("@IsOn",       a.IsOn);
        cmd.Parameters.AddWithValue("@PowerWatts", a.PowerWatts);
        return (int)cmd.ExecuteScalar()!;
    }

    public void Update(Appliance a)
    {
        using var con = Open();
        const string sql =
            """
            DECLARE @RoomId INT = (SELECT Id FROM Rooms WHERE Name = @Room);
            IF @RoomId IS NULL BEGIN INSERT INTO Rooms(Name) VALUES(@Room); SET @RoomId = SCOPE_IDENTITY(); END
            UPDATE Appliances
            SET Name=@Name, RoomId=@RoomId, IsOn=@IsOn, PowerWatts=@PowerWatts, UpdatedAt=GETUTCDATE()
            WHERE Id=@Id;
            """;
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Id",         a.Id);
        cmd.Parameters.AddWithValue("@Name",       a.Name);
        cmd.Parameters.AddWithValue("@Room",       a.Room);
        cmd.Parameters.AddWithValue("@IsOn",       a.IsOn);
        cmd.Parameters.AddWithValue("@PowerWatts", a.PowerWatts);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var con = Open();
        using var cmd = new SqlCommand("DELETE FROM Appliances WHERE Id=@Id", con);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.ExecuteNonQuery();
    }

    public void Toggle(int id)
    {
        using var con = Open();
        using var cmd = new SqlCommand(
            "UPDATE Appliances SET IsOn=~IsOn, UpdatedAt=GETUTCDATE() WHERE Id=@Id", con);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.ExecuteNonQuery();
    }

    public IEnumerable<string> GetRooms()
    {
        using var con = Open();
        using var cmd = new SqlCommand("SELECT Name FROM Rooms ORDER BY Name", con);
        using var rdr = cmd.ExecuteReader();
        var rooms = new List<string>();
        while (rdr.Read()) rooms.Add(rdr.GetString(0));
        return rooms;
    }
}

// ── tiny extension so Open() stays a one-liner ───────────────────────────────
file static class SqlConnectionExt
{
    internal static SqlConnection Also(this SqlConnection c, Action<SqlConnection> action)
    { action(c); return c; }
}
