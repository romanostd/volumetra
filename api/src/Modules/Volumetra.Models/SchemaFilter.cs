using Microsoft.AspNetCore.Http;
using Volumetra.Common;

namespace Volumetra.Models;

internal sealed class SchemaFilter(DatabaseSchema<ModelsDbContext> schema) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        await schema.EnsureAsync(context.HttpContext.RequestAborted);
        return await next(context);
    }
}
