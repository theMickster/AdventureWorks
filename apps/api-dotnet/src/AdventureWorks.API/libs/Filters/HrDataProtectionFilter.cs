using AdventureWorks.Common.Constants;
using AdventureWorks.Common.Filtering;
using AdventureWorks.Models.Features.HumanResources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AdventureWorks.API.libs.Filters;

/// <summary>
/// Keeps HR data from callers who lack the HR or Admin role, for every controller action.
/// </summary>
internal sealed class HrDataProtectionFilter(IAuthorizationService authorizationService)
    : IAsyncActionFilter, IAsyncResultFilter
{
    private readonly IAuthorizationService _authorizationService =
        authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));

    /// <summary>
    /// Returns no matches for a national ID search by a caller who may not read national IDs,
    /// because which rows match would otherwise reveal the ID.
    /// </summary>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var searchesByNationalId = context.ActionArguments.Values
            .OfType<EmployeeSearchModel>()
            .Any(x => !string.IsNullOrWhiteSpace(x.NationalIdNumber));

        if (searchesByNationalId && !await CanReadHrDataAsync(context))
        {
            var paging = context.ActionArguments.Values.OfType<EmployeeParameter>().Single();
            context.Result = new OkObjectResult(new EmployeeSearchResultModel
            {
                PageNumber = paging.PageNumber,
                PageSize = paging.PageSize,
                Results = []
            });
            return;
        }

        await next();
    }

    /// <summary>
    /// Redacts response models that carry HR data.
    /// </summary>
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        IEnumerable<IHrRestrictedModel> models = (context.Result as ObjectResult)?.Value switch
        {
            IHrRestrictedModel model => [model],
            IEnumerable<IHrRestrictedModel> many => many,
            _ => []
        };

        if (models.Any() && !await CanReadHrDataAsync(context))
        {
            foreach (var model in models)
            {
                model.RedactHrFields();
            }
        }

        await next();
    }

    private async Task<bool> CanReadHrDataAsync(FilterContext context)
    {
        var result = await _authorizationService.AuthorizeAsync(
            context.HttpContext.User, AuthorizationConstants.HrPolicy);

        return result.Succeeded;
    }
}
