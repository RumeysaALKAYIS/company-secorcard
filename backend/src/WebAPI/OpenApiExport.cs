using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;

namespace WebAPI;

/// <summary>
/// Writes the Swagger "v1" document to a file (plan 0001 step 5): the source of the generated
/// TypeScript client (`frontend/src/api/schema.d.ts`) and of the `api-contract` check step.
/// </summary>
public static class OpenApiExport
{
    public const string Switch = "--export-openapi";

    public static string? TryGetPath(string[] args)
    {
        int index = Array.IndexOf(args, Switch);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    public static async Task WriteAsync(IServiceProvider services, string path)
    {
        OpenApiDocument document = services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        string json = await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_0);
        // LF line endings and a trailing newline: identical bytes on Windows and Linux CI.
        await File.WriteAllTextAsync(path, json.ReplaceLineEndings("\n") + "\n");
    }
}
