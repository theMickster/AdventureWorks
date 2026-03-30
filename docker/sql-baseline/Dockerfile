# AdventureWorks baseline for the SQL-backed tests in Azure Pipelines. The build context is a directory that
# holds only the .bak. To build it, see "Refresh the pipeline baseline" in
# tools/console-apps/AdventureWorks.DbReset.Console/README.md.
# Do not add --chmod=0444 to COPY: it also applies to the new /baseline directory, and SQL Server then cannot open the file.
FROM mcr.microsoft.com/mssql/server:2025-CU11-GDR1-ubuntu-24.04@sha256:8b39805405ae65bd6342cc9e848ee8fe33f7af819b85899654610c368ebfb901
COPY --chown=mssql:root adventureworks_baseline.bak /baseline/adventureworks.bak
