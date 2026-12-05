using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AniVault.Api.Anivault;
using AniVault.Database;
using AniVault.Database.Context;
using AniVault.Services.Classes.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using TL;

namespace AniVault.Api.Extensions;

public static class ApiServiceBuilderExtension
{
    public static IServiceCollection SetupApiServices(this IServiceCollection services, IConfigurationManager config)
    {
        services.AddAuthentication(options =>
            {
                options.DefaultScheme = "Bearer";
                options.DefaultAuthenticateScheme = "Bearer";
                options.DefaultChallengeScheme = "Bearer";
            })
            .AddJwtBearer("Bearer", options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = config["Jwt:Issuer"],
                    ValidAudience = config["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(config["Jwt:Key"] ??
                                                           throw new InvalidOperationException(
                                                               "JWT key configuration is missing"))),
                };
            });
        services.AddExceptionHandler<ExceptionHandler>();
        services.AddAuthorization();
        services.AddOpenApi(option => option.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
        return services.AddEndpointsApiExplorer();
    }

    public static void SetupApiConfiguration(this WebApplication app)
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options =>
        {
            options.AddPreferredSecuritySchemes("Bearer");
            options.Authentication = new ScalarAuthenticationOptions
            {
                PreferredSecuritySchemes = ["Bearer"]
            };
        });
        app.UseMiddleware<RequestMiddleware>();
        app.UseExceptionHandler("/error");
        app.UseAuthentication();
        app.UseAuthorization();

        if (app.Environment.IsDevelopment())
        {
            var securityApi = app.MapGroup("/security");
            securityApi.MapPost("/addApiUser", (string username, AniVaultDbContext dbContext) =>
            {
                var apiUser = new ApiUser(username);
                dbContext.ApiUsers.Add(apiUser);
                dbContext.SaveChanges();
                return apiUser.ApiKey;
            });
            //securityApi.MapGet("/testJWT", () => "hello").UseAuthentication();
        }

        app.MapTelegramClientApis();
        app.MapConfigurationApis();
        app.MapGet("/testExc", () =>
        {
            throw new NotImplementedException();
        });
        app.MapPost("/login", (IConfiguration configuration, string username, string password) =>
        {
            //todo gestire login
            var key = configuration["Jwt:Key"] ??
                      throw new InvalidOperationException("JWT key configuration is missing");
            var issuer = configuration["Jwt:Issuer"] ??
                         throw new InvalidOperationException("JWT Issuer configuration is missing");
            var audience = configuration["Jwt:Audience"] ??
                           throw new InvalidOperationException("JWT Audience configuration is missing");

            var securityKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: new[] { new Claim(ClaimTypes.Name, username) },
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials);

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
            return tokenString;
        });

        

        // var todosApi = app.MapGroup("/todos");
        // todosApi.MapGet("/hello", () => "Hello world!");
        // todosApi.MapGet("/helloSecure", (HttpContext context) =>
        //     {
        //         var userId = (int)context.Items["userId"];
        //         return $"hello user {userId}";
        //     })
        //     .UseSecurity();
    }

    public static RouteHandlerBuilder UseAuthentication(this RouteHandlerBuilder builder)
    {
        return builder.AddOpenApiOperationTransformer((operation, _, _) =>
        {
            operation.Metadata ??= new Dictionary<string, object>();
            operation.Metadata["secure"] = true;
            return Task.CompletedTask;
        }).RequireAuthorization();
    }

    internal sealed class BearerSecuritySchemeTransformer(
        Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider authenticationSchemeProvider)
        : IOpenApiDocumentTransformer
    {
        public async Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
            CancellationToken cancellationToken)
        {
            var authenticationSchemes = await authenticationSchemeProvider.GetAllSchemesAsync();

            if (authenticationSchemes.Any(authScheme => authScheme.Name == "Bearer"))
            {
                // Define the Bearer security scheme
                var bearerScheme = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWT Authorization header using the Bearer scheme."
                };

                // Ensure components are initialized
                document.Components ??= new OpenApiComponents();

                // Add the scheme to the document components
                document.AddComponent("Bearer", bearerScheme);

                // Create a security requirement referencing the scheme
                var securityRequirement = new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                };

                // Apply the requirement to all operations
                foreach (var operation in document.Paths.Values.SelectMany(p => p.Operations))
                {
                    operation.Value.Metadata ??= new Dictionary<string, object>();
                    if (operation.Value.Metadata.ContainsKey("secure"))
                    {
                        operation.Value.Security ??= new List<OpenApiSecurityRequirement>();
                        operation.Value.Security.Add(securityRequirement);
                    }
                }
            }
        }
    }
}