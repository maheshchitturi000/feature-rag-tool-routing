# Database deployment

Apply the scripts to the IntelligentDocumentQA SQL Server database in this order:

1. Run Schema.sql to create or update tables and indexes, including dbo.AppLogs.
2. Run each script in StoredProcedures. These define all procedures used by the service repositories and dbo.AppLogs_Write used by global exception handling.

Repositories call these procedures through Dapper with CommandType.StoredProcedure. Keep table, procedure, and future user-defined function changes in this folder. There are no user-defined SQL functions in the current application.
