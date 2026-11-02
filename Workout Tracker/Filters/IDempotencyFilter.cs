using Microsoft.Extensions.Caching.Memory;

namespace Workout_Tracker.Filters
{
    public class IDempotencyFilter : IEndpointFilter
    {
        private readonly IMemoryCache _cache;

        public IDempotencyFilter(IMemoryCache cache)
        {
            _cache = cache;
        }

        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            var httpContext = context.HttpContext;

            httpContext.Request.Headers.TryGetValue("Idempotency-Key", out var keyValue);

            if(string.IsNullOrWhiteSpace(keyValue))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Encabezado requerido faltante",
                    detail: "El encabezado 'Idempotency-Key' es obligatorio para esta operacion.",
                    instance: httpContext.Request.Path
                    );
            }
            var key = $"idempotency_{keyValue}";

            if(_cache.TryGetValue(key, out var cachedResponse))
            {
                return cachedResponse;
            }

            var result = await next(context); ;

            _cache.Set(key, result, TimeSpan.FromHours(24));

            return result; ;

        }
    }
}
