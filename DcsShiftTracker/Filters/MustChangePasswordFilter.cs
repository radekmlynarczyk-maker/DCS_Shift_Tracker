using DcsShiftTracker.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DcsShiftTracker.Filters
{
    /// <summary>
    /// Użytkownik z hasłem tymczasowym (nadanym przez administratora) nie może korzystać
    /// z aplikacji, dopóki nie ustawi własnego hasła - każde żądanie trafia na stronę zmiany hasła.
    /// </summary>
    public class MustChangePasswordFilter : IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
            var user = context.HttpContext.User;
            if (user.Identity?.IsAuthenticated != true ||
                !user.HasClaim(AppClaimsPrincipalFactory.MustChangePasswordClaim, "true"))
                return;

            var controller = context.RouteData.Values["controller"] as string;
            var action = context.RouteData.Values["action"] as string;

            var allowed = string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase) &&
                          (string.Equals(action, "ChangePassword", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase));
            var isError = string.Equals(controller, "Home", StringComparison.OrdinalIgnoreCase) &&
                          string.Equals(action, "Error", StringComparison.OrdinalIgnoreCase);

            if (!allowed && !isError)
                context.Result = new RedirectToActionResult("ChangePassword", "Account", null);
        }

        public void OnActionExecuted(ActionExecutedContext context) { }
    }
}
