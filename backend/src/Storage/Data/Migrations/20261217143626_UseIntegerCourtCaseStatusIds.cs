using Microsoft.EntityFrameworkCore.Migrations;

namespace Storage.Data.Migrations;

public partial class UseIntegerCourtCaseStatusIds : Migration
{
    private const string InProgressGuid = "7a69dca8-426d-4c62-9aa4-a1b306577a3f";
    private const string CompletedGuid = "f7fdf715-5690-4fc6-9bd3-d65b7fe23f66";

    protected override void Up(MigrationBuilder migrationBuilder) =>
        ConvertStatusIds(migrationBuilder, "int", $"""
            CONVERT(int, CASE [Id]
                WHEN '{InProgressGuid}' THEN 1
                WHEN '{CompletedGuid}' THEN 2
                ELSE 2 + SUM(CASE WHEN [Id] NOT IN ('{InProgressGuid}', '{CompletedGuid}') THEN 1 ELSE 0 END)
                    OVER (ORDER BY [Id] ROWS UNBOUNDED PRECEDING)
            END)
            """, useIdentity: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        ConvertStatusIds(migrationBuilder, "uniqueidentifier", $"""
            CASE [Id]
                WHEN 1 THEN CONVERT(uniqueidentifier, '{InProgressGuid}')
                WHEN 2 THEN CONVERT(uniqueidentifier, '{CompletedGuid}')
                ELSE NEWID()
            END
            """, useIdentity: false);

    private static void ConvertStatusIds(
        MigrationBuilder migrationBuilder, string columnType, string newIdExpression, bool useIdentity)
    {
        // Keep the ID mapping and status data while swapping the foreign key and primary key types.
        var updateCases = """
            UPDATE [c]
            SET [NewStatusId] = [s].[NewId]
            FROM [CourtCases] AS [c]
            INNER JOIN [#CaseStatusIdMap] AS [s] ON [c].[StatusId] = [s].[OldId];
            """;
        var copyStatuses = """
            INSERT INTO [CourtCaseStatuses] ([Id], [OwnerId], [Name], [NormalizedName])
            SELECT [NewId], [OwnerId], [Name], [NormalizedName] FROM [#CaseStatusIdMap];
            """;
        if (useIdentity)
            copyStatuses = "SET IDENTITY_INSERT [CourtCaseStatuses] ON;\n" + copyStatuses +
                "\nSET IDENTITY_INSERT [CourtCaseStatuses] OFF;";

        // Separate batches let SQL Server bind column names after the preceding schema changes.
        var sql = $"""
            SELECT [Id] AS [OldId], {newIdExpression} AS [NewId], [OwnerId], [Name], [NormalizedName]
            INTO [#CaseStatusIdMap]
            FROM [CourtCaseStatuses];

            ALTER TABLE [CourtCases] DROP CONSTRAINT [FK_CourtCases_CourtCaseStatuses_StatusId];
            DROP INDEX [IX_CourtCases_StatusId] ON [CourtCases];
            ALTER TABLE [CourtCases] ADD [NewStatusId] {columnType} NULL;
            {ExecuteBatch(updateCases)}
            ALTER TABLE [CourtCases] ALTER COLUMN [NewStatusId] {columnType} NOT NULL;
            ALTER TABLE [CourtCases] DROP COLUMN [StatusId];
            EXEC sp_rename N'CourtCases.NewStatusId', N'StatusId', N'COLUMN';

            DROP TABLE [CourtCaseStatuses];
            CREATE TABLE [CourtCaseStatuses] (
                [Id] {columnType}{(useIdentity ? " IDENTITY(1,1)" : "")} NOT NULL,
                [OwnerId] nvarchar(450) NULL,
                [Name] nvarchar(50) NOT NULL,
                [NormalizedName] nvarchar(50) NOT NULL,
                CONSTRAINT [PK_CourtCaseStatuses] PRIMARY KEY ([Id]),
                CONSTRAINT [FK_CourtCaseStatuses_AspNetUsers_OwnerId]
                    FOREIGN KEY ([OwnerId]) REFERENCES [AspNetUsers] ([Id])
            );
            {ExecuteBatch(copyStatuses)}
            DROP TABLE [#CaseStatusIdMap];

            CREATE UNIQUE INDEX [IX_CourtCaseStatuses_OwnerId_NormalizedName]
                ON [CourtCaseStatuses] ([OwnerId], [NormalizedName]) WHERE [OwnerId] IS NOT NULL;
            {ExecuteBatch("""
                CREATE INDEX [IX_CourtCases_StatusId] ON [CourtCases] ([StatusId]);
                ALTER TABLE [CourtCases] ADD CONSTRAINT [FK_CourtCases_CourtCaseStatuses_StatusId]
                    FOREIGN KEY ([StatusId]) REFERENCES [CourtCaseStatuses] ([Id]);
                """)}
            """;

        migrationBuilder.Sql(ExecuteBatch(sql));
    }

    private static string ExecuteBatch(string sql) => $"EXEC(N'{sql.Replace("'", "''")}');";
}
