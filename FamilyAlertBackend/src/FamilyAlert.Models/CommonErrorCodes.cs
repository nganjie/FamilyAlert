namespace FamilyAlert.Models;

public static class CommonErrorCodes
{
    public const string Unexpected = "server.unexpected";
    public const string RouteNotFound = "route.not_found";
    public const string InvalidRequest = "request.invalid";
    public const string ConcurrentUpdate = "data.concurrent_update";
    public const string DatabaseUnreachable = "health.database_unreachable";
}
