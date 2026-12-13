using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace BookStore.Api.Swagger;

public sealed class ConfigureSwaggerOptions(
    IApiVersionDescriptionProvider versionProvider) : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions options)
    {
        foreach (var description in versionProvider.ApiVersionDescriptions)
        {
            options.SwaggerDoc(description.GroupName, new OpenApiInfo
            {
                Title = "BookStore API",
                Version = description.ApiVersion.ToString(),
                Description = description.IsDeprecated
                    ? "Deprecated API version. Use v2."
                    : "Current API version."
            });
        }
    }
}
