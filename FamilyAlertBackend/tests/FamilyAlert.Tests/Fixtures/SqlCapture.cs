using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FamilyAlert.Tests.Fixtures;

/// <summary>Retient le SQL envoyé à la base.</summary>
public sealed class SqlCapture : DbCommandInterceptor
{
    public List<string> Commands { get; } = [];

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Commands.Add(command.CommandText);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
