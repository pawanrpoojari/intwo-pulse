using System.Security.Claims;
using IntwoPulse.Api.Extensions;
using IntwoPulse.Application.Dtos;
using IntwoPulse.Application.Mapping;
using IntwoPulse.Domain.Entities;
using IntwoPulse.Domain.Enums;
using IntwoPulse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace IntwoPulse.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var me = api.MapGroup("/me").RequireAuthorization();

        me.MapPost("/register", RegisterAsync)
            .WithName("RegisterCurrentUser");

        me.MapGet("/profile", GetProfileAsync)
            .WithName("GetCurrentUserProfile");

        return api;
    }

    private static async Task<IResult> RegisterAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        var oid = user.GetEntraObjectId();
        var tid = user.GetEntraTenantId();
        var email = user.GetEmail();

        if (string.IsNullOrWhiteSpace(oid) || string.IsNullOrWhiteSpace(tid) || string.IsNullOrWhiteSpace(email))
        {
            var detail = "The sign-in token is missing required identity claims (oid, tid, or email).";
            if (environment.IsDevelopment())
            {
                detail += $" Missing: oid={(oid is null ? "yes" : "no")}, tid={(tid is null ? "yes" : "no")}, email={(email is null ? "yes" : "no")}.";
                detail += " Re-authorize in Swagger (openid scope is now included) or add optional claims on the API app registration.";
            }

            return Results.Problem(
                detail: detail,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid token");
        }

        var existing = await db.Users
            .IgnoreQueryFilters()
            .Include(u => u.Customer)
            .Include(u => u.LegalEntities)
            .Include(u => u.FeatureFlags)
            .FirstOrDefaultAsync(u => u.EntraObjectId == oid && u.EntraTenantId == tid, cancellationToken);

        if (existing is not null)
        {
            return Results.Ok(UserMapping.ToProfileDto(existing));
        }

        var entity = new User
        {
            EntraObjectId = oid,
            EntraTenantId = tid,
            Email = email,
            DisplayName = user.GetDisplayName(),
            Status = UserStatus.Pending,
        };

        db.Users.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(UserMapping.ToProfileDto(entity));
    }

    private static async Task<IResult> GetProfileAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var oid = user.GetEntraObjectId();
        var tid = user.GetEntraTenantId();

        if (string.IsNullOrWhiteSpace(oid) || string.IsNullOrWhiteSpace(tid))
        {
            return Results.Problem(
                detail: "The sign-in token is missing required identity claims.",
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid token");
        }

        var profile = await db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(u => u.Customer)
            .Include(u => u.LegalEntities)
            .Include(u => u.FeatureFlags)
            .FirstOrDefaultAsync(u => u.EntraObjectId == oid && u.EntraTenantId == tid, cancellationToken);

        if (profile is null)
        {
            return Results.Problem(
                detail: "No Intwo Pulse profile found. Call POST /me/register after first sign-in.",
                statusCode: StatusCodes.Status404NotFound,
                title: "Profile not found");
        }

        return Results.Ok(UserMapping.ToProfileDto(profile));
    }
}
