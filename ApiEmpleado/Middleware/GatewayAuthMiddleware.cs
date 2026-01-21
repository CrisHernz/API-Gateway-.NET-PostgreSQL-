namespace ApiEmpleado.Middleware
{
    public class GatewayAuthMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IConfiguration _configuration;
        private const string API_KEY_HEADER = "X-Gateway-ApiKey";

        public GatewayAuthMiddleware(RequestDelegate next, IConfiguration configuration)
        {
            _next = next;
            _configuration = configuration;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Permitir acceso a Swagger sin autenticación
            if (context.Request.Path.StartsWithSegments("/swagger") || 
                context.Request.Path.StartsWithSegments("/swagger-ui"))
            {
                await _next(context);
                return;
            }

            // Verificar si se requiere Gateway (modo de contingencia)
            var requireGateway = _configuration.GetValue<bool>("Security:RequireGateway", true);
            
            // Si no se requiere Gateway (modo contingencia), permitir acceso directo
            if (!requireGateway)
            {
                await _next(context);
                return;
            }

            // Validar que la petición viene con el API Key del Gateway
            if (!context.Request.Headers.TryGetValue(API_KEY_HEADER, out var extractedApiKey))
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsJsonAsync(new 
                { 
                    mensaje = "Acceso denegado: Debe acceder a través del API Gateway",
                    codigo = "UNAUTHORIZED_DIRECT_ACCESS",
                    sugerencia = "Si el Gateway está caído, configure Security:RequireGateway=false en appsettings.json"
                });
                return;
            }

            var apiKey = _configuration["GatewayApiKey"];
            if (string.IsNullOrEmpty(apiKey) || !apiKey.Equals(extractedApiKey))
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsJsonAsync(new 
                { 
                    mensaje = "Acceso denegado: API Key inválida",
                    codigo = "INVALID_API_KEY"
                });
                return;
            }

            await _next(context);
        }
    }

    public static class GatewayAuthMiddlewareExtensions
    {
        public static IApplicationBuilder UseGatewayAuth(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<GatewayAuthMiddleware>();
        }
    }
}
