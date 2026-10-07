# Step 2 — Branch and Court management

Extract this zip over your solution root (the folder that contains `src`), overwriting
`Result.cs` when asked. Then make the 3 small manual edits and create the migration.

## New files
- Domain: Enums/CourtType, CourtEnvironment, CourtStatus; Entities/Court, BranchOperatingHours
- Application: Branches/*, Courts/*, Abstractions/IBranchService, ICourtService
- Infrastructure: Persistence/Configurations/CourtConfiguration, BranchOperatingHoursConfiguration;
  Services/BranchService, CourtService
- Api: Controllers/ApiControllerBase, BranchesController, CourtsController

## Replaced file
- Application/Common/Result.cs (adds NotFound and Conflict)

## Manual edits (your files, so they keep your formatting)
1. Infrastructure/Persistence/AppDbContext.cs — add two DbSets under the existing ones:

       public DbSet<Court> Courts => Set<Court>();

       public DbSet<BranchOperatingHours> OperatingHours => Set<BranchOperatingHours>();

2. Infrastructure/DependencyInjection.cs — add next to `services.AddScoped<IAuthService, AuthService>();`:

       services.AddScoped<IBranchService, BranchService>();
       services.AddScoped<ICourtService, CourtService>();

3. Api/Program.cs — add `using System.Text.Json.Serialization;` at the top and replace
   `builder.Services.AddControllers();` with:

       builder.Services
           .AddControllers()
           .AddJsonOptions(options =>
           {
               options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
           });

## Migration (from src/PickleballSystem.Api)

    dotnet ef migrations add AddBranchesAndCourts --project ../PickleballSystem.Infrastructure --startup-project .
