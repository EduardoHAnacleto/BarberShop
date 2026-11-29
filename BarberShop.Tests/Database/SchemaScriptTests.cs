using FluentAssertions;
using System.Text.RegularExpressions;

namespace BarberShop.Tests.Database;

/// <summary>
/// database/schema.sql is run by sqlcmd in the sqlserver-init container and
/// never by these tests, which have no database to run it against. So these
/// read the script and the compose file instead, the way HubQueryTokenTests
/// reads its sources: the defects they guard are about what the text says —
/// a check that runs before the CREATE, and a flag that makes its failure
/// stop the stack.
/// </summary>
public class SchemaScriptTests
{
    private static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !File.Exists(Path.Combine(dir.FullName, "BarberShop.API", "BarberShop.API.csproj")))
            dir = dir.Parent;

        dir.Should().NotBeNull("the tests must run inside the repository");
        return Path.Combine(dir!.FullName, Path.Combine(parts));
    }

    // Line endings depend on the checkout (core.autocrlf), not on the file.
    private static string Read(params string[] parts) =>
        File.ReadAllText(RepoFile(parts)).Replace("\r\n", "\n");

    [Fact]
    public void BookingKey_IsOnlyCreatedAfterCheckingForExistingDuplicates()
    {
        var script = Read("database", "schema.sql");

        var create = script.IndexOf(
            "CREATE UNIQUE INDEX [UX_Appointments_Worker_ScheduledFor_Active]", StringComparison.Ordinal);
        create.Should().BePositive();

        // The batch that creates the index, from its existence check to GO.
        var batchStart = script.LastIndexOf(
            "IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'UX_Appointments_Worker_ScheduledFor_Active')",
            create, StringComparison.Ordinal);
        batchStart.Should().BePositive();
        var batch = script[batchStart..create];

        // A duplicate check over the same columns and filter as the index...
        batch.Should().MatchRegex(
            @"GROUP BY \[AppointmentWorkerId\], \[AppointmentScheduledFor\]\s+HAVING COUNT\(\*\) > 1");
        batch.Should().Contain("WHERE [AppointmentStatus] IN (0, 1)");

        // ...that fails loudly (severity 16 is an error sqlcmd -b exits on)
        // and does not try to repair the data itself.
        batch.Should().MatchRegex(@"RAISERROR\(N'Cannot create UX_Appointments_Worker_ScheduledFor_Active:[^']*', 16, 1\)");
        batch.Should().NotMatchRegex(@"(?i)\bUPDATE\b|\bDELETE\b");
    }

    [Fact]
    public void SchemaInit_StopsOnTheFirstError()
    {
        var compose = Read("docker-compose.yml");

        var init = Regex.Match(compose, @"(?ms)^  sqlserver-init:\n(.*?)(?=^  \S)");
        init.Success.Should().BeTrue("docker-compose.yml defines the sqlserver-init service");

        // Without -b sqlcmd reports the error, runs the rest of the script
        // and exits 0, so the api starts against a schema that is missing
        // whatever failed.
        init.Groups[1].Value.Should().Contain("\"/opt/mssql-tools18/bin/sqlcmd\"")
            .And.Contain("\"-b\"");
    }
}
