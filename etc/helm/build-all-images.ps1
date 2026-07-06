./build-image.ps1 -ProjectPath "../../src/Ariel.HR.DbMigrator/Ariel.HR.DbMigrator.csproj" -ImageName hr/dbmigrator
./build-image.ps1 -ProjectPath "../../src/Ariel.HR.HttpApi.Host/Ariel.HR.HttpApi.Host.csproj" -ImageName hr/httpapihost
./build-image.ps1 -ProjectPath "../../angular" -ImageName hr/angular -ProjectType "angular"
