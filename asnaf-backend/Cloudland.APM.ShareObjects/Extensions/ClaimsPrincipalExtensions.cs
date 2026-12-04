using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;

namespace Cloudland.APM.ShareObjects.Extensions;

public static class ClaimsPrincipalExtensions
{
    private static readonly string[] UserIdClaimTypes =
    [
        ClaimTypes.Sid,
        ClaimTypes.NameIdentifier,
        "jti",
        "sub",
        "userId",
        "UserId",
        "id",
        "Id",
        "uid"
    ];

    /// <summary>
    /// Safely retrieves the user identifier from the ClaimsPrincipal.
    /// Checks standard claims (Sid, NameIdentifier, jti, sub, userId) and parses Guid.
    /// </summary>
    public static Guid? GetUserId(this ClaimsPrincipal? principal)
    {
        if (principal == null)
            return null;

        foreach (var claimType in UserIdClaimTypes)
        {
            var value = principal.FindFirst(claimType)?.Value;
            if (!string.IsNullOrEmpty(value) && Guid.TryParse(value, out var parsedGuid))
            {
                return parsedGuid;
            }
        }

        // Fallback: search any claim containing a valid non-empty Guid
        foreach (var claim in principal.Claims)
        {
            if (Guid.TryParse(claim.Value, out var fallbackGuid) && fallbackGuid != Guid.Empty)
            {
                return fallbackGuid;
            }
        }

        return null;
    }

    /// <summary>
    /// Retrieves the user identifier or throws an InvalidOperationException if not present or unauthenticated.
    /// </summary>
    public static Guid GetRequiredUserId(this ClaimsPrincipal? principal)
    {
        return principal.GetUserId() 
            ?? throw new InvalidOperationException("User ID could not be resolved from authenticated claims.");
    }

    /// <summary>
    /// Retrieves the username from the ClaimsPrincipal.
    /// </summary>
    public static string? GetUsername(this ClaimsPrincipal? principal)
    {
        if (principal == null)
            return null;

        return principal.FindFirst(ClaimTypes.Name)?.Value
            ?? principal.FindFirst("name")?.Value
            ?? principal.FindFirst("username")?.Value;
    }

    /// <summary>
    /// Retrieves all role claims assigned to the user.
    /// </summary>
    public static IEnumerable<string> GetRoles(this ClaimsPrincipal? principal)
    {
        if (principal == null)
            return Enumerable.Empty<string>();

        return principal.FindAll(ClaimTypes.Role)
            .Select(c => c.Value)
            .Concat(principal.FindAll("role").Select(c => c.Value))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks whether the user has a specific role (case-insensitive).
    /// </summary>
    public static bool HasRole(this ClaimsPrincipal? principal, string role)
    {
        if (principal == null || string.IsNullOrWhiteSpace(role))
            return false;

        return principal.GetRoles().Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Returns the primary role claim for the authenticated user, normalized to lowercase.
    /// </summary>
    public static string? GetUserRole(this ClaimsPrincipal? principal)
    {
        return principal?.GetRoles().FirstOrDefault()?.ToLowerInvariant();
    }
}

