using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace PoshuBiniyog.API.Data;

public class WriteTransaction : IAsyncActionFilter
{
    private readonly ApplicationDbContext _db;

    public WriteTransaction(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;

        if (HttpMethods.IsGet(request.Method) ||
            request.Path.StartsWithSegments("/api/Auth/login") ||
            request.Path.StartsWithSegments("/api/Auth/logout") ||
            request.Path.StartsWithSegments("/api/Uploads"))
        {
            await next();
            return;
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            var result = await next();

            int statusCode =
                (result.Result as IStatusCodeActionResult)?.StatusCode
                ?? context.HttpContext.Response.StatusCode;

            if (result.Exception == null &&
                statusCode < 400)
            {
                await transaction.CommitAsync();
            }
            else
            {
                await transaction.RollbackAsync();
            }
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}