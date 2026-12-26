using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FamilyAlert.Api.Extensions;

internal sealed class EnumQueryBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Metadata.IsEnum ? new EnumQueryBinder(context.Metadata.UnderlyingOrModelType) : null;
    }
}
