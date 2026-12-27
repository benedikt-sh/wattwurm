using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using RazorSlices;
using Wattwurm.Core.Users;

namespace Wattwurm.Web.Authentication;

internal static class SignInEndpoints
{
	public const string SignInPath = "/sign-in";

	public const string SignOutPath = "/sign-out";

	private const string StartPath = "/";

	public static void MapSignIn(this IEndpointRouteBuilder endpoints)
	{
		endpoints.MapGet(SignInPath, ShowSignIn).AllowAnonymous();
		endpoints.MapPost(SignInPath, SignInAsync).AllowAnonymous();
		endpoints.MapPost(SignOutPath, SignOutAsync);
	}

	private static IResult ShowSignIn(HttpContext context)
	{
		bool isSignedIn = context.User.Identity?.IsAuthenticated == true;

		return isSignedIn ? Results.Redirect(StartPath) : CreatePage(new SignInModel());
	}

	private static async Task<IResult> SignInAsync(
		[FromForm] string? name,
		[FromForm] string? password,
		HttpContext context,
		UserService users,
		SessionService sessions)
	{
		int? userId = await users.CheckPasswordAsync(name ?? "", password ?? "");
		if (userId is null)
		{
			return CreatePage(new SignInModel(name, HasFailed: true));
		}

		// The new cookie replaces the old one, so its session can no longer be used or signed out.
		if (SessionCookie.Read(context) is { } replacedToken)
		{
			await sessions.DeleteAsync(replacedToken);
		}

		SessionCookie.Write(context, await sessions.CreateAsync(userId.Value));

		return Results.Redirect(StartPath);
	}

	private static async Task<IResult> SignOutAsync(HttpContext context, SessionService sessions)
	{
		if (SessionCookie.Read(context) is { } token)
		{
			await sessions.DeleteAsync(token);
		}

		SessionCookie.Delete(context);

		return Results.Redirect(SignInPath);
	}

	private static IResult CreatePage(SignInModel model)
	{
		return Results.RazorSlice<Slices.SignIn, SignInModel>(
			model,
			model.HasFailed ? StatusCodes.Status400BadRequest : StatusCodes.Status200OK);
	}
}
