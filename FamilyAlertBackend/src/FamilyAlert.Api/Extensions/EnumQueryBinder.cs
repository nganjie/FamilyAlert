using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FamilyAlert.Api.Extensions;

/// <summary>Lit une énumération dans l'adresse comme dans le JSON : <c>pending_approval</c>. Les nombres sont refusés.</summary>
internal sealed class EnumQueryBinder(Type type) : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);
        var result = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (result.FirstValue is not { Length: > 0 } text)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, result);
        var name = Enum.GetNames(type).FirstOrDefault(n => JsonNamingPolicy.SnakeCaseLower.ConvertName(n) == text);
        if (name is null)
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, $"The value '{text}' is not valid.");
        }
        else
        {
            bindingContext.Result = ModelBindingResult.Success(Enum.Parse(type, name));
        }

        return Task.CompletedTask;
    }
}
