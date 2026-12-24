using FamilyAlert.Entities.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FamilyAlert.Entities;

/// <summary>Contexte utilisé par « dotnet ef ». La connexion n'est lue que pour appliquer les migrations.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FamilyAlertDataContext>
{
    public FamilyAlertDataContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? "Host=localhost;Database=familyalert";
        var options = new DbContextOptionsBuilder<FamilyAlertDataContext>()
            .UseNpgsql(connection)
            .UseSnakeCaseNamingConvention()
            .Options;
        return new FamilyAlertDataContext(options, new SystemContext(), TimeProvider.System);
    }

    private sealed class SystemContext : ICurrentContext
    {
        public Guid? EstablishmentId => null;

        public Guid? ActorId => null;

        public ActorType ActorType => ActorType.System;
    }
}
