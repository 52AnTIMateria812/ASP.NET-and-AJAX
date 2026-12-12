using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HW4.Api.Binding;

public sealed class CsvGuidArrayBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (value == ValueProviderResult.None || string.IsNullOrWhiteSpace(value.FirstValue))
        {
            bindingContext.Result = ModelBindingResult.Success(Array.Empty<Guid>());
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, value);
        var rawIds = value.FirstValue.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var ids = new List<Guid>(rawIds.Length);

        foreach (var rawId in rawIds)
        {
            if (!Guid.TryParse(rawId, out var id))
            {
                bindingContext.ModelState.TryAddModelError(
                    bindingContext.ModelName,
                    $"«{rawId}» не является корректным идентификатором.");
                bindingContext.Result = ModelBindingResult.Failed();
                return Task.CompletedTask;
            }

            ids.Add(id);
        }

        bindingContext.Result = ModelBindingResult.Success(ids.Distinct().ToArray());
        return Task.CompletedTask;
    }
}
